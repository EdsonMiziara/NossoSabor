// =============================================================
// Nosso Sabor — infraestrutura no Azure
//
//   (site Angular na Vercel e fotos no Cloudinary, fora deste template)
//   App Service Linux F1 (grátis)  API .NET 10 com Managed Identity
//   Azure SQL serverless (grátis)  banco, autenticação só via Entra ID
//
//   Só entram aqui recursos que são gratuitos para sempre. Por isso não há Key Vault
//   (cobra por operação) nem Storage Account (só é grátis nos primeiros 12 meses).
//
// Deploy:
//   az deployment group create -g rg-nossosabor -f infra/main.bicep -p infra/main.bicepparam
// =============================================================

targetScope = 'resourceGroup'

@description('Prefixo curto usado no nome dos recursos (só letras minúsculas e números).')
@minLength(3)
@maxLength(12)
param appName string = 'nossosabor'

@description('Região dos recursos.')
param location string = resourceGroup().location

@description('Plano da API. Só o F1 é gratuito; os outros ficam bloqueados para evitar cobrança.')
@allowed(['F1'])
param apiPlanSku string = 'F1'

@description('Endereços do site na Vercel liberados no CORS, ex.: ["https://nossosabor.vercel.app"].')
@minLength(1)
param frontendOrigins array

@description('Login (e-mail) do administrador Entra ID do SQL Server.')
param sqlAdminLogin string

@description('Object ID desse administrador no Entra ID (az ad signed-in-user show --query id -o tsv).')
param sqlAdminObjectId string

@description('Chave de assinatura dos tokens JWT (mínimo 32 caracteres).')
@secure()
@minLength(32)
param jwtKey string

@description('Autores criados quando o banco ainda não tem nenhuma conta: [{ email, displayName }].')
param authors array

@description('E-mail do autor que vira o único superadmin. Só vale enquanto não existir um.')
param superAdminEmail string = ''

@description('Senha inicial dos autores (troquem depois em Painel > Minha conta).')
@secure()
@minLength(8)
param authorsInitialPassword string

@description('Cloud name da conta gratuita do Cloudinary, onde ficam as fotos.')
@minLength(1)
param cloudinaryCloudName string

@description('API key do Cloudinary (Settings > API Keys).')
@minLength(1)
param cloudinaryApiKey string

@description('API secret do Cloudinary.')
@secure()
@minLength(1)
param cloudinaryApiSecret string

@description('Deploy Hook da Vercel, para refazer o site quando o conteúdo mudar. Vazio desliga o aviso.')
@secure()
param vercelDeployHookUrl string = ''

@description('Chave da API do Resend, para enviar os e-mails de confirmação e de nova senha. Vazia desliga o envio.')
@secure()
param resendApiKey string = ''

@description('Remetente dos e-mails, em um domínio verificado no Resend. Obrigatório com a chave.')
param emailFrom string = ''

@description('Endereço do site, usado nos links dos e-mails. Obrigatório com a chave.')
param siteUrl string = ''

@description('Nominatim, para achar as coordenadas pelo endereço. Vazio desliga. Regras de uso: https://operations.osmfoundation.org/policies/nominatim/')
param geocodingBaseUrl string = ''

@description('Cria os 3 restaurantes do site antigo se o banco estiver vazio. Use true só no primeiro deploy.')
param seedDemoData bool = false

var suffix = uniqueString(resourceGroup().id)
var names = {
  plan: 'plan-${appName}'
  api: 'app-${appName}-api-${suffix}'
  sqlServer: 'sql-${appName}-${suffix}'
  database: 'sqldb-${appName}'
}

// ---------- Banco de dados ----------

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: names.sqlServer
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      login: sqlAdminLogin
      sid: sqlAdminObjectId
      tenantId: subscription().tenantId
      principalType: 'User'
    }
  }
}

// Libera o acesso a partir de serviços do Azure (o App Service).
resource sqlAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: { startIpAddress: '0.0.0.0', endIpAddress: '0.0.0.0' }
}

// Serverless com a oferta gratuita (100 mil vCore-segundos/mês); pausa ao atingir o limite.
resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: names.database
  location: location
  sku: { name: 'GP_S_Gen5_1', tier: 'GeneralPurpose' }
  properties: {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    autoPauseDelay: 60 // com useFreeLimit + AutoPause, o Azure só aceita o valor padrão (60 min)
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368
    requestedBackupStorageRedundancy: 'Local' // a configuração da oferta gratuita
  }
}

// ---------- API ----------

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: names.plan
  location: location
  sku: { name: apiPlanSku, tier: 'Free' }
  kind: 'linux'
  properties: { reserved: true }
}

var corsSettings = map(range(0, length(frontendOrigins)), i => {
  name: 'Cors__AllowedOrigins__${i}'
  value: frontendOrigins[i]
})

var authorSettings = flatten(map(range(0, length(authors)), i => [
  { name: 'Seed__Users__${i}__Email', value: authors[i].email }
  { name: 'Seed__Users__${i}__DisplayName', value: authors[i].displayName }
  { name: 'Seed__Users__${i}__Password', value: authorsInitialPassword }
]))

resource api 'Microsoft.Web/sites@2023-12-01' = {
  name: names.api
  location: location
  kind: 'app,linux'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: false // não existe no plano gratuito
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: concat([
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'ConnectionStrings__Default', value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${names.database};Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;' }
        { name: 'Jwt__Key', value: jwtKey }
        { name: 'ReverseProxy__Enabled', value: 'true' } // o App Service informa o IP do visitante no X-Forwarded-For
        { name: 'Storage__Provider', value: 'Cloudinary' }
        { name: 'Storage__Cloudinary__CloudName', value: cloudinaryCloudName }
        { name: 'Storage__Cloudinary__ApiKey', value: cloudinaryApiKey }
        { name: 'Storage__Cloudinary__ApiSecret', value: cloudinaryApiSecret }
        { name: 'SitePublishing__DeployHookUrl', value: vercelDeployHookUrl }
        { name: 'Geocoding__BaseUrl', value: geocodingBaseUrl }
        { name: 'Email__ApiKey', value: resendApiKey }
        { name: 'Email__From', value: emailFrom }
        { name: 'Email__SiteUrl', value: siteUrl }
        { name: 'Seed__MigrateOnStartup', value: 'false' } // as migrations são aplicadas à mão (veja o README)
        { name: 'Seed__SuperAdminEmail', value: superAdminEmail }
        { name: 'Seed__DemoData', value: string(seedDemoData) }
      ], corsSettings, authorSettings)
    }
  }
}

// ---------- Saídas ----------

output apiName string = api.name
output apiUrl string = 'https://${api.properties.defaultHostName}'
output sqlServerName string = sqlServer.name
output databaseName string = database.name

// =============================================================
// Nosso Sabor — infraestrutura no Azure
//
//   (frontend Angular hospedado na Vercel, fora deste template)
//   App Service Linux (F1/B1) .... API .NET 10 com Managed Identity
//   Azure SQL serverless (free) .. banco, autenticação só via Entra ID
//   Storage Account .............. fotos dos restaurantes (container público)
//   Key Vault .................... chave JWT e senha inicial dos autores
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

@description('Plano da API: F1 (gratuito, "dorme" sem uso) ou B1 (~US$ 13/mês, sempre ligado).')
@allowed(['F1', 'B1'])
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

@description('Autores do blog criados no primeiro start: [{ email, displayName }].')
param authors array

@description('Senha inicial dos autores (troquem depois em Painel > Minha conta).')
@secure()
@minLength(8)
param authorsInitialPassword string

var suffix = uniqueString(resourceGroup().id)
var names = {
  plan: 'plan-${appName}'
  api: 'app-${appName}-api-${suffix}'
  sqlServer: 'sql-${appName}-${suffix}'
  database: 'sqldb-${appName}'
  storage: take('st${appName}${suffix}', 24)
  keyVault: take('kv-${appName}-${suffix}', 24)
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
    autoPauseDelay: 15 // minutos sem uso até pausar; menos tempo acordado = cota grátis dura mais
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368
  }
}

// ---------- Fotos ----------

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: names.storage
  location: location
  sku: { name: 'Standard_LRS' }
  kind: 'StorageV2'
  properties: {
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: true // as fotos são públicas por natureza
    allowSharedKeyAccess: false // escrita só via Managed Identity
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
}

resource imagesContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: 'images'
  properties: { publicAccess: 'Blob' }
}

// ---------- Segredos ----------

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: names.keyVault
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
  }
}

resource jwtKeySecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'jwt-key'
  properties: { value: jwtKey }
}

resource authorsPasswordSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'authors-initial-password'
  properties: { value: authorsInitialPassword }
}

// ---------- API ----------

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: names.plan
  location: location
  sku: { name: apiPlanSku, tier: isFreePlan ? 'Free' : 'Basic' }
  kind: 'linux'
  properties: { reserved: true }
}

// O plano gratuito não permite "Always On" nem health check.
var isFreePlan = apiPlanSku == 'F1'

var corsSettings = map(range(0, length(frontendOrigins)), i => {
  name: 'Cors__AllowedOrigins__${i}'
  value: frontendOrigins[i]
})

var authorSettings = flatten(map(range(0, length(authors)), i => [
  { name: 'Seed__Users__${i}__Email', value: authors[i].email }
  { name: 'Seed__Users__${i}__DisplayName', value: authors[i].displayName }
  { name: 'Seed__Users__${i}__Password', value: '@Microsoft.KeyVault(SecretUri=${authorsPasswordSecret.properties.secretUri})' }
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
      alwaysOn: !isFreePlan
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      healthCheckPath: isFreePlan ? null : '/health'
      appSettings: concat([
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'ConnectionStrings__Default', value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${names.database};Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;' }
        { name: 'Jwt__Key', value: '@Microsoft.KeyVault(SecretUri=${jwtKeySecret.properties.secretUri})' }
        { name: 'Storage__Provider', value: 'AzureBlob' }
        { name: 'Storage__AzureBlob__AccountUrl', value: storage.properties.primaryEndpoints.blob }
        { name: 'Storage__AzureBlob__ContainerName', value: imagesContainer.name }
        { name: 'Seed__MigrateOnStartup', value: 'true' }
        { name: 'Seed__DemoData', value: 'true' }
      ], corsSettings, authorSettings)
    }
  }
}

// ---------- Permissões da Managed Identity da API ----------

var roles = {
  keyVaultSecretsUser: '4633458b-17de-408a-b874-0445c86b69e6'
  storageBlobDataContributor: 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
}

resource apiCanReadSecrets 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, api.id, roles.keyVaultSecretsUser)
  properties: {
    principalId: api.identity.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.keyVaultSecretsUser)
  }
}

resource apiCanWriteImages 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, api.id, roles.storageBlobDataContributor)
  properties: {
    principalId: api.identity.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.storageBlobDataContributor)
  }
}

// ---------- Saídas ----------

output apiName string = api.name
output apiUrl string = 'https://${api.properties.defaultHostName}'
output sqlServerName string = sqlServer.name
output databaseName string = database.name

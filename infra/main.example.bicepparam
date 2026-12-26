using 'main.bicep'

// Copie este arquivo para main.bicepparam (que não vai para o GitHub) e preencha.
param appName = 'nossosabor'
param location = 'canadaeast'

// Plano gratuito. A API "dorme" sem uso.
param apiPlanSku = 'F1'

// Endereço(s) do site na Vercel. Inclua o domínio próprio quando tiver.
param frontendOrigins = [
  'https://seu-site.vercel.app'
  'https://nossosabor.edsonmiziara.com'
]

param sqlAdminLogin = 'seu-email@exemplo.com'
param sqlAdminObjectId = '00000000-0000-0000-0000-000000000000'

param authors = [
  { email: 'autor@exemplo.com', displayName: 'Autor' }
]

// Quem cuida das contas e permissões. Precisa ser um dos autores acima.
param superAdminEmail = 'autor@exemplo.com'

// Fotos: os dois valores estão em Settings > API Keys, no painel do Cloudinary.
param cloudinaryCloudName = 'sua-conta'
param cloudinaryApiKey = '000000000000000'

// Mapa: preencha com 'https://nominatim.openstreetmap.org' depois de ler as regras de uso
// (https://operations.osmfoundation.org/policies/nominatim/). Vazio, o autor informa as coordenadas à mão.
param geocodingBaseUrl = ''

// E-mails de confirmação e de nova senha: veja "Envio de e-mails" no README.
param emailFrom = 'Nosso Sabor <conta@nossosabor.edsonmiziara.com>'
param siteUrl = 'https://nossosabor.edsonmiziara.com'

// Segredos: NUNCA escreva aqui. Passe por variável de ambiente:
//   $env:JWT_KEY = (openssl rand -base64 48)
//   $env:AUTHORS_PASSWORD = '...'
//   $env:CLOUDINARY_API_SECRET = '...'
//   $env:VERCEL_DEPLOY_HOOK = '...'   (opcional, só depois de conectar a Vercel ao GitHub)
//   $env:RESEND_API_KEY = '...'       (opcional; vazia desliga o envio de e-mails)
param jwtKey = readEnvironmentVariable('JWT_KEY')
param authorsInitialPassword = readEnvironmentVariable('AUTHORS_PASSWORD')
param cloudinaryApiSecret = readEnvironmentVariable('CLOUDINARY_API_SECRET')
param vercelDeployHookUrl = readEnvironmentVariable('VERCEL_DEPLOY_HOOK', '')
param resendApiKey = readEnvironmentVariable('RESEND_API_KEY', '')

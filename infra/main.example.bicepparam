using 'main.bicep'

// Copie este arquivo para main.bicepparam (que não vai para o GitHub) e preencha.
param appName = 'nossosabor'
param location = 'brazilsouth'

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

// Segredos: NUNCA escreva aqui. Passe por variável de ambiente:
//   $env:JWT_KEY = (openssl rand -base64 48)
//   $env:AUTHORS_PASSWORD = '...'
param jwtKey = readEnvironmentVariable('JWT_KEY')
param authorsInitialPassword = readEnvironmentVariable('AUTHORS_PASSWORD')

using 'main.bicep'

// Copie este arquivo para main.bicepparam (que não vai para o GitHub) e preencha.
param appName = 'nossosabor'
param location = 'brazilsouth'

// 'F1' = gratuito (a API "dorme" sem uso) · 'B1' = ~US$ 13/mês, sempre ligada
param apiPlanSku = 'F1'

// Endereço(s) do site na Vercel. Inclua o domínio próprio quando tiver.
param frontendOrigins = [
  'https://seu-site.vercel.app'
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

# Nosso Sabor 🍴

Blog de avaliações de restaurantes de Uberaba e região. Qualquer pessoa pode ler;
só quem tem permissão entra no painel para cadastrar lugares e dar notas.

```
frontend/   Angular 22 (standalone, signals, zoneless): o site, hospedado na Vercel
backend/    API .NET 10 em Clean Architecture + DDD
infra/      Bicep para criar a API e o banco no Azure
.github/    CI/CD (testes + deploy)
```

> Para publicar, siga a seção de deploy abaixo.

---

## Arquitetura do backend

```
NossoSabor.Api              → Controllers finos, JWT, rate limit, ProblemDetails
   └─ NossoSabor.Infrastructure → EF Core (SQL Server), repositórios, JWT, hash de senha, Cloudinary, Nominatim, Vercel
        └─ NossoSabor.Application → Casos de uso, portas (interfaces), Result pattern, DTOs
             └─ NossoSabor.Domain   → Agregados, value objects e regras de negócio (sem dependências)
```

**Domínio**

| Conceito | Tipo | Regras |
|---|---|---|
| `Restaurant` | Raiz de agregado | Nome e resumo obrigatórios, URL válida, visita não pode ser no futuro. Guarda quem adicionou, se foi visita ou delivery e a avaliação conjunta, que não conta na média |
| `Review` | Entidade dentro do agregado | **Uma avaliação por autor por restaurante** (criar de novo atualiza a existente) |
| `Score` | Value object | De 0,5 a 5, em passos de 0,5 (meia estrela) |
| `Slug` | Value object | Gerado do nome sem acentos (`Pão & Café` → `pao-cafe`), único via `SlugGenerator` |
| `Email` | Value object | Normalizado e validado |
| `User` | Raiz de agregado | Conta com papel, perfil e senha em hash PBKDF2 |

Também tem: CQRS leve (escrita pelos agregados, leitura por projeções em `IRestaurantQueries`), IDs fortemente tipados,
`TimeProvider` para testar datas, erros esperados como `Result`/`Error` e violações de regra como `DomainException`.
As duas viram respostas HTTP padronizadas (RFC 9457).

**Segurança**
- Login JWT, com tentativas limitadas a 5 por minuto por IP. Sair ou trocar a senha encerra as sessões abertas em todos os aparelhos
- O cadastro público só cria usuários comuns e aceita 10 tentativas por hora por IP
- Confirmar o e-mail não é obrigatório para entrar, mas é para receber uma permissão. Com o envio de e-mails desligado, essa regra não vale: confira com a pessoa se a conta é dela
- Os links de confirmação (24 horas) e de nova senha (1 hora) valem uma vez, e o banco só guarda o hash do código. "Esqueci minha senha" responde igual quando a conta não existe. Pedidos de e-mail: 10 por hora por IP
- Uma troca de e-mail só vale depois de aberto o link enviado ao endereço novo, e o antigo recebe um aviso
- O papel é lido do banco a cada pedido, então tirar uma permissão ou bloquear uma conta vale na hora
- Os autores de `Seed:Users` só são criados com o banco sem nenhuma conta
- Upload valida o formato pelos *magic bytes* (não confia no Content-Type) e limita o tamanho a 5 MB. O Cloudinary remove o GPS antes de guardar a foto
- Em produção não há nenhuma senha no código: o SQL usa Managed Identity, e os segredos ficam nas configurações do App Service, que o Azure guarda criptografadas

**Papéis**

| | Usuário | Moderador | Admin | Superadmin |
|---|---|---|---|---|
| Entrar e editar a própria conta | ✅ | ✅ | ✅ | ✅ |
| Cadastrar e editar restaurantes, enviar fotos | – | ✅ | ✅ | ✅ |
| Excluir restaurantes e publicar avaliações | – | – | ✅ | ✅ |
| Ver contas, mudar papéis e bloquear | – | – | – | ✅ |

Só existe um superadmin, e o banco garante isso. É o autor com o e-mail de `Seed:SuperAdminEmail`, definido no primeiro
início em que o site ainda não tem um. Depois disso a configuração não muda mais nada, nem se ele trocar de e-mail.

## Endpoints

| Método | Rota | Auth |
|---|---|---|
| `POST` | `/api/auth/login` | – |
| `POST` | `/api/auth/register` | – |
| `GET` `PUT` | `/api/auth/me` (o próprio perfil) | ✅ |
| `POST` | `/api/auth/change-email` (devolve um token novo) | ✅ |
| `POST` | `/api/auth/resend-confirmation` | ✅ |
| `POST` | `/api/auth/confirm-email` · `/api/auth/forgot-password` · `/api/auth/reset-password` | – |
| `GET` | `/api/accounts?search=&role=&page=&pageSize=` | superadmin |
| `PUT` | `/api/accounts/{id}/role` · `/api/accounts/{id}/blocked` | superadmin |
| `GET` | `/api/authors` | – |
| `POST` | `/api/auth/logout` | ✅ |
| `POST` | `/api/auth/change-password` (devolve um token novo) | ✅ |
| `GET` | `/api/restaurants?search=&cuisine=&city=&sort=recent\|rating\|name&page=&pageSize=` | – |
| `GET` | `/api/restaurants/{slug}` | – |
| `GET` | `/api/restaurants/cuisines` | – |
| `POST` `PUT` | `/api/restaurants[/{id}]` | moderador |
| `DELETE` | `/api/restaurants/{id}` | admin |
| `PUT` `DELETE` | `/api/restaurants/{id}/reviews/me` | admin |
| `PUT` | `/api/restaurants/{id}/reviews/joint` (avaliação dos dois; sem texto, remove) | admin |
| `POST` | `/api/uploads/images` | moderador |
| `GET` | `/api/stats` · `/health` | – |

---

## Rodando localmente

Pré-requisitos: .NET 10 SDK, Node 24, SQL Server LocalDB (vem com o Visual Studio).

```bash
# API → http://localhost:5174 (cria o banco, os autores e os 3 restaurantes do site antigo)
cd backend
dotnet run --project src/NossoSabor.Api --launch-profile http

# Site → http://localhost:4200
cd frontend
npm install
npm start
```

Configuração de desenvolvimento: copie `backend/src/NossoSabor.Api/appsettings.Development.example.json` para
`appsettings.Development.json` (que não vai para o GitHub) e preencha a chave JWT, os e-mails e a senha de teste.

Sem mais nada, as fotos vão para `wwwroot/uploads`, e o aviso à Vercel, a busca de coordenadas e o envio de e-mails ficam desligados.
Para testar com os serviços de verdade, preencha as chaves no mesmo arquivo:

| Seção | Para quê |
|---|---|
| `Storage` | `Provider: "Cloudinary"` e `Cloudinary: { CloudName, ApiKey, ApiSecret }` guardam as fotos no Cloudinary |
| `SitePublishing` | `DeployHookUrl` pede para a Vercel refazer o site a cada gravação. O endereço é segredo |
| `Geocoding` | `BaseUrl: "https://nominatim.openstreetmap.org"` busca as coordenadas pelo endereço. Leia antes as [regras de uso](https://operations.osmfoundation.org/policies/nominatim/): no máximo 1 consulta por segundo (a API já respeita), créditos ao OpenStreetMap no mapa e sem consultas em massa |
| `Email` | `ApiKey`, `From` e `SiteUrl` enviam os links de confirmação e de nova senha pelo [Resend](https://resend.com). A chave é segredo |

**Testes**

```bash
cd backend  && dotnet test                 # domínio, aplicação, API com banco real e regras de arquitetura
cd frontend && npm test -- --watch=false   # testes de componentes e serviços
cd frontend && npm run lint                # ESLint (regras do Angular e de acessibilidade) e ícones
cd frontend && npm run e2e                 # gera o site com dados de exemplo e testa no navegador (na primeira vez: npx playwright install chromium)
```

Os testes de API usam o LocalDB no Windows e um contêiner do SQL Server (Docker) nos outros sistemas.
Com a API rodando em desenvolvimento, a documentação dos endpoints fica em `http://localhost:5174/scalar`.

**Nova migration** (depois de mudar o domínio):

```bash
cd backend
dotnet tool restore
dotnet ef migrations add NomeDaMudanca -p src/NossoSabor.Infrastructure -s src/NossoSabor.Api -o Persistence/Migrations
```

---

## Deploy (site na Vercel, API e banco no Azure)

```
Navegador ──► Vercel (Angular) ──HTTPS + JWT──► Azure App Service (API .NET) ──► Cloudinary (fotos)
                                                   └── Azure SQL (Managed Identity)
```

**Tudo aqui é gratuito.** O Bicep bloqueia planos pagos.

| Recurso | Plano | Limite do gratuito |
|---|---|---|
| Vercel (site) | Hobby | só para uso não comercial |
| App Service Linux (API) | F1 | 60 minutos de CPU e 165 MB de saída por dia |
| Cloudinary (fotos) | Free | 25 créditos por mês, sem cartão |
| Resend (e-mails) | Free | 100 e-mails por dia e 3.000 por mês |
| Azure SQL serverless | oferta gratuita | 100 mil vCore-segundos por mês e 32 GB; se passar, o banco pausa até o mês seguinte, sem cobrar |
| GitHub Actions | repositório público | sem custo |

- O Azure pede um cartão para criar a conta, mesmo sem cobrar por estes recursos.
- A API e o banco "dormem" sem uso: a primeira visita depois de um tempo parado leva de 20 a 60 s.
- Se o Cloudinary passar do limite, ele avisa antes de desativar a conta. Não há cobrança, porque não existe cartão.
- Não use a opção "Continue using database for additional charges" no Portal: ela liga a cobrança e não dá para voltar atrás.

A ordem abaixo mantém o site antigo no ar até o novo estar testado. O GitHub Pages serve o site antigo
a partir da `main`, então **a junção com a `main` é o último passo**.

### 1. Criar a infraestrutura no Azure (uma vez)

Copie [infra/main.example.bicepparam](infra/main.example.bicepparam) para `infra/main.bicepparam` (que não vai para o GitHub)
e preencha: o e-mail e o Object ID do admin do SQL, os autores, o superadmin, os endereços do site (`frontendOrigins`) e as chaves
da conta gratuita do [Cloudinary](https://cloudinary.com/pricing). Depois, no PowerShell:

```powershell
az login
az group create -n rg-nossosabor -l canadaeast

az ad signed-in-user show --query id -o tsv     # → sqlAdminObjectId
$bytes = [byte[]]::new(48); [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$env:JWT_KEY = [Convert]::ToBase64String($bytes)
$env:AUTHORS_PASSWORD = 'uma-senha-inicial-forte'
$env:CLOUDINARY_API_SECRET = 'api-secret-do-cloudinary'

az deployment group what-if -g rg-nossosabor -f infra/main.bicep -p infra/main.bicepparam   # só mostra o que seria criado
az deployment group create  -g rg-nossosabor -f infra/main.bicep -p infra/main.bicepparam
```

Para começar com os 3 restaurantes do site antigo, acrescente `-p seedDemoData=true` no primeiro `create`.

Anote as saídas `apiName`, `apiUrl`, `sqlServerName` e `databaseName`. Rodar de novo com outra `JWT_KEY` só desconecta quem estiver logado.

### 2. Preparar o banco

No Portal do Azure, abra o banco › **Query editor** › entre com a sua conta e rode
[infra/grant-api-sql-access.sql](infra/grant-api-sql-access.sql), trocando o nome pelo `apiName` (uma vez só).
O Portal pede para liberar o seu IP; isso também vale para o próximo comando, que cria as tabelas:

```powershell
cd backend
dotnet tool restore
$banco = 'Server=tcp:<sqlServerName>.database.windows.net,1433;Database=<databaseName>;Authentication=Active Directory Default;Encrypt=True;Connection Timeout=60'
dotnet ef database update -p src/NossoSabor.Infrastructure -s src/NossoSabor.Api --connection $banco
cd ..
```

**Repita o `dotnet ef database update` sempre que houver uma migration nova, antes de publicar a API.**
A API não muda a estrutura do banco sozinha e se recusa a iniciar se faltar alguma migration.

### 3. Publicar a API pela primeira vez, do seu computador

O GitHub Actions só publica a partir da `main`, que ainda é o site antigo. Por isso a primeira vez é manual:

```powershell
dotnet publish backend/src/NossoSabor.Api -c Release -o "$env:TEMP/nossosabor-api"
tar -a -c -f "$env:TEMP/nossosabor-api.zip" -C "$env:TEMP/nossosabor-api" .   # o Compress-Archive antigo gera um zip que o Linux não lê
az webapp deploy -g rg-nossosabor -n <apiName> --src-path "$env:TEMP/nossosabor-api.zip" --type zip
```

Abra `<apiUrl>/api/stats`. Se aparecer um JSON com números, a API e o banco estão funcionando.

### 4. Publicar o site na Vercel e testar

Também do seu computador, sem depender da `main`:

```powershell
cd frontend
npx vercel link                       # cria o projeto (nome sugerido: nossosabor)
npx vercel env add API_URL production # cole o valor de apiUrl
npx vercel --prod
```

O build lê os restaurantes da API para gerar as páginas, então ela precisa estar no ar (passo 3).

Se o endereço `https://<projeto>.vercel.app` não estiver em `frontendOrigins`, inclua e rode o passo 1 de novo.
Senão o navegador bloqueia as chamadas à API (CORS). Teste o site por esse endereço, inclusive `/entrar`.

### 5. Trocar o domínio

1. Na Vercel, em *Settings › Domains*, adicione `nossosabor.edsonmiziara.com`. Ela mostra um valor de CNAME só deste projeto.
2. No Cloudflare, em *DNS*, edite o CNAME `nossosabor`: troque `edsonmiziara.github.io` pelo valor da Vercel e deixe como **DNS only**.
3. Espere a Vercel marcar o domínio como válido e abra o site.

Para desfazer, volte o CNAME para `edsonmiziara.github.io`. Isso funciona enquanto a `main` ainda tiver o site antigo.

### Envio de e-mails (opcional)

Sem isto o site funciona, mas não confirma e-mails nem recupera senhas.

1. Crie uma conta gratuita em [resend.com](https://resend.com) e, em *Domains*, adicione `nossosabor.edsonmiziara.com`.
2. Clique em **Sign in to Cloudflare** para o Resend criar os registros de DNS, ou copie os que ele mostrar para o Cloudflare.
   São só registros novos (`send.nossosabor` e `resend._domainkey.nossosabor`): não mude o CNAME `nossosabor` nem os MX do domínio principal.
3. Com o domínio *Verified*, crie uma chave em *API Keys* com a permissão **Sending access**, só para este domínio.
4. No Portal do Azure, abra o App Service › *Settings › Environment variables* e adicione `Email__From`
   (`Nosso Sabor <conta@nossosabor.edsonmiziara.com>`), `Email__SiteUrl` (`https://nossosabor.edsonmiziara.com`) e `Email__ApiKey` (a chave).
   Clique em *Apply*: a API reinicia já enviando.

Se rodar o Bicep de novo, preencha antes `$env:RESEND_API_KEY`. Vazia, ela apaga a chave e desliga o envio.

### 6. Ligar o deploy automático da API

O GitHub entra no Azure sem senha (OIDC). No PowerShell, com o `apiName` do passo 1:

```powershell
$api   = '<apiName>'
$appId = az ad app create --display-name github-nossosabor --query appId -o tsv
az ad sp create --id $appId

@{
  name      = 'github-production'
  issuer    = 'https://token.actions.githubusercontent.com'
  subject   = 'repo:EdsonMiziara@189645014/NossoSabor@1348944377:environment:production'
  audiences = @('api://AzureADTokenExchange')
} | ConvertTo-Json | Set-Content "$env:TEMP/fic.json"
az ad app federated-credential create --id $appId --parameters "$env:TEMP/fic.json"

$scope = az webapp show -g rg-nossosabor -n $api --query id -o tsv
az role assignment create --assignee $appId --role 'Website Contributor' --scope $scope

az account show --query '{tenant:tenantId, subscription:id}'
$appId
```

O `subject` precisa ser exatamente esse: os números são os IDs do dono e do repositório, que o GitHub inclui
nos repositórios criados a partir de 15/07/2026.

Em *Settings › Secrets and variables › Actions* do repositório, crie:

| Tipo | Nome | Valor |
|---|---|---|
| Secret | `AZURE_CLIENT_ID` | `$appId` |
| Secret | `AZURE_TENANT_ID` / `AZURE_SUBSCRIPTION_ID` | saídas do `az account show` |
| Variable (do repositório) | `AZURE_API_APP_NAME` | `apiName` |

Enquanto a variável `AZURE_API_APP_NAME` não existir, o workflow **API** testa e pula o deploy.

### 7. Juntar com a `main`

1. Junte o pull request da `migration`. O workflow **API** testa, publica e confere se a API responde.
2. Na Vercel, em *Settings › Git*, conecte o repositório e, em *Settings › Build and Deployment*, defina **Root Directory** como `frontend`.
   A partir daí, cada push na `main` publica o site sozinho.
3. Ainda na Vercel, em *Settings › Git › Deploy Hooks*, crie um para a `main`. Guarde o endereço em `$env:VERCEL_DEPLOY_HOOK`
   (é segredo) e rode o passo 1 de novo, com os outros segredos também preenchidos. Assim o site é refeito a cada gravação no painel.
4. No GitHub, em *Settings › Pages*, desligue o Pages, que não é mais usado.

> Os *Preview Deployments* da Vercel têm URLs aleatórias e não estão liberados no CORS.
> As páginas públicas abrem com os dados do build, mas entrar, buscar e filtrar não funcionam neles.

### 8. Primeiro acesso

Entrem em `https://nossosabor.edsonmiziara.com/entrar` com o e-mail de cada um e a senha inicial,
e troquem a senha em **Painel › Minha conta**.

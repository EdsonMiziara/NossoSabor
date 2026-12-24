# Nosso Sabor 🍴

Blog de avaliações de restaurantes de Uberaba e região. Qualquer pessoa pode ler;
só os autores (o casal) entram no painel para cadastrar lugares e dar notas.

```
frontend/   Angular 22 (standalone, signals, zoneless): o site, hospedado na Vercel
backend/    API .NET 10 em Clean Architecture + DDD
infra/      Bicep para criar a API, o banco e as fotos no Azure
.github/    CI/CD (testes + deploy)
```

> Para publicar, siga a seção de deploy abaixo.

---

## Arquitetura do backend

```
NossoSabor.Api              → Controllers finos, JWT, rate limit, ProblemDetails
   └─ NossoSabor.Infrastructure → EF Core (SQL Server), repositórios, JWT, hash de senha, Blob/disco
        └─ NossoSabor.Application → Casos de uso, portas (interfaces), Result pattern, DTOs
             └─ NossoSabor.Domain   → Agregados, value objects e regras de negócio (sem dependências)
```

**Domínio**

| Conceito | Tipo | Regras |
|---|---|---|
| `Restaurant` | Raiz de agregado | Nome e resumo obrigatórios, URL válida, visita não pode ser no futuro |
| `Review` | Entidade dentro do agregado | **Uma avaliação por autor por restaurante** (criar de novo atualiza a existente) |
| `Score` | Value object | De 0,5 a 5, em passos de 0,5 (meia estrela) |
| `Slug` | Value object | Gerado do nome sem acentos (`Pão & Café` → `pao-cafe`), único via `SlugGenerator` |
| `Email` | Value object | Normalizado e validado |
| `User` | Raiz de agregado | Autor do blog, com senha em hash PBKDF2 |

Também tem: CQRS leve (escrita pelos agregados, leitura por projeções em `IRestaurantQueries`), IDs fortemente tipados,
`TimeProvider` para testar datas, erros esperados como `Result`/`Error` e violações de regra como `DomainException`.
As duas viram respostas HTTP padronizadas (RFC 9457).

**Segurança**
- Login JWT, com tentativas limitadas a 5 por minuto por IP
- Não existe cadastro público: os autores são criados pela configuração `Seed:Users`, e a senha nunca é sobrescrita
- Upload valida o formato pelos *magic bytes* (não confia no Content-Type) e limita o tamanho a 5 MB
- Em produção não há nenhuma senha no código: SQL e Blob usam Managed Identity, e os segredos ficam no Key Vault

## Endpoints

| Método | Rota | Auth |
|---|---|---|
| `POST` | `/api/auth/login` | – |
| `GET` | `/api/auth/me` | ✅ |
| `POST` | `/api/auth/change-password` | ✅ |
| `GET` | `/api/restaurants?search=&cuisine=&city=&sort=recent\|rating\|name&page=&pageSize=` | – |
| `GET` | `/api/restaurants/{slug}` | – |
| `GET` | `/api/restaurants/cuisines` | – |
| `POST` `PUT` `DELETE` | `/api/restaurants[/{id}]` | ✅ |
| `PUT` `DELETE` | `/api/restaurants/{id}/reviews/me` | ✅ |
| `POST` | `/api/uploads/images` | ✅ |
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

**Testes**

```bash
cd backend  && dotnet test                 # domínio, aplicação, API com banco real e regras de arquitetura
cd frontend && npm test -- --watch=false   # testes de componentes e serviços
cd frontend && npm run lint                # ESLint (regras do Angular e de acessibilidade)
cd frontend && npm run e2e                 # Playwright no navegador (na primeira vez: npx playwright install chromium)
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
Navegador ──► Vercel (Angular) ──HTTPS + JWT──► Azure App Service (API .NET)
                                                   ├── Azure SQL (Managed Identity)
                                                   ├── Blob Storage (fotos)
                                                   └── Key Vault (segredos)
```

| Recurso | Plano | Custo aproximado |
|---|---|---|
| Vercel (site) | Hobby | grátis |
| App Service Linux (API) | F1 ou B1 (`apiPlanSku`) | grátis ou ~US$ 13/mês |
| Azure SQL serverless | oferta gratuita | grátis (pausa sozinho se passar do limite) |
| Storage (fotos) e Key Vault | Standard | centavos |

> No **F1** a API e o banco "dormem" sem uso: a primeira visita depois de um tempo parado leva de 20 a 60 s.
> Para mudar para B1: `az appservice plan update -g rg-nossosabor -n plan-nossosabor --sku B1`
> (e faça o deploy do Bicep com `apiPlanSku = 'B1'` para ligar o Always On).

### 1. Criar a infraestrutura no Azure (uma vez)

Copie [infra/main.example.bicepparam](infra/main.example.bicepparam) para `infra/main.bicepparam` (que não vai para o GitHub) e preencha: o e-mail e o Object ID do admin do SQL, os autores,
o plano e o endereço do site na Vercel (`frontendOrigins`). Depois:

```powershell
az login
az group create -n rg-nossosabor -l brazilsouth

az ad signed-in-user show --query id -o tsv     # → sqlAdminObjectId
$env:JWT_KEY = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Max 256 }))
$env:AUTHORS_PASSWORD = 'uma-senha-inicial-forte'

az deployment group create -g rg-nossosabor -f infra/main.bicep -p infra/main.bicepparam
```

Anote as saídas `apiName` e `apiUrl`.

### 2. Dar acesso da API ao banco (uma vez)

No Portal do Azure, abra o banco › **Query editor** › entre com a sua conta e rode
[infra/grant-api-sql-access.sql](infra/grant-api-sql-access.sql), trocando o nome pelo `apiName`.

### 3. Publicar a API pelo GitHub Actions

1. Crie um App Registration com credencial federada para o repositório
   ([guia](https://learn.microsoft.com/azure/developer/github/connect-from-azure-openid-connect))
   e dê a ele o papel **Website Contributor** no App Service.
2. Em *Settings › Secrets and variables › Actions* do repositório:

| Tipo | Nome | Valor |
|---|---|---|
| Secret | `AZURE_CLIENT_ID` / `AZURE_TENANT_ID` / `AZURE_SUBSCRIPTION_ID` | do App Registration |
| Variable | `AZURE_API_APP_NAME` | `apiName` |

3. Faça push na `main`: o workflow **API** testa e publica.

### 4. Publicar o site na Vercel

1. Em [vercel.com/new](https://vercel.com/new), importe o repositório do GitHub.
2. **Root Directory:** `frontend`. O resto já vem do [frontend/vercel.json](frontend/vercel.json).
3. Em **Environment Variables**, crie `API_URL` com o valor de `apiUrl` (ex.: `https://app-nossosabor-api-xxxx.azurewebsites.net`).
4. Clique em **Deploy**. A partir daí, cada push na `main` publica o site sozinho.

Se o endereço final da Vercel (ou um domínio próprio) for diferente do que está em `frontendOrigins`,
ajuste o parâmetro e rode o `az deployment` de novo. Senão o navegador bloqueia as chamadas à API (CORS).

> Os *Preview Deployments* da Vercel têm URLs aleatórias e não estão liberados no CORS.
> Eles abrem, mas sem dados da API. Use a URL de produção para testar.

### 5. Primeiro acesso

Entrem em `https://<seu-site>.vercel.app/entrar` com o e-mail de cada um e a senha inicial,
e troquem a senha em **Painel › Minha conta**.

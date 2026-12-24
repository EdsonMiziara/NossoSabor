# Nosso Sabor: frontend

Angular 22 · standalone components · signals · zoneless · lazy loading por página.

```
src/app/
  core/       modelos, clientes da API, sessão (AuthStore), interceptor, guards, toasts
  shared/     pipes e componentes de UI reutilizáveis (estrelas, card, estado vazio)
  layout/     header, footer, toasts
  features/   uma pasta por página (home, restaurantes, sobre, contato, login, painel)
```

```bash
npm start                 # http://localhost:4200 (API em http://localhost:5174)
npm test -- --watch=false # componentes e serviços
npm run lint              # ESLint e conferência dos ícones
npm run e2e               # gera o site com dados de exemplo e testa no navegador
npm run icons             # depois de usar um ícone novo: baixa a fonte de novo
```

## Build

As páginas públicas são geradas prontas em HTML, então abrem mesmo com a API dormindo. Login, painel e restaurantes
cadastrados depois do build são montados no navegador.

- `npm run build` usa os dados de `scripts/sample-api.mjs`. Serve para os testes; **não publique este resultado**.
- `npm run build:vercel` usa a API da variável `API_URL`. Ele espera até 5 minutos a API acordar e falha se faltar
  algum dado; nesse caso a versão anterior continua no ar.

Depois do Angular, `scripts/build-site.mjs` também escreve o `sitemap.xml` e a CSP (o que o navegador pode carregar).
Para usar um serviço externo novo, inclua o endereço dele em `contentSecurityPolicy`.

O endereço público do site fica em `src/app/core/seo/page-meta.ts` e em `public/robots.txt`.

Veja o [README principal](../README.md) para a arquitetura completa e o deploy.

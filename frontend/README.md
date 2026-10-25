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
npm test -- --watch=false
npm run build
```

A URL da API fica em `src/environments/`. Na Vercel, `scripts/set-api-url.mjs` gera o arquivo de produção a partir da variável `API_URL`.
Veja o [README principal](../README.md) para a arquitetura completa e o deploy.

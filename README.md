# FullStackAuthTest

A small monorepo for the auth flow.

- `src/Auth.Bff` - ASP.NET Core backend-for-frontend (BFF). Talks to AWS Cognito.
- `web` - React + Vite frontend.

## Run locally

```bash
# Backend
cd src/Auth.Bff
dotnet run

# Frontend (proxies /api to the BFF)
cd web
npm install
npm run dev
```

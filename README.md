# HL Finance — MVP

SaaS de gestão financeira e empresarial simplificada para MEIs e pequenos negócios (HL Soft).

## Stack Tecnológica

- **Backend:** C#, ASP.NET Core Web API (.NET 10 LTS), Entity Framework Core, Npgsql (PostgreSQL), FluentValidation, JWT Bearer, Serilog.
- **Frontend:** React 19, TypeScript, Vite, Tailwind CSS (paleta sólida HL Soft/NexOpera — **zero gradientes**), React Router, TanStack Query, React Hook Form, Zod, Lucide React.
- **Banco de Dados:** PostgreSQL 16 (schema compartilhado, `tenant_id` em entidades operacionais, `NUMERIC(18,2)` para valores monetários).
- **Infraestrutura:** Docker e Docker Compose.

## Estrutura do Projeto

- `backend/src/HLFinance.Domain` — Entidades, enums, interfaces de contexto e regras de domínio.
- `backend/src/HLFinance.Application` — Casos de uso, serviços, DTOs e validações FluentValidation.
- `backend/src/HLFinance.Infrastructure` — `AppDbContext`, mapeamentos EF Core, migrations, JWT e hash de senha.
- `backend/src/HLFinance.API` — Controllers REST `/api/v1`, autenticação, `TenantResolutionMiddleware` e `GlobalExceptionMiddleware`.
- `backend/tests/HLFinance.Tests` — Testes unitários, de integração e de isolamento multi-tenant.
- `frontend/` — SPA React organizada por `features`, `components`, `layouts`, `contexts`, `services`, `types` e `utils`.
- `scripts/backup-postgres.sh` — Script de backup comprimido com retenção automática.

## Executando com Docker Compose (Desenvolvimento)

1. Copie `.env.example` para `.env` e ajuste as variáveis conforme necessário:
   ```bash
   cp .env.example .env
   ```
2. Suba os serviços:
   ```bash
   docker compose up --build -d
   ```
3. Acesse:
   - Frontend: `http://localhost:5173`
   - API Health Check: `http://localhost:5000/api/v1/health`

## Executando Testes

### Backend (.NET 10)
```bash
dotnet test backend/HLFinance.slnx
```

### Frontend (TypeScript + Vite Build)
```bash
npm --prefix frontend run build
```

## Migrations (Entity Framework Core)

```bash
dotnet ef database update \
  --project backend/src/HLFinance.Infrastructure \
  --startup-project backend/src/HLFinance.API
```

## Produção e Backup

- Utilize `docker-compose.prod.yml` com variáveis de ambiente seguras (especialmente `Jwt__Secret` com no mínimo 32 caracteres aleatórios e `POSTGRES_PASSWORD` forte).
- Agende `scripts/backup-postgres.sh` via `cron` diário e armazene os arquivos `.sql.gz` em local externo/criptografado em conformidade com a LGPD.

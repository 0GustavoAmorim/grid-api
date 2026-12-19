# GRID API (.NET 10)

Back-end oficial do **GRID** — plataforma brasileira competitiva de corridas automotivas cronometradas e matchmaking geoespacial, construída em **.NET 10**, **PostgreSQL + PostGIS** e **Redis**.

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/) (Docker Desktop ou Engine com Docker Compose)

---

## Setup Local

> **Importante:** Nenhuma credencial é versionada neste repositório. Use `.env` (ignorado pelo Git) para o Docker Compose e `.NET User Secrets` para a `Grid.Api`.

1. **Crie o arquivo `.env` a partir do modelo e preencha suas credenciais locais:**

   ```powershell
   Copy-Item .env.example .env
   ```

   Edite o `.env` definindo `POSTGRES_USER`, `POSTGRES_PASSWORD` e demais variáveis locais.

2. **Suba o banco PostgreSQL/PostGIS e o Redis:**

   ```powershell
   docker compose up -d
   ```

3. **Configure a connection string e a chave JWT no User Secrets da API** (usando o mesmo usuário e senha definidos no `.env` e uma chave JWT aleatória com pelo menos 32 caracteres):

   ```powershell
   dotnet user-secrets --project Grid.Api set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=grid_racing;Username=SEU_USUARIO;Password=SUA_SENHA"
   dotnet user-secrets --project Grid.Api set "Jwt:ChaveAssinatura" "SUA_CHAVE_SECRETA_JWT_COM_PELO_MENOS_32_CARACTERES"
   ```

---

## Build e Testes

```powershell
dotnet build Grid.slnx
dotnet test Grid.slnx
```

---

## Executando a API

```powershell
dotnet run --project Grid.Api
```

A API inicia por padrão em `http://localhost:5129` (perfil HTTP de desenvolvimento).

Endpoints disponíveis:

- `GET http://localhost:5129/health` — verificação de saúde da API
- `GET http://localhost:5129/api/v1/saude` — verificação de saúde versionada (PT-BR)
- `GET http://localhost:5129/openapi/v1.json` — documento OpenAPI nativo do .NET 10 (ambiente `Development`)

Exemplos prontos para execução estão disponíveis em `Grid.Api/Grid.Api.http`.

---

## Estrutura de Camadas

A solução `Grid.slnx` segue Clean Architecture organizada por módulos em português (PT-BR):

- **`Grid.Domain`** — Entidades anêmicas, enums e contratos de repositório. Sem dependência de EF Core ou Npgsql (apenas `NetTopologySuite` para tipos geoespaciais).
- **`Grid.Application`** — DTOs (`sealed record`), interfaces e implementações de serviços (regras de negócio, cálculos e orquestração), exceções de aplicação (`RegraNegocioException`, `RecursoNaoEncontradoException`) e validadores FluentValidation.
- **`Grid.Infrastructure`** — `AppDbContext`, configurações EF Core (`IEntityTypeConfiguration<T>`), migrations, repositórios EF Core/Dapper e integrações externas.
- **`Grid.Api`** — Controllers finos (`/api/v1/...`), `GlobalExceptionHandler` (RFC 7807 `ProblemDetails`), configuração de DI (`Program.cs`), OpenAPI e `Grid.Api.http`.
- **`Grid.Tests`** — Testes unitários (`Unitarios/`) e testes de integração (`Integracao/` com Testcontainers + PostGIS).

---

## Fluxo de Branches e Pull Requests

```text
main (protegida — produção)
  ▲
  │ PR obrigatório (após validação manual em develop)
  │
develop (integração e validação)
  ▲
  │ PR obrigatório (build 0 erros/0 avisos + testes 100%)
  │
feat/* | fix/* | chore/* | refactor/*
```

- **`main`**: protegida; proibido push direto ou merge automático. Só recebe alterações via Pull Request a partir de `develop`.
- **`develop`**: recebe entregas via Pull Request de branches curtas (`feat/*`, `fix/*`, `chore/*`, `refactor/*`).
- **Commits**: pequenos, atômicos e seguindo Conventional Commits em PT-BR (`feat:`, `fix:`, `chore:`, `refactor:`, `test:`, `docs:`).
- **Critério de conclusão**: build limpo (`dotnet build Grid.slnx` com 0 erros e 0 avisos) e 100% dos testes aprovados (`dotnet test Grid.slnx`).

---

## Próximos Passos / Roadmap

- **Filtro por proximidade geográfica em `GET /api/v1/rotas`:** adicionar suporte a `?latitude=...&longitude=...&raioKm=...` utilizando `ST_DWithin` em `ponto_largada` com o índice espacial `GIST` existente.
- **Catálogo próprio de veículos (`GET /api/v1/catalogo/marcas`, `/modelos`, `/anos`):** internalizar a base de marcas, modelos e anos no PostgreSQL + cache em Redis (sincronizada periodicamente via job/seed), eliminando a dependência do `grid-mobile` em APIs comunitárias de terceiros (FIPE) e garantindo SLA, controle de validação no cadastro de carros e zero risco de rate limit externo.

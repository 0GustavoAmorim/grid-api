---
name: grid-padroes-projeto
description: >
  Padrões obrigatórios de arquitetura, nomenclatura em português (PT-BR), modelo anêmico,
  SOLID, Clean Architecture, PostgreSQL/PostGIS e estratégia de testes do projeto GRID (.NET 10).
  USE FOR: qualquer criação ou alteração de código, entidade, serviço, repositório, controller,
  DTO, migration, tabela, coluna, endpoint ou teste no repositório GRID.
  DO NOT USE FOR: projetos fora do repositório GRID.
---

# Padrões de Desenvolvimento — Projeto GRID (.NET 10)

Esta skill define as convenções obrigatórias do projeto **GRID** (plataforma brasileira competitiva de corridas automotivas cronometradas e matchmaking geoespacial). Todo código produzido neste repositório deve seguir estas diretrizes em conjunto com as demais skills instaladas.

## Quando Usar

Ative esta skill antes de qualquer tarefa de código, modelagem, revisão ou planejamento no projeto GRID, incluindo:
- criação ou edição de entidades, DTOs, services, validators, repositories e controllers;
- criação de tabelas, colunas, índices ou migrations no PostgreSQL/PostGIS;
- desenho de novos endpoints REST ou arquivos `.http`;
- escrita de testes unitários ou de integração.

---

## 1. Idioma: 100% Português do Brasil (PT-BR)

O GRID é um projeto brasileiro. Todo o código de domínio, aplicação, infraestrutura, API e banco de dados deve ser escrito em **português**, preservando apenas termos técnicos universais consagrados quando não há equivalente natural (ex.: `Id`, `Jwt`, `Dto`, `Async`, `Http`, `Gps`, `Elo`, `GeoJson`).

### Regras de Nomenclatura
- **Sem acentos e sem `ç` em identificadores** de código e banco (classes, propriedades, métodos, parâmetros, tabelas, colunas, enums). Use acentuação normal apenas em mensagens para o usuário, comentários XML (`<summary>`) e documentação.
- **Classes / Entidades / Serviços / Repositórios / Controllers:** `PascalCase` em português.
  - Entidades: `Piloto`, `Carro`, `Rota`, `TentativaRota`, `PontoTelemetria`.
  - Services: `IRotaService` / `RotaService`, `ITentativaService` / `TentativaService`, `IAntiTrapacaService` / `AntiTrapacaService`, `IRankingRotaService` / `RankingRotaService`.
  - Repositories: `IRotaRepository` / `RotaRepository`, `ITentativaRepository` / `TentativaRepository`, `IRankingRotaRepository` / `RankingRotaRepository`.
  - Controllers: `RotasController`, `TentativasController`, `RankingController`, `PilotosController`, `GaragemController`.
  - Métodos: verbos claros em português + sufixo `Async` em operações assíncronas (ex.: `IniciarCorridaAsync`, `RegistrarTentativaAsync`, `ObterLiderDaRotaAsync`, `ListarRotasPublicasAsync`, `CalcularClasseCarro`).
- **DTOs (Requests & Responses):** `sealed record` em português seguindo o padrão da skill `dotnet-webapi`, **1 tipo público por arquivo**, separados nas subpastas `DTOs/Requests/` e `DTOs/Responses/`:
  - Entrada: `Criar{Entidade}Request`, `Atualizar{Entidade}Request`, `Registrar{Acao}Request` (ex.: `RegistrarTentativaRequest`).
  - Saída: `{Entidade}Response`, `Lista{Entidade}Response` (ex.: `RotaResponse`, `LiderRotaResponse`, `ItemRankingRotaResponse`).
  - Sempre com comentários XML `<summary>` em português e datas usando `DateTimeOffset`.
- **Enums:** valores em `PascalCase` em português (serializados como `string` no JSON via `JsonStringEnumConverter`):
  - `StatusTentativa`: `Pendente`, `Verificada`, `Rejeitada`, `EmDisputa`.
  - `StatusCorrida`: `Agendada`, `AguardandoLargada`, `ContagemRegressiva`, `EmAndamento`, `Finalizada`, `EmDisputa`, `Cancelada`.
  - `TipoTracao`: `Dianteira`, `Traseira`, `Integral` (ou `FWD`, `RWD`, `AWD` quando especificado no contrato técnico).
  - `EstagioPreparacao`: `Original`, `Stage1`, `Stage2`, `Pista`.
- **Endpoints HTTP:** rotas versionadas em português (`kebab-case`, plural):
  - `GET /api/v1/rotas`
  - `GET /api/v1/rotas/{rotaId}`
  - `POST /api/v1/rotas/{rotaId}/tentativas`
  - `GET /api/v1/rotas/{rotaId}/ranking`
  - `GET /api/v1/rotas/{rotaId}/lider`
- **Banco de Dados (PostgreSQL + PostGIS):** `snake_case` em português:
  - Tabelas: `usuarios`, `pilotos`, `carros`, `rotas`, `tentativas_rota`, `pontos_telemetria`.
  - Colunas: `id`, `nome`, `distancia_metros`, `ponto_largada`, `ponto_chegada`, `trajeto`, `raio_largada_metros`, `raio_chegada_metros`, `tempo_total`, `velocidade_media_kmh`, `velocidade_maxima_kmh`, `zero_a_cem_segundos`, `criado_em`, `atualizado_em`.

---

## 2. Modelo Anêmico (Regra Estrita do Projeto)

O projeto adota **explicitamente o Modelo de Domínio Anêmico (Anemic Domain Model)**:

- **O que FICA nas Entidades (`Grid.Domain/Entidades/`):**
  - Apenas propriedades de dados (`{ get; set; }`), chaves, valores default simples e relacionamentos (navegações/FKs).
  - **NUNCA** coloque validações de regras de negócio, lançamentos de exceção, cálculos de domínio ou máquinas de estado dentro das classes de entidade.
- **Onde FICA a Lógica de Negócio:**
  - **Validação de entrada (formato, campos obrigatórios, intervalos):** em classes `AbstractValidator<T>` do **FluentValidation** (`Grid.Application/Modulos/{Modulo}/Validadores/`).
  - **Regras de negócio, cálculos e orquestração:** em **Services** dedicados e enxutos em `Grid.Application/Modulos/{Modulo}/Servicos/` (ex.: `CalculadoraClasseCarroService`, `CalculoTempoTentativaService`, `ValidadorAntiTrapacaService`, `TentativaService`).
  - **Mapeamento Entidade ↔ DTO:** em classes estáticas nativas dedicadas em `Grid.Application/Modulos/{Modulo}/Mappers/{Entidade}Mapper.cs` (ex.: `RotaMapper`), **sem AutoMapper ou bibliotecas externas de mapeamento**, utilizando construtor explícito (`new TipoExplicito(...)`) em vez de `new(...)` implícito.
  - **Consultas, persistência e operações espaciais PostGIS/Dapper:** em **Repositories** em `Grid.Infrastructure/Modulos/{Modulo}/Repositorios/`.

### Exemplo do Padrão Esperado
```csharp
// Grid.Domain/Modulos/Localizacao/Entidades/Rota.cs (Entidade Anêmica — apenas dados)
public class Rota : EntidadeBase
{
    public Guid CriadoPorPilotoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal DistanciaMetros { get; set; }
    public Point PontoLargada { get; set; } = null!;
    public Point PontoChegada { get; set; } = null!;
    public LineString Trajeto { get; set; } = null!;
    public double RaioLargadaMetros { get; set; } = 25.0;
    public double RaioChegadaMetros { get; set; } = 25.0;
    public double ToleranciaDesvioMetros { get; set; } = 35.0;
    public bool Publica { get; set; }
}

// Grid.Application/Modulos/Corrida/Servicos/TentativaService.cs (Regras e orquestração)
public sealed class TentativaService : ITentativaService
{
    private readonly IRotaRepository _rotaRepository;
    private readonly ITentativaRepository _tentativaRepository;
    private readonly ICalculoTempoService _calculoTempoService;
    private readonly IUsuarioAtual _usuarioAtual;

    public TentativaService(
        IRotaRepository rotaRepository,
        ITentativaRepository tentativaRepository,
        ICalculoTempoService calculoTempoService,
        IUsuarioAtual usuarioAtual)
    {
        _rotaRepository = rotaRepository;
        _tentativaRepository = tentativaRepository;
        _calculoTempoService = calculoTempoService;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<TentativaResponse> RegistrarTentativaAsync(
        Guid rotaId,
        RegistrarTentativaRequest request,
        CancellationToken cancellationToken)
    {
        // Validações de negócio, cálculo e persistência orquestrados aqui
    }
}
```

---

## 3. SOLID, Clean Architecture & Organização Modular

### Estrutura de Camadas no Repositório (`Grid.slnx`)
O projeto evolui a partir das 4 camadas em `.NET 10`, separando os módulos por **pastas e namespaces** (`Modulos/Localizacao`, `Modulos/Corrida`, `Modulos/AuthGaragem`, `Modulos/Match`):
- **`Grid.Domain`**: Entidades anêmicas, enums e interfaces de repositório. **Zero** dependência de EF Core ou Npgsql (apenas `NetTopologySuite` para tipos geoespaciais `Point`/`LineString`).
- **`Grid.Application`**: DTOs (`sealed record`), mappers nativos (`Mappers/{Entidade}Mapper.cs` sem bibliotecas externas), interfaces de serviço, implementações de serviços (lógica de negócio e cálculos), exceções de aplicação (`RegraNegocioException`, `RecursoNaoEncontradoException` em `Comum/Excecoes/`) e validadores FluentValidation. Depende apenas de `Grid.Domain`.
- **`Grid.Infrastructure`**: `AppDbContext`, `IEntityTypeConfiguration<T>`, migrations EF Core, repositórios EF Core (escrita) e Dapper (consultas analíticas/ranking), seeders, integrações externas (Redis, Mapbox).
- **`Grid.Api`**: Controllers finos, `Middleware/GlobalExceptionHandler.cs` (RFC 7807 `ProblemDetails`), registro de DI (`Program.cs`), OpenAPI nativo `.NET 10` e `Grid.Api.http`.
- **`Grid.Tests`**: Testes unitários (`Unitarios/`) e testes de integração (`Integracao/`).

### Princípios SOLID Aplicados
- **S (Responsabilidade Única):** Um serviço não mistura cálculo de tempo, validação anti-trapaça e montagem de ranking. Divida em serviços pequenos e coesos.
- **O (Aberto/Fechado):** Novas regras anti-trapaça ou critérios de classificação devem poder ser adicionados sem reescrever fluxos existentes (ex.: `IRegraAntiTrapaca`).
- **L (Substituição de Liskov):** Implementações de interfaces (ex.: `UsuarioAtualDesenvolvimento` vs. `UsuarioAtualJwt`) respeitam exatamente o mesmo contrato.
- **I (Segregação de Interfaces):** Interfaces pequenas e focadas por caso de uso/leitura vs. escrita (ex.: `IRankingRotaRepository` separado de `ITentativaRepository`).
- **D (Inversão de Dependência):** Controllers dependem apenas de interfaces de `Grid.Application`; serviços dependem apenas de interfaces de repositórios/serviços; nunca injete `AppDbContext` direto em Controller.
- **Construtores clássicos em classes:** usar campos `private readonly` com prefixo `_` e construtor explícito para injeção de dependência (NÃO usar Primary Constructors em classes; manter `sealed record` apenas para DTOs).
- **1 tipo público por arquivo (regra obrigatória):** cada classe, `record`, interface ou `enum` público em código de produção deve estar em seu próprio arquivo com o mesmo nome do tipo. DTOs devem ser separados em `DTOs/Requests/{Nome}Request.cs` e `DTOs/Responses/{Nome}Response.cs` (1 classe/record por arquivo; nunca agrupar múltiplos DTOs em um único arquivo nem declará-los dentro de arquivos de Controller).

---

## 4. API REST, EF Core & PostgreSQL/PostGIS

Siga rigorosamente as skills complementares já instaladas no workspace:
1. **`dotnet-webapi`**:
   - Estilo fixo: **Controllers** (`[ApiController]`, `[Route("api/v1/...")]`). Não misturar com Minimal APIs.
   - DTOs sempre `sealed record` com `<summary>` e `DateTimeOffset`.
   - Sempre aceitar e repassar `CancellationToken` em toda a cadeia assíncrona.
   - `JsonStringEnumConverter` configurado globalmente; `AddOpenApi()` + `MapOpenApi()` nativo do `.NET 10` (nunca instalar `Swashbuckle.*`).
   - Tratamento global de erros via `IExceptionHandler` em `Grid.Api/Middleware/` retornando RFC 7807 `ProblemDetails`.
   - Atualizar [`Grid.Api.http`](file:///c:/BKP/Developer/Grid/Grid.Api/Grid.Api.http) a cada novo endpoint entregue.
2. **`optimizing-ef-core-queries`**:
   - Usar `AsNoTracking()` em todas as leituras EF Core sem intenção de edição.
   - Preferir projeções (`Select`) para DTOs ao invés de carregar grafos inteiros de entidades.
   - Nunca fazer `SaveChangesAsync` em loop ou operações concorrentes no mesmo `AppDbContext`.
   - Ao criar migrations (`dotnet ef migrations add ...`), **não rodar `database update` automaticamente** sem aprovação explícita do usuário.
3. **`postgresql-best-practices`**:
   - Colunas geoespaciais sempre em `geography (point, 4326)` ou `geography (linestring, 4326)` com **índice `GIST`**.
   - Índices B-Tree compostos seguindo a ordem: colunas de igualdade primeiro, depois ordenação/faixa (ex.: `(rota_id, status, tempo_total)`).
   - Consultas de ranking/leaderboard e agregações rápidas via **Dapper** com SQL parametrizado.

---

## 5. Desenvolvimento em Fatias Verticais & Pirâmide de Testes

- **Uma fatia por vez:** cada entrega deve ser pequena, completa no back-end (endpoint + regra + persistência + `.http` + testes) e verificada antes de iniciar a próxima.
- **Pirâmide de testes:**
  - **Maioria de testes unitários** (rápidos, sem banco, usando mocks/fakes para repositórios e serviços) cobrindo toda regra de negócio, cálculos e validadores.
  - **Poucos testes de integração** com **Testcontainers** (`postgis/postgis:16-3.4`) reservados exclusivamente para provar o que mock não testa: queries espaciais PostGIS (`ST_DWithin`), SQL Dapper de ranking/líder e aplicação limpa de migrations.
- **Build limpo obrigatório:** toda fatia só está concluída com `dotnet build Grid.slnx` (**0 erros e 0 avisos**) e `dotnet test Grid.slnx` (**100% aprovado**).

---

## 6. Governança Git, Branches, Commits & Pull Requests (GitHub MCP)

Todo o ecossistema GRID utiliza 3 repositórios oficiais no GitHub (`0GustavoAmorim`):
- **Back-end (.NET 10):** `0GustavoAmorim/grid-api`
- **Mobile (React Native / Expo):** `0GustavoAmorim/grid-mobile`
- **Admin Web (React / Vite):** `0GustavoAmorim/grid-admin`

### Estratégia de Branches
- **`main` (protegida — estável/produção):**
  - **PROIBIDO** fazer push direto, merge automático na `main` ou abrir PR direto de `develop → main`.
  - Só recebe código via **Pull Request de branch dedicada (`release/YYYYMMDD.N → main`)** após validação na `release/YYYYMMDD.N` e aprovação explícita no GitHub.
- **`develop` (branch de desenvolvimento e validação):**
  - Recebe as fatias/features via Pull Request (`feat/*`, `fix/*`, `chore/*`, `refactor/*` → `develop`) para testes integrados antes da criação da branch de release.
- **Branches de release (GitFlow, versionamento CalVer `YYYYMMDD.N`):**
  - `release/<YYYYMMDD>.<N>` (ex.: `release/20261217.1`) — criada a partir de `develop` para testes/validação final e abertura do PR `release/YYYYMMDD.N → main`. Após o merge na `main`, sincronizar eventuais ajustes feitos na branch de release de volta para `develop`.
- **Branches de feature/task (sempre curtas, criadas a partir de `develop`):**
  - `feat/<nome-curto>` — nova funcionalidade ou fatia vertical (ex.: `feat/fatia-1-rotas-seed`).
  - `fix/<nome-curto>` — correção de bug.
  - `chore/<nome-curto>` — configuração, higiene técnica, dependências (ex.: `chore/fatia-0-base-ptbr`).
  - `refactor/<nome-curto>` — refatoração sem mudança de comportamento.

### Commits Pequenos e Descritivos (Conventional Commits em PT-BR)
- Quebrar cada fatia em **commits pequenos e atômicos** por responsabilidade lógica (ex.: domínio/entidades, infraestrutura/DbContext, serviços/controllers, testes).
- Usar prefixos padronizados em português sem acentos no assunto quando possível: `feat:`, `fix:`, `chore:`, `test:`, `refactor:`, `docs:`.

### Pull Requests Obrigatórios (via MCP do GitHub)
- **Revisão obrigatória pré-push:** toda implementação de `infra`, `dev`, `refactor` e `qa` (incluindo código de produção e testes) deve passar obrigatoriamente pela revisão e aprovação do **`reviewer`** antes de qualquer `git push` ou abertura de Pull Request.
- Ao finalizar uma fatia/task com build limpo (**0 erros / 0 avisos**), **100% dos testes aprovados** e **aprovação explícita do `reviewer`**:
  1. Fazer `git push -u origin <branch-da-task>`.
  2. Abrir o PR via MCP do GitHub (`create_pull_request`) apontando para `develop` (ou `release/YYYYMMDD.N → main` em releases com versionamento CalVer `YYYYMMDD.N` no título, ex.: `release: 20261218.1 — ...` — nunca `develop → main` direto).
  3. A descrição do PR **deve sempre conter**:
     - **O que foi alterado** (resumo objetivo dos arquivos/componentes).
     - **Por que foi alterado** (contexto da fatia/regra).
     - **Como testar / validar** (comandos de build/teste e requisições `.http`).
     - **Checklist de conformidade** (`grid-padroes-projeto`).
- **Nunca executar `merge_pull_request` na `main`** (e só fazer merge em `develop` se o usuário pedir explicitamente).
- **Zero credenciais versionadas:** nunca commitar senhas, connection strings com senha ou tokens (nem de desenvolvimento local) em `docker-compose.yml` ou `appsettings*.json`; usar `.env` (ignorado pelo Git) + `.env.example` e `dotnet user-secrets`.

---

## Checklist de Validação Antes de Concluir Qualquer Fatia

- [ ] Todos os identificadores (entidades, propriedades, métodos, DTOs, tabelas, colunas, enums, endpoints) estão em **português (PT-BR)** sem acentos/ç?
- [ ] As entidades em `Grid.Domain` estão **100% anêmicas** (apenas dados, sem regras de negócio ou validações internas)?
- [ ] Regras de negócio, cálculos e validações estão em Services/Validators coesos (SOLID) com interfaces injetadas por DI?
- [ ] Todas as classes utilizam **construtores clássicos** com campos `private readonly` (`_campo`) e construtor explícito (sem Primary Constructors em classes, mantendo `sealed record` apenas para DTOs)?
- [ ] Mapeamentos Entidade ↔ DTO estão isolados em `Mappers/{Entidade}Mapper.cs` nativos (sem AutoMapper/bibliotecas externas) usando `new TipoExplicito(...)`?
- [ ] Cada tipo público de produção está em seu próprio arquivo (**1 tipo público por arquivo**, com DTOs separados em `DTOs/Requests/` e `DTOs/Responses/`)?
- [ ] Controllers são finos, usam `sealed record` DTOs com `<summary>`, `DateTimeOffset`, `CancellationToken` e não acessam `AppDbContext` diretamente?
- [ ] Colunas geoespaciais usam `geography(..., 4326)` com índice `GIST`, e leituras EF Core usam `AsNoTracking()`?
- [ ] `Grid.Api.http` foi atualizado com exemplos válidos e de erro para os novos endpoints?
- [ ] `dotnet build Grid.slnx` passou com **0 erros e 0 avisos** e `dotnet test Grid.slnx` passou 100%?
- [ ] Toda alteração de código e testes foi revisada e aprovada pelo **`reviewer`** antes de qualquer `git push` ou abertura de PR?
- [ ] Alterações estão em branch dedicada (criada de `develop`), divididas em commits pequenos, sem push direto na `main`, com PR descritivo aberto via MCP do GitHub?

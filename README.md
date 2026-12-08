# Agenda Nexus

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Vue 3](https://img.shields.io/badge/Vue-3.5-4FC08D?logo=vue.js&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-5.7-3178C6?logo=typescript&logoColor=white)
![PrimeVue](https://img.shields.io/badge/PrimeVue-4.3-10B981)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

Sistema completo de gerenciamento de contatos (**CRUD**) construído com backend em **.NET 8** seguindo **Clean Architecture** (EF Core + PostgreSQL para escrita e Dapper para leitura/paginação) e frontend SPA em **Vue 3 + Vite + TypeScript + Axios + PrimeVue**, totalmente conteinerizado com **Docker Compose**.

---

## Sumário

1. [Arquitetura do Projeto](#arquitetura-do-projeto)
2. [Regras de Negócio Implementadas](#regras-de-negócio-implementadas)
3. [Endpoints da API](#endpoints-da-api)
4. [Como Subir o Projeto via Docker](#como-subir-o-projeto-via-docker)
5. [Como Rodar os Testes](#como-rodar-os-testes)
6. [Desenvolvimento Local (sem Docker para App)](#desenvolvimento-local-sem-docker-para-app)
7. [Boas Práticas para Deploy na Hostinger](#boas-práticas-para-deploy-na-hostinger)

---

## Arquitetura do Projeto

O sistema adota **Clean Architecture** no backend com separação explícita de responsabilidades entre operações de escrita e leitura (**CQRS-lite**), além de uma SPA fortemente componentizada no frontend.

```mermaid
flowchart LR
    Browser["Navegador"] --> FE["Frontend\nVue 3 + PrimeVue\n(Nginx :8080)"]
    FE -->|HTTP JSON / Axios| API["AgendaNexus.API\nControllers + Swagger +\nGlobalExceptionMiddleware (:5000)"]
    API --> APP["AgendaNexus.Application\nContactService + AutoMapper +\nFluentValidation"]
    APP --> DOM["AgendaNexus.Domain\nEntidade Contact + Exceções +\nInterfaces"]
    APP --> WRITE["IContactWriteRepository\n(EF Core + Npgsql)"]
    APP --> READ["IContactReadRepository\n(Dapper + SQL Parametrizado)"]
    WRITE --> PG[("PostgreSQL 16\nTabela contacts")]
    READ --> PG
```

### Estrutura de Diretórios

```text
AgendaNexus/
├── AgendaNexus.sln                     # Solução .NET 8
├── Dockerfile                          # Build multi-stage da API (.NET 8 non-root)
├── docker-compose.yml                  # Orquestração completa: PostgreSQL + API + Frontend
├── src/
│   ├── AgendaNexus.Domain/             # Entidade Contact, exceções de domínio, PagedResult e contratos
│   ├── AgendaNexus.Application/        # DTOs, AutoMapper (ContactProfile), FluentValidation e ContactService
│   ├── AgendaNexus.Infrastructure/     # AgendaNexusDbContext, ContactConfiguration, Migrations, EF Core e Dapper
│   └── AgendaNexus.API/                # ContactsController, Swagger (OpenAPI), CORS e GlobalExceptionMiddleware
├── tests/
│   └── AgendaNexus.Tests/              # 99 testes unitários (xUnit, Moq e FluentAssertions)
└── frontend/                           # SPA Vue 3 + Vite + TypeScript + Axios + PrimeVue
    ├── Dockerfile                      # Build multi-stage Node 22 -> Nginx 1.27 Alpine
    ├── nginx.conf                      # Configuração SPA com Gzip, cache de assets e headers de segurança
    └── src/
        ├── App.vue                     # Orquestração geral com Toast e ConfirmDialog do PrimeVue
        ├── components/
        │   ├── ContactTable.vue        # Tabela paginada server-side, busca com debounce, filtro e ações
        │   └── ContactModal.vue        # Modal de criação/edição com máscara de telefone BR e validação
        ├── services/                   # Instância Axios (api.ts) e contactService.ts
        ├── types/                      # Contratos TypeScript espelhados da API
        └── utils/                      # Máscara de telefone BR, formatação pt-BR e validadores
```

### Separação de Persistência (EF Core vs. Dapper)

- **Escrita (`ContactWriteRepository` — Entity Framework Core + Npgsql)**: gerencia inserção, atualização, ativação/desativação e exclusão com rastreamento de alterações, mapeamento Fluent API (`ContactConfiguration`), controle de schema via Migrations e restrições únicas no banco.
- **Leitura e Paginação (`ContactReadRepository` — Dapper)**: executa SQL parametrizado diretamente sobre `NpgsqlConnection`, usando `QueryMultipleAsync` para obter a contagem total e a página solicitada em uma única viagem ao banco (`OFFSET`/`LIMIT`), busca case-insensitive com `ILIKE`, ordenação segura via whitelist (proteção contra SQL Injection) e consultas `SELECT EXISTS` otimizadas pelos índices únicos.

---

## Regras de Negócio Implementadas

### Entidade `Contact`

| Campo | Tipo (.NET / PostgreSQL) | Descrição |
| --- | --- | --- |
| `Id` | `Guid` / `uuid` | Identificador único gerado no domínio |
| `Name` | `string` / `varchar(150)` | Nome completo (mínimo 3 caracteres, normalizado com `Trim`) |
| `Email` | `string` / `varchar(254)` | E-mail normalizado em minúsculas, único (`ux_contacts_email`) |
| `Phone` | `string` / `varchar(20)` | Telefone brasileiro normalizado para 10 ou 11 dígitos, único (`ux_contacts_phone`) |
| `CreatedAt` | `DateTime` / `timestamptz` | Data/hora UTC de criação |
| `UpdatedAt` | `DateTime?` / `timestamptz` | Data/hora UTC da última atualização (`null` na criação) |
| `IsActive` | `bool` / `boolean` | Status ativo/inativo do contato (padrão `true`) |
| `HasWhatsApp` | `bool` / `boolean` | Indica se o número também possui WhatsApp (habilita atalho `wa.me` na tabela) |

### Validações (FluentValidation + Frontend)

1. **Nome**: obrigatório, mínimo de **3 caracteres** e máximo de **150 caracteres** (desconsiderando espaços nas extremidades).
2. **E-mail**: obrigatório, formato válido com domínio e TLD (`nome@dominio.com`), até **254 caracteres**, normalizado para minúsculas.
3. **Telefone Brasileiro**: obrigatório, aceita entradas com ou sem máscara e com prefixo `+55` (ex.: `(11) 98765-4321`, `+55 21 99876-5432`, `(11) 3456-7890`, `31987654321`), validando:
   - Os **67 DDDs oficiais da ANATEL**;
   - **Celular (11 dígitos)**: obrigatoriamente inicia com o dígito `9` seguido de dígito `1-9`;
   - **Fixo (10 dígitos)**: inicia entre `2` e `5` após o DDD;
   - Rejeição de sequências de dígitos repetidos (ex.: `(11) 99999-9999`).
4. **Prevenção de Duplicidade em Duas Camadas**:
   - **Camada de Aplicação (FluentValidation + Dapper)**: verifica de forma assíncrona se já existe contato com o mesmo e-mail ou telefone normalizado. Na atualização (`PUT /api/contacts/{id}`), o `Id` do próprio contato é repassado via `ValidationContext` para permitir salvar sem falso conflito.
   - **Camada de Banco de Dados (PostgreSQL)**: índices únicos `ux_contacts_email` e `ux_contacts_phone` protegem contra concorrência (*race conditions*), convertendo violações `23505` em `409 Conflict`.
5. **Parâmetros de Consulta**: `PageNumber >= 1`, `PageSize` entre `1` e `100` e `SortBy` restrito à whitelist (`name`, `email`, `createdAt`, `updatedAt`, `isActive`).

### Tratamento Global de Exceções (`GlobalExceptionMiddleware`)

Todas as exceções não tratadas são convertidas em respostas **RFC 7807 (`application/problem+json`)** com `traceId`:

| Cenário / Exceção | HTTP Status | Comportamento |
| --- | --- | --- |
| `ValidationException` (campos inválidos) | `400 Bad Request` | Retorna `errors` agrupado por propriedade |
| `ValidationException` (duplicidade de e-mail/telefone) | `409 Conflict` | Retorna `errors` indicando o campo duplicado |
| `DomainException` | `400 Bad Request` | Regra de domínio violada |
| `NotFoundException` | `404 Not Found` | Contato não encontrado |
| `ConflictException` / `PostgresException (23505)` | `409 Conflict` | Violação de unicidade |
| Exceções inesperadas | `500 Internal Server Error` | Oculta detalhes técnicos em `Production` |

---

## Endpoints da API

URL padrão via Docker: `http://localhost:5000` (Swagger UI em `http://localhost:5000/swagger`)

| Método | Rota | Descrição | Retornos |
| --- | --- | --- | --- |
| `GET` | `/api/contacts` | Lista paginada (`pageNumber`, `pageSize`, `search`, `isActive`, `sortBy`, `sortDescending`) | `200`, `400` |
| `GET` | `/api/contacts/{id}` | Busca contato por UUID | `200`, `404` |
| `POST` | `/api/contacts` | Cria um novo contato | `201`, `400`, `409` |
| `PUT` | `/api/contacts/{id}` | Atualiza nome, e-mail, telefone e status (`isActive`) | `200`, `400`, `404`, `409` |
| `PATCH` | `/api/contacts/{id}/activate` | Ativa um contato (`IsActive = true`) | `204`, `404` |
| `PATCH` | `/api/contacts/{id}/deactivate` | Desativa um contato (`IsActive = false`) | `204`, `404` |
| `DELETE` | `/api/contacts/{id}` | Remove um contato permanentemente | `204`, `404` |
| `PATCH` | `/api/contacts/bulk/activate` | Ativa múltiplos contatos em lote | `200`, `400`, `404` |
| `PATCH` | `/api/contacts/bulk/deactivate` | Desativa múltiplos contatos em lote | `200`, `400`, `404` |
| `POST` | `/api/contacts/bulk/delete` | Exclui múltiplos contatos em lote | `200`, `400`, `404` |
| `GET` | `/api/contacts/export/csv` | Exporta contatos filtrados em CSV (UTF-8 com BOM) | `200`, `400` |
| `GET` | `/api/contacts/export/excel` | Exporta contatos filtrados em planilha Excel (`.xlsx`) | `200`, `400` |

### Exemplo de Requisição (`POST /api/contacts`)

```json
{
  "name": "Maria Silva",
  "email": "maria.silva@example.com",
  "phone": "(11) 98765-4321"
}
```

### Exemplo de Erro de Duplicidade (`409 Conflict`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflito de unicidade.",
  "status": 409,
  "detail": "Já existe um contato cadastrado com o e-mail ou telefone informado.",
  "instance": "/api/contacts",
  "errors": {
    "Email": ["Já existe um contato cadastrado com este e-mail."]
  },
  "traceId": "0HNQKNGJ0GNUC:00000003"
}
```

---

## Como Subir o Projeto via Docker

### Pré-requisitos

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ou Docker Engine + Docker Compose v2 no Linux)

### Subir toda a stack (PostgreSQL + API + Frontend)

Na raiz do repositório, execute:

```bash
docker compose up -d --build
```

O `docker-compose.yml` realiza automaticamente:
1. Inicialização do **PostgreSQL 16** com healthcheck e volume persistente (`agendanexus_pgdata`).
2. Build multi-stage e inicialização da **API .NET 8**, aplicando automaticamente as migrations do EF Core no banco (`Database__ApplyMigrationsOnStartup=true`).
3. Build multi-stage da **SPA Vue 3 + PrimeVue** servida pelo **Nginx** conectada à API.

### URLs de Acesso

| Serviço | URL |
| --- | --- |
| **Frontend (Vue 3 + PrimeVue)** | `http://localhost:8080` |
| **API / Swagger UI** | `http://localhost:5000/swagger` |
| **API REST (Contatos)** | `http://localhost:5000/api/contacts` |
| **PostgreSQL 16** | `localhost:5433` (`db: agendanexus`, `user: postgres`) |

### Comandos Úteis do Docker Compose

```bash
# Ver status dos containers
docker compose ps

# Acompanhar logs em tempo real
docker compose logs -f api frontend

# Parar os containers mantendo os dados do banco
docker compose down

# Parar e remover também o volume de dados do PostgreSQL
docker compose down -v
```

### Variáveis de Ambiente Opcionais (`.env` na raiz)

Você pode sobrescrever portas, credenciais e URL da API criando um arquivo `.env` na raiz (não versionado):

```env
POSTGRES_DB=agendanexus
POSTGRES_USER=postgres
POSTGRES_PASSWORD=sua_senha_forte
POSTGRES_PORT=5433
API_PORT=5000
FRONTEND_PORT=8080
VITE_API_BASE_URL=http://localhost:5000/api
SWAGGER_ENABLED=true
APPLY_MIGRATIONS_ON_STARTUP=true
```

---

## Como Rodar os Testes

### Testes Unitários do Backend (.NET 8 — xUnit + Moq + FluentAssertions)

A suíte [AgendaNexus.Tests](tests/AgendaNexus.Tests/AgendaNexus.Tests.csproj) contém **99 testes unitários** cobrindo:
- **Domain** (`ContactTests`): normalização de nome/e-mail/telefone BR, `Update`, `Activate`, `Deactivate` e `DomainException`.
- **Application / Services** (`ContactServiceTests`): todos os 7 métodos do `ContactService` (`GetPagedAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `ActivateAsync`, `DeactivateAsync`, `DeleteAsync`) — cenários de sucesso, erros de validação, duplicidade de e-mail/telefone, contato não encontrado e validação do mapeamento do `AutoMapper`.
- **Application / Validators** (`ContactValidatorsTests`): `CreateContactRequestValidator`, `UpdateContactRequestValidator` (com exclusão do próprio `Id`) e `ContactQueryParametersValidator`.
- **API / Middleware** (`GlobalExceptionMiddlewareTests`): mapeamento para `400`, `404`, `409` e `500` (Development vs. Production).

```bash
# Executar toda a suíte
dotnet test AgendaNexus.sln

# Executar com saída detalhada por teste
dotnet test AgendaNexus.sln --verbosity normal

# Filtrar apenas testes do ContactService ou dos validadores
dotnet test AgendaNexus.sln --filter "FullyQualifiedName~ContactServiceTests"
dotnet test AgendaNexus.sln --filter "FullyQualifiedName~ContactValidatorsTests"
```

### Verificação de Tipos e Build do Frontend (Vue 3 + TypeScript)

```bash
cd frontend
npm ci
npm run typecheck
npm run build
```

---

## Desenvolvimento Local (sem Docker para App)

Caso queira rodar a API e o Frontend com *hot reload* mantendo apenas o PostgreSQL no Docker:

```bash
# 1. Subir somente o PostgreSQL
docker compose up -d postgres

# 2. Restaurar dotnet-ef local e aplicar migrations
dotnet tool restore
dotnet ef database update --project src/AgendaNexus.Infrastructure --startup-project src/AgendaNexus.API

# 3. Rodar a API (.NET 8) em http://localhost:5000
dotnet run --project src/AgendaNexus.API --launch-profile http

# 4. Em outro terminal, rodar o Frontend (Vite) em http://localhost:5173
cd frontend
npm install
npm run dev
```

---

## Boas Práticas para Deploy na Hostinger

- **Backend (.NET 8 + PostgreSQL)**: por utilizar binários ASP.NET Core e PostgreSQL, o deploy deve ser feito em uma **VPS Linux da Hostinger** com Docker e Docker Compose atrás de um proxy reverso **Nginx** com HTTPS (Let's Encrypt). Planos de hospedagem compartilhada tradicionais (PHP/MySQL) não executam .NET nem PostgreSQL.
- **Segurança em Produção**:
  - Defina `ASPNETCORE_ENVIRONMENT=Production`, `SWAGGER_ENABLED=false` e uma senha forte para `POSTGRES_PASSWORD` via arquivo `.env` na VPS.
  - Restrinja `Cors:AllowedOrigins` exclusivamente ao domínio HTTPS do frontend.
  - Não exponha a porta do PostgreSQL (`5433`) publicamente no firewall (`ufw`); mantenha o banco acessível apenas na rede interna `agendanexus-network`.
- **Frontend (Vue 3)**: pode subir junto na VPS pelo próprio `docker-compose.yml` (definindo `VITE_API_BASE_URL=https://api.seudominio.com/api`) ou ser publicado como site estático (`frontend/dist`) em hospedagem compartilhada da Hostinger.

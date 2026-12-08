# Agenda Nexus

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-3.13-FF6600?logo=rabbitmq&logoColor=white)
![Vue 3](https://img.shields.io/badge/Vue-3.5-4FC08D?logo=vue.js&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-5.7-3178C6?logo=typescript&logoColor=white)
![PrimeVue](https://img.shields.io/badge/PrimeVue-4.3-10B981)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

Aplicação full-stack de gerenciamento de contatos (**CRUD**) desenvolvida com backend em **.NET 8** (Clean Architecture, **CQRS com MediatR**, **JWT Bearer**, **EF Core + PostgreSQL** para escrita, **Dapper** para leitura/paginação e **RabbitMQ** para auditoria assíncrona) e frontend SPA em **Vue 3 + Vite + TypeScript + Axios + PrimeVue** (com **Vitest + Vue Test Utils**), totalmente conteinerizada via **Docker Compose**.

---

## Sumário

1. [Arquitetura do Projeto](#arquitetura-do-projeto)
2. [Regras de Negócio e Segurança](#regras-de-negócio-e-segurança)
3. [Endpoints da API](#endpoints-da-api)
4. [Como Subir o Projeto via Docker](#como-subir-o-projeto-via-docker)
5. [Como Rodar os Testes](#como-rodar-os-testes)
6. [Desenvolvimento Local (sem Docker para App)](#desenvolvimento-local-sem-docker-para-app)
7. [Considerações para Produção](#considerações-para-produção)

---

## Arquitetura do Projeto

O backend segue **Clean Architecture** com **CQRS explícito via MediatR** (`Commands`, `Queries`, `Handlers` e `ValidationBehavior` no pipeline), separando persistência de escrita (**EF Core**) e leitura (**Dapper**), protegido por **JWT Bearer** e integrado a uma fila **RabbitMQ** para auditoria assíncrona.

```mermaid
flowchart LR
    Browser["Navegador"] --> FE["Frontend\nVue 3 + PrimeVue\n(Nginx :8080)"]
    FE -->|HTTP + JWT Bearer| API["AgendaNexus.API\nAuth + Contacts + Swagger +\nGlobalExceptionMiddleware (:5000)"]
    API --> MED["MediatR Pipeline\nValidationBehavior (FluentValidation)"]
    MED --> CMD["Commands (Escrita)\nEF Core + Npgsql"]
    MED --> QRY["Queries (Leitura/Exportação)\nDapper + SQL Parametrizado"]
    CMD --> PG[("PostgreSQL 16\ncontacts, users,\ncontact_audit_logs")]
    QRY --> PG
    CMD -->|Publica Eventos| RMQ["RabbitMQ 3.13\nExchange: agendanexus.contacts\nQueue: agendanexus.contacts.audit"]
    RMQ -->|Consumer Worker| WRK["ContactAuditConsumerHostedService"]
    WRK --> PG
```

### Estrutura de Diretórios

```text
AgendaNexus/
├── AgendaNexus.sln                         # Solução .NET 8
├── Dockerfile                              # Build multi-stage da API (.NET 8 non-root)
├── docker-compose.yml                      # Stack completa: PostgreSQL + RabbitMQ + API + Frontend
├── src/
│   ├── AgendaNexus.Domain/                 # Entidades (Contact, User, ContactAuditLog), exceções e interfaces
│   ├── AgendaNexus.Application/            # CQRS (Commands/Queries/Handlers), ValidationBehavior, DTOs, AutoMapper e FluentValidation
│   ├── AgendaNexus.Infrastructure/         # EF Core + Migrations, Dapper, ClosedXML, JWT/PasswordHasher e RabbitMQ (Publisher/Consumer)
│   └── AgendaNexus.API/                    # AuthController, ContactsController, Swagger Bearer, CORS e GlobalExceptionMiddleware
├── tests/
│   └── AgendaNexus.Tests/                  # 100 testes unitários backend (xUnit, Moq e FluentAssertions)
└── frontend/                               # SPA Vue 3 + Vite + TypeScript + Axios + PrimeVue
    ├── Dockerfile                          # Build multi-stage Node 22 -> Nginx 1.27 Alpine
    ├── nginx.conf                          # SPA fallback, Gzip, cache de assets e headers de segurança
    ├── vitest.config.ts                    # Configuração de testes unitários do frontend
    └── src/
        ├── App.vue                         # Orquestração com AuthView, ContactTable, ContactModal, AuditLogsModal, Toast e ConfirmDialog
        ├── components/
        │   ├── AuthView.vue                # Tela de Login / Cadastro JWT com conta demo
        │   ├── ContactTable.vue            # Tabela server-side, busca com debounce, seleção múltipla, ações em lote, WhatsApp e exportação CSV/Excel
        │   ├── ContactModal.vue            # Modal de criação/edição com máscara de telefone BR, validação e toggle WhatsApp
        │   └── AuditLogsModal.vue          # Visualizador da trilha de auditoria processada via RabbitMQ
        ├── services/                       # Axios com interceptors JWT (api.ts), authService.ts, authStorage.ts e contactService.ts
        ├── types/                          # Contratos TypeScript espelhados da API
        └── utils/                          # Máscara de telefone BR, link wa.me, formatação pt-BR e validadores
```

---

## Regras de Negócio e Segurança

### Entidade `Contact`

| Campo | Tipo (.NET / PostgreSQL) | Descrição |
| --- | --- | --- |
| `Id` | `Guid` / `uuid` | Identificador único gerado no domínio |
| `UserId` | `Guid` / `uuid` | Identificador da conta proprietária (`FK -> users.id`, isolamento multiusuário) |
| `Name` | `string` / `varchar(150)` | Nome completo (mínimo 3 caracteres, normalizado com `Trim`) |
| `Email` | `string` / `varchar(254)` | E-mail normalizado em minúsculas, único por usuário (`ux_contacts_user_email`) |
| `Phone` | `string` / `varchar(20)` | Telefone brasileiro normalizado para 10 ou 11 dígitos, único por usuário (`ux_contacts_user_phone`) |
| `CreatedAt` | `DateTime` / `timestamptz` | Data/hora UTC de criação |
| `UpdatedAt` | `DateTime?` / `timestamptz` | Data/hora UTC da última atualização (`null` na criação) |
| `IsActive` | `bool` / `boolean` | Status ativo/inativo do contato (padrão `true`) |
| `HasWhatsApp` | `bool` / `boolean` | Indica se o número também possui WhatsApp (habilita botão `wa.me/55...` na tabela) |

### Validações (FluentValidation no Pipeline MediatR + Frontend)

1. **Nome**: obrigatório, mínimo de **3 caracteres** e máximo de **150 caracteres**.
2. **E-mail**: obrigatório, formato válido com domínio/TLD, até **254 caracteres**, normalizado para minúsculas.
3. **Telefone Brasileiro**: aceita formatos com ou sem máscara e `+55`, validando os **67 DDDs oficiais da ANATEL**, celular (11 dígitos com 9º dígito), fixo (10 dígitos iniciando em 2–5) e rejeitando dígitos repetidos.
4. **Duplicidade em Duas Camadas (por usuário)**: checagem assíncrona no `FluentValidation` via Dapper (excluindo o próprio `Id` em `PUT`) + índices únicos compostos `ux_contacts_user_email (user_id, email)` e `ux_contacts_user_phone (user_id, phone)` no PostgreSQL. Cada conta possui agenda e trilha de auditoria isoladas (proteção contra IDOR).
5. **Busca Inteligente**: termos alfanuméricos (ex.: `"maria 2"`) buscam literalmente em nome/e-mail sem falso positivo de dígitos; termos exclusivamente telefônicos (ex.: `"(11) 98765-4321"`) normalizam dígitos para encontrar telefones formatados.
6. **Exportação CSV e Excel**: respeita os filtros ativos ou exporta **somente os contatos selecionados** quando a seleção múltipla estiver ativa; CSV em UTF-8 com BOM e proteção contra *CSV Formula Injection*, Excel `.xlsx` nativo via ClosedXML.

### Autenticação JWT e Segurança

- **Senhas**: armazenadas exclusivamente como hash PBKDF2 (`PasswordHasher<User>`).
- **Tokens**: JWT HS256 com claims (`sub`, `name`, `email`, `role`, `jti`), validação estrita de `Issuer`, `Audience`, `Lifetime` (`ClockSkew = TimeSpan.Zero`) e assinatura.
- **Proteção**: todos os endpoints de `/api/contacts` exigem `[Authorize]` (retornando `401 Unauthorized` sem token válido); Swagger configurado com botão **Authorize (Bearer)**.
- **Mensageria RabbitMQ**: todos os Commands de escrita publicam eventos (`ContactCreated`, `ContactUpdated`, `ContactActivated`, `ContactDeactivated`, `ContactDeleted`) na exchange topic `agendanexus.contacts`; o `ContactAuditConsumerHostedService` consome a fila `agendanexus.contacts.audit` e persiste a trilha em `contact_audit_logs`.
- **Tratamento Global de Exceções**: `GlobalExceptionMiddleware` retorna respostas padronizadas em **RFC 7807 (`application/problem+json`)** com `traceId` (`400`, `401`, `404`, `409`, `500`).

---

## Endpoints da API

### Autenticação (`/api/auth`)

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Público | Cria uma nova conta e retorna o token JWT |
| `POST` | `/api/auth/login` | Público | Autentica e retorna o token JWT |
| `GET` | `/api/auth/me` | JWT | Retorna o perfil do usuário autenticado |

### Contatos (`/api/contacts` — todos protegidos por JWT Bearer)

| Método | Rota | Descrição |
| --- | --- | --- |
| `GET` | `/api/contacts` | Lista paginada via Dapper (`pageNumber`, `pageSize`, `search`, `isActive`, `sortBy`, `sortDescending`) |
| `GET` | `/api/contacts/{id}` | Busca contato por UUID via Dapper |
| `POST` | `/api/contacts` | Cria contato (EF Core + evento RabbitMQ) |
| `PUT` | `/api/contacts/{id}` | Atualiza contato (EF Core + evento RabbitMQ) |
| `PATCH` | `/api/contacts/{id}/activate` | Ativa contato |
| `PATCH` | `/api/contacts/{id}/deactivate` | Desativa contato |
| `DELETE` | `/api/contacts/{id}` | Remove contato |
| `PATCH` | `/api/contacts/bulk/activate` | Ativa múltiplos contatos em lote |
| `PATCH` | `/api/contacts/bulk/deactivate` | Desativa múltiplos contatos em lote |
| `POST` | `/api/contacts/bulk/delete` | Exclui múltiplos contatos em lote |
| `GET` | `/api/contacts/export/csv` | Exporta contatos (filtrados ou `ids` selecionados) em CSV |
| `GET` | `/api/contacts/export/excel` | Exporta contatos (filtrados ou `ids` selecionados) em Excel `.xlsx` |
| `GET` | `/api/contacts/audit` | Lista eventos recentes de auditoria consumidos do RabbitMQ |

---

## Como Subir o Projeto via Docker

### Pré-requisitos

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ou Docker Engine + Docker Compose v2)

### Subir toda a stack com um único comando

```bash
docker compose up -d --build
```

O `docker-compose.yml` inicializa automaticamente:
1. **PostgreSQL 16** com healthcheck e volume persistente.
2. **RabbitMQ 3.13** com plugin de gerenciamento e healthcheck.
3. **API .NET 8**, aplicando automaticamente todas as Migrations EF Core e criando a conta de demonstração (`admin@agendanexus.com` / `Admin@123`) no ambiente de desenvolvimento.
4. **Frontend Vue 3 + PrimeVue** servido pelo **Nginx**.

### URLs de Acesso

| Serviço | URL | Credenciais padrão (dev) |
| --- | --- | --- |
| **Frontend (Vue 3 + PrimeVue)** | `http://localhost:8080` | `admin@agendanexus.com` / `Admin@123` (ou crie uma conta) |
| **API / Swagger UI** | `http://localhost:5000/swagger` | Clique em **Authorize** após fazer login |
| **RabbitMQ Management UI** | `http://localhost:15672` | `guest` / `guest` |
| **PostgreSQL 16** | `localhost:5433` | `postgres` / `postgres_dev_password` (`db: agendanexus`) |

### Comandos Úteis

```bash
docker compose ps
docker compose logs -f api rabbitmq
docker compose down        # preserva dados do PostgreSQL
docker compose down -v     # remove também volumes
```

---

## Como Rodar os Testes

O projeto conta com **119 testes automatizados** (**100** no backend + **19** no frontend):

### Backend (.NET 8 — xUnit + Moq + FluentAssertions)

```bash
dotnet test AgendaNexus.sln
```

Cobre:
- `ContactTests`: entidade `Contact`, normalizações e regras de domínio.
- `ContactCqrsTests`: pipeline `ValidationBehavior`, todos os CommandHandlers e QueryHandlers, publicação de eventos RabbitMQ e consulta de auditoria.
- `AuthHandlersAndSecurityTests`: registro, login, hash de senha PBKDF2 e geração/validação de JWT.
- `ContactServiceTests` e `ContactValidatorsTests`: regras de validação FluentValidation (nome, e-mail, telefone BR, duplicidade, paginação, lotes e seleção).
- `ContactReadRepositoryTests` e `ContactExporterTests`: busca alfanumérica vs. telefone, CSV (BOM UTF-8 + proteção contra fórmulas) e Excel `.xlsx`.
- `GlobalExceptionMiddlewareTests`: respostas RFC 7807 para `400`, `401`, `404`, `409` e `500`.

### Frontend (Vue 3 — Vitest + `@vue/test-utils` + `happy-dom`)

```bash
cd frontend
npm ci
npm run test
npm run typecheck
npm run build
```

Cobre `phoneMask.spec.ts`, `validators.spec.ts`, `AuthView.spec.ts`, `ContactModal.spec.ts` e `ContactTable.spec.ts`.

---

## Desenvolvimento Local (sem Docker para App)

```bash
# 1. Subir apenas a infraestrutura (PostgreSQL + RabbitMQ)
docker compose up -d postgres rabbitmq

# 2. Aplicar Migrations EF Core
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

## Considerações para Produção

- Defina `ASPNETCORE_ENVIRONMENT=Production`, `SWAGGER_ENABLED=false`, `SEED_DEFAULT_ADMIN=false`, uma chave forte em `Jwt__SecretKey` (>= 32 caracteres aleatórios) e senhas fortes para PostgreSQL e RabbitMQ via arquivo `.env` ou cofre de segredos.
- Restrinja `Cors:AllowedOrigins` exclusivamente ao domínio HTTPS do frontend.
- Mantenha PostgreSQL e RabbitMQ acessíveis apenas na rede interna de containers, expondo publicamente somente o proxy reverso com HTTPS (TLS).

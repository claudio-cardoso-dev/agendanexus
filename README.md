# Agenda Nexus

API REST em **.NET 8** para gerenciamento de contatos, estruturada em **Clean Architecture** com 4 projetos (`Domain`, `Application`, `Infrastructure` e `API`), utilizando **Entity Framework Core + PostgreSQL** para escrita e **Dapper** para leitura e paginação.

## Arquitetura da Solução

```text
AgendaNexus.sln
├── src/
│   ├── AgendaNexus.Domain          # Entidade Contact, exceções de domínio, PagedResult e contratos de repositório
│   ├── AgendaNexus.Application     # DTOs, AutoMapper, FluentValidation e ContactService
│   ├── AgendaNexus.Infrastructure  # EF Core (Npgsql) para escrita, Dapper para leitura/paginação e Migrations
│   └── AgendaNexus.API             # ContactsController, Swagger (OpenAPI) e GlobalExceptionMiddleware
├── tests/
│   └── AgendaNexus.Tests           # Testes unitários (xUnit, Moq e FluentAssertions)
├── .config/dotnet-tools.json       # Manifesto local do dotnet-ef 8.0.11
└── docker-compose.yml              # Container PostgreSQL 16 para desenvolvimento local
```

### Separação de Responsabilidades (Escrita vs. Leitura)

- **Escrita (`IContactWriteRepository` -> EF Core + PostgreSQL)**: inserção, atualização, ativação/desativação e exclusão com rastreamento de entidades, mapeamento Fluent API (`ContactConfiguration`) e índices únicos em `email` e `phone`.
- **Leitura e Paginação (`IContactReadRepository` -> Dapper + PostgreSQL)**: consultas SQL parametrizadas de alta performance, paginação em ida única ao banco (`QueryMultipleAsync`), busca case-insensitive (`ILIKE`) por nome, e-mail ou telefone, ordenação segura por whitelist e verificação otimizada de duplicidade (`SELECT EXISTS`).

## Regras de Validação (FluentValidation)

- **Nome (`Name`)**: obrigatório, mínimo de 3 caracteres e máximo de 150 caracteres (após `Trim`).
- **E-mail (`Email`)**: obrigatório, formato válido com domínio/TLD, normalizado para minúsculas e único na base.
- **Telefone (`Phone`)**: obrigatório, telefone brasileiro válido com DDD oficial (ANATEL) — fixo (10 dígitos, iniciando de 2 a 5) ou celular (11 dígitos com 9º dígito), aceitando formatos com ou sem máscara e prefixo `+55`, normalizado para dígitos e único na base.
- **Duplicidade**: verificada de forma assíncrona no `CreateContactRequestValidator` e no `UpdateContactRequestValidator` (ignorando o próprio `Id` na atualização), além de protegida por índices únicos `ux_contacts_email` e `ux_contacts_phone` no PostgreSQL.

## Tratamento Global de Exceções

O `GlobalExceptionMiddleware` intercepta exceções não tratadas e retorna respostas padronizadas em **RFC 7807 (`application/problem+json`)** com `traceId`:

| Exceção | Status HTTP |
| --- | --- |
| `ValidationException` (campos inválidos) | `400 Bad Request` |
| `ValidationException` (duplicidade de e-mail/telefone) | `409 Conflict` |
| `DomainException` | `400 Bad Request` |
| `NotFoundException` | `404 Not Found` |
| `ConflictException` / Unique Violation (`23505`) | `409 Conflict` |
| Exceções não tratadas | `500 Internal Server Error` |

## Endpoints da API

Base URL local: `http://localhost:5212` (Swagger UI em `/swagger`)

| Método | Rota | Descrição |
| --- | --- | --- |
| `GET` | `/api/contacts` | Lista contatos paginados (`pageNumber`, `pageSize`, `search`, `isActive`, `sortBy`, `sortDescending`) |
| `GET` | `/api/contacts/{id}` | Busca contato por ID (UUID) |
| `POST` | `/api/contacts` | Cria um novo contato |
| `PUT` | `/api/contacts/{id}` | Atualiza os dados de um contato |
| `PATCH` | `/api/contacts/{id}/activate` | Ativa um contato (`IsActive = true`) |
| `PATCH` | `/api/contacts/{id}/deactivate` | Desativa um contato (`IsActive = false`) |
| `DELETE` | `/api/contacts/{id}` | Remove um contato |

## Como Executar Localmente

### 1. Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (ou SDK superior com runtime .NET 8)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) ou instância local do PostgreSQL 16+

### 2. Subir a stack completa (API + PostgreSQL) com Docker Compose

```bash
docker compose up -d --build
```

Ou construir/executar apenas a imagem da API via `Dockerfile`:

```bash
docker build -t agendanexus-api:latest .
docker run -p 5212:8080 -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Port=5433;Database=agendanexus;Username=postgres;Password=postgres_dev_password" -e Swagger__Enabled=true agendanexus-api:latest
```

### 3. Restaurar ferramentas locais e aplicar Migrations

```bash
dotnet tool restore
dotnet ef database update --project src/AgendaNexus.Infrastructure --startup-project src/AgendaNexus.API
```

### 4. Executar a API localmente sem Docker (opcional)

```bash
dotnet run --project src/AgendaNexus.API
```

Acesse o Swagger UI na URL exibida no console (ex.: `http://localhost:5212/swagger` ou porta configurada em `launchSettings.json`). PostgreSQL sobe na porta `5433` pelo `docker-compose.yml`.

### 5. Executar Testes Automatizados

```bash
dotnet test AgendaNexus.sln
```

## Dica para Hospedagem (Hostinger)

Como esta aplicação utiliza **.NET 8** e **PostgreSQL**, para publicar na Hostinger utilize um plano **VPS (Linux)** com Docker/Docker Compose (ou runtime .NET 8 + PostgreSQL instalados no servidor) atrás de um proxy reverso **Nginx** com HTTPS (Let's Encrypt). Planos de hospedagem compartilhada tradicionais (PHP/MySQL) não executam binários ASP.NET Core nem PostgreSQL.

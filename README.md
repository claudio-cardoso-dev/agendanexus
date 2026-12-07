# Agenda Nexus

API REST em **.NET 8** estruturada em Clean Architecture com 4 camadas (`Domain`, `Application`, `Infrastructure` e `API`), utilizando **Entity Framework Core + PostgreSQL** para escrita e **Dapper** para leitura e paginação.

## Estrutura da Solução

```text
AgendaNexus.sln
├── src/
│   ├── AgendaNexus.Domain          # Entidades, exceções de domínio e contratos de repositório
│   ├── AgendaNexus.Application     # DTOs, AutoMapper, FluentValidation e serviços de aplicação
│   ├── AgendaNexus.Infrastructure  # EF Core (Postgres) para escrita e Dapper para leitura/paginação
│   └── AgendaNexus.API             # Controllers, Swagger e Middleware global de exceções
└── docker-compose.yml              # Banco PostgreSQL 16 para desenvolvimento local
```

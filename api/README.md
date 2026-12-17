# api

Backend Pumpalice: .NET 10 minimal API (clean architecture + vertical slices) i Azure Functions za AI ocjenu videa i podsjetnike.

Planirana struktura:

```
api/
├── src/
│   ├── Pumpalica.Domain/          # entiteti, enumi, domenska pravila
│   ├── Pumpalica.Application/     # feature slice-ovi: servisi, validatori, Result
│   ├── Pumpalica.Infrastructure/  # EF Core (Azure SQL), Blob, Queue, e-mail, PBKDF2
│   ├── Pumpalica.Api/             # minimal API endpointi, JWT, ProblemDetails
│   └── Pumpalica.Functions/       # Blob trigger (AI provjera), Timer i Queue (push)
└── Pumpalica.sln
```

Detalji arhitekture su u [glavnom README-u](../README.md#arhitektura).

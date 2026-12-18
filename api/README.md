# api

Backend Pumpalice: .NET 10 minimal API, EF Core i Azure SQL. Jedan projekt složen po vertical slice-ovima, a domena je u zasebnoj mapi.

## Pokretanje lokalno

Treba ti .NET 10 SDK i Docker.

```bash
cd api
docker compose up -d                       # SQL Server 2022 na localhost:1433
cp src/Pumpalica.Api/appsettings.Development.example.json src/Pumpalica.Api/appsettings.Development.json
dotnet run --project src/Pumpalica.Api     # kod pokretanja sam primijeni EF migracije (u svim okruženjima)
```

API sluša na `http://localhost:5110`. Dokumentacija endpointa (Scalar) je na `/scalar`, OpenAPI na `/openapi/v1.json`.

Mailovi idu preko Azure Communication Services (`Infrastructure/Email`) kad je postavljen `Email:ConnectionString`; bez njega se samo ispisuju u log, s linkovima za potvrdu e-maila, reset lozinke i pozivnice. Videi idu na Azure Blob (`Infrastructure/Storage`) kad je postavljen `Storage:ConnectionString`: blob se zove po GUID-u, preglednik uploada i gleda preko SAS linkova (upload 30 min, gledanje 60 min), a API kod pokretanja stvori container i Blob CORS pravilo za `Cors:AllowedOrigins`. Videi se brišu iz storagea kad se grupa obriše, kad netko pošalje novi video za isti dan (stari se briše) i kad upload ostane nepotvrđen do kraja dana. Bez connection stringa upload linkovi su lažni i svaki video se smatra uploadanim. Push obavijesti idu Web Pushom (`Infrastructure/Push`, biblioteka `Lib.Net.Http.WebPush`) kad su postavljeni `Push:PublicKey` i `Push:PrivateKey`; bez njih se ispisuju u log. Lokalni par ključeva: `npx web-push generate-vapid-keys`, javni ključ ide i u `web/src/environments/environment.development.ts` (`vapidPublicKey`); push lokalno radi samo s `ng build` + posluživanjem builda, jer `ng serve` nema service worker.

Nova migracija:

```bash
dotnet tool install -g dotnet-ef
dotnet ef migrations add ImeMigracije -p src/Pumpalica.Api -o Infrastructure/Persistence/Migrations
```

## Struktura

```
api/
├── Pumpalica.slnx
├── docker-compose.yml
└── src/Pumpalica.Api/
    ├── Program.cs
    ├── Domain/            # entiteti (privatni konstruktor + static Create), enumi, Result/Error, pravila igre
    ├── Features/          # jedan slice po mapi: Auth, Users, Groups, Invitations, Weeks,
    │   ├── FeatureSetup.cs  #   Submissions, Leaderboards, Push, Lifecycle (eksplicitna DI registracija)
    │   └── <Slice>/
    │       ├── <Slice>Endpoints.cs, I<Slice>Service.cs, <Slice>Service.cs
    │       ├── I<Slice>Repository.cs, <Slice>Repository.cs, <Slice>Errors.cs
    │       ├── <Akcija>/  # npr. Create/: CreateGroupRequest, CreateGroupRequestValidator, ...
    │       └── Shared/    # odgovori koje koristi više akcija
    ├── Application/       # zajedničko po temi: Identity, Security, Email, Storage, Notifications,
    │                      #   Persistence, Memberships, Validation (sučelja + zajednička pravila)
    ├── Http/              # ApiSetup, exception handler, ToProblem, validacijski filter, CORS, JSON vrijeme
    └── Infrastructure/    # implementacije sučelja iz Application/ (Email, Storage, Push, Security, Persistence) + InfrastructureSetup.cs
```

Tok poziva je uvijek endpoint → servis → repozitorij → DbContext. Servisi vraćaju `Result`/`Result<T>` umjesto bacanja iznimki; repozitoriji vraćaju `null`/listu direktno kao `Task` (bez `await`), a servis provjerava postojanje. Pravila su u [`DEVELOPMENT_GUIDELINES.md`](../DEVELOPMENT_GUIDELINES.md). Neuhvaćene iznimke hvata jedan `GlobalExceptionHandler` i vraća 500 ProblemDetails.

EF Core: nazivi tablica i stupaca u `snake_case` dolaze iz paketa `EFCore.NamingConventions` (`UseSnakeCaseNamingConvention`). Tablice su u jednini jer `DbContext` nema `DbSet` svojstava, pa je ime tablice ime klase entiteta, a repozitoriji koriste `db.Set<T>()`. Upiti su po defaultu `NoTracking` i takve metode završavaju na `ReadOnly`; metoda koja vraća entitet za izmjenu koristi `AsTracking()`.

## Greške i HTTP statusi

Svaka greška je `Error(Code, Description, ErrorType)`. Tip određuje status na jednom mjestu (`ResultExtensions.ToProblem`):

| ErrorType | HTTP |
|---|---|
| Validation | 400 |
| Unauthorized | 401 |
| Forbidden | 403 |
| NotFound | 404 |
| Conflict | 409 |
| Failure | 500 |

Validacija tijela zahtjeva ide preko FluentValidation filtera i vraća 400 s poljem `errors` (poruke na hrvatskom). Svaki ProblemDetails ima i `code`, npr. `week.already_scheduled`, da web može prikazati svoju poruku.

## Vrijeme

Sve se sprema i računa u UTC-u. Tjedan i svaki dan izazova spremaju se kao UTC intervali (`starts_at`, `ends_at`) izračunati iz IANA zone grupe, pa dan uvijek traje od ponoći do ponoći po vremenu grupe. Access token nosi claim `tz` s korisnikovom IANA zonom, a JSON converter u odgovoru ispisuje svako vrijeme u toj zoni s offsetom (npr. `2026-12-18T00:00:00+01:00`). Ulazna vremena s offsetom pretvaraju se u UTC, a ona bez offseta tumače se u zoni korisnika pa pretvaraju u UTC. Pretvorba je samo u tom JSON sloju; EF Core nema converter za datume, a vrijednosti iz baze uvijek su UTC. Promjena zone u profilu ulazi u token kod sljedećeg refresha.

## Autentikacija

- Registracija e-mailom, korisničkim imenom i lozinkom. Korisničko ime je jedinstveno (bez obzira na velika/mala slova), ima 3 do 20 znakova, bez razmaka i znaka `@`.
- Prijava korisničkim imenom ili e-mailom, uz lozinku (polje `login`; ako sadrži `@`, traži se e-mail). Lozinka se hashira vlastitim PBKDF2-SHA256 hasherom (600.000 iteracija, nasumični salt, usporedba u konstantnom vremenu) iza sučelja `IPasswordHasher`.
- JWT access token traje 1 h, refresh token 4 h. Refresh token se u bazi čuva samo kao SHA-256 hash, rotira se kod svakog osvježavanja, a ponovno korištenje starog tokena poništava sve sesije korisnika.
- Pozivnica potvrđuje e-mail; bez potvrđenog e-maila ne može se predati video.
- Auth endpointi imaju rate limit od 10 zahtjeva u minuti po IP-u.

## Endpointi

| Metoda i ruta | Što radi |
|---|---|
| `POST /api/auth/register`, `/login`, `/refresh`, `/logout` | Registracija, prijava, rotacija i odjava |
| `POST /api/auth/confirm-email`, `/resend-confirmation` | Potvrda e-maila |
| `POST /api/auth/forgot-password`, `/reset-password` | Reset lozinke |
| `GET`/`PATCH /api/users/me` | Profil: korisničko ime, vremenska zona, vrijeme podsjetnika |
| `GET /api/users/lookup?username=` | Provjera postoji li korisnik (za dodavanje u grupu) |
| `POST`/`GET /api/groups`, `GET`/`PATCH /api/groups/{id}` | Grupe; `POST` prima i `usernames` (postojeći korisnici odmah ulaze) i `inviteEmails` (pozivnice) |
| `POST /api/groups/{id}/members` | Dodavanje postojećih korisnika po korisničkom imenu |
| `DELETE /api/groups/{id}/members/{userId}` | Izlazak iz grupe ili izbacivanje (admin) |
| `POST`/`GET /api/groups/{id}/invitations` | Slanje i popis pozivnica |
| `GET /api/invitations/{token}`, `POST /api/invitations/{token}/accept` | Pregled i prihvaćanje pozivnice |
| `GET /api/exercises` | Katalog vježbi |
| `POST`/`GET /api/groups/{id}/weeks`, `GET /api/groups/{id}/today` | Planiranje tjedna i današnji izazov |
| `GET`/`PUT`/`DELETE /api/weeks/{id}`, `POST /api/weeks/{id}/publish`, `GET /api/weeks/{id}/results` | Tjedan, objava, rezultati |
| `POST /api/challenges/{id}/submissions` | Link za upload videa (GUID ime bloba) |
| `POST /api/submissions/{id}/confirm` | Potvrda uploada s AI rezultatom s mobitela |
| `GET /api/submissions/{id}`, `/video-url` | Predaja i link za gledanje |
| `PUT /api/submissions/{id}/vote` | Glas 👍/👎 |
| `GET /api/groups/{id}/submissions/to-review` | Videi koje još trebam ocijeniti |
| `GET /api/groups/{id}/leaderboard?period=Week\|Month\|AllTime` | Ljestvica s pobjedama i nizom |
| `POST /api/push/subscriptions`, `/remove` | Web Push pretplate |
| `POST /api/push/test` | Probna obavijest na sve moje uređaje; vraća odgovor push servisa po uređaju |

## Pozadinski posao

`WeekLifecycleWorker` svakih nekoliko minuta (u Developmentu svake minute) pokreće `IWeekLifecycleService`: pokreće zakazane tjedne, briše nedovršene uploade, nakon zatvaranja glasanja donosi konačnu presudu i dodjeljuje bodove, a nakon zadnjeg dana završava tjedan s bonusima i proglašava pobjednika. Isti worker zatim pokreće `IDailyReminderService`: za aktivne tjedne šalje jutarnji podsjetnik u vrijeme iz profila (u zoni korisnika; prvi dan „Krenulo je!“) i večernji u `GameRules:EveningReminderTime` onima koji još nisu predali. Što je poslano pamti se po članu (`group_member.last_reminder_on`, `last_evening_reminder_on`), pa svatko dobije najviše po jedan od svakog dnevno. `PushDeliveryWorker` šalje obavijesti iz reda u memoriji. Kasnije se sve može preseliti u Azure Function s Timer triggerom.

## Pravila igre

Sva pravila su u sekciji `GameRules` u `appsettings.json` (bodovi, bonusi, rok za glasanje, maksimalan broj članova, trajanje pozivnice), pa se mogu mijenjati bez diranja koda.

## Što slijedi

1. AI provjera videa na serveru (Azure Function, Blob trigger).

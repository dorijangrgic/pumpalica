# Development guidelines

Pravila razvoja Pumpalice koja smo do sada dogovorili (uključujući issue #22 „API Dorade” i #23 „WEB dorade”). Vrijede za svaku novu promjenu, i za ljude i za Claudea. Kad se neko pravilo promijeni, prvo se promijeni ovdje.

## Općenito

- Jedan repozitorij: `api/` (.NET 10) i `web/` (Angular PWA). Deploy na Azure ide automatski s `main` preko GitHub Actionsa, prema putanji promijenjenih datoteka.
- Sve završava na `main`: promjena ide kroz PR koji se merga odmah nakon otvaranja.
- **Bez testova** zasad (ni backend ni web). Provjera je build + ručni/smoke test lokalno (SQL Server iz `docker compose`, API, `ng serve`).
- UI, rute, poruke grešaka, README i opisi PR-ova su na **hrvatskom**. Kod (imena tipova, metoda, varijabli) je na engleskom.
- README (s Mermaid dijagramima) prati odluke: kad se promijeni struktura, tok ili pravilo, ažurira se u istom PR-u. Sekcija „Autori” ostaje: Dorijan planirao/orkestrirao, Claude implementirao.
- Čist, jednostavan kod: bez spekulativnih apstrakcija (generički repozitorij, Specification pattern, MediatR i sl. ne uvodimo dok stvarno ne zatrebaju).

## Vrijeme

- Sve se u bazi sprema u **UTC**. Korisnik nikad ne upisuje datume.
- Korisnik i grupa imaju IANA vremensku zonu. Tjedan i izazovi su UTC intervali izračunati iz zone grupe.
- JWT nosi claim `tz`. JSON konverter je **jedino** mjesto konverzije: piše vremena u zoni korisnika s offsetom; ulaz bez offseta tumači se kao zona korisnika.

## Backend (`api/`)

### Arhitektura

- .NET 10, minimal API, EF Core (SQL Server / Azure SQL), FluentValidation, ProblemDetails.
- **Jedan projekt** `Pumpalica.Api` s pet mapa na vrhu (clean arch slojevi unutar jednog projekta + vertical slices):
  - `Domain/`: entiteti, enumi, `Result`/`Error`, pravila igre. Ne ovisi ni o čemu.
  - `Application/`: ono što featurei dijele, podijeljeno po temi (`Identity`, `Security`, `Email`, `Storage`, `Notifications`, `Persistence`, `Memberships`, `Validation`) + `AppOptions`. Tu su **sučelja** (portovi) prema vanjskom svijetu i zajednička pravila.
  - `Infrastructure/`: **implementacije** tih sučelja, u mapi istog imena (`Application/Email/IEmailSender` ↔ `Infrastructure/Email/AzureEmailSender`). Stub/fake implementacija stoji uz pravu, ne u zasebnoj mapi.
  - `Http/`: web sloj: `ApiSetup`, exception handler, `ToProblem`/`ToHttpResult`, validacijski filter, CORS, JSON konverter vremena, `HttpCurrentUser`.
  - `Features/<Slice>/`: endpointi, servisi, repozitoriji i akcije.
- Smjer ovisnosti: `Features` → `Application` → `Domain`; `Infrastructure` i `Http` implementiraju `Application`. **Featurei nikad ne referenciraju `Infrastructure`.**
- Namespace prati mapu (`Pumpalica.Api.Application.Email`). Klasa se ne zove isto kao mapa/namespace u kojem je (zato `NotificationTexts`, a ne `Notifications`).
- Novi vanjski servis = sučelje u `Application/<Tema>/` + implementacija u `Infrastructure/<Tema>/` + registracija u `InfrastructureSetup`.
- Tok je uvijek **endpoint → servis → repozitorij → DbContext**. Endpoint ne zove repozitorij; repozitorij ne zna za HTTP.
- Bez ASP.NET Identityja: vlastiti PBKDF2 hasher iza `IPasswordHasher`. JWT access 1 h, refresh 4 h (hashirani, rotiraju se, ponovna upotreba poništava sve).

### Struktura featurea (#22)

```
Features/Groups/
├── GroupEndpoints.cs          # svi endpointi slice-a ostaju u jednoj datoteci
├── IGroupService.cs / GroupService.cs
├── IGroupRepository.cs / GroupRepository.cs
├── GroupErrors.cs
├── Create/                    # jedna mapa po akciji
│   ├── CreateGroupRequest.cs
│   └── CreateGroupRequestValidator.cs
├── AddMembers/ ...
└── Shared/                    # odgovori i tipovi koje dijeli više akcija
    └── GroupDetailsResponse.cs
```

- **Jedan tip po datoteci**, ime datoteke = ime tipa.
- Ime mape akcije ne smije se sudarati s postojećim tipom (zato `CastVote`, a ne `Vote`; `GetResults`, a ne `Results`).
- Registracija DI-ja je u datotekama `*Setup.cs` (`ApiSetup`, `InfrastructureSetup`, `FeatureSetup`), ne `*Registration`/`DependencyInjection`.
- Servisi i repozitoriji registriraju se **eksplicitno** u `FeatureSetup` (`services.AddScoped<IXService, XService>()`), po slice-u. Bez skeniranja assemblyja (Scrutor smo probali i maknuli: eksplicitna registracija je preglednija).

### Repozitoriji (#22)

- Repozitorij samo dohvaća i sprema. **Ne provjerava** postojanje i ne vraća `Result`: vraća `T?`, `List<T>`, `Dictionary<..>`, `bool`.
- Metode vraćaju `Task` **direktno** (bez `async`/`await`) kad samo prosljeđuju EF upit.
- Upiti su po defaultu `NoTracking`. Metoda koja ne prati promjene **završava na `ReadOnly`** (`GetWithMembersReadOnlyAsync`). Metoda bez sufiksa vraća praćeni entitet za izmjenu (`AsTracking()`); ne koristiti `FindAsync`.
- Tablice nemaju `DbSet` svojstva: `db.Set<T>()`, tablice u jednini, `snake_case` iz `EFCore.NamingConventions`. Id-evi su `int` sekvencijalni.
- Migracije: `dotnet ef migrations add X -p src/Pumpalica.Api -o Infrastructure/Persistence/Migrations`. API ih sam primjenjuje pri pokretanju.

### Servisi

- Servis vraća `Result`/`Result<T>`; očekivane greške nisu iznimke. Greške su `Error(Code, Description, ErrorType)` u `<Slice>Errors.cs`.
- Servis provjerava `null` iz repozitorija i pretvara ga u grešku (npr. `GroupErrors.NotFound`). Ponovljene provjere idu u privatne helpere (`EnsureMember`, `EnsureAdmin`).
- Prijavljeni korisnik dolazi iz **`ICurrentUser`** (id, e-mail, username, zona iz claimova). Endpointi ne prosljeđuju `userId`.
- Za `Result<IReadOnlyList<T>>` koristiti `Result.Success<IReadOnlyList<T>>(list)` (implicitna konverzija ne radi na sučelja).

### Endpointi i greške

- Endpoint: validacija (filter s FluentValidationom) → poziv servisa → `ToProblem()`/rezultat. Bez logike.
- Mapiranje `ErrorType` → HTTP status postoji samo u `ResultExtensions.ToProblem` (400/401/403/404/409/500); ProblemDetails nosi `code`.
- Neuhvaćene iznimke hvata jedan `GlobalExceptionHandler` (500 ProblemDetails).

### Domena i odgovori (#22)

- Entiteti imaju privatni konstruktor bez parametara (za EF) i **statičku `Create(...)`** factory metodu; promjene stanja su metode na entitetu (`GroupMember.Rejoin`, `PushSubscription.AssignTo`).
- Odgovori (response) se grade statičkom metodom **`From(...)`** (ili `Create(...)`), ne `new` po servisima.
- Pravila igre su u `appsettings` (`GameRules`), ne u kodu.

### Vanjski servisi

- E-mail (ACS), Blob (SAS upload/čitanje), Web Push: svaki ima stub/fake (u istoj mapi u `Infrastructure/`) kad konfiguracija nije postavljena, pa se lokalno može raditi bez Azurea. Greške slanja se logiraju, ne bacaju.
- Videi su u Blobu pod imenom GUID; u bazi je samo GUID, čita se preko SAS URI-ja.

## Frontend (`web/`)

### Općenito

- Angular 22, standalone komponente, signali, **zoneless**, strogi templatei. PWA (service worker).
- Stil: Tailwind 4, teme i tokeni u globalnom `src/styles.css` (ostaje CSS jer Tailwind 4 to traži). Font Plus Jakarta Sans.
- Rute su na hrvatskom (koriste se u linkovima iz mailova).

### Komponente (#23)

- Svaka komponenta: `name.ts` + `name.html` (**`templateUrl`**, nema inline templatea). `name.scss` samo kad treba stil koji Tailwind klase ne pokrivaju.
- **`ChangeDetectionStrategy.OnPush`** svugdje (postavljeno i u `angular.json` schematicsu).
- Kontrolni tok: **`@if` / `@for` / `@let`** (ne `*ngIf`/`*ngFor`: `NgIf` je deprecated od v20).
- Stanje u signalima: `input()`, `model()`, `output()`, `computed()`, `linkedSignal()` (kopija inputa koju korisnik mijenja), `resource()` za asinkrono učitavanje. Nikad `effect()` za postavljanje stanja iz inputa.
- U templateu ne pozivati metode koje stvaraju nove nizove/objekte (`slice`, `filter`…): to ide u `computed()`.
- U async guardovima `inject()` se poziva prije prvog `await`.

### Struktura (#23)

```
src/app/
├── core/                 # servisi bez UI-ja: api, auth, group, video, push, format.ts
├── shared/
│   ├── layout/           # shell, app-header, update-banner
│   └── ui/               # male konfigurabilne komponente (alert, form-field, submit-button,
│                         #   page-header, auth-heading, status-badge, section-heading, stepper,
│                         #   segmented-control, confirm-email-banner, avatar, icon, spinner)
└── features/<ekran>/
    ├── <ekran>.ts/.html  # stranica: dohvat podataka i raspored
    └── <akcija>/         # komponenta po akciji/dijelu ekrana (npr. group/add-member-form)
```

- Stranica drži stanje i podatke; akcijske komponente dobivaju inpute i emitiraju outpute (ili same pozovu servis kad je akcija zatvorena, npr. brisanje).
- HTML/stil koji se ponavlja na dva ili više mjesta postaje komponenta u `shared/ui` s inputima za varijante, umjesto kopiranja klasa.
- Importi preko aliasa `@core/…`, `@shared/…`, `@features/…`, `@env/…`.
- Prettier: `printWidth 100`, `singleQuote`.

## PR-ovi i commitovi

- Rad ide na granu, PR se otvara prema `main` i merga odmah.
- Opis PR-a na hrvatskom: što i zašto, kako je provjereno, povezani issue (`Closes #N`).
- Prije PR-a: `dotnet build` za API, `ng build` za web, smoke test promijenjenih tokova lokalno.
- Lokalne tajne (`appsettings.Development.json`, `environment.ts` iz secretsa) ne idu u git.

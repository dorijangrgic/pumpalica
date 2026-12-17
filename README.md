# Pumpalica 💪

Pumpalica je PWA za grupne fitness izazove među prijateljima. Jedan član grupe isplanira tjedan od 7 dnevnih vježbi, svi ih odrađuju i snimaju kratki video, AI predlaže prolaz ili pad, a grupa glasanjem donosi konačnu odluku. Bodovi se zbrajaju u tjedne, mjesečne i ukupne ljestvice, a push obavijesti podsjećaju da se dan ne propusti.

- [Ideja](#ideja)
- [Kako radi](#kako-radi)
- [Arhitektura](#arhitektura)
- [Tokovi](#tokovi)
- [Model podataka](#model-podataka)
- [Vrijeme i vremenske zone](#vrijeme-i-vremenske-zone)
- [Struktura repozitorija](#struktura-repozitorija)
- [Tehnološki stack](#tehnološki-stack)
- [Autori](#autori)

## Ideja

Vježbati sam je lako preskočiti, a vježbati s ekipom nije. Pumpalica pretvara dogovor „ajmo svi raditi sklekove“ u malu igru:

- **Grupe prijatelja.** Svatko može napraviti grupu i pozvati ljude e-mailom (do 20 članova).
- **Tjedni izazov.** Bilo koji član isplanira tjedan: za svaki od 7 dana jednu vježbu i cilj, npr. „40 čučnjeva“ ili „60 s planka“.
- **Dokaz videom.** Vježba se snima u aplikaciji. MediaPipe na mobitelu odmah broji ponavljanja („AI je izbrojao 18/20 sklekova“).
- **Pošteno ocjenjivanje.** AI daje prijedlog, a grupa glasa 👍 ili 👎. Većina odlučuje; ako nitko ne glasa u 24 sata, vrijedi AI.
- **Bodovi i ljestvice.** Prolaz donosi 10 bodova, uz bonuse za rezultat iznad cilja, savršen tjedan i glasanje za druge. Pobjednik tjedna dobiva 🏆.
- **Podsjetnici.** Push obavijest ujutro s današnjom vježbom i navečer za one koji još nisu gotovi.

Aplikacija je namijenjena manjoj grupi prijatelja, pa je cilj da bude jednostavna, jeftina za održavanje (besplatni ili gotovo besplatni Azure servisi) i da od linka u pozivnici do prvog ekrana prođe manje od minute.

## Kako radi

### Bodovanje

| Događaj | Bodovi |
|---|---|
| Dan s konačnim prolazom | 10 |
| Prolaz s rezultatom ≥ 120 % cilja (prema AI-u) | +2 |
| Svih 7 dana prolaz (savršen tjedan) | +15 |
| Glas za tuđi video | +1 po glasu, najviše 5 tjedno |
| Pad ili propušten dan | 0 |

Maksimum po tjednu je 7 × 12 + 15 + 5 = **104 boda**. Svaki bod je zapis s datumom u tablici `point`, pa je svaka ljestvica (tjedan, mjesec, sve) jedan `SUM(amount)` po razdoblju.

### Konačna odluka o videu

| Situacija | Odluka |
|---|---|
| Više 👍 nego 👎 | Prolaz |
| Više 👎 nego 👍 | Pad |
| Izjednačeno ili nitko nije glasao | Vrijedi AI prijedlog |
| Vlastita vježba (bez AI-a) i nitko nije glasao | Prolaz |

### Životni ciklus tjedna

```mermaid
stateDiagram-v2
    [*] --> Nacrt: član počne planirati
    Nacrt --> Zakazan: Objavi tjedan
    Zakazan --> Nacrt: autor povuče objavu
    Zakazan --> Aktivan: 00:00 prvog dana (vremenska zona grupe)
    Aktivan --> Zavrsen: kraj 7. dana + 24 h za glasanje
    Zavrsen --> [*]

    Nacrt: Nacrt (vidi samo autor)
    Zakazan: Zakazan (svi vide plan, autor još mijenja)
    Aktivan: Aktivan (plan zaključan, predaje videa)
    Zavrsen: Završen (bodovi zaključani, pobjednik)
```

Grupa u jednom trenutku ima najviše jedan aktivan i jedan zakazan tjedan. Video za dan predaje se do 23:59 tog dana u vremenskoj zoni grupe; propušteni dan se ne može nadoknaditi. Kako se rokovi računaju, piše u odjeljku [Vrijeme i vremenske zone](#vrijeme-i-vremenske-zone).

## Arhitektura

Sve živi na Azureu, osim DNS-a koji je na Cloudflareu. Frontend je statična Angular PWA, backend je .NET minimal API, a sve što može pričekati (AI provjera na serveru, podsjetnici, push obavijesti) rade Azure Functions u pozadini.

```mermaid
flowchart LR
    subgraph Klijent["📱 Mobitel / preglednik"]
        PWA["Angular PWA<br/>+ service worker"]
        MP["MediaPipe<br/>(brojanje ponavljanja)"]
        PWA --- MP
    end

    CF["Cloudflare DNS<br/>vlastita domena"]

    subgraph Azure["☁️ Azure"]
        SWA["Static Web Apps<br/>(frontend)"]
        API["App Service<br/>.NET 10 minimal API"]
        SQL[("Azure SQL<br/>(besplatni)")]
        BLOB[("Blob Storage<br/>videi po GUID-u")]
        Q[["Storage Queue<br/>događaji za push"]]
        subgraph FN["Azure Functions"]
            FAI["AI provjera<br/>(Blob trigger)"]
            FPUSH["Slanje pusha<br/>(Queue trigger)"]
            FTIMER["Podsjetnici i zatvaranje tjedna<br/>(Timer, svakih 15 min)"]
        end
        ACS["Communication Services<br/>Email"]
    end

    PUSHSVC["Push servisi preglednika<br/>(Apple / Google / Mozilla)"]

    CF --> SWA
    CF --> API
    PWA -- "HTTPS + JWT" --> API
    PWA -- "upload / gledanje<br/>preko SAS URI-ja" --> BLOB
    API --> SQL
    API -- "izdaje SAS URI" --> BLOB
    API -- "pozivnice, potvrda,<br/>reset lozinke" --> ACS
    API --> Q
    BLOB -- "novi video" --> FAI
    FAI --> SQL
    Q --> FPUSH
    FTIMER --> SQL
    FTIMER --> FPUSH
    FPUSH -- "Web Push (VAPID)" --> PUSHSVC
    PUSHSVC --> PWA
```

| Dio | Uloga |
|---|---|
| **Angular PWA** | UI, kamera i snimanje, MediaPipe na uređaju za trenutni rezultat, service worker za offline i Web Push. |
| **API (.NET 10)** | Autentikacija (JWT access 1 h, refresh 4 h, vlastiti PBKDF2 hasher), grupe i pozivnice, planiranje tjedna, predaje, glasanje, bodovi, izdavanje SAS URI-ja. |
| **Azure SQL** | Jedini izvor istine: korisnici, grupe, tjedni, predaje, glasovi, bodovi, push pretplate. |
| **Blob Storage** | Videi, imenovani GUID-om; u bazi je samo GUID. Mobitel uploada i gleda izravno preko kratkotrajnih SAS URI-ja, pa video ne ide kroz API. |
| **Function: AI provjera** | Kad video stigne na Blob, ponovno ga pusti kroz istu MediaPipe analizu, tako da se rezultat s mobitela ne može krivotvoriti. |
| **Function: podsjetnici** | Svakih 15 minuta nađe korisnike kojima je sad vrijeme podsjetnika (u njihovoj vremenskoj zoni), aktivira i zatvara tjedne te finalizira odluke kojima je istekao rok za glasanje. |
| **Function: push** | Iz reda čita događaje (netko je predao, video ocijenjen, kraj tjedna) i šalje Web Push na sve uređaje korisnika. |
| **ACS Email** | Pozivnice, potvrda e-maila i reset lozinke. |

### Backend: struktura

Backend je jedan projekt (`Pumpalica.Api`) složen po vertical slice-ovima. Svaki feature (`Auth`, `Users`, `Groups`, `Invitations`, `Weeks`, `Submissions`, `Leaderboards`, `Push`, `Lifecycle`) ima u svojoj mapi sve što mu treba: endpointe, ugovore, FluentValidation validatore, servis, repozitorij i greške. Domena (entiteti, enumi, `Result`/`Error`, pravila igre) je u zasebnoj mapi `Domain` i ne ovisi ni o čemu. Tok zahtjeva je uvijek isti: endpoint → servis → repozitorij → `DbContext`.

```mermaid
flowchart TB
    subgraph Api["Pumpalica.Api"]
        subgraph F["Features (po slice-u)"]
            EP["Endpointi"]
            VAL["Validatori"]
            SVC["Servis<br/>(vraća Result)"]
            REPO["Repozitorij"]
        end
        subgraph C["Common"]
            EH["Globalni exception handler<br/>→ ProblemDetails"]
            RES["Result → HTTP status"]
        end
        subgraph I["Infrastructure"]
            DB["EF Core DbContext<br/>+ migracije"]
            EXT["Blob, Email, Push,<br/>PBKDF2, JWT"]
        end
        subgraph D["Domain"]
            ENT["Entiteti i pravila igre"]
        end
    end

    EP --> VAL
    EP --> SVC
    EP --> RES
    SVC --> REPO
    SVC --> EXT
    REPO --> DB
    SVC --> ENT
    DB --> ENT
```

Greške se vraćaju kao `Result` (bez bacanja iznimki za očekivane slučajeve), a API ih pretvara u `ProblemDetails`. Neočekivane iznimke hvata jedan globalni handler. Upiti su po defaultu bez praćenja promjena (`NoTracking`), a repozitoriji koji mijenjaju podatke izričito traže `AsTracking()`.

Konvencije baze: `int` sekvencijalni id-evi, tablice u jednini, tablice i stupci u `snake_case` (paket `EFCore.NamingConventions`).

## Tokovi

### Predaja i ocjena videa

```mermaid
sequenceDiagram
    autonumber
    actor K as Korisnik
    participant P as PWA (+ MediaPipe)
    participant A as API
    participant B as Blob Storage
    participant F as Function: AI provjera
    participant D as Azure SQL
    participant Q as Queue → Push
    actor G as Ostali u grupi

    K->>P: Snimi vježbu (max 60 s)
    P->>P: MediaPipe broji ponavljanja<br/>„AI: 18/20“
    K->>P: Pošalji
    P->>A: POST /submissions (challengeId, aiReps)
    A->>D: Spremi predaju s novim GUID-om
    A-->>P: SAS URI za pisanje (kratko traje)
    P->>B: PUT video (ime = GUID)
    A->>Q: Događaj „predano“
    Q-->>G: Push „Marko je odradio 40 čučnjeva. Ocijeni ga!“
    B->>F: Blob trigger
    F->>D: Rezultat AI-a sa servera
    G->>A: GET video (dobije SAS URI za čitanje, 15 min)
    G->>A: POST vote 👍 / 👎
    A->>D: Spremi glas (+1 bod glasaču)
    Note over A,D: Do 24 h nakon kraja dana:<br/>većina glasova ili AI odlučuje
    A->>D: Konačna odluka i bodovi (point)
    A->>Q: Događaj „ocijenjeno“
    Q-->>K: Push „Tvoji čučnjevi su prošli ✅ +10“
```

### Pozivnica u grupu

```mermaid
flowchart TD
    A["Član upiše e-mail prijatelja"] --> B["API spremi pozivnicu<br/>(hash tokena, vrijedi 7 dana)"]
    B --> C["ACS pošalje mail s linkom<br/>/pozivnica/{token}"]
    C --> D{"Primatelj otvori link"}
    D -- "ima račun, prijavljen" --> E["„Ana te poziva u grupu“<br/>gumb Pridruži se"]
    D -- "ima račun, nije prijavljen" --> F["Prijava"] --> E
    D -- "nema račun" --> G["Registracija s već upisanim<br/>e-mailom (e-mail potvrđen)"]
    E --> H["Ulazak u grupu"]
    G --> H
    H --> I["Dodaj na početni zaslon<br/>+ dopuštenje za obavijesti"]
    I --> J["Push svima:<br/>„Marko se pridružio grupi“"]
```

Pozivnica je vezana uz e-mail adresu, pa proslijeđeni link ne radi s drugim računom.

### Push obavijesti

Obavijesti idu preko Web Push protokola s VAPID ključevima, bez Firebasea. Na iPhoneu rade samo kad je PWA dodana na početni zaslon (iOS 16.4+), pa aplikacija to traži odmah nakon registracije.

| Kada | Tko dobiva |
|---|---|
| Tjedan je zakazan | svi u grupi |
| Svaki dan u odabrano vrijeme (zadano 08:00) | svi |
| Večernji podsjetnik u 20:00 | oni koji danas još nisu predali |
| Netko je predao video | ostali u grupi (grupirano unutar 15 min) |
| Tvoj video je konačno ocijenjen | autor |
| Tjedan je završio | svi |
| Novi član u grupi | svi |

## Model podataka

```mermaid
erDiagram
    user ||--o{ group_member : "je član"
    group ||--o{ group_member : "ima"
    group ||--o{ invitation : "šalje"
    user ||--o{ invitation : "poziva"
    group ||--o{ week : "ima"
    user ||--o{ week : "planira"
    week ||--|{ challenge : "7 dana"
    challenge ||--o{ submission : "ima"
    user ||--o{ submission : "predaje"
    submission ||--o{ vote : "dobiva"
    user ||--o{ vote : "glasa"
    user ||--o{ point : "osvaja"
    group ||--o{ point : "u grupi"
    week ||--o{ point : "u tjednu"
    user ||--o{ push_subscription : "uređaji"

    user {
        int id PK
        string email UK
        string nickname
        string password_hash
        bool email_confirmed
        string timezone "IANA, npr. Europe/Zagreb"
        time reminder_time "lokalno vrijeme korisnika"
        datetime created_at
    }
    group {
        int id PK
        string name
        string timezone "IANA"
        int created_by FK
        datetime created_at
    }
    group_member {
        int group_id PK, FK
        int user_id PK, FK
        string role "admin / member"
        datetime joined_at
        datetime left_at
    }
    invitation {
        int id PK
        int group_id FK
        string email
        string token_hash
        int invited_by FK
        datetime expires_at
        datetime accepted_at
    }
    week {
        int id PK
        int group_id FK
        int created_by FK
        date start_date
        string status "draft / scheduled / active / finished"
        datetime finalized_at
    }
    challenge {
        int id PK
        int week_id FK
        int day_index "0-6"
        date date
        string exercise_type
        int target
        string unit "reps / sec"
        string title
    }
    submission {
        int id PK
        int challenge_id FK
        int user_id FK
        guid video_id "ime bloba"
        datetime submitted_at
        int ai_reps
        string ai_verdict
        string ai_details "json"
        string final_verdict
        datetime finalized_at
    }
    vote {
        int submission_id PK, FK
        int voter_id PK, FK
        bool is_pass
        datetime created_at
    }
    point {
        int id PK
        int user_id FK
        int group_id FK
        int week_id FK
        int submission_id FK "null za bonuse"
        datetime earned_at
        int amount
        string reason "Pass / OverTargetBonus / PerfectWeek / Vote"
        datetime created_at
    }
    push_subscription {
        int id PK
        int user_id FK
        string endpoint
        string p256dh
        string auth
        datetime created_at
    }
```

Svi `datetime` stupci su u UTC-u (`datetime2`, vrijednosti s `Kind = Utc`). `group` je rezervirana riječ u SQL-u, pa je EF Core piše u uglatim zagradama. Indeksi potrebni od prvog dana: `point (group_id, earned_at)`, `submission (challenge_id, user_id)` i `invitation (token_hash)`.

## Vrijeme i vremenske zone

- **Sve se sprema u UTC.** Svaki trenutak u bazi (`created_at`, `submitted_at`, `expires_at`, `finalized_at`...) je UTC, a API ih šalje u ISO 8601 formatu sa sufiksom `Z`.
- **Korisnik nigdje ne upisuje datum.** Datumi nastaju na serveru, a početak tjedna autor bira među ponuđenim danima, pa nema ručnog unosa koji bi trebalo pretvarati.
- **Prikaz je u zoni korisnika.** Web pretvara UTC u lokalno vrijeme preglednika, pa „do ponoći još 4 h“ uvijek odgovara satu na mobitelu.
- **IANA zone na korisniku i grupi.** `user.timezone` (npr. `Europe/Zagreb`) se automatski uzima iz preglednika (`Intl.DateTimeFormat().resolvedOptions().timeZone`) i služi za podsjetnike. `group.timezone` određuje kad počinje i završava dan izazova za cijelu grupu, pa svi imaju isti rok.
- **Rokovi se računaju iz zone grupe.** Za dan izazova server uzme `challenge.date` (kalendarski dan u zoni grupe), izračuna ponoć u toj zoni pomoću `TimeZoneInfo.FindSystemTimeZoneById` (IANA id radi na .NET-u na svim platformama) i pretvori je u UTC. Tako ljetno i zimsko računanje vremena rade sami od sebe.
- **Podsjetnici** se također računaju po IANA zoni: Timer funkcija svakih 15 minuta za svakog korisnika pretvori trenutni UTC u njegovo lokalno vrijeme i usporedi s `reminder_time`.

## Pokretanje lokalno

Trebaju ti Docker, .NET 10 SDK i Node.js 22.22.3+ ili 24.15+. Svaki korak ide u svom terminalu.

```bash
# 1. Baza i API (http://localhost:5110, Scalar na /scalar)
cd api
docker compose up -d
cp src/Pumpalica.Api/appsettings.Development.example.json src/Pumpalica.Api/appsettings.Development.json
dotnet run --project src/Pumpalica.Api

# 2. Web (http://localhost:5173)
cd web
npm install
npm start
```

Web dev server prosljeđuje `/api` na API, pa CORS lokalno nije potreban. Mailovi su zasad stub: linkovi za potvrdu e-maila, pozivnicu i novu lozinku ispisuju se u log API-ja, odakle ih otvoriš u pregledniku. Detalji su u [api/README.md](api/README.md) i [web/README.md](web/README.md).

## Struktura repozitorija

Jedan repozitorij s dvije mape; GitHub Actions deploya svaki dio posebno prema putanji promijenjenih datoteka.

```
pumpalica/
├── api/        # .NET 10 backend i Azure Functions  → App Service + Functions
├── web/        # Angular PWA                         → Static Web Apps
└── README.md
```

```mermaid
flowchart LR
    PR["Push na main"] --> CHK{"Što se promijenilo?"}
    CHK -- "api/**" --> BA["Build i deploy API-ja<br/>i Functions"]
    CHK -- "web/**" --> BW["Build i deploy PWA<br/>na Static Web Apps"]
```

## Tehnološki stack

| Područje | Tehnologija |
|---|---|
| Frontend | Angular 22 (standalone komponente, signali, PWA sa service workerom), Tailwind CSS 4, font Plus Jakarta Sans |
| Analiza pokreta | MediaPipe Pose (na uređaju i u Azure Functionu) |
| Backend | .NET 10, ASP.NET Core minimal API, EF Core, FluentValidation, ProblemDetails |
| Autentikacija | JWT (access 1 h, refresh 4 h), vlastiti PBKDF2 hasher (bez ASP.NET Identityja) |
| Baza | Azure SQL Database (besplatna razina) |
| Videi | Azure Blob Storage, SAS URI-ji |
| Pozadinski poslovi | Azure Functions (Blob, Queue i Timer triggeri), Azure Storage Queue |
| Obavijesti | Web Push (VAPID) |
| E-mail | Azure Communication Services Email |
| Hosting | Azure Static Web Apps (web), Azure App Service (API) |
| DNS | Cloudflare |

## Autori

Pumpalicu je osmislio, isplanirao i orkestrirao **[Dorijan Grgić](https://github.com/dorijangrgic)**: on je donio odluke o ideji, arhitekturi i tehnologijama te vodio izradu korak po korak. Kod, dokumentaciju i dijagrame implementirao je **[Claude](https://claude.ai)** (Anthropic) prema tim uputama.

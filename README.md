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

- **Grupe prijatelja.** Svatko može napraviti grupu i pozvati ljude e-mailom (do 20 članova). Admin grupe može promijeniti ime grupe ili je obrisati.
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

Backend je jedan projekt (`Pumpalica.Api`) složen po vertical slice-ovima. Svaki feature (`Auth`, `Users`, `Groups`, `Invitations`, `Weeks`, `Submissions`, `Leaderboards`, `Push`, `Lifecycle`) ima u svojoj mapi sve što mu treba: u korijenu endpointe, servis, repozitorij i greške, a svaka akcija (npr. `Groups/Create`) ima svoju podmapu sa zahtjevom, validatorom i odgovorom, jedan tip po datoteci. Servisi i repozitoriji se registriraju eksplicitno u `FeatureSetup`. Domena (entiteti, enumi, `Result`/`Error`, pravila igre) je u zasebnoj mapi `Domain` i ne ovisi ni o čemu. `Application` drži ono što featurei dijele: sučelja prema vanjskom svijetu (e-mail, storage, push, tokeni) i zajednička pravila, a `Infrastructure` njihove implementacije u mapama istog imena. Web sloj (exception handler, mapiranje `Result` → HTTP, filteri, CORS) je u `Http`. Tok zahtjeva je uvijek isti: endpoint → servis → repozitorij → `DbContext`.

```mermaid
flowchart TB
    subgraph Api["Pumpalica.Api"]
        subgraph F["Features (po slice-u)"]
            EP["Endpointi"]
            VAL["Validatori"]
            SVC["Servis<br/>(vraća Result)"]
            REPO["Repozitorij"]
        end
        subgraph H["Http"]
            EH["Globalni exception handler<br/>→ ProblemDetails"]
            RES["Result → HTTP status"]
        end
        subgraph A["Application"]
            PORT["Sučelja: e-mail, storage,<br/>push, tokeni, ICurrentUser"]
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
    SVC --> PORT
    EXT -. implementira .-> PORT
    REPO --> DB
    SVC --> ENT
    DB --> ENT
```

Servisi vraćaju `Result` (bez bacanja iznimki za očekivane slučajeve), a API ih pretvara u `ProblemDetails`. Repozitoriji samo dohvaćaju i spremaju: vraćaju `null` ili praznu listu, a servis odlučuje je li to greška (npr. 404). Neočekivane iznimke hvata jedan globalni handler. Upiti su po defaultu bez praćenja promjena (`NoTracking`); metode repozitorija bez praćenja završavaju na `ReadOnly`, a ostale vraćaju entitet s `AsTracking()` za izmjenu. Prijavljeni korisnik (id, zona) dolazi iz `ICurrentUser`, a entiteti i odgovori se grade statičkim metodama `Create`/`From`.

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

### Nova grupa i pozivnica u grupu

Grupa se može napraviti s postojećim korisnicima i/ili pozivnicama. Kod izrade (ili kasnije na ekranu grupe) upisuje se korisničko ime ili e-mail: korisničko ime odmah dodaje postojećeg korisnika u grupu (i dobije push „Ana te dodala u grupu“), a e-mail šalje pozivnicu kao u dijagramu ispod.

Admin na ekranu grupe (Postavke grupe) mijenja ime grupe (`PATCH /api/groups/{id}`) ili briše grupu (`DELETE /api/groups/{id}`). Brisanje je trajno: nestaju tjedni, izazovi, predaje, glasovi, bodovi, članstva i pozivnice, a videi se brišu iz Bloba. Ostali članovi dobiju push „Grupa obrisana“.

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

Obavijesti idu preko Web Push protokola s VAPID ključevima, bez Firebasea. Uključuju se na ekranu Profil („Obavijesti → Uključi“), posebno na svakom uređaju. Na iPhoneu rade samo kad je PWA dodana na početni zaslon (iOS 16.4+); u Safariju Profil to objašnjava umjesto gumba.

| Kada | Tko dobiva |
|---|---|
| Tjedan je zakazan | ostali u grupi |
| Prvi dan tjedna, u vrijeme podsjetnika: „Krenulo je!“ | oni koji još nisu predali |
| Svaki sljedeći dan u vrijeme podsjetnika iz profila (zadano 08:00, zona korisnika) | oni koji još nisu predali |
| Večernji podsjetnik u 20:00 (`GameRules:EveningReminderTime`) | oni koji danas još nisu predali |
| Netko je predao video | ostali u grupi |
| Tvoj video je konačno ocijenjen | autor |
| Tjedan je završio (nakon roka za glasanje) | svi |
| Netko te dodao u grupu / novi član u grupi | dodani / ostali |
| Admin je obrisao grupu | ostali članovi |

U Profilu, kad su obavijesti uključene, „Pošalji probnu obavijest“ odmah šalje push na sve tvoje uređaje i ispiše što je push servis (Apple, Google, Mozilla) odgovorio, pa se odmah vidi je li problem u ključevima, pretplati ili uređaju. Tjedan koji krene istog dana kad je objavljen odmah šalje „Krenulo je!“, a jutarnji podsjetnik tog dana preskače. Klik na obavijest otvara pravi ekran (`/danas`, `/ocijeni`, `/poredak`, rezultati tjedna) i prebacuje na grupu iz obavijesti (`?grupa=<id>`). Za sada sve radi u samom API-ju: `WeekLifecycleWorker` (uz tjedne i `DailyReminderService`) i `PushDeliveryWorker`, koji iz reda u memoriji šalje Web Push na sve uređaje korisnika i briše pretplate koje push servis više ne poznaje (404/410). Prijelaz na Azure Functions iz dijagrama ostaje opcija kad zatreba.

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
        string username UK "jedinstveno, bez obzira na velika/mala slova"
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

Svi `datetime` stupci su u UTC-u (`datetime2`); u bazu se nikad ne upisuje lokalno vrijeme jer se sve pretvara na granici API-ja (vidi niže). `group` je rezervirana riječ u SQL-u, pa je EF Core piše u uglatim zagradama. Indeksi potrebni od prvog dana: `point (group_id, earned_at)`, `submission (challenge_id, user_id)` i `invitation (token_hash)`.

## Vrijeme i vremenske zone

- **Sve se sprema u UTC.** Svaki trenutak u bazi (`created_at`, `submitted_at`, `expires_at`, `finalized_at`...) je UTC. Pretvorba se radi samo na granici API-ja, u JSON sloju: ulazno vrijeme s offsetom pretvara se u UTC, ono bez offseta tumači se u zoni korisnika (claim `tz` iz tokena) pa pretvara u UTC, a u odgovoru se svako vrijeme ispisuje u zoni korisnika s offsetom (npr. `2026-12-18T00:00:00+01:00`). EF Core zato nema poseban converter za datume.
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

Web dev server prosljeđuje `/api` na API, pa CORS lokalno nije potreban. Dok je `Email:ConnectionString` prazan, mailovi se ne šalju nego se ispisuju u log API-ja (s linkovima za potvrdu e-maila, pozivnicu i novu lozinku), odakle ih otvoriš u pregledniku. Za pravo slanje s lokalnog računala upiši `Email:ConnectionString` i `Email:SenderAddress` u `appsettings.Development.json`. Detalji su u [api/README.md](api/README.md) i [web/README.md](web/README.md).

## Struktura repozitorija

Jedan repozitorij s dvije mape; GitHub Actions deploya svaki dio posebno prema putanji promijenjenih datoteka.

```
pumpalica/
├── .github/    # deploy workflow
├── api/        # .NET 10 backend i Azure Functions  → App Service + Functions
├── web/        # Angular PWA                         → Static Web Apps
├── DEVELOPMENT_GUIDELINES.md  # pravila razvoja (kod, struktura, PR-ovi)
└── README.md
```

```mermaid
flowchart LR
    PR["Push na main"] --> CHK{"Što se promijenilo?"}
    CHK -- "api/**" --> BA["Build API-ja, postavke iz secretsa,<br/>deploy na App Service<br/>(API sam primijeni migracije)"]
    CHK -- "web/**" --> BW["environment.ts iz secretsa,<br/>build PWA, deploy na Static Web Apps"]
```

## Deploy na Azure

Workflow [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml) se pokreće na svaki push na `main` koji dira `api/` ili `web/`, a ručno iz Actions taba (Run workflow) uz izbor `sve`, `api` ili `web`. Oba joba rade u GitHub okruženju `production`.

**API job:** `dotnet publish` → prijava u Azure preko OIDC-a (bez lozinke) → connection string i app settings Web Appa postave se iz secretsa → deploy paketa → provjera `GET /health`. Migracije se ne vrte u workflowu: API ih kod svakog pokretanja sam primijeni (`Database.MigrateAsync()`, u svim okruženjima), pa GitHub runneru ne treba pristup bazi ni firewall pravilo.

**Web job:** `npm ci` → `src/environments/environment.ts` generira se iz secretsa (`apiBaseUrl`, `vapidPublicKey`) → `npm run build` → upload `dist/web/browser` na Static Web App. SPA rute i cache service workera namješta [`web/public/staticwebapp.config.json`](web/public/staticwebapp.config.json).

Tajne se ne spremaju u repozitorij ni u build paket API-ja: API ih dobiva kao App Service postavke (`Jwt__SigningKey`, `ConnectionStrings:Database` …), a web samo javne adrese.

### GitHub secrets

Postavljaju se u *Settings → Secrets and variables → Actions* (repository secrets) ili iz terminala s `gh secret set IME`.

| Secret | Što je | Primjer |
|---|---|---|
| `AZURE_CLIENT_ID` | Client ID app registracije za GitHub (OIDC) | `00000000-…` |
| `AZURE_TENANT_ID` | Tenant ID | `00000000-…` |
| `AZURE_SUBSCRIPTION_ID` | ID pretplate | `00000000-…` |
| `AZURE_RESOURCE_GROUP` | Resource group s Web Appom i SQL serverom | `rg-pumpalica` |
| `AZURE_WEBAPP_NAME` | Ime App Service Web Appa za API | `pumpalica-api` |
| `API_BASE_URL` | Javna adresa API-ja, bez `/` na kraju | `https://pumpalica-api.azurewebsites.net` |
| `WEB_BASE_URL` | Javna adresa weba (linkovi u mailovima i CORS) | `https://pumpalica.tvojadomena.hr` |
| `SQL_CONNECTION_STRING` | ADO.NET connection string Azure SQL baze | `Server=tcp:….database.windows.net,1433;Database=pumpalica;User ID=…;Password=…;Encrypt=True;` |
| `JWT_SIGNING_KEY` | Tajni ključ za JWT, barem 32 znaka | `openssl rand -base64 48` |
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | Deployment token Static Web Appa | iz portala: *Manage deployment token* |
| `STORAGE_CONNECTION_STRING` | Connection string Storage accounta za videe | iz portala: *Access keys* |
| `STORAGE_VIDEO_CONTAINER` | Ime Blob containera (prazno = `videos`) | `videos` |
| `EMAIL_CONNECTION_STRING` | Connection string Azure Communication Servicesa | iz portala: *Keys* |
| `EMAIL_SENDER_ADDRESS` | Adresa pošiljatelja | `DoNotReply@tvojadomena.hr` |
| `VAPID_PUBLIC_KEY` | Javni VAPID ključ za Web Push (ide i u web i u API) | `npx web-push generate-vapid-keys` |
| `VAPID_PRIVATE_KEY` | Privatni VAPID ključ, tajna | iz iste naredbe |
| `VAPID_SUBJECT` | Kontakt za push servise (prazno = adresa weba) | `mailto:tvoj@mail.hr` |

Ako su VAPID tajne prazne, API obavijesti samo zapisuje u log, a Profil kaže da preglednik ne podržava obavijesti. Par ključeva se ne mijenja: novi par poništava sve postojeće pretplate, pa bi ih svi morali ponovno uključiti. Ako je `STORAGE_CONNECTION_STRING` prazan, API daje lažne upload linkove i svaki video smatra uploadanim. E-mail radi: ako su `EMAIL_*` tajne prazne, API ne šalje mailove nego ih samo zapisuje u log.

### Jednokratno postavljanje u Azureu

1. **Web App za API:** Linux, runtime .NET 10. Za `WeekLifecycleWorker` treba *Always On* (plan B1 ili jači); na besplatnom F1 aplikacija zaspi kad nema prometa pa pozadinski posao stoji.
2. **Azure SQL:** u *Networking* uključi *Allow Azure services and resources to access this server* (da Web App dođe do baze).
3. **Static Web App:** kod stvaranja za *Deployment source* odaberi *Other* (da Azure ne doda svoj workflow), pa kopiraj deployment token. Vlastitu domenu dodaš u *Custom domains* i CNAME zapisom u Cloudflareu (proxy isključen, sivi oblak).
4. **Storage account** (StorageV2). Connection string s ključem (*Access keys*) ide u `STORAGE_CONNECTION_STRING`; trebaju SAS linkovi, pa *Allow storage account key access* mora ostati uključen. Container i CORS ne treba ručno postavljati: deploy (korak „Blob container i CORS”) stvori privatni container i postavi Blob CORS za `WEB_BASE_URL` (GET, HEAD, PUT, OPTIONS, sva zaglavlja; ručno dodana Blob CORS pravila se brišu), a API to kod pokretanja ponovo provjeri.
5. **E-mail:** Communication Services s verificiranom domenom, vidi [Slanje e-maila](#slanje-e-maila-azure-communication-services).
6. **Prijava GitHuba u Azure (OIDC):**

```bash
RG=rg-pumpalica
SUB=$(az account show --query id -o tsv)
APP_ID=$(az ad app create --display-name pumpalica-github --query appId -o tsv)
az ad sp create --id "$APP_ID"
az role assignment create --assignee "$APP_ID" --role Contributor \
  --scope "/subscriptions/$SUB/resourceGroups/$RG"
az ad app federated-credential create --id "$APP_ID" --parameters '{
  "name": "github-production",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:dorijangrgic@54807507/pumpalica@1500032154:environment:production",
  "audiences": ["api://AzureADTokenExchange"]
}'
echo "AZURE_CLIENT_ID=$APP_ID"
echo "AZURE_TENANT_ID=$(az account show --query tenantId -o tsv)"
echo "AZURE_SUBSCRIPTION_ID=$SUB"
```

GitHub za ovaj repozitorij u OIDC tokenu šalje subject s nepromjenjivim ID-jevima (`vlasnik@id/repo@id`), pa federated credential mora imati točno taj subject. Ako se ne poklapa, Azure javlja `AADSTS700213` i u poruci ispiše subject koji očekuje.

Uloga *Contributor* na resource groupi dovoljna je za postavke Web Appa, deploy i privremeno firewall pravilo na SQL serveru (SQL server mora biti u istoj resource groupi).

### Slanje e-maila (Azure Communication Services)

API šalje mailove (potvrda e-maila, nova lozinka, pozivnica u grupu) preko Azure Communication Services Email, s vlastite domene. Preporuka je poddomena `mail.tvojadomena.hr`: tako SPF zapis ne smeta mailu koji već koristiš na glavnoj domeni.

**Brzi početak bez vlastite domene:** u *Email Communication Services* → *Provision domains* → *Add domain* odaberi *Azure managed domain*. Dobiješ adresu oblika `DoNotReply@xxxx.azurecomm.net`, bez DNS zapisa. Ograničenja su mala (nekoliko mailova u minuti i nekoliko desetaka na sat) i mail češće završi u spamu, ali za testiranje i malu grupu je dovoljno. Kasnije dodaš svoju domenu po koracima ispod, spojiš je na Communication Services i samo promijeniš `EMAIL_SENDER_ADDRESS`; connection string ostaje isti.

1. **Email Communication Services:** u resource groupi napravi resurs *Email Communication Services* (npr. `pumpalica-email`, *Data location* Europe).
2. **Domena:** u njemu *Provision domains* → *Add domain* → *Custom domain*, upiši `mail.tvojadomena.hr`. Portal pokaže TXT zapis za verifikaciju.
3. **Cloudflare DNS** (*DNS* → *Records* → *Add record*; u polje *Name* ide samo dio ispred glavne domene, Cloudflare doda ostatak):

| Tip | Name | Sadržaj | Napomena |
|---|---|---|---|
| TXT | `mail` | `ms-domain-verification=…` (iz portala) | verifikacija domene |
| TXT | `mail` | `v=spf1 include:spf.protection.outlook.com -all` | SPF |
| CNAME | `selector1-azurecomm-prod-net._domainkey.mail` | vrijednost iz portala | DKIM, *Proxy status: DNS only* |
| CNAME | `selector2-azurecomm-prod-net._domainkey.mail` | vrijednost iz portala | DKIM2, *Proxy status: DNS only* |
| TXT | `_dmarc.mail` | `v=DMARC1; p=none;` | DMARC, nije obavezan ali pomaže da mail ne završi u spamu |

   Nakon svakog zapisa u portalu klikni *Verify* (TXT prvi, onda SPF, DKIM i DKIM2). Propagacija obično traje par minuta.
4. **Pošiljatelj:** domena odmah ima adresu `DoNotReply@mail.tvojadomena.hr`. U *MailFrom addresses* joj promijeni *Display name* u `Pumpalica`.
5. **Communication Services:** napravi resurs *Communication Services* (npr. `pumpalica-acs`, isti *Data location*), pa u njemu *Email* → *Domains* → *Connect domain* i odaberi gornju domenu.
6. **Tajne u GitHubu:** `EMAIL_CONNECTION_STRING` = *Communication Services* → *Keys* → *Primary connection string*; `EMAIL_SENDER_ADDRESS` = `DoNotReply@mail.tvojadomena.hr`. Zatim ponovno pokreni deploy API-ja.

Mail se šalje tako da ga ACS samo preuzme u red (`WaitUntil.Started`), pa zahtjev ne čeka isporuku. Ako slanje ne uspije, greška ide u log, a zahtjev svejedno prolazi: svaki mail se može ponovno zatražiti (ponovno slanje potvrde, zaboravljena lozinka, nova pozivnica). Cijena je oko 0,00025 USD po mailu, pa je za grupu prijatelja praktički besplatno.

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

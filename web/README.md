# web

Frontend Pumpalice: Angular 22 PWA (standalone komponente, signali, zoneless), Tailwind CSS 4 i font Plus Jakarta Sans. Sučelje je na hrvatskom i prati [mockup](https://claude.ai/artifact/VKfcC5tMEQ6R6uizjkkRM4).

## Pokretanje lokalno

Treba ti Node.js 22.22.3+ ili 24.15+ i pokrenut API (vidi [api/README.md](../api/README.md)).

```bash
cd web
npm install
npm start          # http://localhost:5173
```

Dev server sluša na portu 5173 (isti port koji API koristi za linkove u mailovima) i prosljeđuje `/api` na `http://localhost:5110` (`proxy.conf.json`), pa za lokalni rad ne treba CORS.

Kako isprobati cijeli tok:

1. Registriraj se i napravi grupu.
2. Dodaj ekipu: korisničko ime postojećeg korisnika odmah ga dodaje u grupu, a e-mail šalje pozivnicu. Bez `Email:ConnectionString` mail se samo ispisuje u log, pa link `/pozivnica/...` nađeš u logu API-ja i otvoriš ga u drugom pregledniku (ili privatnom prozoru).
3. Isplaniraj tjedan. Za početak odaberi „Danas”: tjedan koji počinje danas krene čim ga objaviš, pa je današnji izazov odmah aktivan. Kasniji tjedan pokrene `WeekLifecycleWorker` kad dođe dan.
4. Na ekranu Danas klikni Snimi se, odaberi bilo koji video i pošalji. Lokalno (bez `Storage:ConnectionString`) upload ide na lažni storage, pa se video kod ocjenjivanja neće prikazati, ali glasanje radi. Na produkciji video ide na Azure Blob.
5. Potvrdi e-mail (link je u logu API-ja): bez potvrde se ne može slati video. Prihvaćanje pozivnice e-mail potvrđuje samo.

`npm run build` radi produkcijski build u `dist/web/browser` sa service workerom (offline i obavijest o novoj verziji).

## Struktura

```
web/src/app/
├── core/
│   ├── api/       # tipovi ugovora s API-jem, ApiService, poruke grešaka iz ProblemDetails
│   ├── auth/      # JWT access/refresh (rotacija, jedan refresh za više zahtjeva), interceptor, guardovi
│   ├── group/     # odabrana grupa i broj videa za ocjenu
│   ├── video/     # upload na Blob preko SAS linka, AI analiza (stub)
│   ├── push/      # Web Push: uključivanje, iOS upute, veza pretplate s prijavljenim korisnikom
│   └── format.ts  # datumi u zoni korisnika/grupe, hrvatska množina, boje avatara
├── features/      # ekran = stranica + podmape s komponentama akcija (npr. group/add-member-form)
└── shared/
    ├── layout/    # ljuska s donjom navigacijom, zaglavlje s izborom grupe, banner za novu verziju
    └── ui/        # male konfigurabilne komponente: alert, form-field, submit-button, page-header,
                   #   stepper, segmented-control, status-badge, avatar, icon, spinner...
```

Svaka komponenta ima `.ts` + `.html` (`templateUrl`), `OnPush`, a `.scss` samo ako treba stil koji Tailwind ne pokriva. Importi koriste aliase `@core`, `@shared`, `@features`, `@env`. Pravila su u [`DEVELOPMENT_GUIDELINES.md`](../DEVELOPMENT_GUIDELINES.md).

Rute su na hrvatskom jer se pojavljuju u linkovima iz mailova: `/prijava`, `/registracija`, `/pozivnica/:token`, `/potvrda-emaila`, `/nova-lozinka`, `/danas`, `/ocijeni`, `/poredak`, `/grupa`, `/plan`, `/snimanje/:id`, `/tjedan/:id/rezultati`, `/profil`.

## Push obavijesti

`PushService` (Angular `SwPush`) pretplaćuje preglednik s javnim VAPID ključem iz `environment.ts` i šalje pretplatu API-ju. Kod prijave se postojeća pretplata uređaja veže uz novog korisnika, a kod odjave se odveže, pa drugi račun na istom uređaju ne dobiva tuđe obavijesti. Profil pokazuje stanje (uključeno, isključeno, blokirano, „prvo dodaj na početni zaslon“ na iPhoneu u Safariju). Obavijesti otvara Angular service worker (`navigateLastFocusedOrOpen`), a `groupGuard` čita `?grupa=<id>` iz linka i prebacuje na tu grupu.

## Vrijeme

API sva vremena šalje s offsetom korisnikove zone. Web ih za prikaz formatira u zoni korisnika, a dane u tjednu u zoni grupe. Korisnik nigdje ne upisuje datum: zona se kod registracije i stvaranja grupe uzima iz preglednika, a početak tjedna bira se s popisa sljedećih dana.

## Što je zasad stub

- **AI brojanje (MediaPipe)**: `VideoAnalysisService` vraća `null`, pa ekran snimanja traži da korisnik sam upiše rezultat. Kad stigne MediaPipe, servis vraća broj ponavljanja i taj korak nestaje.
- **Upload videa**: `VideoUploadService` šalje video PUT-om na SAS link (`x-ms-blob-type: BlockBlob`). Na produkciji linkovi vode na Azure Blob; lokalno, dok API vraća lažne linkove (`fake-storage.local`), upload se preskače.
- **Adresa API-ja u produkciji**: deploy pipeline generira `environment.ts` iz GitHub secretsa `API_BASE_URL` i `VAPID_PUBLIC_KEY` (vidi odjeljak Deploy na Azure u glavnom README-u).

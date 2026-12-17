# web

Frontend Pumpalice: Angular PWA (Tailwind, font Plus Jakarta Sans), hostan na Azure Static Web Apps.

Planirana struktura:

```
web/
├── src/
│   ├── app/
│   │   ├── core/        # auth (JWT + refresh), HTTP interceptori, push servis
│   │   ├── features/    # danas, snimanje, ocijeni, poredak, grupa, planiranje, auth
│   │   └── shared/      # UI komponente (kartice, krugovi dana, avatari)
│   ├── assets/          # MediaPipe modeli, ikone
│   └── manifest.webmanifest
└── ngsw-config.json     # service worker (offline + Web Push)
```

Detalji arhitekture su u [glavnom README-u](../README.md#arhitektura).

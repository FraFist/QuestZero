# QuestZero

Piattaforma di formazione sulla sicurezza sul lavoro con realtà virtuale e gamification. Il primo ambiente è un magazzino
logistico con cinque emergenze incendio. Il formatore crea la sessione dal sito, lo studente la gioca in Unity con un
codice di 6 cifre e i risultati arrivano al formatore in tempo reale.

Progetto del corso di Ingegneria del Software. Gruppo: Francesco Fistetto, Paola Pellegrini, Onofrio Prattichizzo.

- Sito: https://dashboard.questzero.it
- Gioco per Windows: https://github.com/FraFist/QuestZero/releases/tag/v1.0

## Struttura

| Cartella | Contenuto |
|---|---|
| `unity/` | Simulazione in Unity 6000.3.31f1 (OpenXR). Istruzioni in `unity/README.md`, crediti in `unity/CREDITI.txt` |
| `backend/` | Supabase: database, accessi e ruoli, funzioni, invio xAPI |
| `dashboard/` | Sito in React, Vite e TypeScript per formatori, studenti e amministratori |
| `brand/` | Logo e guida d'uso |

Le sigle RF e RNF nei commenti e nei test sono i requisiti funzionali e non funzionali descritti nella relazione.

## Avviare il backend in locale

Servono Node.js e Docker Desktop acceso. Dalla cartella `backend/`:

- `npm install`, poi `npm start`: avvia Supabase in locale. `npm run status` mostra indirizzo e chiavi, `npm run stop` lo ferma.
- `npx supabase db reset`: ricrea il database con tutte le migrazioni.
- `npm run demo:utenti`: crea formatori e amministratore di prova, solo in locale. Va rilanciato dopo ogni `db reset`.
- `npm run visore:finto -- <codice>`: gioca una sessione senza Unity, per provare la vista dal vivo.
- `npm test`: test del database. `npm run test:unit`: test delle funzioni. `npm run check`: controllo dei tipi.
- `npm run test:functions`: test completo, con Supabase locale acceso.
- `npm run scenario:sql`: genera l'SQL che pubblica una nuova versione dello scenario, dai file in `scripts/scenario/`.

Dopo una nuova migrazione si rigenerano i tipi del sito:
`npx supabase gen types typescript --local --schema public > ../dashboard/src/lib/database.types.ts`

## Avviare il sito in locale

Dalla cartella `dashboard/`, con il backend acceso: `npm install`, copiare `.env.example` in `.env.local` con indirizzo e
chiave pubblica dati da `npm run status`, poi `npm run dev` (http://127.0.0.1:3000).

- `npm test`: test unitari. `npm run build`: controllo dei tipi e versione finale. `npm run lint`: controllo dello stile.

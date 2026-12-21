# QuestZero

Piattaforma di formazione sulla sicurezza sul lavoro con VR e gamification.
Progetto universitario (Ingegneria del Software), team di 3, consegna MVP entro fine dicembre 2026.

## Perimetro MVP
- Un solo scenario: emergenza incendio in un magazzino logistico.
- Dashboard del formatore in tempo reale.
- Tracciamento sessione ed esito (indicatori calcolati nel client VR).
- Invio dei risultati in formato xAPI a un LRS di prova.
- Account del partecipante per consultare i propri risultati (RF-20, RF-21).
- Area di studio del partecipante (formazione ibrida): lezioni e domande dello scenario prima e dopo il visore, ripasso degli errori (RF-24–RF-26). È un supporto allo studio, non un corso e-learning certificato.
- Debriefing con linea del tempo, export CSV e riepilogo PDF per l'azienda (RF-27, RF-29, RF-30). La vista per l'aula (RF-28) è stata eliminata il 21/12/2026: si proietta il visore (RF-9). xAPI è uno dei formati di uscita.
- Classi del formatore, ognuna con uno scenario; uno studente può stare in più classi (RF-31).
- Corsi antincendio livello 1, 2 e 3 come dati (lezioni prima/dopo, quiz d'ingresso, moduli VR); la classe sceglie il corso e ha incontri con data e luogo; percorso a tappe dello studente (RF-32–RF-34).
- L'amministratore crea gli account (RF-35) e gestisce gli enti clienti: ogni ente sceglie i corsi offerti, i formatori appartengono a un ente, studenti e classi seguono il formatore (RF-36).
- FUORI dall'MVP: certificati, presenze e ore di frequenza, modifica dei corsi dalla dashboard, esito della prova pratica reale, ripassi programmati, SCORM/cmi5, gioco web, avvio da LMS, più visori insieme, interruzione dalla dashboard. Non implementarli. L'elenco completo è in `docs/requisiti.md`.
- Gli scenari devono essere aggiungibili in seguito senza toccare backend e dashboard.

## Struttura del repository
- `unity/` — simulazione VR (Unity/OpenXR). Logica scenario, ambiente 3D, indicatori.
- `backend/` — Supabase (database Postgres, Auth, Realtime, Edge Functions in TypeScript). Database, auth e ruoli, API eventi, integrazione xAPI.
- `dashboard/` — React + Vite + TypeScript. Dashboard web del formatore.
- `docs/` — specifiche. Leggile solo quando servono al task:
  - `docs/requisiti.md` — requisiti utente, funzionali, non funzionali e prove di verifica (ID tipo RF-01, RNF-01).
  - `docs/eventi-xapi.md` — contratto degli eventi VR → backend e mappatura in statement xAPI.

## Regole
- IMPORTANT: il contratto eventi in `docs/eventi-xapi.md` è la fonte di verità tra Unity e backend. Se una modifica lo cambia, aggiorna prima il documento e segnalalo.
- Quando implementi un requisito, cita il suo ID nel commit e nei test.
- Niente segreti nel codice: chiavi e URL in `.env` (mai committato).

## Comandi
Backend (dalla cartella `backend/`, serve Docker Desktop acceso; la CLI Supabase è una dipendenza del progetto, si lancia con `npx supabase ...`):
- `npm install` — prima volta, installa la CLI Supabase
- `npm start` — avvia Supabase in locale (`npm run stop` per fermarlo, `npm run status` per URL e chiavi locali)
- `npm test` — test del database (pgTAP, file in `supabase/tests/database/`)
- `npm run test:unit` — test unitari delle Edge Functions (Deno, `supabase/tests/functions/unit/`)
- `npm run test:functions` — test completo contro Supabase locale acceso (`supabase/tests/functions/integration/`)
- `npm run check` — controllo dei tipi TypeScript delle Edge Functions
- Deno è una dipendenza npm del progetto: niente installazioni a parte. `deno task` va in crash su Windows: usare gli script npm.
- Dopo aver cambiato `config.toml` (es. `[functions.*]`) serve `npx supabase stop` e `npm start`.
- LRS di prova locale (SQL LRS in Docker, porta 44380): `npm run lrs:start` / `npm run lrs:stop`. Va avviato DOPO `npm start` (usa la rete `supabase_network_questzero`). Serve `supabase/functions/.env` copiato da `.env.example`.
- Invio automatico xAPI (pg_cron ogni minuto) in locale: dopo ogni `db reset` il Vault si svuota e vanno ricreati i segreti `project_url` (`http://supabase_kong_questzero:8000`) e `xapi_sender_key` (SERVICE_ROLE_KEY locale). I test non ne hanno bisogno: chiamano `xapi-sender` direttamente.
- Porte locali spostate su 4432x (API 44321, DB 44322, Studio http://127.0.0.1:44323, Mailpit 44324) perché Windows riserva il blocco 54282–54381 usato di default da Supabase.
- `analytics` è spento in `config.toml`: su Windows bloccava `db reset`. La pagina Logs di Studio locale quindi non funziona.
- `npx supabase db reset` ricrea il DB locale applicando tutte le migrazioni (circa 75 s); lanciarlo prima di `npm test` dopo aver cambiato una migrazione.
- `npm run demo:utenti` — crea nel Supabase locale i formatori e l'amministratore di prova (credenziali in `backend/scripts/utenti-demo.mjs`); da rilanciare dopo ogni `db reset`.
- `npm run visore:finto -- <codice>` — visore finto: si abbina con il codice di 6 cifre e invia un tentativo completo (opzioni `--non-superato`, `--interrompi`, `--pausa <s>`, `--url <progetto>`). Serve per provare la vista dal vivo senza Unity.

Dashboard (dalla cartella `dashboard/`, con il backend locale acceso):
- Prima volta: `npm install` e copia `.env.example` in `.env.local` con URL e Publishable key da `npm run status` in `backend/`.
- `npm run dev` — dashboard su http://127.0.0.1:3000 (porta fissa: è il `site_url` di Supabase).
- `npm test` — test unitari (Vitest, file `src/**/*.test.ts`); `npm run build` — controllo dei tipi e build; `npm run lint`.
- Dopo una nuova migrazione rigenera i tipi: da `backend/`, `npx supabase gen types typescript --local --schema public > ../dashboard/src/lib/database.types.ts`.

## Workflow
- Francesco è alle prime armi con backend e web: spiega ogni scelta tecnica in parole semplici prima di applicarla, e dimmi cosa devo fare io a mano (account, chiavi, comandi).
- Per modifiche su più file: prima piano, poi codice.
- Dopo ogni modifica esegui i test pertinenti e mostra l'output.
- Commit piccoli, messaggi in italiano, formato: `tipo(area): descrizione` (es. `feat(backend): endpoint eventi sessione`).

## Ramo, anteprima e commit
- Lavora SOLO sul ramo `claude/project-thread-zlja8g` (è la PR 2). Prima di iniziare: `git fetch` e `git pull`. Non toccare `main`.
- Ogni push di quel ramo aggiorna da sola l'anteprima Vercel: https://questzero-git-claude-project-thread-zlja8g-quest-zero.vercel.app
- Dopo ogni modifica da far vedere a Francesco: `npm test` in `dashboard/`, commit, push; poi digli che l'anteprima si sta aggiornando.
- Commit a nome di Francesco, SENZA righe Co-Authored-By né altri riferimenti a Claude.
- Accessi di prova dell'anteprima: `formatore@questzero.test`, `studente@questzero.test`, `admin@questzero.test`. Le password le dà Francesco: non vanno scritte nel repository.

## Grafica della dashboard (con Impeccable, vedi `DESIGN.md`)
- Il meno "AI slop" possibile: niente pastelli, niente ombre pesanti, angoli poco tondi.
- Testi neutri rispetto allo scenario: in futuro ci saranno anche corsi diversi dall'antincendio.
- Le pagine devono reggere tante classi e tanti studenti.
- Nell'interfaccia si dice "Scenario", non "situazione".
- Nuova sessione VR: la struttura NON si cambia (filtri Classe e Cerca, tabella studenti, link "Oppure avvia come ospite", carte scenario in riga, barra in basso con "Genera il codice"). Si può cambiare solo l'aspetto.
- Nel lavoro sulla grafica non toccare backend, migrazioni, contratto xAPI né `unity/`.

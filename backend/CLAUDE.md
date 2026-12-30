# Backend

Comandi dalla cartella `backend/`; serve Docker Desktop acceso. La CLI Supabase e Deno sono dipendenze npm del progetto (`npm install`, poi `npx supabase ...`). `deno task` va in crash su Windows: usa gli script npm.

- `npm start` / `npm run stop` / `npm run status` — Supabase in locale; `status` dà URL e chiavi.
- `npm test` — test del database (pgTAP, `supabase/tests/database/`). Vogliono un database pulito.
- `npm run test:unit` — test unitari delle Edge Functions. `npm run check` — controllo dei tipi.
- `npm run test:functions` — test completo, con Supabase locale acceso.
- `npx supabase db reset` — ricrea il DB locale con tutte le migrazioni (circa 75 s). Lancialo prima di `npm test` se è cambiata una migrazione.
- `npm run demo:utenti` — crea formatori e amministratore di prova (credenziali in `scripts/utenti-demo.mjs`). Da rilanciare dopo ogni `db reset`.
- `npm run visore:finto -- <codice>` — si abbina con il codice di 6 cifre e invia un tentativo completo, per provare la vista dal vivo senza Unity. Gioca l'incendio della sessione. Opzioni: `--errori <codici>`, `--non-superato` (un errore critico), `--interrompi`, `--guida` / `--da-solo` (altrimenti come ha scelto il formatore), `--variante <id>`, `--pausa <s>`, `--url <progetto>`.
- `node scripts/codice.mjs --studente MR-001 [--guida]` — entra come formatore e crea sessione e codice come fa il sito, per le prove dal vivo; `--stato <id>` dice come va. Email, password e chiave pubblica si passano dall'ambiente (`QZ_EMAIL`, `QZ_PASSWORD`, `QZ_CHIAVE`), con `--url` per il progetto online.
- `npm run scenario:sql` — dai file in `scripts/scenario/` (copie di quelli del visore) genera `supabase/seed-scenario-<versione>.sql`: nuova versione del catalogo e, se indicati in `collegamenti.json`, di lezioni e corsi. Da rilanciare se cambiano; lo stesso SQL vale online.
- `npm run lrs:start` / `npm run lrs:stop` — LRS di prova (porta 44380). Va avviato DOPO `npm start`, perché usa la sua rete Docker, e vuole `supabase/functions/.env` copiato da `.env.example`.

Dopo una nuova migrazione rigenera i tipi della dashboard:
`npx supabase gen types typescript --local --schema public > ../dashboard/src/lib/database.types.ts`

## Problemi noti
- Porte locali spostate su 4432x (API 44321, DB 44322, Studio http://127.0.0.1:44323, Mailpit 44324): Windows riserva il blocco 54282–54381 usato di default da Supabase.
- `analytics` è spento in `config.toml` perché su Windows bloccava `db reset`: la pagina Logs di Studio locale non funziona.
- Dopo aver cambiato `config.toml` (es. `[functions.*]`) servono `npx supabase stop` e `npm start`.
- Invio automatico xAPI (pg_cron ogni minuto) in locale: `db reset` svuota il Vault e vanno ricreati i segreti `project_url` (`http://supabase_kong_questzero:8000`) e `xapi_sender_key` (SERVICE_ROLE_KEY locale). I test non ne hanno bisogno: chiamano `xapi-sender` direttamente.

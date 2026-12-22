# Dashboard

Comandi dalla cartella `dashboard/`, con il backend locale acceso. La prima volta: `npm install` e copia `.env.example` in `.env.local` con URL e Publishable key da `npm run status` in `backend/`.

- `npm run dev` — http://127.0.0.1:3000 (porta fissa: è il `site_url` di Supabase).
- `npm test` — test unitari (Vitest, `src/**/*.test.ts`). `npm run build` — controllo dei tipi e build. `npm run lint`.
- `src/lib/database.types.ts` è generato dalle migrazioni: il comando è in `backend/CLAUDE.md`.

## Grafica
Lo stile approvato è in `DESIGN.md`, le parole dell'interfaccia in `PRODUCT.md`. Si lavora con Impeccable. In più:
- Il meno "AI slop" possibile: niente pastelli, niente ombre pesanti, angoli poco tondi.
- Testi neutri rispetto allo scenario: in futuro ci saranno anche corsi diversi dall'antincendio. Nell'interfaccia si dice "Scenario", non "situazione".
- Le pagine devono reggere tante classi e tanti studenti.
- Nuova sessione VR: la struttura NON si cambia (filtri Classe e Cerca, tabella studenti, link "Oppure avvia come ospite", carte scenario in riga, barra in basso con "Genera il codice"). Si può cambiare solo l'aspetto.
- Se una pagina lo richiede, backend e migrazioni si possono modificare in locale; online solo con l'ok di Francesco. Contratto xAPI (`docs/eventi-xapi.md`) e `unity/` non si toccano.

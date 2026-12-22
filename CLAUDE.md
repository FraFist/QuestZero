# QuestZero

Piattaforma di formazione sulla sicurezza sul lavoro con VR e gamification.
Progetto universitario (Ingegneria del Software), team di 3, consegna MVP entro fine dicembre 2026.

## Struttura
- `unity/` — simulazione VR (Unity/OpenXR). La sviluppa una collega; per ora la sostituisce il visore finto (`backend/scripts/visore-finto.mjs`).
- `backend/` — Supabase: database, accessi e ruoli, Realtime, Edge Functions, invio xAPI. Comandi e problemi noti in `backend/CLAUDE.md`.
- `dashboard/` — React + Vite + TypeScript, per formatore, studente e amministratore. Comandi e regole di grafica in `dashboard/CLAUDE.md`.
- `docs/requisiti.md` — requisiti e prove di verifica (ID tipo RF-01, RNF-01). È il riferimento per cosa fa l'MVP.
- `docs/eventi-xapi.md` — contratto degli eventi VR → backend e traduzione in xAPI.
- `PRODUCT.md` — utenti, parole dell'interfaccia, principi. `DESIGN.md` — stile grafico.

## Perimetro MVP
- Un solo ambiente: il magazzino logistico con un'emergenza incendio. Gli altri si devono poter aggiungere senza toccare backend e dashboard: etichette, lezioni e corsi arrivano dai dati (RNF-14).
- Esito e indicatori li calcola il visore; la dashboard li mostra senza ricalcolarli.
- L'area di studio è un supporto alla prova pratica, non un corso e-learning certificato.
- Allenamento da casa nel browser: nell'MVP dal 21/12/2026, ancora da fare (`docs/da-fare.md`, punto 21; il file per ora è solo sul PC di Francesco).
- FUORI, da non implementare: certificati, presenze e ore di frequenza, modifica dei corsi dalla dashboard, esito della prova pratica reale, ripassi programmati, SCORM/cmi5, avvio da LMS, più visori insieme, interruzione dalla dashboard, vista per l'aula (si proietta il visore, RF-9). L'elenco completo è in `docs/requisiti.md`.

## Regole
- `docs/eventi-xapi.md` è la fonte di verità tra Unity e backend. Se una modifica lo cambia, aggiorna prima il documento e segnalalo a Francesco: la collega di Unity ci lavora sopra. Vale anche per `docs/guida-unity.md`.
- Il progetto Supabase online (migrazioni, funzioni, dati) si modifica solo dopo l'ok esplicito di Francesco per quella modifica.
- Quando implementi un requisito, cita il suo ID nel commit e nei test.
- Niente segreti nel codice: chiavi e URL in `.env` (mai committato). Le password degli accessi di prova le dà Francesco e non vanno scritte nel repository.

## Lavorare con Francesco
- È alle prime armi con backend e web: spiega ogni scelta tecnica in parole semplici prima di applicarla, e digli cosa deve fare a mano (account, chiavi, comandi).
- Per modifiche su più file: prima piano, poi codice.
- Dopo ogni modifica esegui i test pertinenti e mostra l'output.

## Ramo, anteprima e commit
- Lavora SOLO sul ramo `claude/project-thread-zlja8g` (è la PR 2). Prima di iniziare: `git fetch` e `git pull`. Non toccare `main`.
- Ogni push di quel ramo aggiorna da sola l'anteprima Vercel: https://questzero-git-claude-project-thread-zlja8g-quest-zero.vercel.app
- Dopo ogni modifica da far vedere a Francesco: `npm test` in `dashboard/`, commit, push; poi digli che l'anteprima si sta aggiornando.
- Accessi di prova dell'anteprima: `formatore@questzero.test`, `studente@questzero.test`, `admin@questzero.test`.
- Commit piccoli, in italiano, formato `tipo(area): descrizione` (es. `feat(backend): endpoint eventi sessione`), a nome di Francesco, SENZA righe Co-Authored-By né altri riferimenti a Claude.

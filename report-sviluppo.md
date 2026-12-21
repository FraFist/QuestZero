# QuestZero — Report dello sviluppo (per l'analisi dei costi)

Aggiornato al **29/11/2026**. Dati presi dal repository git e dai documenti del progetto.
Scopo: dare a chi legge tutto il necessario per stimare e mettere in evidenza i costi dello sviluppo (tempo, servizi, strumenti).

## 1. Il progetto in breve
- **Cos'è**: piattaforma di formazione sulla sicurezza sul lavoro con realtà virtuale (VR) e gamification. Progetto universitario (Ingegneria del Software).
- **MVP**: un solo scenario (emergenza incendio in un magazzino logistico), dashboard del formatore in tempo reale, tracciamento di sessioni ed esiti, invio dei risultati in formato xAPI a un LRS (archivio di dati di apprendimento), account dello studente per vedere i propri risultati.
- **Team**: 3 persone. Backend e dashboard fatti da **una sola persona** (Francesco), con l'aiuto di **Claude Code** (assistente AI di programmazione). Una collega si occupa del client VR in Unity (non ancora nel repository).
- **Scadenza MVP**: fine dicembre 2026.

## 2. Tempi
| Voce | Valore |
|---|---|
| Specifica consegnata | 18/11/2026 |
| Primo commit | 24/11/2026 |
| Ultimo commit | 26/11/2026 |
| Giorni di sviluppo attivo | **3** (24, 25, 26 novembre) |
| Commit totali | **70** |
| Fasce orarie con almeno un commit | 16 |

Ripartizione indicativa:
- **24/11** — tutto il backend (10 migrazioni del database, 4 funzioni server, test, invio xAPI) + pubblicazione online del backend + inizio dashboard.
- **25/11** — dashboard: tutte le pagine di formatore, studente e amministratore, report PDF, studio di direzioni grafiche.
- **26/11** — grafica: nuova pagina di accesso animata, transizione a sipario, correzioni.
- **dopo il 26/11** — lavoro sul logo/marchio (cartella `brand/`, non ancora committata).

## 3. Cosa è stato prodotto

### Dimensioni del codice (righe, esclusi pacchetti esterni)
| Parte | File | Righe |
|---|---|---|
| Migrazioni database (SQL) | 10 | 1.446 |
| Test del database (pgTAP) | 10 | 1.898 |
| Edge Functions (TypeScript, lato server) | 8 | 853 |
| Test delle Edge Functions | 4 | 728 |
| Script di supporto (utenti demo, visore finto) | 2 | 220 |
| Dashboard — componenti React (.tsx) | 21 | 2.882 |
| Dashboard — logica (.ts, compresi 11 file di test e i tipi generati dal database) | 26 | 1.995 |
| Dashboard — stile (CSS) | 1 | 1.085 |
| Documentazione (requisiti, contratto eventi, guida Unity, stato) | 4 | 744 |
| **Totale repository** | **121 file** | **~17.500 righe aggiunte** |

### Test automatici (tutti passano)
- **174** test del database
- **31** test unitari delle funzioni server
- **2** test completi end-to-end (15 passaggi, contro un LRS reale in locale)
- **64** test unitari della dashboard
- **Totale: 271 test**

### Backend (Supabase: database Postgres, login, tempo reale, funzioni server)
- Ruoli studente / formatore / amministratore, con regole di accesso nel database (ognuno vede solo ciò che gli spetta).
- Informativa privacy con versioni e accettazioni.
- Catalogo degli scenari nel database: un nuovo scenario si aggiunge senza modificare backend e dashboard.
- Sessioni con codice di abbinamento del visore a 6 cifre (scadenza, uso singolo, limite ai tentativi sbagliati) e token del visore.
- Ricezione degli eventi dal visore, senza doppioni, con aggiornamento in tempo reale della dashboard.
- Coda degli statement xAPI con riprova automatica e invio ogni minuto all'LRS.
- Chiusura automatica delle sessioni dopo 30 minuti di inattività.
- Registrazione dello studente con email (invito) o con il solo codice.
- 4 Edge Functions: `pair`, `events`, `invite-participant`, `xapi-sender`.
- **Pubblicato online** sul progetto Supabase (regione UE, Irlanda): 10 migrazioni e 4 funzioni.

### Dashboard web (React + Vite + TypeScript)
- Accesso con email e password, recupero password, nessuna registrazione libera.
- Formatore: elenco sessioni, studenti, nuova sessione con codice, **vista dal vivo** (eventi in pagina in 0,2–2,4 s), risultati per studente, errori più frequenti, **report PDF** della sessione.
- Studente: impostazione password dall'invito, informativa al primo accesso, i propri risultati.
- Amministratore: tutte le sessioni, spostamento studenti tra formatori, gestione formatori.
- Grafica: pagina di accesso blu con simbolo Z animato e transizione "a sipario"; 4 direzioni grafiche studiate e confrontate.
- **Non ancora pubblicata online** (gira in locale).

### Documenti
- Requisiti aggiornati con le decisioni del gruppo, contratto degli eventi VR → backend (bozza 0.7), guida per lo sviluppatore Unity, documento di stato del progetto, PRODUCT.md (contesto per il design).

### Strumenti di sviluppo creati
- "Visore finto": simula il client Unity per provare la dashboard senza visore.
- Script per creare utenti di prova.
- LRS di prova in locale (Docker).

### Marchio
- Studio del logo in corso (`brand/`): concept, kit, mockup, guida del logo.

## 4. Servizi, strumenti e voci di costo
I prezzi non sono nel repository: le voci segnate **da verificare** vanno completate con i dati reali (fatture, piani sottoscritti).

| Voce | Uso | Stato | Costo |
|---|---|---|---|
| **Claude Code** (AI di programmazione) | Ha scritto con Francesco backend, dashboard, test e documenti | In uso | **da verificare** (piano/abbonamento e consumo) |
| **Supabase** | Database, login, tempo reale, funzioni server; progetto in UE | Attivo dal 24/11 | **da verificare** (piano gratuito o Pro) |
| **Dominio `questzero.it`** (register.it) | Indirizzo del sito e della dashboard | Registrato il 24/11 | **da verificare** (costo annuo) |
| Hosting della dashboard (Vercel / Netlify / Cloudflare Pages) | Pubblicazione su `dashboard.questzero.it` | Da fare | Previsto piano gratuito |
| LRS online (LRS.io di Veracity) | Archivio dei risultati xAPI | Da fare | Previsto piano gratuito |
| SMTP per le email d'invito (es. Resend) | Email con mittente `@questzero.it` | Da fare | Previsto piano gratuito |
| Docker Desktop, Node.js, Deno, Supabase CLI | Sviluppo e test in locale | In uso | Gratuiti |
| Librerie (React, Vite, supabase-js, jsPDF, font open source) | Dashboard | In uso | Gratuite (open source) |
| SQL LRS (Yet Analytics) in Docker | LRS di prova in locale | In uso | Gratuito |
| Unity / OpenXR + visore VR | Client VR (collega) | Da sviluppare | **da verificare** (hardware del visore, licenza Unity) |

## 5. Cosa resta da fare (costi futuri)
- **Passaggi manuali online**: account amministratore e primo formatore, informativa privacy reale, catalogo dello scenario (contenuti dall'esperto di sicurezza), LRS online, segreti del Vault, SMTP, indirizzo della dashboard.
- **Pubblicazione della dashboard** su `dashboard.questzero.it`.
- **Client Unity** (scenario VR completo): la parte ancora più grande del lavoro, a carico della collega.
- Ritocchi grafici dopo la prima simulazione vera.
- Fuori dall'MVP (non previsti): certificati, gestione corsi, avvio da LMS, più visori insieme, interruzione dalla dashboard.

## 6. Dati utili per la stima
- In **3 giorni** una persona alle prime armi con backend e web, con Claude Code, ha prodotto un backend completo e testato (pubblicato online) e una dashboard completa in locale: circa **13.000 righe** di codice e test (esclusa la documentazione), **271 test**, **70 commit**.
- Il lavoro equivalente senza AI richiederebbe a uno sviluppatore esperto molto più tempo: la stima va fatta da chi legge, con le proprie tariffe orarie di riferimento.
- Mancano per un quadro completo: il costo effettivo di Claude Code nel periodo, il piano Supabase, il costo del dominio, le ore effettivamente lavorate da Francesco, e tutto il lato Unity/VR.

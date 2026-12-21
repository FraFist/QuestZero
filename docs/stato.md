# Stato del progetto

Aggiornato al **16/12/2026**. Serve a chi riprende il lavoro (anche in una nuova chat): cosa c'è, cosa manca, cosa è stato deciso.
Documenti di riferimento: [`requisiti.md`](requisiti.md), [`eventi-xapi.md`](eventi-xapi.md) (contratto, bozza 0.8), [`guida-unity.md`](guida-unity.md). Comandi e regole di lavoro: [`../CLAUDE.md`](../CLAUDE.md).

## In una riga
Il **backend** (Supabase) è completo e testato; la **dashboard** ha tutte le pagine di formatore, studente e amministratore e gira in locale; dal 16/12 c'è anche la **formazione ibrida** (area di studio dello studente, debriefing, riepilogo per l'azienda con CSV e PDF, xAPI leggibile dai gestionali) e le **classi** del formatore; il **client Unity** è da scrivere (intanto c'è il visore finto). Online il backend c'è (migrazioni 1–10; la 11, la 12 e la nuova funzione `events` vanno pubblicate, passaggio manuale 1) ma va riempito con i dati iniziali (passaggi manuali più sotto); la dashboard non è ancora pubblicata.

## Fatto

### Backend (`backend/`)
| Pezzo | Cosa fa | Requisiti |
|---|---|---|
| Migrazione 1 — profili e privacy | Ruoli `participant`, `trainer`, `admin`; informativa privacy con versioni e accettazioni | RF-20, RF-21, RF-22, RNF-11, RNF-18, RNF-19 |
| Migrazione 2 — scenari | Catalogo di ogni versione di scenario (JSON), immutabile, pubblicato solo dall'amministratore | RNF-14, RNF-15 |
| Migrazione 3 — sessioni e abbinamento | Sessioni create dal formatore per i propri studenti; codice di 6 cifre (10 min, uso singolo); token del visore; limite di 20 codici sbagliati in 10 minuti | RF-11, RF-22, RNF-9, RNF-11 |
| Migrazione 4 — tentativi ed eventi | Eventi del visore senza doppioni e senza dati di tracciamento; riepilogo dei tentativi; Realtime per la dashboard | RF-4, RF-12, RF-14, RF-16, RNF-9, RNF-13 |
| Migrazione 5 — coda xAPI | Statement da inviare, con riprova e attesa crescente | RF-15, RNF-19 |
| Migrazione 6 — viste dashboard | `attempt_overview`, `attempt_errors`, `frequent_errors` (solo conteggi), etichette dal catalogo | RF-17, RF-18, RF-21, RNF-14 |
| Migrazione 7 — salvataggio eventi | `ingest_events`: salva, aggiorna il tentativo, registra l'informativa, mette in coda gli statement | RF-12, RF-14, RF-15, RNF-9, RNF-18 |
| Migrazione 8 — invio automatico | pg_cron ogni minuto chiama `xapi-sender` (indirizzo e chiave nel Vault) | RF-15 |
| Migrazione 9 — chiusura sessioni | Chiusura dal formatore o dopo 30 minuti di inattività (pg_cron ogni minuto) | RF-23 |
| Migrazione 10 — nomi dei formatori | Colonna display_name per formatori e amministratori, impostata dall'amministratore; mai per gli studenti | RF-22, RNF-19 |
| Migrazione 11 — area di studio | `study_materials`: lezioni e domande di autoverifica per scenario (JSON versionato e immutabile, pubblicato dall'amministratore); `study_progress`: lezioni completate dallo studente, lette dal formatore per i propri studenti | RF-24, RF-26, RNF-11, RNF-14 |
| Migrazione 12 — classi | `classes` (nome, scenario, formatore, archiviabile) e `class_members` (solo studenti del formatore, anche in più classi); `sessions.class_id` facoltativo e controllato; `attempt_overview` con la classe | RF-31, RF-22, RNF-11 |
| Migrazione 13 — corsi | `courses`: corsi per livello (lezioni prima/dopo, quiz d'ingresso, moduli VR; JSON versionato e immutabile); `classes.course_id` facoltativo; `entry_quiz_results` (risposte giuste contate dal database); `class_meetings` (data, luogo, tipo). Seed: corsi antincendio livello 1, 2 e 3 e 7 lezioni nuove dalla dispensa, segnate `draft` | RF-32, RF-33, RF-34 |
| Migrazione 14 — enti | `organizations` e `organization_courses`: enti clienti e corsi offerti; ente del formatore (`profiles.organization_id`), studenti e classi seguono il formatore; il formatore crea classi solo con i corsi del suo ente | RF-36, RNF-11 |
| Migrazione 17 — nomi degli studenti | `profiles.first_name` e `last_name` (tutti e due o nessuno, solo per gli studenti); `set_student_name` li cambia solo per il formatore dello studente o l'amministratore; `attempt_overview` e xAPI non li hanno | RF-17, RF-20, RF-22, RNF-19 |
| Migrazione 18 — eliminare le classi | Si elimina solo una classe archiviata, dal suo formatore; `sessions.class_id` passa a "nessuna classe" quando la classe sparisce, iscrizioni e incontri si cancellano | RF-31, RF-22 |
| Migrazione 19 — aspetto delle classi | `classes.cover_tint` e `cover_drawing` (0-5): colore e disegno della copertina, a caso per le classi nuove, quelli di prima per le classi già create; li cambia solo il formatore della classe | RF-31, RF-22 |
| Migrazione 20 — proprio nome | Nome e cognome anche per formatori e amministratori; `set_my_name` cambia solo il proprio, e il nome mostrato (`display_name`) si tiene allineato da solo | RF-22, RNF-11 |
| Migrazione 21 — annunci | Tabella `class_posts` (avviso, incontro, lezione): scrive ed elimina il formatore della classe attiva, leggono gli iscritti; `create_meeting_post` crea incontro e annuncio insieme; eliminare l'annuncio elimina l'incontro e viceversa | RF-42, RF-34, RF-22 |
| Migrazione 22 — immagini | Spazi file privati `copertine` (10 MB) e `profili` (5 MB), solo JPG, PNG e WebP; `classes.cover_image` e `cover_position`, `profiles.avatar_path`; carica il formatore della classe o la persona stessa, vedono chi vede la classe o la persona e l'amministratore; `set_my_avatar` | RF-31, RF-22, RNF-11 |
| Edge Function `pair` | Abbinamento del visore con il codice | contratto "Avvio sul visore" |
| Edge Function `events` | Controllo degli eventi, traduzione xAPI (dalla 0.8 anche `passed`/`failed` e `score.scaled`, `homePage` configurabile con `XAPI_ACTOR_HOMEPAGE`), salvataggio | RF-12, RF-15, RNF-13 |
| Edge Function `invite-participant` | Il formatore registra uno studente con nome e cognome: con email (invito) o con il solo codice | RF-20, RF-22 |
| Edge Function `xapi-sender` | Invio della coda all'LRS (xAPI 1.0.3), statement sbagliati isolati | RF-15, RNF-5 |

Regole di accesso nel database (RLS): lo studente vede solo i propri dati, il formatore solo i propri studenti e sessioni, l'amministratore tutto, chi non ha fatto il login niente. Codici e token salvati solo come impronta SHA-256. L'email dello studente non esce mai dal sistema di login (RNF-19).

### Dashboard (`dashboard/`, React + Vite + TypeScript)
Schede (16/12, classi come un'aula virtuale):
- Formatore: **Classi** (pagina iniziale a carte con testata colorata, sessioni aperte in alto, sessioni di prova in fondo), **Studenti**, **Report** (Riepilogo per l'azienda ed Errori frequenti su più classi). Dentro la classe: **Bacheca** (sessioni aperte, cosa fare adesso, attività), **Lezioni** (chi ha fatto cosa), **Persone** (formatore e studenti, iscrizioni), **Risultati** (tabella, errori del gruppo, CSV e PDF).
- Amministratore: le stesse, con tutte le classi e il filtro per formatore, più **Formatori** ed **Enti**; in alto sceglie l'ente da guardare (RF-36).
- Studente: **Le mie classi** a carte (dentro: Bacheca con cosa fare adesso, Lezioni con il ripasso in alto, Risultati) e **Profilo**. Le sessioni senza classe compaiono come corso "Senza classe".
- Una sessione senza classe è una "sessione di prova" (demo, prove del visore).

| Pagina | Cosa fa | Requisiti |
|---|---|---|
| Accesso | Email e password; il ruolo (profiles) decide le pagine; nessuna registrazione libera | RF-20, RF-22 |
| Classi (pagina iniziale) | Classi a carte, sessioni aperte in 1 clic, sessioni di prova; si aggiorna con Realtime | RNF-8, RF-31 |
| Studenti | Elenco dei propri studenti; registrazione con solo codice o con email (invito) | RF-20, RF-22, RNF-19 |
| Nuova sessione e sessione | Codice di 6 cifre con scadenza; passa da sola a "In corso" all'abbinamento; chiusura | RF-11, RF-23 |
| Vista dal vivo | Tempo, errori, punti, obiettivi ed eventi con etichette dal catalogo | RF-16, RNF-4, RNF-14 |
| Risultati dello studente | Esito, punti, livello, errori, tempo e sequenza per tentativo, con il dettaglio degli errori | RF-17, RF-8 |
| Errori frequenti | Classifica di errori e zone su tutte le sessioni dello scenario, solo conteggi | RF-18, RF-22 |
| Report PDF | Dalla pagina della sessione: dati, indicatori ed errori di ogni tentativo, generato nel browser (jsPDF) | RF-19, RNF-19 |
| Studente | Password scelta dal link d'invito, informativa al primo accesso, i propri tentativi | RF-20, RF-21, RNF-18 |
| Amministratore | Tutte le sessioni; studenti con spostamento tra formatori; formatori con nome e ruolo | RF-22 |
| Studia (studente) | Lezioni da fare prima del visore e di approfondimento, con domande di autoverifica e spiegazioni; ripasso delle lezioni collegate agli errori dell'ultima simulazione | RF-24, RF-25 |
| Studio (formatore) | Colonna "Studio" nell'elenco studenti e tabella lezione per lezione nella pagina dello studente | RF-26 |
| Debriefing | Aprendo un tentativo: linea del tempo degli eventi, errori in rosso, primo errore | RF-27 |
| Riepilogo per l'azienda | Scenario e periodo; cifre del gruppo, tabella per studente, errori più frequenti del gruppo; download CSV (Excel) e PDF per il fascicolo | RF-29, RF-30 |
| Corsi | Nuova classe sceglie il corso (livello 1, 2, 3) o solo lo scenario; nella bacheca della classe incontri in aula e argomenti deboli dal quiz d'ingresso; lezioni filtrate per corso. Studente: percorso a tappe Prima / In aula / Dopo e quiz d'ingresso | RF-32, RF-33, RF-34 |
| Classe | Bacheca con attività e cosa fare adesso, lezioni con avanzamento del gruppo, persone e iscrizioni, risultati con CSV/PDF; filtro per classe in Studenti, Nuova sessione e Report | RF-31 |

Grafica: accesso tutto Blu Elettrico, pagine interne neutre con barra blu, Reddit Sans (fondamenta grafiche da rivedere). 151 test unitari (Vitest). Misura RNF-4 in locale: eventi in pagina tra 0,2 e 2,4 s.

Strumenti in `backend/scripts/`: `npm run demo:utenti` (formatori e amministratore di prova, solo in locale) e `npm run visore:finto -- <codice>` (simula il client Unity).

### Test del backend (tutti passano)
- **244** test del database (pgTAP): `npm test`. Presuppongono un database pulito: dopo prove a mano lanciare prima `npx supabase db reset` (e poi `npm run demo:utenti`).
- **34** test unitari delle funzioni (Deno): `npm run test:unit`
- **2** test completi contro Supabase locale e LRS di prova (15 passaggi): `npm run test:functions` — coprono anche la prova **P-4** (statement accettati da un LRS reale).

### Documenti
- `requisiti.md` aggiornato con le decisioni del gruppo (vedi "Differenze rispetto alla specifica").
- `eventi-xapi.md` bozza 0.8: cambia solo la mappatura xAPI (passed/failed, score.scaled, homePage configurabile); gli eventi del visore restano quelli della 0.7.
- `guida-unity.md`: abbinamento, invio eventi con esempio completo, coda offline, indirizzi.

### Online (progetto Supabase `xqwcjnvbptrcjjsnmnjc`, regione eu-west-1)
- Migrazioni **1–10** allineate al repository (la 10 pubblicata il 25/11, verificato: 10 su 10 uguali). Le 4 Edge Functions sono quelle pubblicate il 24/11, ancora uguali al repository (verificato allora: funzioni che rispondono).
- Le tabelle online sono **vuote**: niente utenti, scenari o informativa.

## Cosa resta

### Passaggi manuali online, in ordine
1. **Aggiornare il backend online** — fatto il 24/11; **da rifare** per le migrazioni 11, 12 e 13 e la funzione `events` del 16/12. Da ripetere dopo ogni nuova migrazione o funzione (dalla rete di casa: altre reti possono bloccare le porte 5432/6543 del database). In `backend/`:
   `npx supabase db push --remote --dry-run` (controllo), poi `npx supabase db push --remote` e `npx supabase functions deploy`.
2. **Chiudere la registrazione libera** — fatto da Francesco (26/11): sito Supabase → Authentication → Sign In / Providers → disattivare "Allow new users to sign up" (RF-20: si entra solo su invito).
3. **Account amministratore**: fatto il 16/12 (account di prova `@questzero.test`). Per crearne uno da zero: Authentication → Users → Add user → Create new user (email, password, "Auto Confirm User"), poi in SQL Editor
   `insert into public.profiles (id, role) select id, 'admin' from auth.users where email = '<email>';`
4. **Formatori e altri amministratori**: dalla dashboard, pagina **Formatori** → "Nuovo account" (RF-35, serve la funzione `create-staff` pubblicata).
5. **Informativa privacy**: in SQL Editor
   `insert into public.privacy_notices (version, content) values ('<versione, es. 2026-12-01>', '<testo>');`
6. **Catalogo dello scenario**: in SQL Editor, un `insert into public.scenarios (scenario_id, version, catalog)` con il JSON del catalogo (esempio in `backend/supabase/seed.sql`, che però vale solo in locale). Contenuti reali dall'esperto di sicurezza (D2).
7. **LRS online — LRS.io di Veracity, piano gratuito**: creare l'account e un LRS, generare le credenziali (chiave e segreto), poi in `backend/`:
   `npx supabase secrets set LRS_ENDPOINT=<indirizzo xAPI, senza /statements> LRS_KEY=<chiave> LRS_SECRET=<segreto>`
8. **Vault online** (per l'invio automatico ogni minuto), in SQL Editor:
   `select vault.create_secret('https://xqwcjnvbptrcjjsnmnjc.supabase.co', 'project_url');`
   `select vault.create_secret('<service role key, da Project Settings → API>', 'xapi_sender_key');`
9. **Email degli inviti** (quando il dominio `questzero.it` su register.it sarà attivo): servizio SMTP esterno (es. Resend) con mittente `@questzero.it`, collegato in Authentication → Emails → SMTP. Finché manca, online gli inviti arrivano solo agli indirizzi del team Supabase; la registrazione con il solo codice funziona comunque.
10. **Indirizzo della dashboard** (quando sarà pubblicata su `dashboard.questzero.it`): Authentication → URL Configuration (Site URL e Redirect URLs) e `npx supabase secrets set DASHBOARD_URL=https://dashboard.questzero.it DASHBOARD_ORIGIN=https://dashboard.questzero.it`.

11. **Materiale di studio online** (dopo il passaggio 1): in SQL Editor lo stesso `insert into public.study_materials ...` che sta in fondo a `backend/supabase/seed.sql`, dopo averne fatto rivedere i testi all'esperto di sicurezza (D2). Per correggere una lezione si pubblica una nuova `version`.
12. **Corsi online** (dopo il passaggio 11): in SQL Editor gli `insert into public.courses ...` di `backend/supabase/seed.sql` (livelli 1, 2, 3). Prima far rivedere all'esperto le 7 lezioni nuove con `"draft": true` e le domande dei quiz d'ingresso.
13. **Facoltativo, xAPI verso il gestionale di un'azienda**: `npx supabase secrets set XAPI_ACTOR_HOMEPAGE=<indirizzo del gestionale>` se i codici partecipante sono gli username di quel gestionale.

### Da sviluppare
- **Dashboard**, ancora da fare: pubblicazione su `dashboard.questzero.it` (passaggio manuale 10); ritocchi grafici e di organizzazione dopo la prima simulazione vera. L'amministratore crea formatori e studenti dalla dashboard (pagine Formatori e Studenti, RF-35).
- **Client Unity** (`unity/`): seguire `guida-unity.md` e il contratto.
- **Non implementato** (non richiesto finora): aggiungere l'email in un secondo momento a uno studente registrato con il solo codice.

## Decisioni prese
| Tema | Decisione |
|---|---|
| Account | Studente, formatore, amministratore; nessuna registrazione libera |
| Visibilità | Formatore: solo i propri studenti e sessioni. Amministratore: tutto |
| Studente senza email | Registrabile con il solo codice; l'email serve solo per accedere alla dashboard |
| Abbinamento visore | Codice di 6 cifre generato dal formatore → token valido solo per quella sessione |
| Chiusura sessione | Dal formatore, oppure automatica dopo 30 minuti senza eventi né abbinamenti |
| Interruzione dalla dashboard | Fuori dall'MVP (solo il partecipante interrompe, RNF-16) |
| Privacy | Informativa accettata una volta per persona, di nuovo se cambia versione |
| Errori più frequenti | Contano errori e zone, su tutte le sessioni, solo come conteggi |
| Catalogo scenari | Nel database (`scenarios`): un nuovo scenario non tocca backend e dashboard |
| xAPI | Profilo xAPI-SG; errori con il verbo ADL `failed`; attore = solo il codice studente; dalla 0.8 anche `passed`/`failed` sullo scenario per i gestionali |
| Formazione ibrida (16/12) | La dashboard è supporto allo studio (prima e dopo il visore), la prova pratica resta in presenza nel visore; non è un corso e-learning certificato |
| Classi (16/12) | Il formatore divide gli studenti in classi, ognuna con uno scenario; uno studente può stare in più classi. Niente iscrizioni, calendari, ore di frequenza |
| Formati di uscita (16/12) | xAPI è uno dei formati: anche CSV (Excel) e riepilogo PDF di gruppo; SCORM/cmi5 dopo l'MVP |
| LRS | In locale SQL LRS (Docker); online LRS.io di Veracity, piano gratuito |
| Hosting | Backend su Supabase (UE, Irlanda); dashboard su `dashboard.questzero.it` |

## Differenze rispetto alla specifica consegnata (18/11/2026)
Da segnalare al docente e nella relazione (elenco completo in testa a `requisiti.md`):
- Account dello studente per consultare i propri risultati (RU-8, RF-20, RF-21, RNF-19): nella specifica i profili erano fuori perimetro.
- Ruolo amministratore e formatore limitato ai propri studenti (RF-22).
- Chiusura della sessione dal formatore o per inattività (RF-23).
- Studente registrabile con il solo codice, email facoltativa (RF-20, A8).
- Interruzione dalla dashboard esplicitamente fuori dall'MVP.
- LRS di prova scelto (D1).
- Formazione ibrida: area di studio, debriefing, export CSV e PDF di gruppo (RU-9, RF-24–RF-27, RF-29, RF-30). La vista per l'aula (RF-28) è stata eliminata il 21/12/2026.
- Classi del formatore (RF-31): i gruppi erano fuori perimetro.

## Cose da sapere sull'ambiente locale (Windows)
- Porte di Supabase spostate su 4432x: Windows riserva il blocco 54282–54381.
- `analytics` spento: bloccava `db reset`.
- `deno task` va in crash su Windows: usare gli script npm.
- Dopo `db reset` il Vault locale si svuota: l'invio automatico xAPI locale si ferma finché non si ricreano `project_url` e `xapi_sender_key` (i test non ne hanno bisogno).
- L'LRS locale (`npm run lrs:start`) va avviato dopo `npm start`; serve `supabase/functions/.env` copiato da `.env.example`.

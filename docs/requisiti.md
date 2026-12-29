# Requisiti di QuestZero (MVP)

Fonte: specifica dei requisiti consegnata il 18/11/2026 (ISO/IEC/IEEE 29148). Questo file è la versione operativa per lo sviluppo.
- «deve» = obbligatorio, «dovrebbe» = desiderabile.
- Le soglie numeriche sono ipotesi di progetto (vedi Ipotesi): se cambiano, cambia solo il criterio della prova.
- Quando implementi o testi un requisito, cita il suo ID (es. `RF-12`) nel commit e nel nome o nella descrizione del test.

> **Differenze rispetto alla specifica consegnata.** Decise dal gruppo dopo la consegna, da segnalare al docente e nella relazione:
> - Il partecipante ha un account e consulta i propri risultati nella dashboard (nuovi RU-8, RF-20, RF-21, RNF-19; modificati RF-11, RNF-10, RNF-18). Nella specifica i profili dei partecipanti erano fuori perimetro.
> - L'interruzione della sessione dalla dashboard del formatore resta fuori dall'MVP.
> - Ogni formatore vede solo i propri studenti e le proprie sessioni; un amministratore vede tutto (nuovo RF-22; modificati Ruoli, RF-17, RNF-11). Nella specifica l'amministratore non era un utente del sistema.
> - La sessione si chiude dal formatore oppure da sola dopo 30 minuti di inattività (nuovo RF-23). La specifica non diceva come si chiude una sessione.
> - Il formatore può registrare un partecipante con il solo codice, senza email né invito; l'email serve solo per dare allo studente l'accesso alla dashboard (modificati RF-20, A8).
> - LRS di prova online: LRS.io di Veracity, piano gratuito (precisata D1).
> - Formazione ibrida (16/12/2026): la dashboard diventa anche supporto allo studio del partecipante, prima e dopo il visore; la prova pratica resta in presenza nel visore (nuovi RU-9, RF-24, RF-25, RF-26). Non è un corso e-learning certificato.
> - Debriefing, vista per l'aula ed export (16/12/2026): linea del tempo del tentativo, vista da proiettare dalla dashboard, export CSV e riepilogo PDF di gruppo per l'azienda (nuovi RF-27, RF-28, RF-29, RF-30). xAPI resta uno dei formati di uscita, non l'unico (modificato RF-15).
> - Classi (16/12/2026): il formatore divide i propri studenti in classi, ognuna legata a uno scenario; uno studente può stare in più classi (nuovo RF-31; i gruppi erano fuori perimetro). Restano fuori iscrizioni, calendari e ore di frequenza.
> - Corsi per livello (16/12/2026): i corsi antincendio di livello 1, 2 e 3 (DM 2/9/2021) sono modelli caricati come dati; la classe sceglie un corso, ha uno o più incontri (data e luogo) e lo studente segue un percorso Prima, In aula, Dopo con un quiz d'ingresso (nuovi RF-32, RF-33, RF-34). Restano fuori presenze, ore, lezioni legate al singolo incontro, esito della prova pratica reale e ripassi programmati.
> - Situazione scelta dal formatore (18/12/2026): creando la sessione il formatore sceglie quale situazione del magazzino far vivere (es. ciabatta sovraccarica, quadro elettrico) oppure "Casuale"; il visore varia i dettagli a ogni tentativo; l'elenco delle situazioni sta nel catalogo dello scenario (nuovo RF-37). Resta un solo scenario: le situazioni sono emergenze diverse nello stesso magazzino.
> - Ospite e situazioni per classe (18/12/2026): il formatore può creare una sessione per un ospite senza account, che non entra in risultati, riepiloghi né xAPI (nuovo RF-38); le situazioni proponibili in una sessione di classe sono quelle previste dai moduli VR del corso della classe, anche per "Casuale" (nuovo RF-39). Una classe segue un solo corso (decisione di Francesco, 18/12/2026). RF-11 vale per le sessioni con uno studente.
> - Vista per l'aula eliminata (21/12/2026): in aula si proietta solo quello che vede chi indossa il visore (RF-9), fatto dal client VR. RF-28 non c'è più e la prova P-3 non lo controlla.
> - Cambio password (21/12/2026): il formatore cambia la propria password dalle Impostazioni, con controllo di quella attuale (nuovo RF-40); la lunghezza minima è 8 anche nel sistema di autenticazione.
> - Avanzamento nelle lezioni (21/12/2026): il formatore non lo vede più; restano visibili i risultati del quiz d'ingresso (modificati RF-26, RF-31, RF-33 e P-11).
> - Nome e cognome degli studenti (21/12/2026): il formatore li inserisce alla registrazione e li cambia dalla scheda dello studente; si vedono nelle pagine del formatore, nel PDF e nel file per Excel, mai nel visore né in xAPI. Gli studenti registrati prima mostrano il codice finché il nome non viene aggiunto (modificati RF-17, RF-20, RNF-19 e P-9).
> - Eliminare una classe (21/12/2026): si elimina solo una classe archiviata; con lei spariscono iscrizioni e incontri, mentre studenti e sessioni restano, con le sessioni senza classe (modificato RF-31).
> - Colore e disegno della classe (21/12/2026): ogni classe ha una tinta e un disegno salvati, scelti in automatico e cambiati dal formatore con il pennello (modificato RF-31).
> - Proprio nome (21/12/2026): formatori e amministratori cambiano da soli il proprio nome e cognome dalle Impostazioni; nient'altro del proprio account (RF-22 invariato).
> - Annunci (21/12/2026): il formatore scrive nella bacheca della classe avvisi, nuovi incontri e lezioni consigliate, che gli studenti iscritti leggono (nuovi RF-42 e P-19).
> - Immagini (22/12/2026): il formatore può mettere una propria immagine nel banner della classe e nel proprio profilo; senza immagine restano colore e disegno, e le iniziali (modificato RF-31).
> - Report in una pagina (21/12/2026): riepilogo per l'azienda ed errori più frequenti stanno in una sola pagina con filtri per classe e periodo; CSV e PDF non contengono più l'avanzamento nelle lezioni (modificato RF-30).
> - Calendario (21/12/2026): il formatore vede in un calendario gli incontri di tutte le sue classi non archiviate e da lì li aggiunge, modifica ed elimina (nuovo RF-41). Restano fuori presenze, ore e iscrizioni agli incontri.
> - Nomi nella parte dello studente (22/12/2026): lo studente cambia da solo il proprio nome e cognome e vede il nome del formatore della classe e di chi scrive nella bacheca (modificato RF-20).
> - Partecipanti (22/12/2026): nella classe lo studente vede chi c'è, con solo nome e cognome di formatore e compagni; mai codici né risultati degli altri (nuovi RF-44 e P-21).
> - Traguardi (22/12/2026): nella pagina della classe lo studente vede traguardi calcolati dai dati che esistono già (lezioni, quiz, prove nel visore); non decidono l'esito, non si confrontano con gli altri e non stanno nel profilo (nuovi RF-43 e P-20).
> - Contatti del formatore (22/12/2026): il formatore scrive, se vuole, una descrizione e un'email di contatto, viste da chi è nelle sue classi; l'email di accesso resta privata (nuovi RF-45 e P-22, precisati RNF-19 e P-9).
> - Più formatori per classe (22/12/2026): il formatore principale aggiunge colleghi del suo ente, che gestiscono incontri e annunci e vedono i risultati di quella classe; studenti, sessioni VR, archiviazione ed eliminazione restano al principale (nuovi RF-46 e P-23, modificati RF-22, RF-44 e P-6).
> - Allenamento nel browser (22/12/2026): il formatore principale lo accende per classe, all'inizio è spento; compare solo quando la versione browser dello scenario è pubblicata (nuovi RF-47 e P-24). Come registrare gli allenamenti è ancora da decidere.
> - Classe della sessione (22/12/2026): con "Tutte le classi" la sessione si lega alla classe dello studente, se ne ha una sola; se è in più classi il formatore la sceglie prima di generare il codice (precisato RF-31).
> - Report e classi con gli stessi numeri (22/12/2026): nel report ogni classe conta solo le prove fatte in quella classe, come la sua pagina Risultati; le prove senza classe restano nel totale di tutte le classi (precisato RF-30).
> - Partita guidata (29/12/2026): per chi non ha mai seguito un corso il formatore può far cominciare con la guida, cioè cartelli scritti, aiuti che crescono e gesti pericolosi fermati; è un allenamento senza esito, fuori da percentuali, errori, report e traguardi (nuovi RF-48, RF-49, RF-50, P-25 e P-26). Le regole sono in `docs/scenari/guida.md`.

## Perimetro
Dentro: un solo scenario decisionale in VR (emergenza incendio con estintore) per un partecipante alla volta, con obiettivi intermedi, punti e livello; proiezione della vista in aula; tracciamento e valutazione dell'esito; dashboard del formatore in tempo reale; account del partecipante per consultare i propri risultati e studiare il materiale dello scenario (lezioni e domande di autoverifica, prima e dopo il visore); debriefing con linea del tempo; export dei risultati (xAPI verso un sistema esterno, CSV, PDF); struttura che permette di aggiungere scenari senza modificare il resto.

Fuori (non implementare): altri scenari, gestione di corsi oltre a RF-32–RF-34 (presenze, ore di frequenza, iscrizioni con calendario, modifica dei corsi dalla dashboard, test finale certificato, esito della prova pratica reale, ripassi programmati; il materiale di studio di RF-24 è un supporto, non un corso e-learning), profili dei partecipanti oltre all'account di RF-20 e RF-21 e alle classi di RF-31 (anagrafiche, registrazione libera), interruzione della sessione dalla dashboard, attestati, avvio da LMS, prova di richiamo a distanza, sessioni con più visori, aula virtuale condivisa, misurazione fisiologica dello stress.

## Ruoli
- **Partecipante**: svolge lo scenario nel visore; con il proprio account consulta i propri risultati nella dashboard.
- **Formatore**: conduce l'aula, segue la sessione dalla dashboard, fa il debriefing. Invita i propri studenti e vede solo loro e le proprie sessioni.
- **Amministratore**: vede tutti i dati di tutti i formatori e studenti; crea gli account di formatori, amministratori e studenti (RF-35); gestisce gli enti e vede i dati per ente (RF-36); sposta uno studente da un formatore a un altro.
- Gli altri stakeholder (ente di formazione, amministratore IT, responsabile privacy) non sono utenti del sistema, ma generano requisiti.

## Requisiti utente
| ID | Requisito | Fonte |
|---|---|---|
| RU-1 | Il partecipante deve poter svolgere uno scenario di sicurezza sul lavoro in un ambiente virtuale immersivo. | Partecipante |
| RU-2 | Il partecipante deve ricevere un riscontro immediato sulle scelte compiute. | Partecipante |
| RU-3 | Il partecipante deve poter vedere il proprio punteggio e i propri progressi. | Partecipante |
| RU-4 | Il formatore deve poter seguire una sessione in tempo reale e proiettare la vista del partecipante. | Formatore |
| RU-5 | Il formatore deve poter consultare esiti ed errori di ogni partecipante. | Formatore |
| RU-6 | L'ente deve poter aggiungere nuovi scenari senza modificare il sistema esistente. | Ente, SdA R2 |
| RU-7 | L'amministratore IT deve poter ricevere i risultati in un sistema esterno di tracciamento. | Amm. IT, SdA R7 |
| RU-8 | Il partecipante deve poter consultare in seguito esiti, punti ed errori dei propri tentativi. | Partecipante |
| RU-9 | Il partecipante deve potersi preparare prima del visore e ripassare dopo, con materiale collegato allo scenario. | Partecipante, ente |

## Requisiti funzionali
Componente indicativo: **VR** = client Unity, **BE** = backend, **DB** = dashboard. È una guida per lo sviluppo, non fa parte della specifica consegnata.

| ID | Area | Requisito | Origine | Componente |
|---|---|---|---|---|
| RF-1 | Scenario | Proporre uno scenario decisionale di sicurezza in un ambiente 3D immersivo, con un obiettivo di apprendimento dichiarato. | RU-1 | VR |
| RF-2 | Scenario | Mostrare le conseguenze simulate di ogni scelta. | RU-2 | VR |
| RF-3 | Scenario | Consentire di ripetere lo scenario concluso senza limite di tentativi. | RU-1 | VR |
| RF-4 | Scenario | Conservare lo storico dei tentativi di ogni partecipante. | RU-5 | BE |
| RF-5 | Gamification | Suddividere lo scenario in obiettivi intermedi e mostrare quelli completati. | RU-3 | VR |
| RF-6 | Gamification | Assegnare punti a ogni azione corretta. | RU-3 | VR |
| RF-7 | Gamification | Assegnare un livello in base ai punti accumulati. | RU-3 | VR |
| RF-8 | Gamification | **Non** usare punti o livello per decidere l'esito. | SdA R1 | VR, BE |
| RF-9 | Proiezione | Consentire al formatore di avviare la proiezione della vista del partecipante su proiettore o schermo. | RU-4 | VR |
| RF-10 | Proiezione | Proporre una fase di familiarizzazione con i comandi prima dello scenario. | Partecipante | VR |
| RF-11 | Tracciamento | Associare ogni sessione a un partecipante identificato dal codice del suo account (RF-20), scelto dal formatore alla creazione della sessione; fa eccezione la sessione con ospite (RF-38). | RU-5 | BE, DB |
| RF-12 | Tracciamento | Registrare per ogni sessione gli eventi rilevanti (inizio e fine scenario, scelta effettuata, errore, violazione della distanza di sicurezza), ciascuno con data e ora. | RU-5, SdA R3, R6 | VR → BE |
| RF-13 | Tracciamento | Calcolare numero di errori, tempo di completamento e rispetto della sequenza di sicurezza prevista. | SdA R3 | VR |
| RF-14 | Tracciamento | Assegnare l'esito «superato» o «non superato» confrontando gli indicatori di RF-13 con i criteri dello scenario. | RU-5 | VR |
| RF-15 | Tracciamento | Inviare i risultati di ogni sessione a un sistema esterno di tracciamento in formato xAPI, con il partecipante identificato dal suo codice, l'esito (superato o non superato) e il punteggio. xAPI è uno dei formati di uscita (vedi anche RF-19, RF-29, RF-30). | RU-7, SdA R2 | BE |
| RF-16 | Dashboard | Mostrare, durante la sessione, scenario in corso, tempo trascorso, errori commessi e punti ottenuti. | RU-4, SdA R8 | DB |
| RF-17 | Dashboard | Mostrare per ogni proprio partecipante, nella sua scheda, esito, punteggio, livello ed errori di ogni prova e gli errori da rivedere insieme. | RU-5 | DB |
| RF-18 | Dashboard | Mostrare gli errori più frequenti tra tutte le sessioni dello scenario. | RU-5 | BE, DB |
| RF-19 | Dashboard | Consentire di scaricare il report di una sessione in PDF. | RU-5 | BE, DB |
| RF-20 | Account | Consentire al formatore di registrare un partecipante con nome, cognome e codice partecipante, senza email, per avviare subito una sessione; se il formatore indica anche l'email, il partecipante riceve un invito per accedere alla dashboard (RF-21). Nome e cognome si possono correggere in seguito, dal formatore o dallo studente stesso; il codice no. Non è prevista la registrazione libera. | RU-8 | BE, DB |
| RF-21 | Account | Consentire al partecipante autenticato di consultare solo i propri tentativi, con esito, punti, livello ed errori. | RU-8 | BE, DB |
| RF-22 | Account | Limitare ogni formatore ai propri studenti (quelli che ha registrato o invitato) e alle proprie sessioni, più studenti e risultati delle classi in cui un collega lo ha aggiunto (RF-46); consentire all'amministratore di vedere tutto. Gli errori più frequenti (RF-18) restano calcolati su tutte le sessioni, ma come soli conteggi. | RU-5 | BE, DB |
| RF-23 | Tracciamento | Chiudere una sessione quando il formatore lo chiede oppure automaticamente dopo 30 minuti senza attività (nessun evento ricevuto dal visore e nessun abbinamento). Una sessione chiusa non si riapre. | RU-4, RU-5 | BE, DB |
| RF-24 | Studio | Mostrare al partecipante le lezioni dello scenario, ciascuna con domande di autoverifica e la spiegazione della risposta, e registrare quali lezioni ha completato e con quante risposte giuste. Lezioni e domande sono dati dello scenario, non codice. | RU-9 | BE, DB |
| RF-25 | Studio | Dopo un tentativo, proporre al partecipante il ripasso delle lezioni collegate agli errori che ha commesso. | RU-9, RU-2 | DB |
| RF-26 | Studio | Mostrare al partecipante il proprio avanzamento nello studio (lezioni completate e risposte giuste). Il formatore non lo vede: le lezioni sono facoltative e di supporto. | RU-5, RU-9 | BE, DB |
| RF-27 | Dashboard | Mostrare al formatore e al partecipante la linea del tempo di un tentativo: eventi in ordine, con il momento in cui sono avvenuti e gli errori evidenziati. | RU-5, RU-8 | DB |
| RF-28 | Proiezione | *Eliminato il 21/12/2026.* In aula si proietta solo quello che vede chi indossa il visore (RF-9), a cura del client VR; la dashboard non ha più una vista da proiettare. | RU-4 | — |
| RF-29 | Dashboard | Consentire di scaricare in CSV (apribile con Excel) i tentativi dei propri partecipanti. | RU-5, RU-7 | DB |
| RF-30 | Dashboard | Consentire di scaricare un riepilogo PDF per un gruppo di partecipanti (una classe, oppure tutte le classi con quanti hanno superato in ognuna) in un periodo, da allegare al fascicolo del corso: esiti ed errori più frequenti del gruppo. | RU-5, RU-7 | DB |
| RF-31 | Account | Consentire al formatore di creare classi, ciascuna con un nome e uno scenario, e di iscrivervi i propri partecipanti (anche a più classi); legare una sessione a una classe; filtrare per classe studenti, sessioni e riepilogo (RF-30); archiviare una classe ed eliminare una classe archiviata, lasciando studenti e sessioni (senza classe); scegliere colore e disegno della copertina, oppure una propria immagine. Il partecipante vede il materiale di studio delle proprie classi. | RU-5, RU-9 | BE, DB |
| RF-32 | Corsi | Gestire i corsi come modelli caricati nel database (titolo, livello, ore, scenario, lezioni da fare prima e dopo l'aula, moduli VR); consentire al formatore di scegliere il corso quando crea una classe; mostrare a formatore e partecipante solo le lezioni del corso della classe. | RU-5, RU-9, RU-6 | BE, DB |
| RF-33 | Corsi | Proporre al partecipante, prima del corso, un quiz d'ingresso sulle lezioni del corso, con la correzione e la spiegazione di ogni risposta; mostrare al formatore quanti hanno fatto il quiz e gli argomenti deboli della classe secondo il quiz, senza classifiche. | RU-5, RU-9 | BE, DB |
| RF-34 | Corsi | Consentire al formatore di indicare gli incontri in aula della classe (data, luogo, tipo); mostrare al partecipante il percorso a tappe Prima (quiz e lezioni), In aula (incontri e simulazioni), Dopo (ripasso e approfondimento). | RU-5, RU-9 | BE, DB |
| RF-35 | Account | Consentire all'amministratore di creare dalla dashboard gli account di formatori e amministratori (nome, email, password iniziale o invito via email) e gli account dei partecipanti assegnandoli a un formatore; il formatore crea solo partecipanti per sé. La password iniziale ha almeno 8 caratteri. | RU-5 | BE |
| RF-36 | Account | Gestire gli enti clienti (es. Poliba): l'amministratore crea un ente, sceglie quali corsi offre tra quelli comuni e assegna i formatori all'ente; studenti, classi e sessioni stanno nell'ente del loro formatore. L'amministratore sceglie l'ente in alto e vede classi, studenti, formatori e riepilogo solo di quell'ente; il formatore crea classi solo con i corsi del suo ente. | RU-5 | BE, DB |
| RF-37 | Scenario | Consentire al formatore, quando crea la sessione e genera il codice del visore, di scegliere una situazione dello scenario tra quelle elencate nel catalogo (es. ciabatta sovraccarica sotto il banco) oppure "Casuale", estratta subito dal backend e mostrata al formatore; il visore riceve la situazione con l'abbinamento, a ogni tentativo sceglie una variante (es. quale banco) e comunica situazione e variante giocate, che la dashboard mostra. | RU-5 | VR, BE, DB |
| RF-38 | Tracciamento | Consentire al formatore di creare una sessione per un ospite senza account (es. una demo): la sessione si segue dal vivo e nella sua pagina, ma non entra in classi, risultati, riepiloghi né statement xAPI, e l'accettazione dell'informativa nel visore non viene salvata. | RU-5 | BE, DB |
| RF-39 | Scenario | Proporre, nelle sessioni di una classe, solo le situazioni previste dai moduli VR del corso della classe (un modulo può elencarle; se non le elenca valgono tutte quelle del catalogo); "Casuale" estrae solo tra quelle. Il formatore non le sceglie a mano: le decide il corso. | RU-5 | BE, DB |
| RF-40 | Account | Consentire a formatore e amministratore di cambiare la propria password dalle Impostazioni: la password attuale viene controllata prima di accettare quella nuova, che ha almeno 8 caratteri. | RU-5 | BE |
| RF-41 | Corsi | Mostrare al formatore un calendario degli incontri di tutte le sue classi non archiviate, per mese e come elenco per giorno, filtrabile per classe; da lì il formatore aggiunge, modifica ed elimina un incontro (data, ora, luogo, tipo, nota). | RU-5 | BE, DB |
| RF-42 | Corsi | Consentire al formatore di scrivere annunci nella bacheca della classe: avviso, nuovo incontro (che crea l'incontro di RF-34) e lezione consigliata, che resta facoltativa. Gli studenti iscritti li leggono; nessuno li modifica; il formatore li elimina, e l'annuncio di un incontro si elimina insieme all'incontro dopo una conferma. In una classe archiviata non si scrivono annunci. | RU-5 | BE, DB |
| RF-43 | Gamification | Mostrare allo studente, nella pagina della classe, i traguardi raggiunti e quelli ancora da ottenere (preparazione nelle lezioni, quiz d'ingresso, prova superata, tutti gli obiettivi, prova senza errori, ripasso dopo una prova), calcolati dai dati già registrati. I traguardi non decidono l'esito (RF-8), non si confrontano tra studenti e non compaiono nel profilo. | RU-3 | BE |
| RF-44 | Corsi | Mostrare a formatori e studenti, nella scheda Partecipanti della classe, chi c'è. Allo studente: i formatori, con ente e contatti se scritti (RF-45), e i compagni iscritti con solo nome e cognome; mai codici partecipante né risultati degli altri. | RU-8 | BE, DB |
| RF-45 | Account | Consentire al formatore di scrivere, modificare e togliere una breve descrizione (massimo 280 caratteri) e un'email di contatto, facoltative e diverse dall'email di accesso; le vedono chi è nelle sue classi e l'amministratore. | RU-5, RU-8 | BE, DB |
| RF-46 | Account | Consentire al formatore principale di una classe di aggiungere e togliere altri formatori dello stesso ente. Il formatore aggiunto gestisce incontri e annunci e vede studenti e risultati solo di quella classe; non iscrive studenti, non avvia né chiude le sessioni del principale, non archivia né elimina la classe; può uscirne da solo. Chi cambia ente esce dalle classi condivise. | RU-5 | BE, DB |
| RF-47 | Corsi | Consentire al formatore principale di accendere e spegnere, per tutta la classe, l'allenamento nel browser (all'inizio spento). Lo studente lo vede solo se è acceso in una sua classe non archiviata e se la versione browser dello scenario è pubblicata. L'allenamento non è una prova: non ha esito e non entra nei risultati (RF-8). | RU-3, RU-5 | BE, DB |
| RF-48 | Scenario | Offrire una modalità guidata dello stesso scenario: un cartello alla volta dice che cosa fare e perché, l'oggetto da usare è evidenziato, l'aiuto cresce se il partecipante si blocca, il fuoco non cresce e i gesti molto pericolosi vengono fermati e spiegati. Senza voce, quiz, punti o esito. A fine partita il partecipante può provare da solo con lo stesso codice. | RU-1, RU-9 | VR |
| RF-49 | Scenario | Consentire al formatore, quando crea la sessione, di scegliere se si comincia con la guida o da soli; per chi non ha mai fatto una prova la guida è già scelta. | RU-5 | BE, DB |
| RF-50 | Tracciamento | Registrare i tentativi guidati con gli aiuti ricevuti e mostrarli a formatore e partecipante, senza esito e fuori da percentuali di superamento, errori più frequenti, report, traguardi. Al sistema esterno arrivano come completati, mai come superati. | RU-5, RU-8 | VR, BE, DB |

## Requisiti non funzionali
| ID | Caratteristica (ISO 25010) | Requisito | Fonte |
|---|---|---|---|
| RNF-1 | Idoneità funzionale | Gli esiti calcolati devono coincidere con il calcolo manuale su 10 sessioni di prova. | Ente |
| RNF-2 | Efficienza prestazionale | Il client deve mantenere almeno 72 fps per il 95% della durata dello scenario. | Partecipante |
| RNF-3 | Efficienza prestazionale | Feedback visivo o sonoro entro 1 s da ogni scelta. | Partecipante |
| RNF-4 | Efficienza prestazionale | La dashboard deve mostrare un evento entro 3 s dal momento in cui si verifica. | Formatore |
| RNF-5 | Compatibilità | I risultati inviati devono rispettare il profilo xAPI per i serious game (xAPI-SG). | Amm. IT, SdA R2 |
| RNF-6 | Compatibilità | Il client deve funzionare su un visore standalone, senza computer. | Ente |
| RNF-7 | Capacità di interazione | Lo scenario si svolge solo con i controller del visore, senza tastiera né mouse. | Partecipante |
| RNF-8 | Capacità di interazione | La vista in tempo reale di una sessione si raggiunge in non più di 3 clic dalla pagina iniziale della dashboard. | Formatore |
| RNF-9 | Affidabilità | Se cade la connessione durante una sessione, il sistema conserva tutti gli eventi e li invia al ripristino, senza perdite in 10 prove. | Formatore |
| RNF-10 | Sicurezza informatica | Accesso alla dashboard solo a utenti autenticati (formatori e partecipanti). | Amm. IT |
| RNF-11 | Sicurezza informatica | Accesso a ogni funzione limitato ai ruoli autorizzati (partecipante, formatore, amministratore). | Amm. IT |
| RNF-12 | Sicurezza informatica | Dati personali cifrati durante la trasmissione. | Amm. IT, Privacy |
| RNF-13 | Sicurezza informatica | **Non** memorizzare i movimenti continui di testa, mani e sguardo. | Privacy, SdA R6 |
| RNF-14 | Manutenibilità | Un nuovo scenario si aggiunge senza modificare tracciamento, valutazione e dashboard. | Ente, SdA R2 |
| RNF-15 | Manutenibilità | I criteri di superamento si modificano senza toccare il contenuto dello scenario. | Ente, SdA R2 |
| RNF-16 | Safety | La sessione si interrompe entro 1 s dal comando di interruzione del partecipante, disponibile in ogni momento. | Partecipante |
| RNF-17 | Safety | Nei contenuti visivi non più di 3 lampeggiamenti al secondo. | Partecipante |
| RNF-18 | Vincoli esterni | Mostrare l'informativa sul trattamento dei dati e registrarne l'accettazione prima del primo utilizzo: una volta per partecipante, di nuovo se cambia la versione dell'informativa. | Privacy, GDPR |
| RNF-19 | Sicurezza informatica | Email, nome e cognome del partecipante restano nel backend e nella dashboard: non compaiono negli eventi, nel visore né nei dati inviati al sistema esterno, dove si usa solo il codice partecipante. | Privacy, GDPR |

## Vincoli che pesano sul codice
- **RF-8**: l'esito dipende solo dagli indicatori di RF-13. Punti e livello non entrano mai nel calcolo dell'esito.
- **RF-12 + RNF-13**: si inviano solo eventi discreti, mai uno per frame o flussi continui di posizione e sguardo.
- **RNF-9**: il client mette gli eventi in coda e li reinvia al ripristino della connessione, senza duplicarli.
- **RNF-14 + RNF-15**: tracciamento, valutazione e dashboard non contengono logica specifica dello scenario incendio; i criteri di superamento sono dati di configurazione, non codice.
- **RNF-11 + RF-21 + RF-22**: le regole di accesso stanno nel database (RLS): il partecipante legge solo le proprie righe, il formatore quelle dei propri studenti e delle proprie sessioni, l'amministratore tutte.
- **RNF-19**: l'email del partecipante vive solo nel sistema di autenticazione (il formatore può scrivere una propria email di contatto, RF-45); ovunque altrove il partecipante è il suo codice.
- Il formato degli eventi VR → backend e la mappatura in xAPI sono definiti in `docs/eventi-xapi.md`.

## Prove di verifica
Gli ID P-n sono aggiunti qui per comodità; nella specifica le prove non sono numerate.

| ID | Prova | Metodo | Requisiti | Criterio di superamento |
|---|---|---|---|---|
| P-1 | Esecuzione dello scenario davanti al formatore | Dimostrazione | RF-1, RF-2, RF-3, RF-5, RF-9, RF-10, RNF-7, RNF-18 | Ogni funzione è mostrata funzionante, lo scenario si svolge solo con i controller e l'informativa compare al primo accesso. |
| P-2 | Sessioni di prova con risultati attesi noti | Test | RF-4, RF-6, RF-7, RF-11, RF-12, RF-13, RF-14, RF-23 | Eventi, indicatori, punti, livello ed esiti coincidono con i valori attesi. |
| P-3 | Dashboard | Test, dimostrazione | RF-16, RF-17, RF-18, RF-19, RF-21, RF-27, RF-29, RF-30, RNF-8 | Dati attesi in tempo reale, vista live in non più di 3 clic, linea del tempo coerente con gli eventi, report PDF e CSV scaricati; il partecipante vede i propri tentativi. |
| P-12 | Corsi | Test, dimostrazione | RF-32, RF-33, RF-34 | Il formatore crea una classe del livello 2 e ne aggiunge l'incontro; lo studente vede solo le 11 lezioni del livello 2, fa il quiz d'ingresso e vede il percorso a tappe; il formatore vede chi è preparato e gli argomenti deboli; il database conta le risposte giuste del quiz. |
| P-13 | Enti | Test, dimostrazione | RF-36 | L'amministratore crea l'ente Poliba con i corsi di livello 1 e 2 e gli assegna un formatore; scegliendo Poliba vede solo le classi e gli studenti di quel formatore; il formatore non può creare una classe di livello 3 e vede solo il proprio ente. |
| P-11 | Area di studio e classi | Test, dimostrazione | RF-24, RF-25, RF-26, RF-31 | Il partecipante completa una lezione con le domande e vede il ripasso degli errori del proprio tentativo; il formatore non vede l'avanzamento nelle lezioni; un formatore crea una classe, iscrive solo i propri studenti e ne vede il riepilogo; lo studente vede il materiale delle proprie classi. |
| P-4 | Invio a un sistema di tracciamento di prova | Test | RF-15, RNF-5 | I risultati arrivano al sistema di prova in formato xAPI. |
| P-5 | Misure di prestazione | Test | RNF-2, RNF-3, RNF-4 | Soglie rispettate durante lo scenario e sulla dashboard. |
| P-6 | Affidabilità e accesso | Test | RF-20, RF-21, RF-22, RF-35, RNF-9, RNF-10, RNF-11 | Nessuna perdita di eventi in 10 prove; accessi consentiti solo ai ruoli previsti; un partecipante non vede i dati di un altro; un formatore non vede studenti e sessioni di un altro, salvo quelli delle classi condivise (RF-46); l'amministratore vede tutto; solo formatore e amministratore creano account partecipante, solo l'amministratore crea formatori e amministratori. |
| P-7 | Compatibilità con il visore | Test | RNF-6 | Il client si installa e funziona sul visore senza computer. |
| P-8 | Interruzione sul visore | Test | RNF-16 | La sessione si interrompe entro 1 s dal comando. |
| P-9 | Controllo di dati e contenuti | Ispezione | RNF-12, RNF-13, RNF-17, RNF-19 | Trasmissione cifrata, nessun movimento continuo nei dati salvati, nessuna email di partecipanti fuori dal sistema di autenticazione, nessun nome o cognome negli eventi, nel visore e negli statement xAPI, non più di 3 lampeggiamenti al secondo. |
| P-14 | Situazione della sessione | Test, dimostrazione | RF-37 | Il formatore crea una sessione con una situazione scelta e una con "Casuale"; la seconda riceve subito una situazione del catalogo, mostrata nella pagina della sessione; il visore abbinato riceve la situazione giusta; il tentativo registra situazione e variante giocate; una situazione che non è nel catalogo viene rifiutata. |
| P-15 | Sessione con ospite | Test, dimostrazione | RF-38 | Il formatore crea una sessione "Ospite", la abbina e la gioca con il visore finto: la vede dal vivo, gli eventi sono salvati ma nessuno statement entra nella coda xAPI; un ospite con una classe viene rifiutato; un altro formatore non vede la sessione. |
| P-16 | Situazioni dal corso | Test, dimostrazione | RF-39 | Una classe il cui corso prevede una sola situazione: in Nuova sessione compare solo quella; "Casuale" estrae sempre quella; un'altra situazione viene rifiutata; con un corso che non elenca situazioni sono ammesse tutte. |
| P-17 | Cambio password | Test, dimostrazione | RF-40 | Con la password attuale sbagliata il cambio viene rifiutato e la vecchia resta valida; con quella giusta la nuova funziona al login successivo e la vecchia no; una nuova password di meno di 8 caratteri viene rifiutata dalla pagina e dal sistema di autenticazione. |
| P-18 | Calendario | Test, dimostrazione | RF-41, RF-34 | Il formatore aggiunge un incontro dal calendario e lo ritrova nel mese giusto all'ora giusta; lo modifica spostandolo di giorno e di classe; lo elimina dopo la conferma; gli incontri di una classe archiviata non compaiono; un altro formatore non vede, non modifica e non elimina gli incontri. |
| P-19 | Annunci | Test, dimostrazione | RF-42, RF-34, RF-22 | Il formatore pubblica un avviso, un incontro e una lezione consigliata; lo studente iscritto li legge, chi non è iscritto e gli altri formatori no; l'incontro compare nel Calendario; eliminando l'annuncio dell'incontro sparisce anche l'incontro. |
| P-20 | Traguardi | Test, dimostrazione | RF-43, RF-8 | Dopo una prova superata senza errori lo studente vede i traguardi "superata" e "zero errori" con la data; quelli non ottenuti compaiono come da ottenere; l'esito della prova non cambia in base ai traguardi. |
| P-21 | Partecipanti | Test, dimostrazione | RF-44, RNF-11, RNF-19 | Lo studente iscritto vede nome e cognome del formatore e dei compagni, e "Tu" accanto al proprio; non vede codici né risultati dei compagni; chi non è iscritto alla classe e gli altri formatori non vedono l'elenco. |
| P-22 | Contatti del formatore | Test, dimostrazione | RF-45, RNF-11, RNF-19 | Il formatore salva descrizione ed email e le rilegge; il suo studente le vede in Partecipanti, un formatore estraneo no; un'email scritta male non si salva; uno studente non può averne una. |
| P-23 | Più formatori | Test, dimostrazione | RF-46, RF-22, RNF-11 | Il principale aggiunge un collega dello stesso ente e non uno di un altro ente; il collega aggiunge un incontro e un annuncio e vede i risultati della classe condivisa, non le altre classi e sessioni degli stessi studenti; non archivia, non elimina e non iscrive studenti; tolto dalla classe, non la vede più. |
| P-24 | Allenamento nel browser | Test, dimostrazione | RF-47, RF-8, RNF-14 | Con l'allenamento spento lo studente non lo vede e non può leggerne l'indirizzo; acceso, lo apre; chi non è nella classe no; un altro formatore non può accenderlo; pubblicare la versione browser di uno scenario non richiede modifiche al codice. |
| P-25 | Modalità guidata nel visore | Test, dimostrazione | RF-48, RNF-16, RNF-17 | Ogni incendio si completa seguendo solo i cartelli; fermandosi compaiono i tre aiuti; schiuma con la corrente e montacarichi vengono fermati; «Prova da solo» parte senza un codice nuovo; nella partita normale non compare nessun cartello. |
| P-26 | Guida nei risultati | Test, dimostrazione | RF-49, RF-50, RF-8 | La guida è già scelta per chi non ha mai giocato; un tentativo guidato si vede dal vivo con gli aiuti, non ha esito e non cambia percentuali, errori frequenti e traguardi; una prova superata da soli sì; all'LRS non arriva nessun `passed` o `failed`. |
| P-10 | Analisi di dati e progetto | Analisi | RF-8, RNF-1, RNF-14, RNF-15 | L'esito non dipende da punti o livello, coincide con il calcolo manuale su 10 sessioni, scenario e criteri sono separati da tracciamento, valutazione e dashboard. |

Le prove si svolgono sul prototipo dell'MVP, senza utenti esterni al gruppo; quelle di affidabilità si ripetono 10 volte.

## Ipotesi e dipendenze
- A1. In aula ci sono un proiettore o uno schermo e una rete Wi-Fi.
- A2. Il visore è standalone e lo fornisce il gruppo.
- A3. Un solo partecipante alla volta; il formatore è presente in aula.
- A4. Scenario dimostrativo: emergenza incendio con uso dell'estintore.
- A5. Il sistema è progettato per accogliere altri scenari, ma l'MVP ne include uno solo.
- A6. Il limite dell'area di movimento e l'avviso di prossimità li gestisce il sistema del visore.
- A7. Le soglie numeriche (72 fps, 3 s, 10 sessioni…) sono ipotesi da validare sul prototipo.
- A8. L'email del partecipante è facoltativa: serve solo se deve consultare i propri risultati nella dashboard (RF-20, RF-21).
- D1. È disponibile un sistema di tracciamento di prova (LRS) che riceve i risultati in xAPI: in locale SQL LRS di Yet Analytics (Docker), online LRS.io di Veracity, piano gratuito.
- D2. I contenuti normativi e procedurali dello scenario li fornisce un esperto di sicurezza.

## Glossario
- **Scenario**: situazione simulata in cui il partecipante prende decisioni di sicurezza.
- **Obiettivo intermedio**: tappa dello scenario (es. raggiungere l'estintore).
- **Corso**: modello di formazione (es. "Addetto antincendio, livello 2") con le sue lezioni, il quiz d'ingresso e i moduli VR; caricato come dato, non modificabile dalla dashboard (RF-32).
- **Incontro**: giornata in aula di una classe, con data, luogo e tipo (RF-34).
- **Classe**: gruppo di partecipanti di un formatore che segue uno scenario (es. i magazzinieri di un'azienda in un mese); un partecipante può stare in più classi (RF-31).
- **Lezione**: unità di studio dello scenario, con testo e domande di autoverifica; può essere da fare prima del visore o di ripasso (RF-24).
- **Indicatori**: numero di errori, tempo di completamento, rispetto della sequenza di sicurezza (RF-13).
- **LRS**: sistema che riceve e conserva i dati di apprendimento in formato xAPI.
- **xAPI / xAPI-SG**: formato standard per registrare le attività di apprendimento / suo profilo per i serious game.
- **SdA R1–R8**: requisiti emersi dallo Stato dell'arte.

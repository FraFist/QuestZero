# QuestZero · Revisione 06 | 18 dicembre 2026

**Esito** — Prototipo geometrico verificato nelle condizioni sotto indicate. Nessuna attestazione di conformità o approvazione per l’addestramento. Le scelte di progetto descrivono un magazzino fittizio.

## Come leggere la consegna
Le tre pagine del file Draw.io corrispondono alle immagini 0 (terra), 1 (soppalco) e 2 (piazzale). Origine nell’angolo nord-ovest dell’edificio. Coordinate in metri, x verso est e d verso sud. In Unity usare (x, quota, −d). La tavola esterna è a scala diversa. Le etichette delle attrezzature sono simboliche.

Rispetto alla Rev. 05 si aggiungono U7, ante, appoggi di ingombro, barriere, linee di arresto e percorsi esterni fino a PR. La ricarica ha due accessi pedonali a nord e un varco per i mezzi a sud. U6 e U7 condividono la stessa facciata. Un evento comune potrebbe comprometterle entrambe. Il modello non li considera accessi protetti. La collocazione di PR è una scelta scenica.

## Quote per il prototipo
- Terra 34,80 × 34,80 m, ossia 1.211,04 m². Soppalco a +4,08 m con superficie disegnata di 313,60 m² al netto dei fori. Pianta superiore composta da ovest x 0–17,5 e d 0–12,5, est x 29,6–34,8 e d 0–12,5, ponte x 17,5–29,6 e d 8–12,5.
- SC1 x 4,3–5,8 e SC2 x 30,5–32. Entrambe tra d 2 e 10,2. Salita verso nord. Due rampe, ciascuna con 12 alzate da 17 cm e 11 pedate da 30 cm. Ripiano intermedio lungo 1,60 m. In Unity riservare spazio supplementare per cosciali, corrimano e parapetti. Evitare il passaggio sotto le scale.
- Ipotesi verticali per la scena. Intradosso copertura a 8,50 m, 4,42 m sopra il piano superiore. Ingombro massimo ipotizzato di solaio, travi e impianti 0,65 m. Sotto il ponte restano 3,43 m, con 0,98 m di margine rispetto a una sagoma alta 2,45 m. Semplice differenza fra quote ipotetiche. Verificare anche la luce dei portoni e le quote effettive.
- 14 ingombri da 40 × 40 cm. Corretto un conflitto da 5 cm con una barriera. Nessun dimensionamento strutturale. Mantenere l’area merci esterna separata dai raccordi a sud.

## Prove ripetute sulla versione consegnata

| Prova | Risultato e limite |
|---|---|
| Percorsi | Griglia da 5 cm, 4 direzioni, raggi virtuali 35 e 45 cm. 12 punti a terra e 4 sul soppalco. Nessun punto campionato isolato da PR. |
| Indisponibilità | 8 stati delle uscite (tutte aperte oppure una fra U1–U7 chiusa) × 3 stati delle scale (entrambe oppure una sola) × 2 raggi. Superate 48 combinazioni. Le due mappe sono collegate logicamente tramite gli sbarchi. Nessuna fisica 3D sulle rampe. |
| Ostacoli | Ostacoli fissi, appoggi, barriere e ante aperte a 90°. Verificati i settori di apertura delle tre ante interne rispetto agli ingombri modellati, esclusi i giunti. Ante esterne considerate aperte su piazzale libero. La fascia x 21,5–26 da d 7 verso sud è esclusa dai test pedonali. |
| Veicolo | Mezzo compatto fittizio senza operatore esterno né carico sporgente, 1,80 × 0,90 m. Disco circoscritto di prova con raggio 1,05 m. Dal portone si segue l’asse x 23,75, poi due archi opposti di raggio 1,50 m e un tratto diritto fino allo stallo. Le altre due postazioni sono occupate. Margini minimi campionati fra disco e ostacoli di circa 48 cm, 100 cm e 66 cm per RC1, RC2 e RC3. Non applicare i risultati a carrelli reali, sterzate tra scaffali, manovre di carico o persone in movimento. |
| File | Tre pagine con identificativi distinti, XML leggibile, larghezze testi e integrità PNG controllate. |

Il test di connettività non misura la lunghezza regolamentare dei percorsi, la larghezza di deflusso, l’indipendenza delle uscite, il comportamento della folla o la propagazione dei fumi. La griglia approssima i bordi. Non sono inclusi gli ingombri fisici dei simboli a parete. L’attraversamento a transito alternato è una proposta da implementare. L’arresto del mezzo va verificato nel motore prima di consentire l’attraversamento. Nessuna prova in Unity o in visore.

## Condizioni per validare i contenuti formativi
1. Definire materiali, masse combustibili, affollamento, persone con necessità specifiche e attività presenti. La superficie supera il limite di 1.000 m² del DM 3 settembre 2021 per il basso rischio. Per la voce 70 del DPR 151/2011 controllare anche la soglia di oltre 5.000 kg di merci e materiali combustibili. Esaminare eventuali altre attività soggette.
2. Far verificare da tecnici competenti carichi, vincoli e fondazioni, protezioni anticaduta, altezza libera, compartimentazione, resistenza al fuoco, esodo, impianti, presidi, illuminazione, segnaletica, fumo e condizioni esterne. Verificare la posizione di PR rispetto a fumo, irraggiamento, capacità e accessi di soccorso.
3. Acquisire dati del mezzo, batteria e caricabatterie, progetto di ventilazione e valutazione del rischio di esplosione. Confermare svolte, spazi di arresto, visibilità e protezioni dei passaggi con mezzo e carico effettivi.
4. Prima di assegnare punteggi agli utenti, far validare dal formatore le scelte di esodo per ogni scenario. Ripetere le verifiche con geometria Unity, porte animate, collisioni, transito alternato, fumo e ostacoli. Evitare di considerare automaticamente corretta la scala più vicina.

## Riproduzione delle prove
Nel pacchetto è incluso verifica_rev06.py. Usare Python 3 con numpy e scipy, eseguire in una cartella di prova con python verifica_rev06.py senza ottimizzazioni. Il programma genera nella sottocartella deliverables il Draw.io e tre SVG e prova la geometria generata. Non legge modifiche manuali al Draw.io. Riportare le modifiche nel generatore per ripetere le prove.

## Fonti
- [Corpo nazionale dei Vigili del Fuoco, Codice di prevenzione incendi, capitolo S.4](https://www.vigilfuoco.it/servizi-le-aziende-e-i-professionisti/prevenzione-incendi/testi-coordinati-di-prevenzione/codice-prevenzione-incendi)
- [DM 3 settembre 2021, allegato I](https://www.vigilfuoco.it/sites/default/files/2024-06/Decreto%20interministeriale%203%20settembre%202021_0.pdf)
- [DPR 151/2011, voce 70](https://www.vigilfuoco.it/sites/default/files/assets/mc/servizi-al-pubblico/prevenzione-incendi/Regolamento%20Prevenzione%20Incendi.v5.1.pdf)
- [INAIL, InforMO, scheda 21 sulla viabilità dei carrelli](https://www.inail.it/content/dam/inail-hub-site/documenti/2024/01/Scheda%2021%20InforMO.pdf)

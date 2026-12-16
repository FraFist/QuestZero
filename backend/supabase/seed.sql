-- Dati di prova SOLO per il database locale: li carica `npx supabase db reset`.
-- Non vengono mai inviati al progetto online (`db push` porta solo le migrazioni).
-- I contenuti reali dello scenario li fornisce l'esperto di sicurezza (D2):
-- questi ID ed etichette sono segnaposto (docs/eventi-xapi.md).

insert into public.privacy_notices (version, content) values
  ('2026-12-01', 'Informativa di prova: testo da sostituire con quello definitivo.');

insert into public.scenarios (scenario_id, version, catalog) values (
  'incendio-magazzino',
  '1.0.0',
  $json$
  {
    "scenarioId": "incendio-magazzino",
    "scenarioVersion": "1.0.0",
    "name": "Emergenza incendio in magazzino",
    "objectives": [
      { "id": "dare-allarme", "label": "Dare l'allarme" },
      { "id": "raggiungere-estintore", "label": "Raggiungere l'estintore" }
    ],
    "choices": [
      { "id": "tipo-estintore", "label": "Scelta dell'estintore", "options": ["acqua", "co2", "polvere"] }
    ],
    "errors": [
      { "code": "estintore-acqua-su-quadro-elettrico", "label": "Acqua su incendio elettrico" }
    ],
    "zones": [
      { "id": "zona-fumo-denso", "label": "Zona di fumo denso" }
    ],
    "passCriteria": { "maxErrors": 2, "maxCompletionTimeMs": 600000, "sequenceRequired": true }
  }
  $json$::jsonb
);

-- Materiale di studio dello scenario (RF-24, RF-25): lezioni e domande di autoverifica.
-- Testi di prova scritti per lo sviluppo: vanno rivisti dall'esperto di sicurezza (D2)
-- prima di usarli con lavoratori veri. Online si pubblica con lo stesso insert.
insert into public.study_materials (scenario_id, version, content) values (
  'incendio-magazzino',
  '1.0.0',
  $json$
{
  "scenarioId": "incendio-magazzino",
  "version": "1.0.0",
  "title": "Emergenza incendio in magazzino: prepararsi e ripassare",
  "lessons": [
    {
      "id": "come-nasce-un-incendio",
      "title": "Come nasce un incendio e le classi di fuoco",
      "phase": "prima",
      "minutes": 5,
      "sections": [
        { "heading": "Il triangolo del fuoco", "text": "Per bruciare servono tre cose insieme: un combustibile (carta, legno, plastica, liquidi), l'ossigeno dell'aria e una fonte di calore (una scintilla, un cortocircuito, una fiamma). Se ne togli una, il fuoco si spegne: ogni estintore lavora togliendo calore, togliendo ossigeno o interrompendo la combustione." },
        { "heading": "Le classi di fuoco", "text": "Gli incendi si dividono in classi secondo ciò che brucia. A: materiali solidi come legno, carta, cartone, tessuti. B: liquidi infiammabili come benzina, solventi, vernici. C: gas infiammabili. D: metalli. F: oli e grassi da cucina. Sull'etichetta di ogni estintore sono indicate le classi su cui si può usare." },
        { "heading": "E gli impianti elettrici?", "text": "Un quadro o un macchinario sotto tensione non è una classe a sé, ma cambia tutto: l'acqua conduce la corrente e chi la usa rischia la folgorazione. Prima si toglie corrente, se si può farlo in sicurezza, e si usa solo un estintore adatto agli apparecchi elettrici." }
      ],
      "errorCodes": [],
      "zoneIds": [],
      "questions": [
        { "id": "q-triangolo", "text": "Quali sono i tre elementi del triangolo del fuoco?", "options": ["Combustibile, ossigeno, calore", "Fumo, fiamma, calore", "Legno, carta, plastica"], "answer": 0, "explanation": "Servono combustibile, ossigeno (comburente) e calore (innesco). Togliendone uno il fuoco si spegne." },
        { "id": "q-classe-cartone", "text": "Brucia una catasta di scatole di cartone. Di che classe è l'incendio?", "options": ["Classe B", "Classe A", "Classe C"], "answer": 1, "explanation": "Cartone, carta e legno sono materiali solidi: classe A." }
      ]
    },
    {
      "id": "scegliere-l-estintore",
      "title": "Scegliere l'estintore giusto",
      "phase": "prima",
      "minutes": 6,
      "sections": [
        { "heading": "Leggi l'etichetta", "text": "Ogni estintore riporta le classi di fuoco su cui funziona e se si può usare su apparecchi sotto tensione. In un magazzino trovi di solito estintori a polvere, a CO2 (anidride carbonica) e a schiuma o acqua." },
        { "heading": "Acqua e schiuma", "text": "Vanno bene sui solidi (classe A). Non si usano mai su quadri elettrici o macchinari sotto tensione: l'acqua conduce la corrente." },
        { "heading": "CO2", "text": "Adatto agli apparecchi elettrici perché non conduce e non lascia residui. Il getto è molto freddo: non toccare il cono di uscita. In un locale piccolo e chiuso riduce l'ossigeno: dopo l'uso esci e fai aerare il locale." },
        { "heading": "Polvere", "text": "È il più versatile (classi A, B, C) e si può usare anche su apparecchi elettrici fino alla tensione indicata. Crea una nube che riduce la visibilità e sporca: tienine conto in un ambiente chiuso." }
      ],
      "errorCodes": ["estintore-acqua-su-quadro-elettrico"],
      "zoneIds": [],
      "questions": [
        { "id": "q-quadro", "text": "Prende fuoco un quadro elettrico. Quale estintore NON devi usare?", "options": ["CO2", "Polvere", "Acqua"], "answer": 2, "explanation": "L'acqua conduce la corrente: su un quadro sotto tensione rischi la folgorazione. Vanno bene CO2 o polvere." },
        { "id": "q-etichetta", "text": "Dove trovi su quali fuochi si può usare un estintore?", "options": ["Sull'etichetta dell'estintore", "Dal colore della bombola", "Lo sa solo l'addetto antincendio"], "answer": 0, "explanation": "Le classi di fuoco e l'uso su apparecchi elettrici sono scritti sull'etichetta. Il colore rosso è uguale per quasi tutti." },
        { "id": "q-co2-chiuso", "text": "Hai usato un estintore a CO2 in uno stanzino chiuso. Cosa fai dopo?", "options": ["Resto dentro a controllare", "Esco e faccio aerare il locale", "Chiudo la porta a chiave"], "answer": 1, "explanation": "La CO2 toglie ossigeno all'aria: in un locale piccolo bisogna uscire e aerare." }
      ]
    },
    {
      "id": "allarme-e-sequenza",
      "title": "Dare l'allarme: la sequenza giusta",
      "phase": "prima",
      "minutes": 4,
      "sections": [
        { "heading": "Prima l'allarme", "text": "Appena vedi un principio d'incendio, dai l'allarme: pulsante di allarme, avviso a voce ai colleghi, chiamata agli addetti antincendio della tua azienda e, se serve, al 112. Anche se pensi di spegnerlo da solo, gli altri devono sapere." },
        { "heading": "Poi valuta", "text": "Intervieni con l'estintore solo se il fuoco è piccolo, se sei formato a farlo e se hai una via di fuga libera alle spalle. Se il fuoco cresce, se c'è molto fumo o se hai dubbi, allontanati e segui il piano di emergenza." },
        { "heading": "Il piano di emergenza", "text": "Ogni luogo di lavoro ha un piano che dice chi fa cosa, quali sono le vie di uscita e dov'è il punto di raccolta. Leggilo prima che serva: durante l'emergenza non c'è tempo." }
      ],
      "errorCodes": [],
      "zoneIds": [],
      "questions": [
        { "id": "q-prima-cosa", "text": "Vedi del fumo uscire da un bancale. Qual è la prima cosa da fare?", "options": ["Prendere subito l'estintore", "Dare l'allarme", "Fotografare per documentare"], "answer": 1, "explanation": "Prima si dà l'allarme, così gli altri sono avvisati e gli addetti possono intervenire. Poi si valuta se agire." },
        { "id": "q-quando-intervenire", "text": "Quando puoi provare a spegnere il fuoco con l'estintore?", "options": ["Sempre, se c'è un estintore vicino", "Solo se il fuoco è piccolo, sei formato e hai una via di fuga alle spalle", "Solo se arrivano i vigili del fuoco"], "answer": 1, "explanation": "Si interviene solo su un principio d'incendio, se si è formati e con una via di fuga libera alle spalle." }
      ]
    },
    {
      "id": "usare-l-estintore",
      "title": "Usare l'estintore in sicurezza",
      "phase": "prima",
      "minutes": 5,
      "sections": [
        { "heading": "I passaggi", "text": "Togli la spina di sicurezza. Impugna la lancia. Avvicinati alla distanza indicata sull'etichetta, di solito pochi metri. Premi la leva e dirigi il getto alla base delle fiamme, non al fumo, muovendolo a ventaglio." },
        { "heading": "Dove metterti", "text": "Tieni sempre la via di fuga alle spalle. All'aperto mettiti con il vento alle spalle. Non avvicinarti troppo: il calore e le fiamme possono raggiungerti, e il getto troppo vicino spande il materiale che brucia." },
        { "heading": "Quando smettere", "text": "Un estintore portatile si svuota in pochi secondi. Se il fuoco non si spegne, non cercare un secondo estintore da solo: allontanati e lascia intervenire gli addetti." }
      ],
      "errorCodes": [],
      "zoneIds": [],
      "questions": [
        { "id": "q-dove-dirigere", "text": "Dove dirigi il getto dell'estintore?", "options": ["Sulla punta delle fiamme", "Nel fumo", "Alla base delle fiamme"], "answer": 2, "explanation": "Il getto va alla base delle fiamme, dove c'è il materiale che brucia." },
        { "id": "q-via-di-fuga", "text": "Dove deve essere la via di fuga mentre usi l'estintore?", "options": ["Alle tue spalle", "Davanti a te, oltre il fuoco", "Non importa"], "answer": 0, "explanation": "La via di fuga va tenuta alle spalle, così puoi allontanarti senza passare vicino al fuoco." }
      ]
    },
    {
      "id": "fumo-e-vie-di-fuga",
      "title": "Fumo, distanze e vie di fuga",
      "phase": "approfondimento",
      "minutes": 4,
      "sections": [
        { "heading": "Il fumo è il pericolo più grande", "text": "Nella maggior parte degli incendi si viene colpiti dal fumo, non dalle fiamme: è caldo, tossico e toglie la visibilità in pochi istanti. Non entrare in una zona di fumo denso." },
        { "heading": "Se devi attraversare il fumo", "text": "Stai basso, dove l'aria è più pulita, copri naso e bocca e segui le pareti verso l'uscita. Chiudi le porte dietro di te per rallentare il fumo." },
        { "heading": "Evacuazione", "text": "Segui la segnaletica verde delle vie di esodo, non usare gli ascensori e raggiungi il punto di raccolta. Non tornare indietro a prendere oggetti." }
      ],
      "errorCodes": [],
      "zoneIds": ["zona-fumo-denso"],
      "questions": [
        { "id": "q-fumo", "text": "Davanti a te c'è una zona di fumo denso. Cosa fai?", "options": ["La attraverso in fretta in piedi", "Non ci entro e cerco un'altra via", "Ci entro per cercare l'estintore"], "answer": 1, "explanation": "Il fumo denso è la prima causa di vittime negli incendi: non ci si entra." },
        { "id": "q-ascensore", "text": "Durante l'evacuazione puoi usare l'ascensore?", "options": ["Sì, se è vicino", "Solo per scendere", "No"], "answer": 2, "explanation": "L'ascensore può bloccarsi o portarti al piano dell'incendio: si usano le scale e le vie di esodo." }
      ]
    }
  ]
}
  $json$::jsonb
);

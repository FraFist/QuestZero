-- Dati di prova SOLO per il database locale: li carica `npx supabase db reset`.
-- Non vengono mai inviati al progetto online (`db push` porta solo le migrazioni).
-- I contenuti reali dello scenario li fornisce l'esperto di sicurezza (D2):
-- questi ID ed etichette sono segnaposto (contratto degli eventi).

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
    "situations": [
      { "id": "ciabatta-imballaggi", "label": "Ciabatta sovraccarica sotto il banco",
        "description": "Una ciabatta surriscaldata incendia uno scatolone nell'area imballaggi." },
      { "id": "quadro-elettrico", "label": "Quadro elettrico in fiamme",
        "description": "Fumo e piccole fiamme escono dal quadro elettrico di una zona." }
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
  '1.2.0',
  $json$
{
  "scenarioId": "incendio-magazzino",
  "version": "1.2.0",
  "title": "Emergenza incendio in magazzino: prepararsi e ripassare",
  "lessons": [
    {
      "id": "come-nasce-un-incendio",
      "title": "Come nasce un incendio e le classi di fuoco",
      "phase": "prima",
      "minutes": 5,
      "description": "Che cosa serve perché un fuoco parta e come si riconoscono le classi di fuoco.",
      "image": "/lezioni/triangolo-del-fuoco.svg",
      "sections": [
        {
          "heading": "Il triangolo del fuoco",
          "text": "Per bruciare servono tre cose insieme: un combustibile (carta, legno, plastica, liquidi), l'ossigeno dell'aria e una fonte di calore (una scintilla, un cortocircuito, una fiamma). Se ne togli una, il fuoco si spegne: ogni estintore lavora togliendo calore, togliendo ossigeno o interrompendo la combustione."
        },
        {
          "heading": "Le classi di fuoco",
          "text": "Gli incendi si dividono in classi secondo ciò che brucia. A: materiali solidi come legno, carta, cartone, tessuti. B: liquidi infiammabili come benzina, solventi, vernici. C: gas infiammabili. D: metalli. F: oli e grassi da cucina. Sull'etichetta di ogni estintore sono indicate le classi su cui si può usare."
        },
        {
          "heading": "E gli impianti elettrici?",
          "text": "Un quadro o un macchinario sotto tensione non è una classe a sé, ma cambia tutto: l'acqua conduce la corrente e chi la usa rischia la folgorazione. Prima si toglie corrente, se si può farlo in sicurezza, e si usa solo un estintore adatto agli apparecchi elettrici."
        }
      ],
      "errorCodes": [],
      "zoneIds": [],
      "questions": [
        {
          "id": "q-triangolo",
          "text": "Quali sono i tre elementi del triangolo del fuoco?",
          "options": [
            "Combustibile, ossigeno, calore",
            "Fumo, fiamma, calore",
            "Legno, carta, plastica"
          ],
          "answer": 0,
          "explanation": "Servono combustibile, ossigeno (comburente) e calore (innesco). Togliendone uno il fuoco si spegne."
        },
        {
          "id": "q-classe-cartone",
          "text": "Brucia una catasta di scatole di cartone. Di che classe è l'incendio?",
          "options": [
            "Classe B",
            "Classe A",
            "Classe C"
          ],
          "answer": 1,
          "explanation": "Cartone, carta e legno sono materiali solidi: classe A."
        }
      ]
    },
    {
      "id": "fumo-gas-e-calore",
      "title": "Fumo, gas e calore: cosa fanno alle persone",
      "phase": "prima",
      "minutes": 5,
      "description": "Perché in un incendio il fumo è più pericoloso delle fiamme e come proteggersi.",
      "image": "/lezioni/fumo.svg",
      "sections": [
        {
          "heading": "Si muore più per il fumo che per le fiamme",
          "text": "In un incendio le persone sono colpite soprattutto dai prodotti della combustione: fumo, gas tossici, calore e mancanza di ossigeno. Il fumo toglie la visibilità in pochi secondi e porta con sé gas che non si vedono e non sempre si sentono."
        },
        {
          "heading": "I gas più pericolosi",
          "text": "Il monossido di carbonio (CO) si forma quando l'ossigeno scarseggia ed è il più pericoloso: blocca il trasporto di ossigeno nel sangue. L'anidride carbonica (CO2) non è tossica ma prende il posto dell'ossigeno: sotto il 17% di ossigeno nell'aria si va in asfissia. Bruciando, alcune plastiche producono gas tossici come l'acido cianidrico e il fosgene."
        },
        {
          "heading": "Il calore",
          "text": "Circa 60 °C è la temperatura massima dell'aria che si può respirare per poco tempo; con l'aria umida di un incendio il limite si abbassa. Il calore irraggiato provoca ustioni anche a distanza dalle fiamme. Per questo nel fumo si sta bassi, dove l'aria è più fresca e pulita, e non si entra in un locale invaso dal fumo."
        }
      ],
      "zoneIds": [
        "zona-fumo-denso"
      ],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-gas-piu-pericoloso",
          "text": "Quale gas dell'incendio è il più pericoloso per il sangue?",
          "options": [
            "Il monossido di carbonio (CO)",
            "Il vapore acqueo",
            "L'azoto"
          ],
          "answer": 0,
          "explanation": "Il CO si lega al sangue al posto dell'ossigeno ed è il gas tossico più diffuso negli incendi."
        },
        {
          "id": "q-stare-bassi",
          "text": "Perché nel fumo conviene stare bassi?",
          "options": [
            "Perché si corre più veloci",
            "Perché vicino al pavimento l'aria è più fresca e respirabile",
            "Perché il fumo va verso il basso"
          ],
          "answer": 1,
          "explanation": "Fumo e gas caldi salgono verso il soffitto: in basso l'aria resta più a lungo respirabile."
        }
      ],
      "draft": true
    },
    {
      "id": "cause-e-prevenzione",
      "title": "Le cause più comuni e come prevenirle",
      "phase": "prima",
      "minutes": 6,
      "description": "Le cause più frequenti in un magazzino e le abitudini che le evitano.",
      "image": "/lezioni/ciabatta.svg",
      "sections": [
        {
          "heading": "Da dove partono gli incendi",
          "text": "Le cause più comuni sono sempre le stesse: impianti e apparecchi elettrici difettosi o sovraccarichi, fonti di calore vicino a materiali combustibili, sigarette, rifiuti e scarti lasciati in giro, lavori con fiamme o scintille, e in qualche caso incendi dolosi."
        },
        {
          "heading": "Le regole di tutti i giorni",
          "text": "Non sovraccaricare le prese multiple e le ciabatte; segnalare cavi rovinati e far fare le riparazioni solo a personale qualificato. Tenere i materiali combustibili lontani da stufe, lampade e quadri elettrici. Fumare solo dove è permesso. Non lasciare rifiuti lungo le vie di esodo. Tenere sgombre le aree poco frequentate, come depositi e scantinati."
        },
        {
          "heading": "Il ruolo dell'addetto",
          "text": "L'addetto antincendio controlla ogni giorno con gli occhi: estintori al loro posto e accessibili, uscite libere, porte tagliafuoco chiuse, nessun materiale ammassato dove non dovrebbe. Quello che non va si segnala e si annota nel registro dei controlli."
        }
      ],
      "zoneIds": [],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-ciabatta",
          "text": "Una ciabatta elettrica alimenta stufetta, bollitore e caricabatterie insieme. Cosa fai?",
          "options": [
            "Niente, se funziona va bene",
            "Segnali il sovraccarico e stacchi gli apparecchi non necessari",
            "Copri la ciabatta per proteggerla"
          ],
          "answer": 1,
          "explanation": "Le prese multiple sovraccaricate si scaldano e sono una delle cause più comuni di incendio."
        },
        {
          "id": "q-rifiuti",
          "text": "Dove NON vanno mai lasciati rifiuti e scatoloni vuoti?",
          "options": [
            "Nei contenitori appositi",
            "Lungo le vie di esodo",
            "Nell'area rifiuti esterna"
          ],
          "answer": 1,
          "explanation": "Lungo corridoi e scale bloccano la fuga e alimentano il fuoco."
        }
      ],
      "draft": true
    },
    {
      "id": "scegliere-l-estintore",
      "title": "Scegliere l'estintore giusto",
      "phase": "prima",
      "minutes": 6,
      "description": "Come leggere l'etichetta e quale estintore usare su ogni tipo di fuoco.",
      "image": "/lezioni/estintore.svg",
      "sections": [
        {
          "heading": "Leggi l'etichetta",
          "text": "Ogni estintore riporta le classi di fuoco su cui funziona e se si può usare su apparecchi sotto tensione. In un magazzino trovi di solito estintori a polvere, a CO2 (anidride carbonica) e a schiuma o acqua."
        },
        {
          "heading": "Acqua e schiuma",
          "text": "Vanno bene sui solidi (classe A). Non si usano mai su quadri elettrici o macchinari sotto tensione: l'acqua conduce la corrente."
        },
        {
          "heading": "CO2",
          "text": "Adatto agli apparecchi elettrici perché non conduce e non lascia residui. Il getto è molto freddo: non toccare il cono di uscita. In un locale piccolo e chiuso riduce l'ossigeno: dopo l'uso esci e fai aerare il locale."
        },
        {
          "heading": "Polvere",
          "text": "È il più versatile (classi A, B, C) e si può usare anche su apparecchi elettrici fino alla tensione indicata. Crea una nube che riduce la visibilità e sporca: tienine conto in un ambiente chiuso."
        }
      ],
      "errorCodes": [
        "estintore-acqua-su-quadro-elettrico"
      ],
      "zoneIds": [],
      "questions": [
        {
          "id": "q-quadro",
          "text": "Prende fuoco un quadro elettrico. Quale estintore NON devi usare?",
          "options": [
            "CO2",
            "Polvere",
            "Acqua"
          ],
          "answer": 2,
          "explanation": "L'acqua conduce la corrente: su un quadro sotto tensione rischi la folgorazione. Vanno bene CO2 o polvere."
        },
        {
          "id": "q-etichetta",
          "text": "Dove trovi su quali fuochi si può usare un estintore?",
          "options": [
            "Sull'etichetta dell'estintore",
            "Dal colore della bombola",
            "Lo sa solo l'addetto antincendio"
          ],
          "answer": 0,
          "explanation": "Le classi di fuoco e l'uso su apparecchi elettrici sono scritti sull'etichetta. Il colore rosso è uguale per quasi tutti."
        },
        {
          "id": "q-co2-chiuso",
          "text": "Hai usato un estintore a CO2 in uno stanzino chiuso. Cosa fai dopo?",
          "options": [
            "Resto dentro a controllare",
            "Esco e faccio aerare il locale",
            "Chiudo la porta a chiave"
          ],
          "answer": 1,
          "explanation": "La CO2 toglie ossigeno all'aria: in un locale piccolo bisogna uscire e aerare."
        }
      ]
    },
    {
      "id": "segnaletica-e-illuminazione",
      "title": "Segnaletica e illuminazione di sicurezza",
      "phase": "prima",
      "minutes": 5,
      "description": "Come trovare uscite, estintori e punti di raccolta anche con poca luce.",
      "image": "/lezioni/segnaletica.svg",
      "sections": [
        {
          "heading": "I colori dei cartelli",
          "text": "I cartelli rossi indicano le attrezzature antincendio: estintori, idranti, pulsanti d'allarme. I cartelli verdi indicano le vie di esodo, le uscite di emergenza e il punto di raccolta. I cartelli gialli avvertono di un pericolo, quelli blu indicano un obbligo, quelli rossi con la barra un divieto."
        },
        {
          "heading": "L'illuminazione di sicurezza",
          "text": "Quando manca la corrente si accendono da sole le lampade di emergenza, alimentate a batteria: illuminano le vie di esodo e i cartelli delle uscite per il tempo necessario a uscire. Una lampada spenta o rotta va segnalata."
        },
        {
          "heading": "Cosa controlla l'addetto",
          "text": "I cartelli devono essere visibili, non coperti da scaffali o merce, e corrispondere a ciò che indicano: un cartello d'estintore senza estintore, o una freccia verso un'uscita chiusa, è un errore da correggere subito."
        }
      ],
      "zoneIds": [],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-colore-uscita",
          "text": "Di che colore è il cartello di un'uscita di emergenza?",
          "options": [
            "Rosso",
            "Verde",
            "Giallo"
          ],
          "answer": 1,
          "explanation": "Il verde indica salvataggio e vie di esodo; il rosso le attrezzature antincendio."
        },
        {
          "id": "q-lampade",
          "text": "A cosa servono le lampade di emergenza?",
          "options": [
            "A illuminare le vie di esodo quando manca la corrente",
            "A segnalare che c'è un incendio",
            "A risparmiare energia di notte"
          ],
          "answer": 0,
          "explanation": "Si accendono da sole senza corrente e illuminano il percorso verso l'uscita."
        }
      ],
      "draft": true
    },
    {
      "id": "allarme-e-sequenza",
      "title": "Dare l'allarme: la sequenza giusta",
      "phase": "prima",
      "minutes": 4,
      "description": "Chi avvisare e in che ordine, prima di provare a spegnere.",
      "image": "/lezioni/allarme.svg",
      "sections": [
        {
          "heading": "Prima l'allarme",
          "text": "Appena vedi un principio d'incendio, dai l'allarme: pulsante di allarme, avviso a voce ai colleghi, chiamata agli addetti antincendio della tua azienda e, se serve, al 112. Anche se pensi di spegnerlo da solo, gli altri devono sapere."
        },
        {
          "heading": "Poi valuta",
          "text": "Intervieni con l'estintore solo se il fuoco è piccolo, se sei formato a farlo e se hai una via di fuga libera alle spalle. Se il fuoco cresce, se c'è molto fumo o se hai dubbi, allontanati e segui il piano di emergenza."
        },
        {
          "heading": "Il piano di emergenza",
          "text": "Ogni luogo di lavoro ha un piano che dice chi fa cosa, quali sono le vie di uscita e dov'è il punto di raccolta. Leggilo prima che serva: durante l'emergenza non c'è tempo."
        }
      ],
      "errorCodes": [],
      "zoneIds": [],
      "questions": [
        {
          "id": "q-prima-cosa",
          "text": "Vedi del fumo uscire da un bancale. Qual è la prima cosa da fare?",
          "options": [
            "Prendere subito l'estintore",
            "Dare l'allarme",
            "Fotografare per documentare"
          ],
          "answer": 1,
          "explanation": "Prima si dà l'allarme, così gli altri sono avvisati e gli addetti possono intervenire. Poi si valuta se agire."
        },
        {
          "id": "q-quando-intervenire",
          "text": "Quando puoi provare a spegnere il fuoco con l'estintore?",
          "options": [
            "Sempre, se c'è un estintore vicino",
            "Solo se il fuoco è piccolo, sei formato e hai una via di fuga alle spalle",
            "Solo se arrivano i vigili del fuoco"
          ],
          "answer": 1,
          "explanation": "Si interviene solo su un principio d'incendio, se si è formati e con una via di fuga libera alle spalle."
        }
      ]
    },
    {
      "id": "usare-l-estintore",
      "title": "Usare l'estintore in sicurezza",
      "phase": "prima",
      "minutes": 5,
      "description": "Come avvicinarsi, dove dirigere il getto e quando allontanarsi.",
      "image": "/lezioni/usare-estintore.svg",
      "sections": [
        {
          "heading": "I passaggi",
          "text": "Togli la spina di sicurezza. Impugna la lancia. Avvicinati alla distanza indicata sull'etichetta, di solito pochi metri. Premi la leva e dirigi il getto alla base delle fiamme, non al fumo, muovendolo a ventaglio."
        },
        {
          "heading": "Dove metterti",
          "text": "Tieni sempre la via di fuga alle spalle. All'aperto mettiti con il vento alle spalle. Non avvicinarti troppo: il calore e le fiamme possono raggiungerti, e il getto troppo vicino spande il materiale che brucia."
        },
        {
          "heading": "Quando smettere",
          "text": "Un estintore portatile si svuota in pochi secondi. Se il fuoco non si spegne, non cercare un secondo estintore da solo: allontanati e lascia intervenire gli addetti."
        }
      ],
      "errorCodes": [],
      "zoneIds": [],
      "questions": [
        {
          "id": "q-dove-dirigere",
          "text": "Dove dirigi il getto dell'estintore?",
          "options": [
            "Sulla punta delle fiamme",
            "Nel fumo",
            "Alla base delle fiamme"
          ],
          "answer": 2,
          "explanation": "Il getto va alla base delle fiamme, dove c'è il materiale che brucia."
        },
        {
          "id": "q-via-di-fuga",
          "text": "Dove deve essere la via di fuga mentre usi l'estintore?",
          "options": [
            "Alle tue spalle",
            "Davanti a te, oltre il fuoco",
            "Non importa"
          ],
          "answer": 0,
          "explanation": "La via di fuga va tenuta alle spalle, così puoi allontanarti senza passare vicino al fuoco."
        }
      ]
    },
    {
      "id": "fumo-e-vie-di-fuga",
      "title": "Fumo, distanze e vie di fuga",
      "phase": "approfondimento",
      "minutes": 4,
      "description": "Perché evitare il fumo, come comportarsi se va attraversato e come uscire.",
      "image": "/lezioni/via-di-fuga.svg",
      "sections": [
        {
          "heading": "Il fumo è il pericolo più grande",
          "text": "Nella maggior parte degli incendi si viene colpiti dal fumo, non dalle fiamme: è caldo, tossico e toglie la visibilità in pochi istanti. Non entrare in una zona di fumo denso."
        },
        {
          "heading": "Se devi attraversare il fumo",
          "text": "Stai basso, dove l'aria è più pulita, copri naso e bocca e segui le pareti verso l'uscita. Chiudi le porte dietro di te per rallentare il fumo."
        },
        {
          "heading": "Evacuazione",
          "text": "Segui la segnaletica verde delle vie di esodo, non usare gli ascensori e raggiungi il punto di raccolta. Non tornare indietro a prendere oggetti."
        }
      ],
      "errorCodes": [],
      "zoneIds": [
        "zona-fumo-denso"
      ],
      "questions": [
        {
          "id": "q-fumo",
          "text": "Davanti a te c'è una zona di fumo denso. Cosa fai?",
          "options": [
            "La attraverso in fretta in piedi",
            "Non ci entro e cerco un'altra via",
            "Ci entro per cercare l'estintore"
          ],
          "answer": 1,
          "explanation": "Il fumo denso è la prima causa di vittime negli incendi: non ci si entra."
        },
        {
          "id": "q-ascensore",
          "text": "Durante l'evacuazione puoi usare l'ascensore?",
          "options": [
            "Sì, se è vicino",
            "Solo per scendere",
            "No"
          ],
          "answer": 2,
          "explanation": "L'ascensore può bloccarsi o portarti al piano dell'incendio: si usano le scale e le vie di esodo."
        }
      ]
    },
    {
      "id": "compartimentazione-e-porte",
      "title": "Compartimentazione, porte tagliafuoco e resistenza al fuoco",
      "phase": "prima",
      "minutes": 6,
      "description": "A cosa servono porte tagliafuoco e compartimenti, e perché non vanno bloccati.",
      "image": "/lezioni/porta-tagliafuoco.svg",
      "sections": [
        {
          "heading": "Protezione passiva",
          "text": "Alcune difese contro l'incendio funzionano da sole, senza che nessuno intervenga: si chiamano protezione passiva. Sono le distanze di sicurezza, i materiali che resistono al fuoco, le vie di uscita e la divisione dell'edificio in compartimenti."
        },
        {
          "heading": "Il compartimento",
          "text": "Un compartimento è una parte dell'edificio chiusa da pareti e solai che resistono al fuoco per un certo tempo. Serve a tenere fuoco e fumo dove sono nati, per dare tempo alle persone di uscire e ai soccorsi di arrivare."
        },
        {
          "heading": "REI e porte tagliafuoco",
          "text": "La sigla REI seguita da un numero (es. REI 60) dice per quanti minuti un elemento mantiene la resistenza meccanica (R), la tenuta a fumi e fiamme (E) e l'isolamento termico (I). Le porte tagliafuoco fanno parte del compartimento: devono restare chiuse o chiudersi da sole in caso d'allarme. Una porta tagliafuoco bloccata aperta con un cuneo o un bancale annulla il compartimento."
        }
      ],
      "zoneIds": [],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-rei",
          "text": "Cosa indica REI 60 su una porta?",
          "options": [
            "Che pesa 60 kg",
            "Che resiste al fuoco per 60 minuti",
            "Che va aperta ogni 60 minuti"
          ],
          "answer": 1,
          "explanation": "Il numero sono i minuti per cui la porta mantiene resistenza, tenuta e isolamento."
        },
        {
          "id": "q-porta-bloccata",
          "text": "Trovi una porta tagliafuoco tenuta aperta da un bancale. Cosa fai?",
          "options": [
            "La lasci così, è più comodo",
            "Togli il bancale e segnali il problema",
            "Aggiungi un secondo bancale"
          ],
          "answer": 1,
          "explanation": "Bloccata aperta non ferma fumo e fiamme: va liberata e il fatto va segnalato."
        }
      ],
      "draft": true
    },
    {
      "id": "idranti-naspi-e-impianti",
      "title": "Idranti, naspi, sprinkler e rivelatori",
      "phase": "prima",
      "minutes": 7,
      "description": "Come funzionano gli impianti fissi e quando si usano idranti e naspi.",
      "image": "/lezioni/idrante.svg",
      "sections": [
        {
          "heading": "La rete idranti",
          "text": "Gli idranti sono attacchi alla rete idrica antincendio, a muro, a colonna o sotto il suolo, con una tubazione flessibile e una lancia. Danno molta acqua e richiedono addestramento: si usano su incendi di materiali solidi, mai su impianti elettrici sotto tensione."
        },
        {
          "heading": "I naspi",
          "text": "Il naspo è una tubazione semirigida avvolta su una bobina, sempre collegata all'acqua: si srotola e si apre la lancia. Ha prestazioni inferiori all'idrante ma è più facile da usare anche per chi è meno esperto."
        },
        {
          "heading": "Impianti automatici",
          "text": "I rivelatori sentono fumo o calore e fanno partire l'allarme. Gli impianti sprinkler spruzzano acqua da soli sulla zona dell'incendio quando la temperatura sale. Gli evacuatori di fumo e calore si aprono sul tetto per far uscire il fumo. Sono protezione attiva: per funzionare vanno controllati e mantenuti."
        }
      ],
      "zoneIds": [],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-naspo",
          "text": "Che differenza c'è tra naspo e idrante?",
          "options": [
            "Il naspo è più facile da usare ma dà meno acqua",
            "Il naspo funziona senza acqua",
            "Nessuna"
          ],
          "answer": 0,
          "explanation": "Il naspo ha prestazioni inferiori ma è pensato anche per chi non è un esperto."
        },
        {
          "id": "q-idrante-elettrico",
          "text": "Puoi usare l'idrante su un quadro elettrico sotto tensione?",
          "options": [
            "Sì",
            "No",
            "Solo se il getto è nebulizzato"
          ],
          "answer": 1,
          "explanation": "L'acqua conduce la corrente: prima si toglie tensione, e sugli impianti elettrici si usano estintori adatti."
        }
      ],
      "draft": true
    },
    {
      "id": "dpi-soccorsi-e-piano",
      "title": "DPI, collaborazione con i Vigili del Fuoco, piano di emergenza",
      "phase": "prima",
      "minutes": 6,
      "description": "Protezioni personali, il piano di emergenza e cosa fare all'arrivo dei Vigili del Fuoco.",
      "image": "/lezioni/casco-e-piano.svg",
      "sections": [
        {
          "heading": "Il piano di emergenza",
          "text": "Ogni azienda ha un piano di emergenza: dice chi fa cosa quando suona l'allarme, quali sono le vie di esodo, dov'è il punto di raccolta e come si chiamano i soccorsi. Gli addetti devono conoscerlo bene, e una volta l'anno si fa una prova di evacuazione."
        },
        {
          "heading": "Quando arrivano i Vigili del Fuoco",
          "text": "Chi chiama il 115 (o il 112) dice con calma dove si trova, cosa brucia, se ci sono persone coinvolte e come arrivare. All'arrivo dei Vigili del Fuoco l'addetto li accoglie, spiega cosa è successo, dove sono il quadro elettrico generale, la valvola del gas e le eventuali sostanze pericolose, e segue le loro indicazioni."
        },
        {
          "heading": "I dispositivi di protezione",
          "text": "Per intervenire su un principio d'incendio l'addetto usa i dispositivi di protezione previsti: guanti, occhiali o visiera, e dove serve indumenti adatti al calore. I DPI proteggono, ma non rendono sicuro entrare nel fumo o in un locale in fiamme."
        }
      ],
      "zoneIds": [],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-chiamata",
          "text": "Chiamando i soccorsi, cosa è più importante dire subito?",
          "options": [
            "Il proprio nome completo e la data di nascita",
            "Dove ci si trova, cosa brucia e se ci sono persone coinvolte",
            "Da quanto tempo si lavora in azienda"
          ],
          "answer": 1,
          "explanation": "Luogo, tipo di incendio e persone coinvolte servono ai soccorsi per partire con i mezzi giusti."
        },
        {
          "id": "q-prova-evacuazione",
          "text": "Ogni quanto si fa la prova di evacuazione?",
          "options": [
            "Almeno una volta l'anno",
            "Ogni dieci anni",
            "Solo dopo un incendio"
          ],
          "answer": 0,
          "explanation": "La prova annuale serve a verificare il piano e ad abituare tutti al percorso."
        }
      ],
      "draft": true
    },
    {
      "id": "liquidi-gas-ed-esplosioni",
      "title": "Liquidi e gas infiammabili, esplosioni, autorespiratori",
      "phase": "approfondimento",
      "minutes": 8,
      "description": "I rischi di liquidi e gas infiammabili e quando serve l'autorespiratore.",
      "image": "/lezioni/gas-e-liquidi.svg",
      "sections": [
        {
          "heading": "Liquidi infiammabili",
          "text": "Un liquido non brucia come liquido: bruciano i vapori che si formano sulla sua superficie. La temperatura di infiammabilità è la più bassa a cui il liquido produce abbastanza vapori da prendere fuoco: la benzina li produce già sotto zero, il gasolio sopra i 60 °C. Più è bassa, più il liquido è pericoloso."
        },
        {
          "heading": "Gas ed esplosioni",
          "text": "Un gas mescolato all'aria brucia o esplode solo dentro il suo campo di infiammabilità, tra un limite inferiore e uno superiore. Un incendio di gas non si spegne finché esce gas: spegnendo la fiamma senza chiudere la valvola, il gas si accumula e può esplodere. Prima si chiude l'alimentazione, poi si spegne."
        },
        {
          "heading": "Autorespiratori",
          "text": "L'autorespiratore è un apparecchio con una bombola d'aria che rende indipendenti dall'aria dell'ambiente. Serve dove il fumo o i gas rendono l'aria irrespirabile; richiede un addestramento specifico ed è previsto nel livello 3."
        }
      ],
      "zoneIds": [],
      "errorCodes": [],
      "questions": [
        {
          "id": "q-vapori",
          "text": "In un liquido infiammabile, cosa brucia davvero?",
          "options": [
            "Il liquido stesso",
            "I vapori sulla sua superficie",
            "Il contenitore"
          ],
          "answer": 1,
          "explanation": "Bruciano i vapori: per questo la temperatura di infiammabilità è il dato più importante."
        },
        {
          "id": "q-fuga-gas",
          "text": "Brucia una fuga di gas da una tubazione. Prima di spegnere la fiamma cosa fai?",
          "options": [
            "Chiudo la valvola del gas",
            "Spengo subito la fiamma",
            "Apro tutte le finestre e aspetto"
          ],
          "answer": 0,
          "explanation": "Spegnendo senza chiudere il gas, questo si accumula e può esplodere."
        }
      ],
      "draft": true
    }
  ]
}
$json$::jsonb
);

-- Corsi per livello (RF-32): quali lezioni si fanno prima e dopo l'aula, quiz d'ingresso
-- (RF-33) e moduli VR. Testi di prova da far rivedere al docente dell'ente.
insert into public.courses (course_id, version, content) values (
  'antincendio-livello-1',
  '1.0.0',
  $json$
{
  "courseId": "antincendio-livello-1",
  "version": "1.0.0",
  "title": "Addetto antincendio, livello 1",
  "level": 1,
  "hours": 4,
  "scenarioId": "incendio-magazzino",
  "description": "Rischio basso: 4 ore in aula, 2 di teoria e 2 di pratica con l'estintore. Prima del corso 7 lezioni brevi a casa.",
  "lessons": [
    {
      "id": "come-nasce-un-incendio",
      "phase": "prima"
    },
    {
      "id": "fumo-gas-e-calore",
      "phase": "prima"
    },
    {
      "id": "cause-e-prevenzione",
      "phase": "prima"
    },
    {
      "id": "scegliere-l-estintore",
      "phase": "prima"
    },
    {
      "id": "segnaletica-e-illuminazione",
      "phase": "prima"
    },
    {
      "id": "allarme-e-sequenza",
      "phase": "prima"
    },
    {
      "id": "usare-l-estintore",
      "phase": "prima"
    }
  ],
  "entryQuiz": [
    {
      "id": "i-triangolo",
      "topic": "come-nasce-un-incendio",
      "text": "Cosa serve perché ci sia un incendio?",
      "options": [
        "Combustibile, ossigeno e una fonte di calore",
        "Solo una fiamma",
        "Legno e vento"
      ],
      "answer": 0,
      "explanation": "È il triangolo del fuoco: togliendo uno dei tre elementi il fuoco si spegne."
    },
    {
      "id": "i-quadro",
      "topic": "scegliere-l-estintore",
      "text": "Su un quadro elettrico in fiamme quale estintore NON si usa?",
      "options": [
        "Ad acqua o a schiuma",
        "A CO2",
        "A polvere"
      ],
      "answer": 0,
      "explanation": "Acqua e schiuma conducono la corrente."
    },
    {
      "id": "i-prima-cosa",
      "topic": "allarme-e-sequenza",
      "text": "Vedi del fumo in magazzino: qual è la prima cosa da fare?",
      "options": [
        "Dare l'allarme",
        "Cercare la causa",
        "Aprire le finestre"
      ],
      "answer": 0,
      "explanation": "Prima l'allarme, poi si valuta se intervenire."
    },
    {
      "id": "i-getto",
      "topic": "usare-l-estintore",
      "text": "Dove si dirige il getto dell'estintore?",
      "options": [
        "Sulla punta delle fiamme",
        "Alla base delle fiamme",
        "Sul fumo"
      ],
      "answer": 1,
      "explanation": "Alla base, dove c'è il materiale che brucia."
    },
    {
      "id": "i-uscita",
      "topic": "segnaletica-e-illuminazione",
      "text": "Di che colore sono i cartelli delle vie di esodo?",
      "options": [
        "Rossi",
        "Verdi",
        "Blu"
      ],
      "answer": 1,
      "explanation": "Verde per salvataggio e vie di esodo."
    }
  ],
  "vrModules": [
    {
      "label": "Tutorial",
      "description": "Afferrare, premere, spostarsi nel visore. Prima di tutto il resto."
    },
    {
      "label": "Emergenza",
      "description": "Principio d'incendio in magazzino, difficoltà facile: allarme, tensione, scelta e uso dell'estintore, evacuazione.",
      "scenarioId": "incendio-magazzino",
      "situations": ["ciabatta-imballaggi"]
    }
  ]
}
  $json$::jsonb
);

insert into public.courses (course_id, version, content) values (
  'antincendio-livello-2',
  '1.0.0',
  $json$
{
  "courseId": "antincendio-livello-2",
  "version": "1.0.0",
  "title": "Addetto antincendio, livello 2",
  "level": 2,
  "hours": 8,
  "scenarioId": "incendio-magazzino",
  "description": "Rischio medio, tipico del magazzino: 8 ore in aula, 5 di teoria e 3 di pratica con estintori, naspi e idranti. Prima del corso 11 lezioni a casa.",
  "lessons": [
    {
      "id": "come-nasce-un-incendio",
      "phase": "prima"
    },
    {
      "id": "fumo-gas-e-calore",
      "phase": "prima"
    },
    {
      "id": "cause-e-prevenzione",
      "phase": "prima"
    },
    {
      "id": "scegliere-l-estintore",
      "phase": "prima"
    },
    {
      "id": "segnaletica-e-illuminazione",
      "phase": "prima"
    },
    {
      "id": "allarme-e-sequenza",
      "phase": "prima"
    },
    {
      "id": "usare-l-estintore",
      "phase": "prima"
    },
    {
      "id": "fumo-e-vie-di-fuga",
      "phase": "prima"
    },
    {
      "id": "compartimentazione-e-porte",
      "phase": "prima"
    },
    {
      "id": "idranti-naspi-e-impianti",
      "phase": "prima"
    },
    {
      "id": "dpi-soccorsi-e-piano",
      "phase": "prima"
    }
  ],
  "entryQuiz": [
    {
      "id": "i-triangolo",
      "topic": "come-nasce-un-incendio",
      "text": "Cosa serve perché ci sia un incendio?",
      "options": [
        "Combustibile, ossigeno e una fonte di calore",
        "Solo una fiamma",
        "Legno e vento"
      ],
      "answer": 0,
      "explanation": "È il triangolo del fuoco: togliendo uno dei tre elementi il fuoco si spegne."
    },
    {
      "id": "i-quadro",
      "topic": "scegliere-l-estintore",
      "text": "Su un quadro elettrico in fiamme quale estintore NON si usa?",
      "options": [
        "Ad acqua o a schiuma",
        "A CO2",
        "A polvere"
      ],
      "answer": 0,
      "explanation": "Acqua e schiuma conducono la corrente."
    },
    {
      "id": "i-prima-cosa",
      "topic": "allarme-e-sequenza",
      "text": "Vedi del fumo in magazzino: qual è la prima cosa da fare?",
      "options": [
        "Dare l'allarme",
        "Cercare la causa",
        "Aprire le finestre"
      ],
      "answer": 0,
      "explanation": "Prima l'allarme, poi si valuta se intervenire."
    },
    {
      "id": "i-getto",
      "topic": "usare-l-estintore",
      "text": "Dove si dirige il getto dell'estintore?",
      "options": [
        "Sulla punta delle fiamme",
        "Alla base delle fiamme",
        "Sul fumo"
      ],
      "answer": 1,
      "explanation": "Alla base, dove c'è il materiale che brucia."
    },
    {
      "id": "i-porta-rei",
      "topic": "compartimentazione-e-porte",
      "text": "Una porta tagliafuoco può restare aperta con un cuneo?",
      "options": [
        "Sì, se si passa spesso",
        "No, deve restare chiusa o chiudersi da sola",
        "Solo d'estate"
      ],
      "answer": 1,
      "explanation": "Bloccata aperta non ferma fumo e fiamme."
    }
  ],
  "vrModules": [
    {
      "label": "Tutorial",
      "description": "Afferrare, premere, spostarsi nel visore. Prima di tutto il resto."
    },
    {
      "label": "Ispezione",
      "description": "Giro del magazzino a caccia di anomalie (in arrivo)."
    },
    {
      "label": "Emergenza",
      "description": "Principio d'incendio in magazzino, difficoltà media: allarme, tensione, scelta e uso dell'estintore, evacuazione.",
      "scenarioId": "incendio-magazzino"
    }
  ]
}
  $json$::jsonb
);

insert into public.courses (course_id, version, content) values (
  'antincendio-livello-3',
  '1.0.0',
  $json$
{
  "courseId": "antincendio-livello-3",
  "version": "1.0.0",
  "title": "Addetto antincendio, livello 3",
  "level": 3,
  "hours": 16,
  "scenarioId": "incendio-magazzino",
  "description": "Rischio alto: 16 ore in più incontri, più 4 ore di ripasso e simulazioni prima dell'esame dei Vigili del Fuoco. Lezioni a casa tra un incontro e l'altro.",
  "lessons": [
    {
      "id": "come-nasce-un-incendio",
      "phase": "prima"
    },
    {
      "id": "fumo-gas-e-calore",
      "phase": "prima"
    },
    {
      "id": "cause-e-prevenzione",
      "phase": "prima"
    },
    {
      "id": "scegliere-l-estintore",
      "phase": "prima"
    },
    {
      "id": "segnaletica-e-illuminazione",
      "phase": "prima"
    },
    {
      "id": "allarme-e-sequenza",
      "phase": "prima"
    },
    {
      "id": "usare-l-estintore",
      "phase": "prima"
    },
    {
      "id": "fumo-e-vie-di-fuga",
      "phase": "prima"
    },
    {
      "id": "compartimentazione-e-porte",
      "phase": "prima"
    },
    {
      "id": "idranti-naspi-e-impianti",
      "phase": "prima"
    },
    {
      "id": "dpi-soccorsi-e-piano",
      "phase": "prima"
    },
    {
      "id": "liquidi-gas-ed-esplosioni",
      "phase": "dopo"
    }
  ],
  "entryQuiz": [
    {
      "id": "i-triangolo",
      "topic": "come-nasce-un-incendio",
      "text": "Cosa serve perché ci sia un incendio?",
      "options": [
        "Combustibile, ossigeno e una fonte di calore",
        "Solo una fiamma",
        "Legno e vento"
      ],
      "answer": 0,
      "explanation": "È il triangolo del fuoco: togliendo uno dei tre elementi il fuoco si spegne."
    },
    {
      "id": "i-quadro",
      "topic": "scegliere-l-estintore",
      "text": "Su un quadro elettrico in fiamme quale estintore NON si usa?",
      "options": [
        "Ad acqua o a schiuma",
        "A CO2",
        "A polvere"
      ],
      "answer": 0,
      "explanation": "Acqua e schiuma conducono la corrente."
    },
    {
      "id": "i-prima-cosa",
      "topic": "allarme-e-sequenza",
      "text": "Vedi del fumo in magazzino: qual è la prima cosa da fare?",
      "options": [
        "Dare l'allarme",
        "Cercare la causa",
        "Aprire le finestre"
      ],
      "answer": 0,
      "explanation": "Prima l'allarme, poi si valuta se intervenire."
    },
    {
      "id": "i-getto",
      "topic": "usare-l-estintore",
      "text": "Dove si dirige il getto dell'estintore?",
      "options": [
        "Sulla punta delle fiamme",
        "Alla base delle fiamme",
        "Sul fumo"
      ],
      "answer": 1,
      "explanation": "Alla base, dove c'è il materiale che brucia."
    },
    {
      "id": "i-fuga-gas",
      "topic": "liquidi-gas-ed-esplosioni",
      "text": "Brucia una fuga di gas: cosa si fa prima di spegnere la fiamma?",
      "options": [
        "Si chiude la valvola del gas",
        "Si spegne subito",
        "Si aspetta i soccorsi senza fare nulla"
      ],
      "answer": 0,
      "explanation": "Senza chiudere il gas, spegnendo si rischia un'esplosione."
    },
    {
      "id": "i-porta-rei",
      "topic": "compartimentazione-e-porte",
      "text": "Una porta tagliafuoco può restare aperta con un cuneo?",
      "options": [
        "Sì, se si passa spesso",
        "No, deve restare chiusa o chiudersi da sola",
        "Solo d'estate"
      ],
      "answer": 1,
      "explanation": "Bloccata aperta non ferma fumo e fiamme."
    }
  ],
  "vrModules": [
    {
      "label": "Tutorial",
      "description": "Afferrare, premere, spostarsi nel visore. Prima di tutto il resto."
    },
    {
      "label": "Ispezione",
      "description": "Giro del magazzino a caccia di anomalie (in arrivo)."
    },
    {
      "label": "Emergenza",
      "description": "Principio d'incendio in magazzino, difficoltà difficile: allarme, tensione, scelta e uso dell'estintore, evacuazione.",
      "scenarioId": "incendio-magazzino"
    },
    {
      "label": "Prova d'esame",
      "description": "La prova dei Vigili del Fuoco: fuoco in vasca, distanza, getto alla base (in arrivo)."
    }
  ]
}
  $json$::jsonb
);


-- Ente di prova (RF-36): Poliba, con i corsi antincendio di livello 1, 2 e 3.
insert into public.organizations (id, name) values
  ('0e000000-0000-4000-8000-000000000001', 'Poliba');
insert into public.organization_courses (organization_id, course_id) values
  ('0e000000-0000-4000-8000-000000000001', 'antincendio-livello-1'),
  ('0e000000-0000-4000-8000-000000000001', 'antincendio-livello-2'),
  ('0e000000-0000-4000-8000-000000000001', 'antincendio-livello-3');

-- GENERATO da scripts/pubblica-scenario.mjs (npm run scenario:sql): non modificare a mano.
-- Pubblica incendio-magazzino 1.3.0, lezioni e corsi restano come sono.
-- Aggiunge soltanto: le versioni già pubblicate restano come sono. Si può rilanciare.

insert into public.scenarios (scenario_id, version, catalog) values
  ('incendio-magazzino', '1.3.0', $json${
  "scenarioId": "incendio-magazzino",
  "scenarioVersion": "1.3.0",
  "name": "Emergenza incendio in magazzino",
  "objectives": [
    {
      "id": "segnalare-multipresa",
      "label": "Staccare la ciabatta sovraccarica"
    },
    {
      "id": "segnalare-rifiuti",
      "label": "Liberare la via di esodo dai rifiuti"
    },
    {
      "id": "segnalare-porta-tagliafuoco",
      "label": "Sbloccare la porta tagliafuoco"
    },
    {
      "id": "segnalare-estintore-coperto",
      "label": "Liberare l'estintore coperto"
    },
    {
      "id": "dare-allarme",
      "label": "Dare l'allarme"
    },
    {
      "id": "chiamare-soccorsi",
      "label": "Chiamare i soccorsi"
    },
    {
      "id": "togliere-tensione",
      "label": "Togliere tensione"
    },
    {
      "id": "raggiungere-estintore",
      "label": "Raggiungere l'estintore o il naspo"
    },
    {
      "id": "preparare-mezzo",
      "label": "Preparare l'estintore o il naspo"
    },
    {
      "id": "spegnere-incendio",
      "label": "Spegnere il principio d'incendio"
    },
    {
      "id": "verificare-spegnimento",
      "label": "Controllare che il fuoco non riparta"
    },
    {
      "id": "assistere-collega",
      "label": "Accompagnare fuori il collega"
    },
    {
      "id": "chiudere-porte",
      "label": "Chiudere la porta tagliafuoco"
    },
    {
      "id": "raggiungere-uscita",
      "label": "Raggiungere l'uscita di emergenza"
    },
    {
      "id": "fare-appello",
      "label": "Fare l'appello al punto di raccolta"
    },
    {
      "id": "informare-vigili-del-fuoco",
      "label": "Dare la planimetria ai Vigili del Fuoco"
    }
  ],
  "choices": [
    {
      "id": "informazioni-chiamata",
      "label": "Dati detti ai soccorsi",
      "options": [
        {
          "id": "indirizzo-e-telefono",
          "label": "Indirizzo e numero di telefono"
        },
        {
          "id": "tipo-emergenza",
          "label": "È un incendio"
        },
        {
          "id": "persone-coinvolte",
          "label": "C'è un collega in difficoltà"
        },
        {
          "id": "reparto-coinvolto",
          "label": "In quale zona del magazzino"
        },
        {
          "id": "stadio-evento",
          "label": "Quanto è esteso il fuoco"
        },
        {
          "id": "materiali-coinvolti",
          "label": "Che materiale sta bruciando"
        }
      ]
    },
    {
      "id": "tipo-estintore",
      "label": "Mezzo usato sul fuoco",
      "options": [
        {
          "id": "polvere",
          "label": "Estintore a polvere"
        },
        {
          "id": "co2",
          "label": "Estintore a CO2"
        },
        {
          "id": "schiuma",
          "label": "Estintore a schiuma"
        },
        {
          "id": "naspo",
          "label": "Naspo"
        }
      ]
    },
    {
      "id": "direzione-getto",
      "label": "Dove ha colpito il getto",
      "options": [
        {
          "id": "base",
          "label": "Alla base delle fiamme"
        },
        {
          "id": "fiamme",
          "label": "Al centro delle fiamme"
        },
        {
          "id": "fumo",
          "label": "Verso il fumo"
        }
      ]
    }
  ],
  "errors": [
    {
      "code": "estinguente-conduttivo-su-tensione",
      "label": "Schiuma o acqua su un impianto sotto tensione",
      "critical": true
    },
    {
      "code": "acqua-su-liquido-infiammabile",
      "label": "Getto pieno d'acqua su un liquido infiammabile",
      "critical": true
    },
    {
      "code": "via-di-fuga-non-garantita",
      "label": "Fuoco affrontato senza una via di fuga",
      "critical": true
    },
    {
      "code": "fuoco-generalizzato-affrontato",
      "label": "Fuoco troppo esteso affrontato invece di evacuare",
      "critical": true
    },
    {
      "code": "montacarichi-usato",
      "label": "Montacarichi usato durante l'emergenza",
      "critical": true
    },
    {
      "code": "collega-abbandonato",
      "label": "Uscita senza il collega in difficoltà",
      "critical": true
    },
    {
      "code": "rientro-prima-cessato-allarme",
      "label": "Rientro prima del cessato allarme",
      "critical": true
    },
    {
      "code": "allarme-non-dato",
      "label": "Allarme non dato prima di intervenire o di uscire",
      "critical": false
    },
    {
      "code": "alimentazione-non-intercettata",
      "label": "Tensione non tolta prima di spegnere",
      "critical": false
    },
    {
      "code": "soccorsi-non-chiamati",
      "label": "Soccorsi non chiamati",
      "critical": false
    },
    {
      "code": "chiamata-incompleta",
      "label": "Telefonata ai soccorsi chiusa senza tutti i dati",
      "critical": false
    },
    {
      "code": "valutazione-sbagliata",
      "label": "Getto cominciato su un fuoco ormai troppo esteso",
      "critical": false
    },
    {
      "code": "estinguente-non-adatto",
      "label": "Estinguente non adatto a questo fuoco",
      "critical": false
    },
    {
      "code": "getto-non-alla-base",
      "label": "Getto non diretto alla base delle fiamme",
      "critical": false
    },
    {
      "code": "liquido-proiettato",
      "label": "Getto troppo vicino: liquido in fiamme sparso",
      "critical": false
    },
    {
      "code": "getto-su-persona",
      "label": "Getto diretto verso una persona",
      "critical": false
    },
    {
      "code": "spegnimento-non-verificato",
      "label": "Fuoco lasciato senza controllare che fosse spento",
      "critical": false
    },
    {
      "code": "porte-non-chiuse",
      "label": "Porta tagliafuoco lasciata aperta",
      "critical": false
    },
    {
      "code": "appello-sbagliato",
      "label": "Appello non fatto o sbagliato",
      "critical": false
    },
    {
      "code": "vigili-non-informati",
      "label": "Vigili del Fuoco lasciati senza planimetria",
      "critical": false
    },
    {
      "code": "pericoli-non-segnalati",
      "label": "Meno di due pericoli sistemati nel giro di controllo",
      "critical": false
    },
    {
      "code": "sequenza-saltata",
      "label": "Sequenza di sicurezza non rispettata",
      "critical": false
    }
  ],
  "zones": [
    {
      "id": "zona-fumo-denso",
      "label": "Zona di fumo denso"
    },
    {
      "id": "uscita-invasa-dal-fumo",
      "label": "Uscita invasa dal fumo"
    }
  ],
  "situations": [
    {
      "id": "ciabatta-imballaggi",
      "label": "Ciabatta sovraccarica sotto il banco",
      "description": "Una ciabatta surriscaldata incendia uno scatolone, ogni volta in un punto diverso del magazzino.",
      "objectives": [
        "segnalare-multipresa",
        "segnalare-rifiuti",
        "segnalare-porta-tagliafuoco",
        "segnalare-estintore-coperto",
        "dare-allarme",
        "chiamare-soccorsi",
        "togliere-tensione",
        "raggiungere-estintore",
        "preparare-mezzo",
        "spegnere-incendio",
        "verificare-spegnimento",
        "assistere-collega",
        "chiudere-porte",
        "raggiungere-uscita",
        "fare-appello",
        "informare-vigili-del-fuoco"
      ],
      "choices": [
        "informazioni-chiamata",
        "tipo-estintore",
        "direzione-getto"
      ]
    },
    {
      "id": "cartone-uscita",
      "label": "Cartone in fiamme vicino a un'uscita",
      "description": "Brucia un cumulo di cartone e rifiuti: si può usare il naspo e bisogna uscire da un'altra parte.",
      "objectives": [
        "segnalare-multipresa",
        "segnalare-rifiuti",
        "segnalare-porta-tagliafuoco",
        "segnalare-estintore-coperto",
        "dare-allarme",
        "chiamare-soccorsi",
        "raggiungere-estintore",
        "preparare-mezzo",
        "spegnere-incendio",
        "verificare-spegnimento",
        "assistere-collega",
        "raggiungere-uscita",
        "fare-appello",
        "informare-vigili-del-fuoco"
      ],
      "choices": [
        "informazioni-chiamata",
        "tipo-estintore",
        "direzione-getto"
      ]
    },
    {
      "id": "scaffalatura-estesa",
      "label": "Scaffalatura già in fiamme",
      "description": "Il fuoco è troppo esteso per gli estintori: bisogna evacuare subito.",
      "objectives": [
        "segnalare-multipresa",
        "segnalare-rifiuti",
        "segnalare-porta-tagliafuoco",
        "segnalare-estintore-coperto",
        "dare-allarme",
        "chiamare-soccorsi",
        "assistere-collega",
        "chiudere-porte",
        "raggiungere-uscita",
        "fare-appello",
        "informare-vigili-del-fuoco"
      ],
      "choices": [
        "informazioni-chiamata",
        "tipo-estintore"
      ]
    },
    {
      "id": "solvente-versato",
      "label": "Solvente versato in fiamme",
      "description": "Una tanica perde e la pozza di solvente prende fuoco nella zona merci.",
      "objectives": [
        "segnalare-multipresa",
        "segnalare-rifiuti",
        "segnalare-porta-tagliafuoco",
        "segnalare-estintore-coperto",
        "dare-allarme",
        "chiamare-soccorsi",
        "raggiungere-estintore",
        "preparare-mezzo",
        "spegnere-incendio",
        "verificare-spegnimento",
        "assistere-collega",
        "chiudere-porte",
        "raggiungere-uscita",
        "fare-appello",
        "informare-vigili-del-fuoco"
      ],
      "choices": [
        "informazioni-chiamata",
        "tipo-estintore",
        "direzione-getto"
      ]
    },
    {
      "id": "quadro-elettrico",
      "label": "Quadro elettrico in fiamme",
      "description": "Fumo e piccole fiamme escono dal quadro elettrico di una zona.",
      "objectives": [
        "segnalare-multipresa",
        "segnalare-rifiuti",
        "segnalare-porta-tagliafuoco",
        "segnalare-estintore-coperto",
        "dare-allarme",
        "chiamare-soccorsi",
        "togliere-tensione",
        "raggiungere-estintore",
        "preparare-mezzo",
        "spegnere-incendio",
        "verificare-spegnimento",
        "assistere-collega",
        "raggiungere-uscita",
        "fare-appello",
        "informare-vigili-del-fuoco"
      ],
      "choices": [
        "informazioni-chiamata",
        "tipo-estintore",
        "direzione-getto"
      ]
    }
  ],
  "passCriteria": {
    "maxErrors": 2,
    "maxCriticalErrors": 0,
    "maxCompletionTimeMs": 900000,
    "sequenceRequired": true
  }
}$json$::jsonb)
on conflict do nothing;

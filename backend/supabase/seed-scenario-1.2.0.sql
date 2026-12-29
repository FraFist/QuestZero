-- GENERATO da scripts/pubblica-scenario.mjs (npm run scenario:sql): non modificare a mano.
-- Pubblica incendio-magazzino 1.2.0, materiale di studio 1.3.0, corso antincendio-livello-1 1.1.0.
-- Aggiunge soltanto: le versioni già pubblicate restano come sono. Si può rilanciare.

insert into public.scenarios (scenario_id, version, catalog) values
  ('incendio-magazzino', '1.2.0', $json${
  "scenarioId": "incendio-magazzino",
  "scenarioVersion": "1.2.0",
  "name": "Emergenza incendio in magazzino",
  "objectives": [
    {
      "id": "segnalare-multipresa",
      "label": "Segnalare la multipresa sovraccarica"
    },
    {
      "id": "segnalare-rifiuti",
      "label": "Segnalare i rifiuti sulla via di esodo"
    },
    {
      "id": "segnalare-porta-tagliafuoco",
      "label": "Segnalare la porta tagliafuoco bloccata aperta"
    },
    {
      "id": "segnalare-estintore-coperto",
      "label": "Segnalare l'estintore non raggiungibile"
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
      "id": "valutare-incendio",
      "label": "Decidere se intervenire o evacuare"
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
      "label": "Informare i Vigili del Fuoco"
    }
  ],
  "choices": [
    {
      "id": "informazioni-chiamata",
      "label": "Cosa dire ai soccorsi",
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
        },
        {
          "id": "valore-merce",
          "label": "Quanto vale la merce"
        },
        {
          "id": "colpevole",
          "label": "Di chi è la colpa"
        }
      ]
    },
    {
      "id": "intervenire-o-evacuare",
      "label": "Intervenire o evacuare",
      "options": [
        {
          "id": "intervenire",
          "label": "Provo a spegnerlo"
        },
        {
          "id": "evacuare",
          "label": "Evacuo subito"
        }
      ]
    },
    {
      "id": "tipo-estintore",
      "label": "Scelta dell'estintore o del naspo",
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
      "label": "Dove dirigere il getto",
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
    },
    {
      "id": "dialogo-collega",
      "label": "Cosa dire al collega",
      "options": [
        {
          "id": "rassicurare",
          "label": "Stai calmo, usciamo insieme."
        },
        {
          "id": "allarmare",
          "label": "Scappa, brucia tutto!"
        }
      ]
    },
    {
      "id": "esito-appello",
      "label": "Esito dell'appello",
      "options": [
        {
          "id": "tutti-presenti",
          "label": "Ci siamo tutti"
        },
        {
          "id": "manca-qualcuno",
          "label": "Manca qualcuno"
        }
      ]
    },
    {
      "id": "aiuto-vigili-del-fuoco",
      "label": "Come aiutare i Vigili del Fuoco",
      "options": [
        {
          "id": "descrivere-luoghi",
          "label": "Descrivo il magazzino: accessi, quadri, dove brucia, chi manca"
        },
        {
          "id": "non-dire-nulla",
          "label": "Mi allontano, ora tocca a loro"
        },
        {
          "id": "rientrare-con-loro",
          "label": "Rientro con loro per fare strada"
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
      "label": "Chiamata ai soccorsi incompleta o imprecisa",
      "critical": false
    },
    {
      "code": "valutazione-sbagliata",
      "label": "Decisione sbagliata tra intervenire ed evacuare",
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
      "code": "panico-trasmesso",
      "label": "Panico trasmesso al collega",
      "critical": false
    },
    {
      "code": "appello-sbagliato",
      "label": "Appello sbagliato",
      "critical": false
    },
    {
      "code": "vigili-non-informati",
      "label": "Vigili del Fuoco non aiutati nel modo giusto",
      "critical": false
    },
    {
      "code": "pericoli-non-segnalati",
      "label": "Pericoli non segnalati nel giro di controllo",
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
        "valutare-incendio",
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
        "intervenire-o-evacuare",
        "tipo-estintore",
        "direzione-getto",
        "dialogo-collega",
        "esito-appello",
        "aiuto-vigili-del-fuoco"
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
        "valutare-incendio",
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
        "intervenire-o-evacuare",
        "tipo-estintore",
        "direzione-getto",
        "dialogo-collega",
        "esito-appello",
        "aiuto-vigili-del-fuoco"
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
        "valutare-incendio",
        "assistere-collega",
        "chiudere-porte",
        "raggiungere-uscita",
        "fare-appello",
        "informare-vigili-del-fuoco"
      ],
      "choices": [
        "informazioni-chiamata",
        "intervenire-o-evacuare",
        "tipo-estintore",
        "dialogo-collega",
        "esito-appello",
        "aiuto-vigili-del-fuoco"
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
        "valutare-incendio",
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
        "intervenire-o-evacuare",
        "tipo-estintore",
        "direzione-getto",
        "dialogo-collega",
        "esito-appello",
        "aiuto-vigili-del-fuoco"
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
        "valutare-incendio",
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
        "intervenire-o-evacuare",
        "tipo-estintore",
        "direzione-getto",
        "dialogo-collega",
        "esito-appello",
        "aiuto-vigili-del-fuoco"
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

-- Materiale di studio: uguale alla 1.2.0, con gli errori nuovi aggiunti alla lezione che li spiega.
with nuovi as (select $json${
  "cause-e-prevenzione": {
    "errorCodes": [
      "pericoli-non-segnalati"
    ],
    "zoneIds": []
  },
  "scegliere-l-estintore": {
    "errorCodes": [
      "estinguente-conduttivo-su-tensione",
      "acqua-su-liquido-infiammabile",
      "estinguente-non-adatto",
      "alimentazione-non-intercettata"
    ],
    "zoneIds": []
  },
  "allarme-e-sequenza": {
    "errorCodes": [
      "allarme-non-dato",
      "soccorsi-non-chiamati",
      "sequenza-saltata",
      "valutazione-sbagliata",
      "fuoco-generalizzato-affrontato"
    ],
    "zoneIds": []
  },
  "usare-l-estintore": {
    "errorCodes": [
      "via-di-fuga-non-garantita",
      "getto-non-alla-base",
      "liquido-proiettato",
      "getto-su-persona",
      "spegnimento-non-verificato"
    ],
    "zoneIds": []
  },
  "fumo-e-vie-di-fuga": {
    "errorCodes": [
      "montacarichi-usato",
      "collega-abbandonato",
      "panico-trasmesso",
      "rientro-prima-cessato-allarme"
    ],
    "zoneIds": [
      "zona-fumo-denso",
      "uscita-invasa-dal-fumo"
    ]
  },
  "compartimentazione-e-porte": {
    "errorCodes": [
      "porte-non-chiuse"
    ],
    "zoneIds": []
  },
  "dpi-soccorsi-e-piano": {
    "errorCodes": [
      "chiamata-incompleta",
      "appello-sbagliato",
      "vigili-non-informati"
    ],
    "zoneIds": []
  }
}$json$::jsonb as l)
insert into public.study_materials (scenario_id, version, content)
select m.scenario_id, '1.3.0', jsonb_set(
         jsonb_set(m.content, '{version}', '"1.3.0"'), '{lessons}', (
           select jsonb_agg(
             case when nuovi.l -> (x.lesson ->> 'id') is null then x.lesson
             else x.lesson || jsonb_build_object(
               'errorCodes', (select coalesce(jsonb_agg(distinct c), '[]'::jsonb) from jsonb_array_elements(
                 coalesce(x.lesson -> 'errorCodes', '[]'::jsonb) || (nuovi.l -> (x.lesson ->> 'id') -> 'errorCodes')) c),
               'zoneIds', (select coalesce(jsonb_agg(distinct c), '[]'::jsonb) from jsonb_array_elements(
                 coalesce(x.lesson -> 'zoneIds', '[]'::jsonb) || (nuovi.l -> (x.lesson ->> 'id') -> 'zoneIds')) c))
             end order by x.n)
           from jsonb_array_elements(m.content -> 'lessons') with ordinality as x(lesson, n)))
  from public.study_materials m, nuovi
 where m.scenario_id = 'incendio-magazzino' and m.version = '1.2.0'
on conflict do nothing;

-- Corso antincendio-livello-1: gli incendi previsti dal modulo VR (RF-39).
insert into public.courses (course_id, version, content)
select c.course_id, '1.1.0', jsonb_set(
         jsonb_set(c.content, '{version}', '"1.1.0"'), '{vrModules}', (
           select jsonb_agg(case when m.modulo ->> 'scenarioId' = 'incendio-magazzino'
                            then m.modulo || $json${
  "description": "Giro di controllo, poi un principio d'incendio in magazzino: allarme, chiamata, scelta tra intervenire ed evacuare, uso del mezzo giusto, uscita e appello.",
  "situations": [
    "ciabatta-imballaggi",
    "cartone-uscita",
    "scaffalatura-estesa",
    "solvente-versato",
    "quadro-elettrico"
  ]
}$json$::jsonb
                            else m.modulo end order by m.n)
           from jsonb_array_elements(c.content -> 'vrModules') with ordinality as m(modulo, n)))
  from public.courses c
 where c.course_id = 'antincendio-livello-1'
 order by c.published_at desc
 limit 1
on conflict do nothing;

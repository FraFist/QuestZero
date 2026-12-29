# Conseguenze visibili

Ogni scelta cambia qualcosa **nella scena**, entro un secondo (RF-2, RNF-3). Il testo spiega e i punti contano, ma la conseguenza si deve vedere. Sono scelte nostre, coerenti con la dispensa.

**Come si collegano:** la scena sceglie l'effetto dal **codice dell'errore**, dall'ID della zona o dall'ID del passo completato. Per il getto conta anche il mezzo usato (`polvere`, `co2`, `schiuma`, `naspo`). Nessun campo nuovo nei JSON.

**Limiti:** niente ferite né scene cruente. Niente lampi oltre 3 al secondo (RNF-17). La vista non si muove mai da sola. Nessun effetto blocca la partita: si può sempre arrivare alla fine.

## Errori critici

| Codice | Cosa si vede e si sente | Quanto dura | Incendi |
|---|---|---|---|
| `estinguente-conduttivo-su-tensione` | Un arco azzurro risale il getto, scintille dalla ciabatta o dal quadro, il controller vibra e la vista si scurisce per un attimo. Il fuoco cresce | Effetto 1–2 s, il fuoco resta più grande | Ciabatta, quadro |
| `acqua-su-liquido-infiammabile` | Il getto spinge la pozza in fiamme, che si allarga verso chi gioca | La pozza resta larga | Solvente |
| `via-di-fuga-non-garantita` | Le fiamme e il fumo chiudono il passaggio verso l'uscita, il cartello verde sparisce nel fumo | Finché non ci si sposta | Tutti tranne la scaffalatura |
| `fuoco-generalizzato-affrontato` | Il getto sparisce tra le fiamme senza effetto, il fumo scende all'altezza degli occhi | Fino all'uscita | Tutti |
| `montacarichi-usato` | Le porte si chiudono, la luce si spegne, la cabina non parte ed entra fumo. Poi le porte si riaprono | Circa 5 s | Tutti |
| `collega-abbandonato` | Da fuori si vede il collega dietro un vetro o sulla porta, che chiede aiuto. All'appello il suo posto è vuoto | Fino alla fine | Tutti |
| `rientro-prima-cessato-allarme` | Dietro la porta c'è fumo denso, la vista si restringe e si sente tossire. Si può solo tornare fuori | Finché non si esce | Tutti |

## Altri errori

| Codice | Cosa si vede e si sente | Quanto dura |
|---|---|---|
| `allarme-non-dato` | Nessuna sirena, le spie d'allarme restano spente e il collega non si accorge di nulla | Finché l'allarme non viene dato |
| `alimentazione-non-intercettata` | La spia del quadro è ancora accesa e la ciabatta continua a fare scintille anche a fiamme spente | Finché non si toglie tensione |
| `soccorsi-non-chiamati` | Al punto di raccolta non c'è nessuno: i Vigili del Fuoco arrivano molto dopo, chiamati da un passante | Attesa più lunga, circa 10 s |
| `chiamata-incompleta` | L'operatore ripete la domanda rimasta senza risposta. Al punto di raccolta il mezzo arriva tardi e si ferma nel posto sbagliato | Attesa più lunga, circa 5 s |
| `valutazione-sbagliata` | Mentre si esita le fiamme salgono e il fumo si abbassa. Se si comincia un getto su un fuoco già troppo esteso, il getto sparisce tra le fiamme senza effetto | Subito dopo la scelta |
| `estinguente-non-adatto` | CO2 sul cartone: le fiamme calano, restano braci rosse, poi il fuoco riparte. Schiuma o acqua sul quadro senza tensione: il liquido cola e il quadro continua a bruciare | Finché non si cambia mezzo |
| `getto-non-alla-base` | Il getto attraversa le fiamme o muove il fumo, mentre la base brucia come prima | Finché non si corregge la mira |
| `liquido-proiettato` | Gocce accese schizzano a terra e accendono piccoli fuochi intorno alla pozza | Restano da spegnere |
| `getto-su-persona` | Il collega si copre il viso, tossisce e indietreggia | 2–3 s |
| `spegnimento-non-verificato` | Alle spalle il fuoco si riaccende: bagliore e fumo si vedono anche da fuori | Fino alla fine |
| `porte-non-chiuse` | Il fumo passa dalla porta aperta e riempie la zona accanto | Fino alla fine |
| `panico-trasmesso` | Il collega si agita, si guarda intorno e non segue più | Finché non lo si rassicura |
| `appello-sbagliato` | Le persone al punto di raccolta si contano di nuovo e il numero sul cartello non torna | Finché non si corregge |
| `vigili-non-informati` | I Vigili del Fuoco si fermano, si guardano intorno e non sanno da che parte entrare | Finché non li si aiuta |
| `pericoli-non-segnalati` | I pericoli non segnalati restano dov'erano: porta tagliafuoco aperta e fumo che passa, estintore ancora coperto, rifiuti sull'uscita, multipresa che fuma | Per tutta la partita |
| `sequenza-saltata` | Si vede l'effetto del passo saltato; se non ce n'è uno, il passo lampeggia piano sul pannello del controller | 2 s |

## Zone

| Codice | Cosa si vede e si sente |
|---|---|
| `zona-fumo-denso` | La vista si riduce a pochi metri e si sente tossire. Abbassandosi si vede meglio |
| `uscita-invasa-dal-fumo` | Fumo nero dalla porta, il cartello non si legge più |

## Che cosa fa ogni mezzo sul fuoco

| Incendio | Polvere | CO2 | Schiuma | Naspo |
|---|---|---|---|---|
| Ciabatta, con tensione | Spegne, ma le scintille continuano | Braci, poi riparte | Arco e scintille, il fuoco cresce | Arco e scintille, il fuoco cresce |
| Ciabatta, senza tensione | Spegne | Braci, poi riparte | Spegne, strato bianco | Spegne, vapore e acqua a terra |
| Cartone | Spegne | Braci, poi riparte | Spegne, strato bianco | Spegne meglio di tutti, molto vapore |
| Scaffalatura | Nessun effetto | Nessun effetto | Nessun effetto | Nessun effetto, solo vapore |
| Solvente | Spegne | Spegne lentamente, da vicino | Copre la pozza e spegne | La pozza si allarga |
| Quadro, con tensione | Spegne, il quadro resta coperto di polvere | Spegne, quadro pulito | Arco e scintille, il fuoco cresce | Arco e scintille, il fuoco cresce |
| Quadro, senza tensione | Spegne, il quadro resta coperto di polvere | Spegne, quadro pulito | Cola, il fuoco resta uguale | Cola, il fuoco resta uguale |

Troppo lontano, il getto cade prima del fuoco. A estintore scarico escono solo sbuffi.

## Anche le azioni giuste si vedono

| Passo | Cosa si vede |
|---|---|
| `segnalare-multipresa`, `segnalare-rifiuti`, `segnalare-porta-tagliafuoco`, `segnalare-estintore-coperto` | Il pericolo si risolve: spina staccata, rifiuti spariti, cuneo tolto e porta che si chiude, scatole spostate |
| `dare-allarme` | Vetrino premuto, sirena, spie accese, il collega si volta. Una voce o un testo conferma: «Allarme ricevuto, il gestore dell'emergenza è avvisato» |
| `chiamare-soccorsi` | L'operatore conferma; al punto di raccolta i Vigili del Fuoco arrivano presto |
| `valutare-incendio` | Se si evacua, si accendono le frecce verdi verso le uscite libere |
| `togliere-tensione` | La spia del quadro si spegne, le scintille smettono, le luci della zona passano a quelle di sicurezza |
| `raggiungere-estintore`, `preparare-mezzo` | Mezzo in mano; spina tolta che cade, oppure valvola aperta e tubo che si gonfia |
| `spegnere-incendio` | Fiamme spente, resta fumo chiaro |
| `verificare-spegnimento` | Le ultime braci diventano grigie |
| `assistere-collega` | Il collega annuisce e segue |
| `chiudere-porte` | Il fumo si ferma contro la porta |
| `raggiungere-uscita` | Luce del giorno, il fumo resta dentro |
| `fare-appello` | Il gruppo è completo, oppure si segna chi manca |
| `informare-vigili-del-fuoco` | I Vigili del Fuoco entrano dalla parte giusta |

## Alla fine della partita
Il riepilogo richiama ciò che si è visto, non il codice: per esempio «Hai usato la CO2 sul cartone: il fuoco è ripartito dalle braci».

## Da dove cominciare
Prima gli errori della ciabatta: `estinguente-conduttivo-su-tensione`, `estinguente-non-adatto`, `getto-non-alla-base`, `alimentazione-non-intercettata`, `porte-non-chiuse`, `spegnimento-non-verificato`, `collega-abbandonato`. Poi `fuoco-generalizzato-affrontato` e le zone di fumo; poi il resto.

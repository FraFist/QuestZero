# Conseguenze visibili

Ogni azione cambia qualcosa **nella scena**, entro un secondo (RF-2, RNF-3). Sono scelte nostre, coerenti con la dispensa.

**Durante la partita non compare nessun testo di esito**: niente «giusto» o «sbagliato», punti, spiegazioni, prossimo passo o avvisi da chiudere. Nemmeno suoni o colori da quiz. Restano i segnali del mondo: fuoco, fumo, sirena, spie, cartelli, voci e gesti delle persone. La spiegazione arriva solo nella scheda finale.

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
| `chiamata-incompleta` | Chi gioca ha riagganciato, o è uscito, prima di dare tutti i dati (si sente la linea che cade), oppure ha detto una cosa non vera (l'operatore si fida e non si sente nulla). Al punto di raccolta il mezzo arriva tardi e si ferma nel posto sbagliato | Attesa più lunga, circa 5 s |
| `valutazione-sbagliata` | Il getto sparisce tra le fiamme senza effetto e il fumo si abbassa | Finché si spruzza |
| `estinguente-non-adatto` | CO2 sul cartone: le fiamme calano, restano braci rosse, poi il fuoco riparte. Schiuma o acqua sul quadro senza tensione: il liquido cola e il quadro continua a bruciare | Finché non si cambia mezzo |
| `getto-non-alla-base` | Il getto attraversa le fiamme o muove il fumo, mentre la base brucia come prima | Finché non si corregge la mira |
| `liquido-proiettato` | Gocce accese schizzano a terra e accendono piccoli fuochi intorno alla pozza | Restano da spegnere |
| `getto-su-persona` | Il collega si copre il viso, tossisce e indietreggia | 2–3 s |
| `spegnimento-non-verificato` | Alle spalle il fuoco si riaccende: bagliore e fumo si vedono anche da fuori | Fino alla fine |
| `porte-non-chiuse` | Il fumo passa dalla porta aperta e riempie la zona accanto. Poi la porta si chiude da sola, ma è tardi | Fino alla fine |
| `appello-sbagliato` | Il nome segnato resta sul tabellone ma il posto della persona è vuoto e gli altri si guardano intorno. Se l'appello non si fa, il tabellone resta in bianco | Fino alla fine |
| `vigili-non-informati` | I Vigili del Fuoco si fermano, si guardano intorno e non sanno da che parte entrare. Poi vanno da soli a prendere la planimetria | Circa 5 s, poi la partita finisce |
| `pericoli-non-segnalati` | I pericoli non sistemati restano dov'erano: porta tagliafuoco che non si può chiudere, estintore ancora coperto, rifiuti sull'uscita, multipresa che fuma | Per tutta la partita |
| `sequenza-saltata` | Si vede l'effetto del passo saltato. Nient'altro | Come il passo saltato |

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

**La nuvola di polvere.** Con l'estintore a polvere, al chiuso, si alza una nuvola chiara intorno al punto colpito. Vale per tutti gli incendi e non è un errore: è l'effetto vero di quel mezzo.
- Compare entro 1 secondo dall'inizio del getto e copre circa 4 metri intorno al punto colpito.
- Dentro la nuvola si vede a 2–3 metri, mai di meno. Le fiamme restano riconoscibili come un bagliore, così si può continuare a mirare.
- Comincia a diradarsi quando il getto si ferma e sparisce in circa 6 secondi. Più raffiche non la fanno durare di più né diventare più fitta.
- Non copre cartelli delle uscite, collega e porta tagliafuoco oltre quei 4 metri. Non attiva `zona-fumo-denso`, non fa tossire come il fumo e non cambia crescita del fuoco, punti o errori.
- Per la verifica delle braci si aspetta che si diradi: il conto dei 3 secondi non cambia.
- Tempi e misure sono una scelta di gioco. Niente lampi e niente movimenti della vista (RNF-17).

Troppo lontano, il getto cade prima del fuoco. A estintore scarico escono solo sbuffi.

## Anche le azioni giuste si vedono

| Passo | Cosa si vede |
|---|---|
| `segnalare-multipresa`, `segnalare-rifiuti`, `segnalare-porta-tagliafuoco`, `segnalare-estintore-coperto` | Il pericolo è sistemato con le mani: spina staccata e spia della ciabatta spenta, rifiuti fuori dal passaggio, cuneo o scatoloni tolti e porta tagliafuoco di nuovo libera di chiudersi, scatole spostate |
| `dare-allarme` | Vetrino premuto, sirena, spie accese, il collega si volta. Una voce dagli altoparlanti conferma: «Allarme ricevuto, il gestore dell'emergenza è avvisato» |
| `chiamare-soccorsi` | L'operatore dice che la squadra parte e chiude, con le stesse parole anche se un dato non è vero; con i dati veri al punto di raccolta i Vigili del Fuoco arrivano presto |
| `togliere-tensione` | La spia del quadro si spegne, le scintille smettono, le luci della zona passano a quelle di sicurezza |
| `raggiungere-estintore`, `preparare-mezzo` | Mezzo in mano; spina tolta che cade, oppure valvola aperta e tubo che si gonfia |
| `spegnere-incendio` | Fiamme spente, resta fumo chiaro |
| `verificare-spegnimento` | Le ultime braci diventano grigie |
| `assistere-collega` | Toccato su una spalla, il collega si calma, annuisce e segue. Il passo si completa quando è in salvo |
| `chiudere-porte` | Le due ante si accostano o la serranda scende fino a terra, e il fumo si ferma contro la porta |
| `raggiungere-uscita` | Luce del giorno, il fumo resta dentro |
| `fare-appello` | I nomi dei presenti sono segnati; quello di chi manca resta in bianco |
| `informare-vigili-del-fuoco` | Il caposquadra prende la planimetria, la guarda e fa cenno alla squadra. I Vigili del Fuoco entrano dalla parte giusta |

## Alla fine della partita
Qui, e solo qui, compaiono i risultati: esito e motivo, passi fatti e mancati, errori con la spiegazione, tempo, punti e livello. Il riepilogo richiama ciò che si è visto, non il codice: per esempio «Hai usato la CO2 sul cartone: il fuoco è ripartito dalle braci».

## Da dove cominciare
Prima gli errori della ciabatta: `estinguente-conduttivo-su-tensione`, `estinguente-non-adatto`, `getto-non-alla-base`, `alimentazione-non-intercettata`, `porte-non-chiuse`, `spegnimento-non-verificato`, `collega-abbandonato`. Poi `fuoco-generalizzato-affrontato` e le zone di fumo; poi il resto.

**Quando il fuoco diventa troppo esteso**, dagli altoparlanti una voce invita a lasciare l'edificio e si accendono le frecce verdi verso le uscite libere.

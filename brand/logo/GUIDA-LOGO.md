# QuestZero — guida d'uso del logo

## L'idea
La **Z** di QuestZero è disegnata come una **via di fuga**: si parte dal punto (lo *zero*), si segue il percorso
e si arriva alla freccia d'uscita. È lo scenario dell'MVP (evacuazione del magazzino) e lo slogan in un solo
segno: *la tua prima missione per completare tutte le altre*.

## File (cartella `kit/`)
| Uso | File |
|---|---|
| Logo principale (sito, slide, documenti) | `lockup/questzero-orizzontale-*.svg` |
| Spazi stretti o quadrati (copertine, schermata d'avvio) | `lockup/questzero-verticale-*.svg` |
| Simbolo da solo, sopra 32 px | `simbolo/questzero-simbolo-*.svg` |
| Simbolo da solo, 32 px o meno (favicon, icone UI, HUD lontano) | `simbolo/questzero-simbolo-piccolo-*.svg` |
| Solo scritta (quando il simbolo è già presente vicino) | `logotipo/questzero-logotipo-*.svg` |
| Favicon e icone web/PWA | `web/` (vedi `web/head-snippet.html`) |

Varianti di colore per ogni file: `blu`, `nero`, `bianco`, `notte`, `luce`.
Tutti i file sono tracciati pieni: nessun font da installare. Per modificarli si cambiano le misure in
`build_logo.py` e si rigenera con `python brand/logo/build_logo.py`.

## Colori
| Nome | HEX | RGB | CMYK (indicativo) | Uso |
|---|---|---|---|---|
| Blu Elettrico | `#2B50FF` | 43 80 255 | 85 70 0 0 | Colore del marchio su sfondo chiaro |
| Notte | `#0B1026` | 11 16 38 | 90 80 40 70 | Sfondi scuri (dashboard, HUD), testo |
| Blu Luce | `#8FA2FF` | 143 162 255 | 45 33 0 0 | Marchio e accenti su sfondo scuro |
| Verde Uscita | `#12C46B` | 18 196 107 | 75 0 75 0 | Solo accento: esito positivo, uscita raggiunta. Mai nel logo |

I valori CMYK sono una conversione indicativa: per la stampa verificateli con lo stampatore.

Contrasti misurati (WCAG):
- Blu Elettrico su bianco: 5,7:1.
- Blu Luce su Notte: 7,9:1.
- Bianco su Notte: 18,8:1.
- Blu Elettrico su Notte: solo 3,3:1. **Sullo scuro usate il logo bianco o Blu Luce**, non il Blu Elettrico.
- Verde Uscita su bianco: 2,3:1. Non usatelo per testo su sfondo chiaro.

## Sfondi
- Chiaro (bianco, grigi chiari): logo **blu** o **notte**.
- Scuro (Notte, nero, HUD del visore): logo **bianco** o **luce**.
- Foto o ambienti 3D: logo **bianco** su una zona calma dell'immagine, oppure su una barra Notte.

## Spazio di rispetto e dimensioni minime
- **Spazio di rispetto:** intorno al logo lasciate libero almeno **X**, cioè l'altezza delle minuscole del logotipo
  (la "u" di Quest). Nel simbolo da solo, X è la larghezza del punto.
- **Lockup orizzontale:** minimo 120 px di larghezza a schermo, 30 mm in stampa.
- **Simbolo:** sotto i 32 px usate sempre la versione `piccolo`. Il minimo assoluto è 16 px (favicon).
- **HUD nel visore:** testo e simbolo diventano sfocati in fretta. Il simbolo deve occupare almeno 2–3° del
  campo visivo, all'incirca la dimensione di un pulsante dell'interfaccia.

## Da non fare
- Non ricolorare le parti del simbolo in colori diversi (per esempio la freccia verde e la Z blu).
- Non ruotare né specchiare il simbolo: la freccia deve puntare **a destra**, verso l'uscita.
- Non deformarlo, non aggiungere ombre, contorni o sfumature.
- Non riscrivere "QuestZero" con un altro font accanto al simbolo: usate sempre i file del lockup.
- Non usare il Blu Elettrico sul Notte (contrasto troppo basso).
- Non scrivere "Questzero", "Quest Zero" o "QUESTZERO": sempre **QuestZero**.

## Movimento (idea per il visore)
All'avvio di una missione il punto compare, la linea percorre la Z e la freccia "scatta" a destra (circa 0,8 s).
A fine missione si può ripetere in Verde Uscita, accanto al logo e non dentro il logo.

## Note aperte
- **Marchio:** prima dell'uso pubblico serve una ricerca di anteriorità (banche dati UIBM/EUIPO e ricerca per
  immagini). Non è stata fatta.
- **Font per l'interfaccia:** il logotipo è disegnato a mano. Per i testi di dashboard e slide scegliete un font
  open source (per esempio Inter o Space Grotesk, licenza OFL), da non usare *al posto* del logotipo.
- I mockup in `presentazione.html` e `mockup-hud-dashboard.png` sono indicativi: l'unico elemento definitivo è il logo.

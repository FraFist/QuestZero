# Istruttore a fasi: montaggio in Unity

Regole in [guida.md](guida.md). Motore, testi e codice della scena sono già scritti. Il motore è provato con i test; il codice della scena ha solo superato un controllo dei tipi fuori da Unity: **nell'editor non è stato aperto**.

In ordine di importanza:

1. **Unire il ramo e ricostruire la guida** con il montaggio di `GuidaEditor`: spariscono la scatola della pratica e i suoi campi, il resto degli oggetti è lo stesso. Il ramo contiene già `claude/project-thread-olw4li` fino a 11225b0 (frecce piatte, segno sopra l'oggetto, aggiramento del fuoco, prova a piedi): i conflitti sono risolti.
2. **Scheda di fase.** La mostra `FlussoApp.MostraFase` sul pannello della scheda finale: controllare che il testo più lungo ci stia (fase 3, ciabatta: circa 450 caratteri più due titoli; i commenti stanno in 11 righe e se serve diventano due schede) e che il pannello non finisca dentro il fuoco o un muro.
3. **Prova in modalità Play:** `GuidaSceneTests` (tre prove, riscritte) e `PartitaPc`. `SegueLaGuida` ora chiede aiuto finché vede le frecce; `Interrompi` interrompe con la scheda aperta, ripete e controlla che la prima scheda torni davanti. Da guardare a occhio: scoppio dell'incendio, la fase 2 si apre 1,5 secondi dopo; con la scheda aperta non si cammina e il fuoco aspetta.
4. **Frecce, cerchio e contorno:** compaiono solo con «Mostrami dove» o dopo 50 secondi. Le frecce verso l'uscita ora sono quelle della guida: quelle verdi dell'edificio (`FrecceEsodo`) si comportano come nella partita normale. Lampeggio: quello di `FrecciaGuida.shader`. Anche il segno sopra l'oggetto compare solo con le frecce.
5. **Uscita:** la porta avvisa una volta e dopo 3 secondi si apre. Se il collega è rimasto dentro, `AlSuoPosto` riceve `accompagna` e li porta fuori tutti e due con la dissolvenza.
6. **Promemoria** (fase e passi): sul polso con il visore, dove servono fino a 6 righe (`PannelloProgressi`); in alto a sinistra sul PC (`ComandiPc.Promemoria`).

Si può saltare, se manca il tempo: le due mani che mostrano il gesto, il cerchio a terra, il promemoria sul polso (sul PC non si usa).

Se `GuidaScena.cs` è cambiato nel frattempo, vale questa regola: `_mostrato` è il passo che si segue, `_visibile` dice se il cartello si vede, `Strada` se si vedono frecce, contorno, cerchio e mani.

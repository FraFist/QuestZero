# Fuoco, fumo, estintori e naspo

Il motore dello scenario decide quanto cresce il fuoco e che cosa è un errore. Questi componenti mostrano lo stato e riferiscono il getto, attraverso `ILogicaFuoco` e `GestoreScenario`, che trovano da soli: niente da collegare a mano.

## Montaggio
1. Menu **QuestZero > Incendio > Crea materiali e prefab** (o `-executeMethod QuestZero.Vr.EditorTools.IncendioEditor.Crea`). Crea `Incendio/Materiali` e `Incendio/Prefab`. Se nel progetto ci sono i modelli `Estintore_Polvere`, `Estintore_CO2`, `Estintore_Schiuma` e `Naspo` usa quelli, altrimenti forme provvisorie. Si rilancia quando arrivano i modelli: i prefab già in scena si aggiornano. Dei modelli veri crea anche il materiale, dalle texture `_Colore`, `_Normali` e `_Maschera`, accanto all'FBX; se il materiale c'è già non lo tocca.
2. Sotto l'oggetto `ambiente` del gestore metti **un** `Effetti_Incendio`: contiene i cinque fuochi, l'arco elettrico, il velo sulla vista e le conseguenze degli errori.
   - `SceltaFuoco > punti`: il padre degli oggetti vuoti chiamati con le sigle (`BI1`, `OP`, `RF4`, `MT3`, `SA1`…), figli diretti. L'elenco con le coordinate è in `unity/Strumenti/scenario/punti.json`: servono tutti quelli usati come `innesco`, altrimenti la console segnala quello che manca. A ogni tentativo il fuoco giusto va sul punto `innesco` della variante. Il punto sta a terra; per `QZ1` e `QZ2` sul bordo basso del quadro.
   - `ConseguenzeIncendio > uscite`: oggetti vuoti a terra chiamati `U1`…`U7`, appena dentro la porta. Senza, l'errore `via-di-fuga-non-garantita` non scatta.
   - `PercorsiFuga`: calcola da solo i percorsi a piedi dai collider. `zona` deve comprendere tutto il magazzino; in `apribili` vanno le porte e ciò che si sposta, altrimenti da chiuse bloccano il percorso. Muri e scaffali devono avere un collider.
   - `ConseguenzeIncendio > fumo`: il `Fumo_Zona` della zona dove brucia.
3. **Fumo**: `Fumo_Zona` nella zona dell'incendio, regolando il BoxCollider (il lato alto è il soffitto). Per la zona oltre la porta tagliafuoco un secondo `Fumo_Zona` con `da` = il primo: il fumo passa finché non si completa `chiudere-porte`. `Fumo_Uscita` sull'uscita invasa. In `zona` si può mettere la `ZonaPericolo`: si accende quando il fumo arriva ad altezza d'uomo.
4. **Estintori** e **Naspo**: nelle postazioni, fronte -Z verso la stanza. Il naspo ha l'origine sul muro, l'estintore alla base. L'estintore impugnato si gira da solo: la leva dalla parte della mano, il getto in avanti (punto `Presa`). Il tubo del naspo esce dalla cassetta e tocca terra 45 cm davanti: lì il pavimento deve avere un collider.
5. Sul collega: `PersonaColpibile` più un collider non trigger. L'evento `Colpita` serve a chi lo anima.
6. Togli `EffettiMagazzino` dalla scena: muoverebbe un secondo fuoco.

La nebbia di Unity viene accesa solo quando c'è fumo. In `GraphicsSettings` resta compilata la sola variante Exponential Squared: senza, nell'APK il fumo non ridurrebbe la vista.

## Comandi (RNF-7)
- Tasto laterale: si impugna l'estintore o la lancia. Con l'altra mano, da vicino, si sfila la spina, si apre la valvola o si dirige la lancia.
- Grilletto della mano che impugna: esce il getto. Con la spina inserita o la valvola chiusa non esce nulla.

## Che cosa accende ogni effetto
| Codice, stato o passo | Che cosa si vede |
|---|---|
| `tensione` | Scintille dall'impianto ogni 1,2–3 s, anche a fiamme spente |
| `estinguente-conduttivo-su-tensione` | Arco azzurro sul getto, scintille forti, vampata, vibrazione, vista scura per 0,6 s |
| `acqua-su-liquido-infiammabile`, naspo sul solvente | Vampata; la pozza si allarga e prende fuoco verso chi spruzza |
| `liquido-proiettato` | Gocce accese e 4 piccoli fuochi intorno |
| `estinguente-non-adatto` con CO2, `fuoco-braci` | Fiamme basse, braci rosse, poi il fuoco riparte (lo decide il motore) |
| `getto-non-alla-base` | Il getto attraversa le fiamme; niente vapore, il fuoco non cambia |
| `via-di-fuga-non-garantita` | Fiamme verso l'uscita più vicina, fumo più basso |
| `fuoco-generalizzato-affrontato` | Il getto sparisce tra le fiamme, il fumo scende fino a 1,2 m |
| `valutazione-sbagliata` | Il getto sparisce tra le fiamme, il fumo si abbassa. Scatta quando si comincia a spruzzare su un fuoco troppo esteso |
| `spegnimento-non-verificato` | Il fuoco riparte |
| `rientro-prima-cessato-allarme` | Vista scura per 4 s |
| `getto-su-persona` | Segnalato quando il getto tocca il collega |
| `chiudere-porte` | Il fumo non passa più |
| `spegnere-incendio`, `verificare-spegnimento` | Fumo chiaro e braci; dopo 3 s a guardarle si spengono e il passo è fatto |

**Non sono coperti qui e li deve mostrare la scena:** `allarme-non-dato`, `soccorsi-non-chiamati`, `chiamata-incompleta`, `collega-abbandonato`, `montacarichi-usato`, `appello-sbagliato`, `vigili-non-informati`, `pericoli-non-segnalati`, le frecce verdi e la voce quando il fuoco è troppo esteso, la spia del quadro per `alimentazione-non-intercettata`, l'anta della porta per `porte-non-chiuse` (qui passa solo il fumo) e il collega che si copre il viso per `getto-su-persona`. I suoni, tosse compresa, sono in `QuestZero/Suoni`: quando partono è nel loro LEGGIMI.

**Via di fuga:** l'errore scatta quando, per 2 secondi mentre si spruzza, le fiamme stanno sul percorso a piedi verso l'uscita libera più vicina (Appendice A). L'uscita invasa dal fumo non conta.

**Nuvola di polvere:** solo con l'estintore a polvere. È piena in meno di un secondo, copre circa 4 metri intorno al punto colpito e si dirada in 6 secondi dopo l'ultimo getto. Dentro si vede a 2–3 metri e le fiamme restano riconoscibili. Non è un errore e non accende `zona-fumo-denso`. Nasce da sola al primo getto: niente da montare, basta un `Fumo_Zona` attivo, che gestisce la nebbia. Le misure sono in `Mira.cs`.

## Peso e sicurezza
- Particelle al massimo: fuoco 152 (36 fiamme, 36 fumo, 40 braci, 40 scintille); ogni mezzo 60 in volo, 40 depositate, 16 di vapore; nuvola di polvere 10. Un fuoco e un getto insieme: 278 al massimo.
- Una luce in tempo reale, senza ombre. Varia dell'8%, sotto un'onda al secondo. Scariche al massimo 2 al secondo (RNF-17).
- Il fumo di zona è una lastra sola più la nebbia.
- Nessuna posizione esce dal visore (RNF-13).

## Texture e suoni
Tutti generati da `unity/Strumenti/genera_effetti.py`: nessun file di terzi, nessuna licenza da citare.

## Prove
- `MiraTests`: calcoli di mira, distanza, via di fuga e fumo.
- `IncendioTests` (Play Mode, solo nell'editor): spina, carica, valvola, tubo, crescita e spegnimento. Salva le foto in `unity/Temp/incendio`, o nella cartella indicata da `QZ_FOTO`.

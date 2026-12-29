# Luci e materiali del magazzino: valori per Unity

Sono i valori usati nell'immagine di prova (`prova_ambiente.py`), tradotti per URP. I colori e le misure sono sicuri; intensità e riflessi vanno ritoccati guardando la scena, perché il motore è diverso.

## Superfici (`Modelli/Superfici/`)
Tre file per superficie: `_Colore` (sRGB), `_Maschera` (R metallo, G occlusione, A lucidità; sRGB spento), `_Normali` (tipo Normal map). Shader URP/Lit, Smoothness Source = Metallic Alpha, Smoothness 1, ripetizione attiva, mipmap attive, anisotropia 8 sul pavimento.

| Texture | Misura reale di una ripetizione | Dove |
|---|---|---|
| Pavimento_Cemento | 5,80 x 5,80 m: 6 x 6 sul pavimento da 34,80 m, giunti già sul bordo | Pavimento del piano terra |
| Muro_Zoccolo | 4,00 x 1,00 m, si ripete solo in larghezza | Pareti esterne, da terra a 1 m |
| Muro_Pannelli | 2,00 x 2,00 m | Pareti esterne, da 1 m in su |
| Soffitto_Lamiera | 2,00 x 2,00 m, greche lungo V | Sotto il tetto |
| Striscia_Gialla | 4,00 x 0,10 m, si ripete in lunghezza | Due strisce ai lati di ogni percorso |
| Passaggio_Verde | 2,40 x 1,20 m, si ripete in lunghezza | Solo dove un percorso attraversa la corsia dei carrelli e davanti alle uscite |
| Segni_Gomme | 3,00 x 3,00 m, da posare una volta | Curve della corsia carrelli, 4–6 in tutto, girati in modo diverso |
| Macchia_Olio | 1,10 x 1,10 m | Ricarica e corsia, 2–3 in tutto |

Le ultime quattro hanno la trasparenza nel colore. Sul Quest usare **Alpha Clipping (soglia 0,5)** per striscia e passaggio, e Transparent solo per gomme e olio, che sono pochi e piccoli. Posarle 2–3 mm sopra il pavimento.

I percorsi restano dove sono: si toglie il riempimento verde e si mettono le due strisce sui bordi.

## Luci
- Lampade `Lampada_LED` sotto le travi, una ogni 4,8 m, sopra il centro di ogni corsia. Colore della luce 4000 K circa (#FFF6E8).
- Luci **precalcolate** (Baked), rettangolari 0,3 x 3 m, sotto ogni lampada. Fra una lampada e l'altra il pavimento deve risultare un po' più scuro, e sotto i ripiani degli scaffali nettamente più scuro.
- Luce ambiente bassa: #99A8B8 a 0,15 circa. Togliere la luce diretta uniforme dall'interno.
- Una sola luce in tempo reale: quella del fuoco.
- Una sonda di riflessione per zona (corsie, imballaggi, ricarica, spedizioni), con Box Projection e 128 px, calcolata una volta. Senza sonda cemento e metalli sembrano plastica.
- Una griglia di sonde di luce ogni 3 m, a 0,3 m e 1,8 m da terra, per persone e oggetti che si muovono.

## Colori da allineare
| Cosa | Colore | Lucidità | Metallo |
|---|---|---|---|
| Montanti degli scaffali | #24487C | 0,55 | 0 |
| Correnti degli scaffali | #C9571A | 0,55 | 0 |
| Parapetti, ringhiere, protezioni | #D9A212 | 0,55 | 0 |
| Travi e strutture | #6A7074 | 0,45 | 0 |
| Pareti interne in cartongesso | #C4C5C0 | 0,25 | 0 |

## Prestazioni
- Superfici: ASTC 6x6; pavimento 2048, il resto 1024. Modelli piccoli (interruttori, rilevatori, telefono): 512.
- Merce sugli scaffali e scaffali: Static, un materiale per modello con GPU Instancing, versione leggera oltre 8 m.
- Mai più di sei modelli di pallet diversi nella stessa inquadratura: bastano quelli pronti, girati di 180° a caso.

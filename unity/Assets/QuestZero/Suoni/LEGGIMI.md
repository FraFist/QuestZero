# Suoni del magazzino

Sono 48 file `.wav` mono a 24 kHz, 2,6 MB in tutto. Fuoco, getti, spina, valvola e scarica elettrica c'erano già in `Incendio/Suoni`; la sirena d'allarme la genera `SuoniMagazzino`. Nessun suono dice se si fa bene o male.

**Non ancora ascoltati:** durata, volume, giunte e spettro sono controllati, l'orecchio no. Prima di montarli conviene sentirli tutti nell'editor.

## Come si montano
- Dal mondo: `spatialBlend` 1, distanza minima 1,5 m, massima 25 (come `Particelle.Suono`). Ambiente e tosse di chi gioca: `spatialBlend` 0.
- Il volume in tabella è quello di `AudioSource.volume`, pensato rispetto alla sirena a 0,25 e al fuoco a 1. Va ritoccato a orecchio.
- «Sì» nella colonna Ripete vuol dire `loop`: la giunta è pulita. Per fermarli, sfumare in 0,2 s.
- Con più versioni numerate: scegliere a caso, mai la stessa due volte di fila, e variare `pitch` tra 0,95 e 1,05.
- Al via e alla fine della partita si ferma tutto ciò che si ripete.

## Che cosa parte e quando
| File | Quando | Da dove | Volume | Ripete |
|---|---|---|---|---|
| `tosse-grave-1…3` | Chi gioca ha il fumo agli occhi (`FumoAmbiente.AgliOcchi` > 0,2) o rientra (`rientro-prima-cessato-allarme`): subito, poi ogni 5–8 s | Testa di chi gioca | 0,5 | No |
| `tosse-acuta-1…3` | `getto-su-persona`: una volta per colpo (`PersonaColpibile.Colpita`) | Testa del collega | 0,8 | No |
| `telefono-tasto` | Cifra premuta | Telefono | 0,4 | No |
| `telefono-libero` | Tasto verde con 115 o 112. Facoltativo: la risposta va ritardata di 1,4 s | Telefono | 0,4 | No |
| `telefono-occupato` | Chiamata durante il giro, finché si riaggancia o si preme un tasto | Telefono | 0,4 | Sì |
| `telefono-inesistente` | Numero diverso da 115 e 112 | Telefono | 0,4 | No |
| `telefono-caduta` | Errore `chiamata-incompleta`. Se chi gioca è già uscito, dal telefono alla cintura | Telefono | 0,6 | No |
| `telefono-chiudi` | Tasto rosso, o fine normale della telefonata | Telefono | 0,4 | No |
| `allarme-vetrino` | Pulsante d'allarme premuto, prima della sirena | Il pulsante premuto | 0,8 | No |
| `quadro-sportello` | Primo tocco sul quadro | Quadro | 0,7 | No |
| `quadro-leva` | La leva scende (`QuadroElettrico.Abbassato`) | Quadro | 0,9 | No |
| `spina-corrente` | Spina della multipresa staccata nel giro | Spina | 0,7 | No |
| `scatola` | Scatola o rifiuto spostato, quando si lascia | Oggetto | 0,6 | No |
| `cuneo` | Cuneo tolto da sotto la porta | Cuneo | 0,7 | No |
| `porta-apre` | Porta a battente che si apre (`AmbienteMagazzino.Cambiata`, true) | Porta | 0,7 | No |
| `porta-chiude` | La stessa porta quando arriva a battuta. Il colpo è a 0,28 s dall'inizio | Porta | 0,9 | No |
| `serranda-corsa` | Mentre la serranda si muove, in su o in giù | Serranda | 0,6 | Sì |
| `serranda-fine` | La serranda tocca terra o arriva in cima (in cima a metà volume) | Serranda | 0,8 | No |
| `montacarichi-porte` | Porte della cabina in movimento: dura 1,1 s come loro | Cabina | 0,6 | No |
| `montacarichi-motore` | Cabina in viaggio | Cabina | 0,5 | Sì |
| `montacarichi-arrivo` | Cabina al piano | Cabina | 0,5 | No |
| `montacarichi-blocco` | `MontacarichiFermo` true, a porte chiuse: 1,1 s dopo l'evento | Cabina | 0,9 | No |
| `estintore-sbuffo` | Estintore scarico con la leva premuta, a ogni sbuffo | Ugello | 0,5 | No |
| `vampata` | Il fuoco divampa (`FuocoVr.Vampata`) o riparte dalle braci | Fuoco | 0,9 | No |
| `collega-bussa` | `collega-abbandonato`, quando il collega è alla porta: ogni 4–6 s. Facoltativo, i copioni chiedono solo di vederlo | Porta | 0,8 | No |
| `pennarello` | Nome segnato o tolto sul tabellone | Tabellone | 0,4 | No |
| `foglio` | Planimetria presa in mano e consegnata | Foglio | 0,5 | No |
| `vigili-sirena` | Il camion arriva. Si spegne quando si ferma | Camion, distanza massima 80 m | 0,5 | Sì |
| `vigili-motore` | Dall'arrivo in poi; da fermo `pitch` 0,75 e volume 0,3 | Camion, distanza massima 50 m | 0,6 | Sì |
| `vigili-freno` | Il camion si ferma | Camion | 0,7 | No |
| `passo-cemento-1…6` | Ogni 0,7 m camminati con la levetta, non col teletrasporto; anche i passi del collega e dei Vigili | Piedi | 0,25 chi gioca, 0,4 gli altri | No |
| `passo-metallo-1…6` | Come sopra, su scala o soppalco di metallo | Piedi | 0,25 | No |
| `ambiente-magazzino` | Sempre, dentro. Senza corrente (quadro generale) scende a 0,05 | 2D | 0,15 | Sì |
| `ambiente-esterno` | Fuori, al punto di raccolta; dissolvenza di 1 s con quello interno | 2D | 0,2 | Sì |

Se servono meno voci insieme sul visore, si tolgono per primi ambiente e passi del collega.

## Fonti e licenze
Tutto ciò che non è in tabella è calcolato da `unity/Strumenti/genera_suoni.py`, senza file di altri. La sirena dei Vigili è una bitonale inventata sul modello di quelle vere: le note non sono quelle ufficiali verificate.

| File | Autore e fonte | Licenza | Modifiche |
|---|---|---|---|
| `tosse-*` | Massachusetts Institute of Technology, Scratch 1.4, `Media/Sounds/Human/Cough-male.wav` e `Cough-female.wav` | CC BY-SA 3.0 | Tagliati, uniti, cambiati di tono |
| `passo-cemento-*` | swuing, freesound.org/people/swuing/sounds/38873, e ceberation, freesound.org/people/ceberation/sounds/235524; presi da C-Dogs SDL 2.0.0 | CC BY 3.0 | Filtrati, volume |
| `passo-metallo-*` | Eelke, freesound.org/people/Eelke/sounds/462598; preso da C-Dogs SDL 2.0.0 | CC BY 4.0 | Filtrati, volume |

I nomi vanno messi nei crediti del gioco. La tosse modificata resta CC BY-SA 3.0: vale per quei file, non per il gioco. Le licenze sono quelle dichiarate nei pacchetti Ubuntu `scratch` e `cdogs-sdl-data`; le pagine di freesound non le ho potute aprire.

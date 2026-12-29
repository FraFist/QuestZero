# Come montare l'esterno

`unity/Assets/QuestZero/Modelli/Esterno/`: `Esterno.fbx` (156 pezzi, 26.047 triangoli in tutto), texture e `Cielo_Panorama.png`. Fatto sulla pianta Rev07 di Paola, che non è stata cambiata.
Riaperto in Blender: tutti i pezzi tornano al loro posto. **Mai aperto in Unity.**

- **Posizione**: `Esterno` a (0, 0, 0) con rotazione zero. L'origine è l'angolo nord-ovest dell'edificio, x verso est, -z verso sud, come la pianta. Se in scena l'edificio è spostato, dare a `Esterno` lo stesso spostamento.
- **Da nascondere** (non cancellare): la lastra `Piazzale` provvisoria, le strisce verdi e gialle e il quadrato del punto di raccolta creati da `MagazzinoRev06Editor.Yard`. Altrimenti sfarfallano.
- La facciata sta 3,5 cm fuori dai muri di Paola, con i vani già aperti per le sette uscite e per il portone merci. Il tetto resta quello della scena.
- **Collisioni**: MeshCollider su `Piazzale`; un BoxCollider per lato sulla recinzione. Il resto non serve.
- Tutto statico, tranne `Cancello_Scorrevole_01` se lo si vuole chiudere: scorre lungo Z. È già aperto per i soccorsi (varco da z 5,3 a z 9,9).

## Materiali
URP/Lit, un materiale per nome: `Asfalto`, `Vernice_Verde`, `Vernice_Bianca`, `Vernice_Gialla`, `Pannello_Facciata`, `Cemento_Esterno`, `Prato`, `Rete_Recinzione`, `Arredi_Esterni`. Texture `<nome>_Colore`, `_Normali`, `_Maschera`, come gli altri modelli (`_Maschera` con sRGB spento).
- Wrap Mode **Repeat**, tiling 1 (la ripetizione è già nel modello), Aniso 8 su asfalto e vernici.
- `Rete_Recinzione`: **Alpha Clipping** 0,5, Render Face Both; nelle mipmap accendere «Preserve Coverage», altrimenti da lontano la rete sparisce.
- Strisce e percorsi: Cast Shadows spento (stanno a 6–13 mm da terra).
- Per il visore: Max Size 1024, ASTC 6x6.

## Cielo
Materiale `Skybox/Panoramic`, Mapping Latitude Longitude, **Rotation 0**: così i capannoni stanno a est, oltre il cancello. Texture sRGB, Max Size 4096, senza mipmap, Wrap U Repeat e V Clamp.
Sole: luce direzionale con rotazione (44, 235, 0), come nelle foto.

## Punto di raccolta
- `Palo_Punto_Raccolta_01` è a (-10,55, 0, 8,55). Il cartello è `Cartello_Punto_Raccolta_Grande` (in Modelli/Cartelli), centro a 2,49 m, rivolto verso il centro del quadrato (sud-est).
- Quadrato da x -11 a -5, z da 3 a 9: lasciare libero il posto del `Tabellone_Appello` (circa 1,2 × 0,5 m).
- Il camion arriva sulla corsia a z 7,6, a nord del percorso verde. Quando si ferma a x 1 il muso è a circa x -3: resta fuori dal quadrato.

Tutto disegnato da noi, nessuna licenza da citare. Sorgenti: `piazzale.py`, `tessere.py`, `panorama.py`; controllo `rileggi_esterno.py`; foto d'insieme `raccolta_foto.py`.

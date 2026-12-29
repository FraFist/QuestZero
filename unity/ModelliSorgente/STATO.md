# Modelli 3D: stato al 29/12, ore 07:25

**Finiti:** `Estintore_Polvere`, `Estintore_CO2`, `Estintore_Schiuma` (in `unity/Assets/QuestZero/Modelli/`), ognuno con la versione `_lontano`. Perni, punti e misure ricontrollati rileggendo gli FBX. Difetto noto: sulla CO2 la fascetta nera copre l'ultima riga dell'etichetta.

**In bozza** (disegno a posto, texture a metà risoluzione, in `rush-vr/modelli/bozze`): naspo, quadro di zona, pulsante d'allarme, ciabatta A, scatoloni A. Vanno rigenerati senza `QZ_BOZZA`.

**Scritti ma mai provati:** il resto di `imballaggi.py` (altre ciabatte, scatoloni bruciati, banchi), tutto `ambiente.py` (porte, colonnina, cartelli, telefono, pallet, cumuli, taniche, scaffale, pozza), quadro generale e quadro bruciato in `impianti.py`.

**Mancano:** materiali Unity (.mat) e impostazioni di importazione, sirena, luci di sicurezza, tabella dell'appello, collega, nota di montaggio completa, elenco per rendere più vero il resto del magazzino.

## Uso
`pip install bpy==5.3.1`, poi `QZ_GRAFICA=grafica/png QZ_USCITA=<cartella> python estintori.py`. Con `QZ_BOZZA=1` è più veloce. Controllo: `verifica_fbx.py <file.fbx>`.

## In Unity
Fronte verso -Z, Y in alto, metri, parti con rotazione zero. Materiale URP/Lit: `_Colore` in Base Map, `_Maschera` in Metallic Map (alfa = smoothness) e in Occlusion Map, senza sRGB, `_Normali` come Normal map. In `Maschera`: rosso = metallo, verde = occlusione, alfa = smoothness.

## Fonti e licenze
Modelli e texture fatti da noi con gli script. Simboli ISO 7010 dal pacchetto npm `@iso-safety-signs/assets` 2.0.0 (MIT; disegni da Wikimedia Commons, licenza del singolo disegno da verificare). Carattere Inter (SIL OFL).

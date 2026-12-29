# Come montare persone, Vigili del Fuoco e camion

Tutto è in `unity/Assets/QuestZero/Modelli/<Nome>/`. Metri, Y in alto, origine a terra tra i piedi. **Persone e camion guardano verso +Z** (gli altri modelli del magazzino hanno il fronte verso -Z).
Provati riaprendo gli FBX in Blender. **Mai aperti in Unity**: la prima cosa da guardare è l'avatar Humanoid.

## Persone

| Modello | Chi è | Dove |
|---|---|---|
| Collega | CONTI, il collega da aiutare | in magazzino |
| Collega_Rossi, Collega_Bianchi, Collega_Ferrari | colleghi già usciti, nome sul gilet uguale al tabellone | punto di raccolta |
| Vigile_Caposquadra | casco rosso, radio sul petto, mani libere | scende dal camion, prende la planimetria |
| Vigile_A, Vigile_B | caschi neri, bombola | squadra |

- **Importazione**: Rig = Humanoid, «Create From This Model»; la posa del file è già a T. Lasciare acceso «Import BlendShapes». Scala 1.
- **Materiale**: uno solo, URP/Lit. `_Colore` in Base Map (sRGB); `_Normali` come Normal map; `_Maschera` in Metallic Map e Occlusion Map con **sRGB spento** (rosso metallo, verde occlusione, alfa lucidità), Smoothness 1.
- **Dettaglio**: LODGroup con `<Nome>_LOD0`, `_LOD1`, `_LOD2` (circa 11.000–12.500, 4.300–4.800 e 1.600–1.750 triangoli). Soglie consigliate 35 %, 12 %, 1 %. Sul visore, per gli altri già fuori basta partire da LOD1.
- **Texture**: 2048; per il visore Max Size 1024 in ASTC 6x6 per tutti tranne Conti e il caposquadra.
- **Espressioni** (blend shape su LOD0 e LOD1, 0–100): `Occhi_Chiusi` (battito: 0,12 s ogni 3–5 s), `Paura` (circa 60 per Conti durante l'incendio), `Parla` (muoverla tra 0 e 60 quando c'è la voce).

## Animazioni
`Persone_Animazioni.fbx`: 15 clip, scheletro uguale per tutti. Rig = Humanoid, avatar creato dal file stesso; i clip poi vanno su tutte le persone.

| Clip | Ciclica | Uso |
|---|---|---|
| Fermo, SiGuardaIntorno | sì | attesa, squadra, colleghi già fuori |
| Disorientato, Agitato, ChiedeAiuto | sì | Conti prima di essere aiutato |
| Annuisce, Saluta | no | risposta quando lo si chiama |
| Cammina | sì, 1,30 m/s | |
| CamminaBasso | sì, 1,10 m/s | chinato sotto il fumo |
| CopreViso | no | tosse o fumo |
| Corri | sì, 3,17 m/s | solo Vigili del Fuoco: chi evacua **cammina** |
| TendeMano, GuardaPlanimetria, CennoSquadra | sì, sì, no | sequenza del caposquadra |
| Indica | sì | |

- Per le cicliche accendere Loop Time. I clip camminano **sul posto**: lo spostamento lo dà la scena, alla velocità della tabella, altrimenti i piedi scivolano.
- «Bake Into Pose» per rotazione e altezza; Root Motion spento.
- La planimetria va attaccata alla mano destra (`GetBoneTransform(HumanBodyBones.RightHand)`).

## Camion_VVF
18.300 triangoli, `Camion_VVF_lontano.fbx` 4.888. 8,24 × 3,08 (con gli specchi) × 3,31 m.
- Pezzi: `Ruota_AntSx`, `Ruota_AntDx`, `Ruota_PostSx`, `Ruota_PostDx` girano sull'asse X (raggio 0,50 m: gradi = metri / 0,50 × 57,3). `Fari` e `Lampeggianti` sono separati.
- `Lampeggianti` usa il materiale `QZ_Lampeggiante_Blu`, `Fari` usa `QZ_Luce_Bianca`: con emissione. **Accesi fissi, nessun lampeggio (RNF-17).**
- `Posto_Scesa`: punto dove scende il caposquadra.
- Va verso ovest: ruotare di -90° su Y.
- Nessuno stemma, targa o marchio vero: solo la scritta «VIGILI DEL FUOCO».

## Origine e licenze
- Corpi, pelli, capelli, abiti e scarpe di partenza: MakeHuman, **CC0**. Rimodellati e ritinti da noi.
- Movimenti segnati «CMU» in `Persone_Animazioni.json`: CMU Graphics Lab Motion Capture Database, uso libero anche commerciale, non si possono rivendere così come sono. Da mettere nei crediti: «The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.»
- Gilet, divise, caschi, bombole, radio, camion e altri gesti: fatti da noi.
- Sorgenti in `unity/ModelliSorgente/persone/` e `camion.py`.

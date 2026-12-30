# Modelli 3D: stato

Finiti: quelli in `unity/Assets/QuestZero/Modelli/`. Come si montano: `NOTA-MONTAGGIO.md`. Idee per il resto del magazzino: `MAGAZZINO-REALISTICO.md`. Persone, mezzi ed esterno sono di un'altra conversazione.

Nessun modello è stato provato in Unity da chi li ha fatti: `verifica_fbx.py` rilegge gli FBX e controlla misure, perni e triangoli.

## Uso
`pip install bpy==5.3.1`, poi `QZ_GRAFICA=grafica/png QZ_USCITA=<cartella> python estintori.py`. Gli script: `estintori`, `impianti`, `imballaggi`, `ambiente`, `sicurezza`. Con `QZ_BOZZA=1` è più veloce. Controllo: `verifica_fbx.py <file.fbx>`.

## In Unity
Fronte verso -Z, Y in alto, metri, parti con rotazione zero. Materiale URP/Lit: `_Colore` in Base Map, `_Maschera` in Metallic Map (alfa = smoothness) e in Occlusion Map, senza sRGB, `_Normali` come Normal map. In `Maschera`: rosso = metallo, verde = occlusione, alfa = smoothness.

## Fonti e licenze
Modelli e texture fatti da noi con gli script. Carattere Inter: SIL OFL.

| Simbolo ISO 7010 | Origine | Licenza dichiarata su Wikimedia Commons (letta il 29/12/2026) |
|---|---|---|
| E001, E002, E007, F001, F002, F005, W012, W021 | `File:ISO 7010 <codice>.svg`, autore MaxxL, preso dal pacchetto npm `@iso-safety-signs/assets` 2.0.0 (MIT) | Pubblico dominio |
| P003, P011, P020 | Ridisegnati da noi in `grafica/altre_grafiche.js` | Nostri |

## 29/12, seconda consegna
- Finiti tutti i modelli dei cinque incendi e 18 modelli di mezzi, merce, arredi e impianti (`magazzino.py`), più le texture di pavimento, muri, soffitto e strisce (`superfici.py`, cartella `Modelli/Superfici`).
- Valori di luci e materiali per Unity: `LUCI-E-MATERIALI.md`. Immagine di prova: `prova_ambiente.py`.
- Nuovo materiale condiviso `QZ_Specchio`. Porta_Tagliafuoco e Tabellone_Appello non hanno la versione lontana.
- Verificati: misure e facce dei file FBX. Non provati in Unity da chi li ha fatti.

## 29/12, terza consegna
- 15 modelli per gli oggetti ancora squadrati (`uffici.py`, più `Carrello_Elevatore_Leggero` in `magazzino.py`): 52-888 triangoli l'uno, il carrello 2962.
- Verificati: misure e facce dei file FBX, foto guardate una per una nella bozza. Non provati in Unity da chi li ha fatti.

## 30/12, quarta consegna: riempire il magazzino
- 16 modelli nuovi (`riempimento.py`) e lista di 87 posizioni in `docs/scenari/arredi.json`, che riusa anche 12 modelli già consegnati.
- Verificati: 51 varianti ancora superabili in pianta, spazio davanti a uscite, estintori, pulsanti, naspi, quadri, posti del collega e punti d'incendio, passaggi del soppalco, nessun contatto con gli oggetti della scena (letta dal ramo Unity f3b4630). Non provato in Unity.
- Grafiche e simboli dei cartelli disegnati da noi.

## 30/12, quinta consegna: estetica
- 13 modelli nuovi (`estetica.py`), 5 superfici e un foglio di decalcomanie (`superfici_uffici.py`), 124 posizioni in `docs/scenari/arredi_estetica.json`.
- Verificati: 51 varianti superabili in pianta con tutti e due gli elenchi, spazio davanti a uscite e presidi, percorsi esterni, contatti con la scena (f3b4630) e con il primo elenco, facce dei modelli, immagini d'insieme. Non provato in Unity.
- Tutto disegnato da noi; targhe e insegna sono inventate.

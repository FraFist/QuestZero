# QuestZero - Simulazione VR

Progetto Unity **6000.3.31f1** (6.3 LTS) per Meta Quest. Usare la stessa versione in tutto il gruppo, con il modulo
Android Build Support (SDK, NDK e OpenJDK).

## Provare senza visore

1. Unity Hub → **Add → Add project from disk** → cartella `unity/`.
2. Premere **Play**, qualunque scena sia aperta: si parte sempre dalla schermata d'ingresso. Il simulatore del visore parte
   da solo e mostra i comandi sullo schermo.
3. Nella Home, premere **Prova senza codice (sviluppo)**: si va avanti senza backend e non salva niente.
   Vale solo nell'editor e nelle build di sviluppo.

Con un codice vero l'app si collega al backend scritto in `Assets/QuestZero/ConfigurazioneBackend.asset`
(di base quello online).

## Provare sul Quest

1. Menu **QuestZero → Crea APK di sviluppo**: crea `Build/QuestZero-dev.apk`. La prima volta servono circa 10 minuti.
2. Sul visore deve essere attiva la modalità sviluppatore. L'APK si installa con Meta Quest Developer Hub o con `adb install`.

## Le scene

- `Attesa.unity`: la schermata d'ingresso, sempre caricata. Contiene il partecipante, i pannelli e il percorso.
- `incendio-magazzino.unity`: solo l'ambiente e le regole dello scenario. Si carica sopra la prima, con una dissolvenza.

Il visore carica la scena che si chiama come lo `scenarioId` ricevuto con il codice. Come aggiungerne una è spiegato in
`Assets/QuestZero/Scenari/LEGGIMI.md`.

## Dove sta cosa

| Cartella | Contenuto |
|---|---|
| `Assets/QuestZero/Scenari/` | Contenuti dello scenario e informativa, modificabili senza toccare il codice |
| `Assets/QuestZero/Script/` | Scena: percorso, pannelli, oggetti, effetti |
| `Assets/QuestZero/Test/` | Test PlayMode sulle scene vere |
| `Packages/it.questzero.scenario/` | Regole: punti, errori, sequenza, esito |
| `Packages/it.questzero.tracciamento/` | Codice di abbinamento, coda su disco, invio |
| `Assets/Samples/`, `Assets/XR*`, `Assets/TextMesh Pro/` | File di Unity: non modificarli a mano |

Test: **Window → General → Test Runner**, schede EditMode e PlayMode.

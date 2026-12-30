# Scenari

Ogni scenario ha due file:

- `<id>.catalogo.json`: ID, etichette e criteri di superamento, come da `docs/eventi-xapi.md`. Va pubblicato uguale nella tabella `scenarios`. Se cambia dopo la pubblicazione, alzare `scenarioVersion`.
- `<id>.regia.json`: punti, risposte corrette, conseguenze e livelli. Serve solo al visore.
- `<id>.guida.json` (facoltativo): fasi e cartelli della modalità guidata. Regole in `docs/scenari/guida.md`; controllo con `python docs/scenari/valida_guida.py unity/Assets/QuestZero/Scenari`.

Per aggiungere uno scenario sul visore, oltre ai due file:

1. Creare la scena `Assets/QuestZero/Scene/<id>.unity`, senza partecipante né pannello principale.
2. Mettere fra gli oggetti principali un `GestoreScenario` con i due file, la partenza e l'oggetto `Ambiente`, che contiene tutto ciò che si vede.
3. Aggiungere la scena all'elenco della build, dopo `Attesa`.

I cinque incendi di `incendio-magazzino` sono raccontati passo per passo in `docs/scenari/copioni.md`, con le fonti; gli oggetti che servono sono in `docs/scenari/oggetti.md`. Dopo ogni modifica ai due JSON: `python docs/scenari/valida_scenari.py unity/Assets/QuestZero/Scenari`. Se cambiano le varianti o `docs/scenari/punti.json`, anche `python docs/scenari/percorsi_varianti.py unity/Assets/QuestZero/Scenari`, che controlla in pianta che ogni variante si possa superare (servono numpy e scipy).

**I contenuti vengono dalla dispensa dell'ente e da fonti pubbliche; nessun docente li ha rivisti.** Le scelte di gioco sono dichiarate in `docs/scenari/copioni.md`, "Scelte fatte e perché". `informativa.txt` è ancora segnaposto.

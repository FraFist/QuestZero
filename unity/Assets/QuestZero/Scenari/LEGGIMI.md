# Scenari

Ogni scenario ha due file:

- `<id>.catalogo.json`: ID, etichette e criteri di superamento, come da contratto degli eventi. Va pubblicato uguale nella tabella `scenarios`. Se cambia dopo la pubblicazione, alzare `scenarioVersion`.
- `<id>.regia.json`: punti, risposte corrette, conseguenze e livelli. Serve solo al visore.
- `<id>.guida.json` (facoltativo): fasi e cartelli della modalità guidata.

Per aggiungere uno scenario sul visore, oltre ai due file:

1. Creare la scena `Assets/QuestZero/Scene/<id>.unity`, senza partecipante né pannello principale.
2. Mettere fra gli oggetti principali un `GestoreScenario` con i due file, la partenza e l'oggetto `Ambiente`, che contiene tutto ciò che si vede.
3. Aggiungere la scena all'elenco della build, dopo `Attesa`.

Le coordinate di oggetti e arredi della scena sono in `unity/Strumenti/scenario/`: le legge il comando dell'editor che monta il magazzino. Dopo ogni modifica ai JSON vanno rilanciati i test EditMode e PlayMode.

**I contenuti vengono dalla dispensa dell'ente e da fonti pubbliche; nessun docente li ha rivisti.** `informativa.txt` è ancora segnaposto.

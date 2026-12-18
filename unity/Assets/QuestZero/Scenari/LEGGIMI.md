# Scenari

Ogni scenario ha due file:

- `<id>.catalogo.json`: ID, etichette e criteri di superamento, come da `docs/eventi-xapi.md`. Va pubblicato uguale nella tabella `scenarios`. Se cambia dopo la pubblicazione, alzare `scenarioVersion`.
- `<id>.regia.json`: punti, risposte corrette, conseguenze e livelli. Serve solo al visore.

Per aggiungere uno scenario sul visore, oltre ai due file:

1. Creare la scena `Assets/QuestZero/Scene/<id>.unity`, senza partecipante né pannello principale.
2. Mettere fra gli oggetti principali un `GestoreScenario` con i due file, la partenza e l'oggetto `Ambiente`, che contiene tutto ciò che si vede.
3. Aggiungere la scena all'elenco della build, dopo `Attesa`.

**I contenuti di sicurezza di `incendio-magazzino` sono segnaposto**: vanno sostituiti con quelli dell'esperto (D2). Lo stesso vale per `informativa.txt`.

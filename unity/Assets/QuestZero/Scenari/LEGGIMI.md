# Scenari

Ogni scenario ha due file:

- `<id>.catalogo.json`: ID, etichette e criteri di superamento, come da `docs/eventi-xapi.md`. Va pubblicato uguale nella tabella `scenarios`. Se cambia dopo la pubblicazione, alzare `scenarioVersion`.
- `<id>.regia.json`: situazioni (gli incendi), percorsi, punti, conseguenze, fuoco, regole e varianti. Serve solo al visore. Un campo scritto male o un ID che non è nel catalogo viene rifiutato all'avvio.

Per aggiungere uno scenario sul visore, oltre ai due file:

1. Creare la scena `Assets/QuestZero/Scene/<id>.unity`, senza partecipante né pannello principale.
2. Mettere fra gli oggetti principali un `GestoreScenario` con i due file, la partenza e l'oggetto `Ambiente`, che contiene tutto ciò che si vede.
3. Aggiungere la scena all'elenco della build, dopo `Attesa`.

**I contenuti di sicurezza di `incendio-magazzino`** seguono il corso antincendio e vanno confermati dall'esperto (D2). `informativa.txt` è ancora un segnaposto.

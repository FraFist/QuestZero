# QuestZero - Scenario

Il motore degli scenari: conta obiettivi, scelte, errori, punti, livello e tempo, calcola l'esito e registra gli
eventi tramite il pacchetto `it.questzero.tracciamento`. Non sa nulla dell'incendio: legge due file JSON
(vedi `unity/Assets/QuestZero/Scenari/LEGGIMI.md`). Non usa Unity, quindi si prova senza visore.

Regole applicate:

- L'ordine degli obiettivi nel catalogo è la sequenza di sicurezza. Completarne uno saltando i precedenti è un errore
  (`erroreSequenza`), non dà punti e segna la sequenza come non rispettata. Ogni obiettivo saltato conta una volta sola.
- L'ultimo obiettivo conclude lo scenario.
- Una scelta sbagliata conta come errore e si può riprovare; una giusta non si ripete.
- Entrare in una zona di pericolo è un errore.
- L'esito usa solo errori, tempo e sequenza, mai punti o livello (RF-8).

Test: **Window → General → Test Runner → EditMode**.

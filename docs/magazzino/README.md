# QuestZero · Magazzino antincendio
La revisione 07 è il riferimento geometrico proposto per lo scenario `incendio-magazzino`. Ha la stessa struttura della 06 e aggiunge i punti usati dalle varianti degli scenari (quadro della ricarica, quadro generale spostato, rifiuti RF1–RF3, montacarichi MC, partenze del collega C1–C4): vedi [le modifiche](rev07/QuestZero_Verifica_Rev07.md). La Rev. 06 resta in `rev06/` come riferimento delle prove originali. Le verifiche disponibili riguardano il modello 2D. Le prove in Unity e la validazione dei contenuti da parte dell’esperto D2 restano aperte.

| Tavola | Contenuto |
|---|---|
| [00 · Piano terra](rev07/QuestZero_Rev07_0.png) | Scaffali, postazioni, viabilità e varchi |
| [01 · Soppalco](rev07/QuestZero_Rev07_1.png) | Scale SC1 e SC2, ufficio, passaggio e vuoti |
| [02 · Piazzale](rev07/QuestZero_Rev07_2.png) | Raccordi esterni e punto di raccolta PR |

![Piano terra del magazzino](rev07/QuestZero_Rev07_0.png)

[File Draw.io](rev07/QuestZero_Rev07.drawio) · [Modifiche e prove Rev. 07](rev07/QuestZero_Verifica_Rev07.md) · [Quote e limiti delle prove](rev06/QuestZero_Verifica_Rev06.md) · [Attività Unity](attivita.md)

## Integrazione nel client
Il client è stato esaminato sul branch `claude/unity-client` della [PR #1](https://github.com/FraFist/QuestZero/pull/1). Prima di intervenire controllare il README dentro `unity/` e le istruzioni in `unity/Assets/QuestZero/Scenari/LEGGIMI.md` sul branch di lavoro.

- Aprire il progetto esistente in `unity/` con la versione indicata in `ProjectSettings/ProjectVersion.txt`. Al momento della lettura il README del client indica 6000.3.31f1.
- Conservare `Attesa.unity` e la scena additiva `unity/Assets/QuestZero/Scene/incendio-magazzino.unity`. Lavorare sulla gerarchia di `Ambiente`. Conservare il collegamento al GestoreScenario e controllare il punto di partenza.
- Un metro equivale a una unità. Dall’angolo nord-ovest convertire le coordinate delle tavole in `(x, quota, -d)`. Centro del piano terra `(17.4, 0, -17.4)`, quota superiore `4.08`, centro di PR `(-8, 0, 6)`.
- La geometria da sola non richiede un nuovo ID scenario. Conservare catalogo, regia, tracciamento e pannelli. Se cambiano le regole o i contenuti pubblicati, seguire le istruzioni del client per la versione.

## Ripetere i controlli geometrici
Dalla radice del repository, con Python 3, NumPy e SciPy installati, eseguire in Git Bash in una cartella temporanea.

```bash
src="$PWD/docs/magazzino/rev07"
tmp=$(mktemp -d) && (
  cd "$tmp" &&
  python "$src/verifica_rev07.py" &&
  cmp "$src/QuestZero_Rev07.drawio" deliverables/QuestZero_Rev07.drawio
)
```

Il generatore ricostruisce le tavole dai parametri Python. Il confronto controlla che la copia Draw.io coincida byte per byte. Una modifica manuale al disegno non aggiorna i test. Registrare eventuali variazioni in una nuova revisione e riallineare generatore, disegno e immagini. I risultati non attestano la conformità di un edificio.

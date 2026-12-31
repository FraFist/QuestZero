# QuestZero - Tracciamento

Collega lo scenario VR al backend: abbinamento con il codice di 6 cifre, coda degli eventi su disco, invio.
Segue il contratto degli eventi del progetto, lo stesso controllato dal backend in `backend/supabase/functions/_shared/contract.ts`. Non contiene logica di scenario:
punti, errori, indicatori ed esito li calcola lo scenario e li passa qui.

È un pacchetto dentro `unity/Packages/`: Unity lo carica da solo quando `unity/` è la cartella del progetto.
Versione di Unity: quella in `unity/ProjectSettings/ProjectVersion.txt`, uguale per tutto il gruppo.

## Uso nella scena

1. Menu **Assets → Create → QuestZero → Configurazione backend**: contiene l'indirizzo del backend (di base quello online).
2. Nella prima scena, un oggetto vuoto con il componente **ClientQuestZero** e la configurazione collegata.
3. Dal codice dello scenario:

```csharp
var client = ClientQuestZero.Istanza;

// Codice inserito con i controller
var esito = await client.AbbinaAsync("482913");   // Abbinato, CodiceNonValido, TroppiTentativi…

var eventi = client.CreaRegistratore("1.0.0");    // versione del catalogo dello scenario
if (client.Sessione.PrivacyRichiesta)
{
    // mostra l'informativa; quando il partecipante accetta:
    eventi.InformativaAccettata();
}
eventi.ScenarioIniziato();
eventi.ObiettivoCompletato("dare-allarme", completati: 1, totali: 2, punti: 10, puntiTotali: 10);
eventi.ScenarioCompletato(new Indicatori(errori: 0, tempoMs: 412300, sequenzaRispettata: true),
    superato: true, puntiTotali: 85, livello: 3, obiettiviCompletati: 2, obiettiviTotali: 2);
```

**Situazione e variante** (contratto 0.9, RF-37): `client.Sessione.SituationId` è la situazione scelta dal
formatore (o estratta per "Casuale"), da caricare nella scena; `null` se lo scenario non ne ha. A ogni tentativo
lo scenario estrae la propria variante (es. quale banco brucia) e la passa a `eventi.ScenarioIniziato("banco-2")`:
la situazione la aggiunge il registratore da solo. Se la sessione continua su un altro visore, numerazione degli
eventi e dei tentativi ripartono da quelle già salvate dal backend (`lastSeq`, `lastAttemptNumber`).

I metodi del registratore scrivono su disco e ritornano: non aspettano la rete. Se `client.ServeNuovoCodice`
diventa `true`, il token non vale più: serve un nuovo codice dal formatore, la coda resta salva.

## Test

In Unity: **Window → General → Test Runner → EditMode**. Compaiono grazie alla voce `testables` in
`unity/Packages/manifest.json`: non va tolta.

## Limite noto

Se i dati dell'app vengono cancellati (o si cambia visore) e ci si abbina di nuovo alla **stessa** sessione, la
numerazione riparte da 1 e il backend rifiuta gli eventi con un `seq` già usato. Finché il contratto non prevede
che `pair` restituisca l'ultimo `seq`, in quel caso conviene creare una sessione nuova.

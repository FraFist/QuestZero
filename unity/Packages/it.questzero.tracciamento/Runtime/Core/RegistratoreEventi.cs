using System;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace QuestZero.Tracciamento
{
    /// <summary>Indicatori calcolati dallo scenario (RF-13), unica base dell'esito (RF-8).</summary>
    public readonly struct Indicatori
    {
        public readonly int Errori;
        public readonly int TempoMs;
        public readonly bool SequenzaRispettata;
        /// <summary>Quanti degli errori sono critici: sono già compresi in Errori.</summary>
        public readonly int ErroriCritici;

        public Indicatori(int errori, int tempoMs, bool sequenzaRispettata, int erroriCritici = 0)
        {
            ErroriCritici = erroriCritici;
            Errori = errori;
            TempoMs = tempoMs;
            SequenzaRispettata = sequenzaRispettata;
        }
    }

    /// <summary>
    /// Crea gli 8 eventi del contratto e li mette in coda su disco (RF-12). Non aspetta mai la rete.
    /// I totali (punti, errori, obiettivi) sono cumulativi e li calcola lo scenario: qui non c'è
    /// logica di scenario (RNF-14). Accetta solo questi campi, quindi niente posizioni o sguardo (RNF-13).
    /// </summary>
    public sealed class RegistratoreEventi : IRegistroEventi
    {
        readonly ArchivioSessione _sessione;
        readonly string _versioneScenario;
        readonly string _versioneClient;
        readonly Func<DateTime> _ora;
        string _tentativo;

        public bool TentativoInCorso => _tentativo != null;

        public RegistratoreEventi(ArchivioSessione sessione, string versioneScenario, string versioneClient,
            Func<DateTime> oraUtc)
        {
            _sessione = sessione ?? throw new ArgumentNullException(nameof(sessione));
            _versioneScenario = versioneScenario;
            _versioneClient = versioneClient;
            _ora = oraUtc;
        }

        /// <summary>Il partecipante ha accettato l'informativa (RNF-18). Non fa nulla se non era richiesta.</summary>
        public void InformativaAccettata()
        {
            if (!_sessione.PrivacyRichiesta) return;
            Accoda("privacy.accepted", null, new JObject { ["privacyNoticeVersion"] = _sessione.VersioneInformativa });
            _sessione.SegnaInformativaAccettata();
        }

        /// <summary>
        /// Inizia un tentativo, il primo o una ripetizione (RF-3). <paramref name="variantId"/> è la
        /// variante estratta dallo scenario per questo tentativo (RF-37, es. "banco-2"), se ne ha.
        /// La situazione la aggiunge da sé, quella ricevuta con l'abbinamento.
        /// </summary>
        public void ScenarioIniziato(string variantId = null, bool guidato = false)
        {
            if (_sessione.PrivacyRichiesta)
                throw new InvalidOperationException("Prima serve l'accettazione dell'informativa (RNF-18)");
            if (TentativoInCorso) throw new InvalidOperationException("C'è già un tentativo in corso");
            var id = Guid.NewGuid().ToString();
            var payload = new JObject
            {
                ["attemptNumber"] = _sessione.NuovoTentativo(),
                ["clientVersion"] = _versioneClient,
            };
            if (_sessione.SituationId != null) payload["situationId"] = _sessione.SituationId;
            if (variantId != null) payload["variantId"] = variantId;
            if (guidato) payload["guided"] = true;
            Accoda("scenario.started", id, payload);
            _tentativo = id;
        }

        public void ObiettivoCompletato(string objectiveId, int completati, int totali, int punti, int puntiTotali) =>
            AccodaNelTentativo("objective.completed", new JObject
            {
                ["objectiveId"] = objectiveId,
                ["objectivesCompleted"] = completati,
                ["objectivesTotal"] = totali,
                ["pointsAwarded"] = punti,
                ["pointsTotal"] = puntiTotali,
            });

        /// <summary>Se la scelta è sbagliata va chiamato anche ErroreCommesso con lo stesso choiceId.</summary>
        public void SceltaEffettuata(string choiceId, string optionId, bool corretta, int punti, int puntiTotali) =>
            AccodaNelTentativo("choice.made", new JObject
            {
                ["choiceId"] = choiceId,
                ["optionId"] = optionId,
                ["correct"] = corretta,
                ["pointsAwarded"] = punti,
                ["pointsTotal"] = puntiTotali,
            });

        public void ErroreCommesso(string errorCode, int erroriTotali, string relatedChoiceId = null, bool critico = false)
        {
            var payload = new JObject { ["errorCode"] = errorCode, ["errorsTotal"] = erroriTotali };
            if (relatedChoiceId != null) payload["relatedChoiceId"] = relatedChoiceId;
            if (critico) payload["critical"] = true;
            AccodaNelTentativo("error.committed", payload);
        }

        /// <summary>Ingresso in una zona di pericolo. Conta già come errore: non chiamare anche ErroreCommesso.</summary>
        public void DistanzaViolata(string zoneId, int erroriTotali, bool critico = false)
        {
            var payload = new JObject { ["zoneId"] = zoneId, ["errorsTotal"] = erroriTotali };
            if (critico) payload["critical"] = true;
            AccodaNelTentativo("safety_distance.violated", payload);
        }

        /// <summary>Aiuto ricevuto in un tentativo guidato (RF-50).</summary>
        public void AiutoDato(string objectiveId, string tipo, int aiutiTotali, string errorCode = null)
        {
            var payload = new JObject { ["objectiveId"] = objectiveId, ["kind"] = tipo };
            if (errorCode != null) payload["errorCode"] = errorCode;
            payload["helpsTotal"] = aiutiTotali;
            AccodaNelTentativo("help.given", payload);
        }

        /// <summary>Scenario finito, con l'esito deciso dai soli indicatori (RF-8, RF-14).</summary>
        public void ScenarioCompletato(Indicatori indicatori, bool superato, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali, int? aiuti = null) =>
            Termina("completed", aiuti != null ? null : superato ? "passed" : "failed", indicatori, puntiTotali, livello,
                obiettiviCompletati, obiettiviTotali, aiuti);

        /// <summary>Comando di interruzione del partecipante (RNF-16): nessun esito.</summary>
        public void ScenarioInterrotto(Indicatori indicatori, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali, int? aiuti = null) =>
            Termina("aborted_by_participant", null, indicatori, puntiTotali, livello,
                obiettiviCompletati, obiettiviTotali, aiuti);

        void Termina(string motivo, string esito, Indicatori i, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali, int? aiuti)
        {
            var payload = new JObject
            {
                ["reason"] = motivo,
                ["indicators"] = new JObject
                {
                    ["errors"] = i.Errori,
                    ["completionTimeMs"] = i.TempoMs,
                    ["sequenceRespected"] = i.SequenzaRispettata,
                    ["criticalErrors"] = i.ErroriCritici,
                },
                ["outcome"] = esito,
                ["pointsTotal"] = puntiTotali,
                ["level"] = livello,
                ["objectivesCompleted"] = obiettiviCompletati,
                ["objectivesTotal"] = obiettiviTotali,
            };
            if (aiuti != null) payload["helps"] = aiuti;
            AccodaNelTentativo("scenario.ended", payload);
            _tentativo = null;
        }

        void AccodaNelTentativo(string tipo, JObject payload)
        {
            if (!TentativoInCorso) throw new InvalidOperationException(tipo + ": nessun tentativo in corso");
            Accoda(tipo, _tentativo, payload);
        }

        // Busta comune del contratto; il seq lo aggiunge l'archivio quando scrive su disco.
        void Accoda(string tipo, string tentativo, JObject payload) => _sessione.Accoda(new JObject
        {
            ["schemaVersion"] = 1,
            ["eventId"] = Guid.NewGuid().ToString(),
            ["sessionId"] = _sessione.SessionId,
            ["attemptId"] = tentativo,
            ["seq"] = 0,
            ["type"] = tipo,
            ["timestamp"] = _ora().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            ["scenarioId"] = _sessione.ScenarioId,
            ["scenarioVersion"] = _versioneScenario,
            ["payload"] = payload,
        });
    }
}

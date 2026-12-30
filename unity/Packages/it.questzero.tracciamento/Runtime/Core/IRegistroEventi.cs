namespace QuestZero.Tracciamento
{
    /// <summary>Gli eventi del contratto visti dallo scenario. RegistratoreEventi li salva e li invia.</summary>
    public interface IRegistroEventi
    {
        /// <param name="variantId">Variante estratta per il tentativo (RF-37), null se nessuna.</param>
        /// <param name="guidato">Tentativo con la guida (RF-48): nessun esito, aiuti al posto degli errori.</param>
        void ScenarioIniziato(string variantId = null, bool guidato = false);
        void ObiettivoCompletato(string objectiveId, int completati, int totali, int punti, int puntiTotali);
        void SceltaEffettuata(string choiceId, string optionId, bool corretta, int punti, int puntiTotali);
        void ErroreCommesso(string errorCode, int erroriTotali, string relatedChoiceId = null, bool critico = false);
        void DistanzaViolata(string zoneId, int erroriTotali, bool critico = false);
        /// <summary>Solo nei tentativi guidati (RF-50).</summary>
        /// <param name="tipo">simpler-text, gesture-shown, done-for-you, explained o stopped.</param>
        /// <param name="errorCode">Per explained e stopped: errore, zona o "uscita-anticipata".</param>
        void AiutoDato(string objectiveId, string tipo, int aiutiTotali, string errorCode = null);
        /// <param name="aiuti">Null se il tentativo non è guidato; altrimenti l'esito non si manda.</param>
        void ScenarioCompletato(Indicatori indicatori, bool superato, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali, int? aiuti = null);
        void ScenarioInterrotto(Indicatori indicatori, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali, int? aiuti = null);
    }
}

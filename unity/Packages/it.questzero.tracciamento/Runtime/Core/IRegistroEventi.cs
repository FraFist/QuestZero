namespace QuestZero.Tracciamento
{
    /// <summary>Gli eventi del contratto visti dallo scenario. RegistratoreEventi li salva e li invia.</summary>
    public interface IRegistroEventi
    {
        void ScenarioIniziato();
        void ObiettivoCompletato(string objectiveId, int completati, int totali, int punti, int puntiTotali);
        void SceltaEffettuata(string choiceId, string optionId, bool corretta, int punti, int puntiTotali);
        void ErroreCommesso(string errorCode, int erroriTotali, string relatedChoiceId = null);
        void DistanzaViolata(string zoneId, int erroriTotali);
        void ScenarioCompletato(Indicatori indicatori, bool superato, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali);
        void ScenarioInterrotto(Indicatori indicatori, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali);
    }
}

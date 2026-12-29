using QuestZero.Tracciamento;

namespace QuestZero.Vr
{
    /// <summary>Per provare la scena senza backend: non salva e non invia nulla.</summary>
    internal sealed class RegistroDiProva : IRegistroEventi
    {
        public void ScenarioIniziato(string variantId = null) { }
        public void ObiettivoCompletato(string objectiveId, int completati, int totali, int punti, int puntiTotali) { }
        public void SceltaEffettuata(string choiceId, string optionId, bool corretta, int punti, int puntiTotali) { }
        public void ErroreCommesso(string errorCode, int erroriTotali, string relatedChoiceId = null, bool critico = false) { }
        public void DistanzaViolata(string zoneId, int erroriTotali, bool critico = false) { }
        public void ScenarioCompletato(Indicatori indicatori, bool superato, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali) { }
        public void ScenarioInterrotto(Indicatori indicatori, int puntiTotali, int livello,
            int obiettiviCompletati, int obiettiviTotali) { }
    }
}

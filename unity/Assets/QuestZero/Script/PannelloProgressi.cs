using QuestZero.Scenario;
using TMPro;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Sul controller sinistro: cosa sta succedendo e nient'altro. Niente punti, errori o prossima mossa,
    /// che stanno solo nella scheda finale (RF-5, RF-6, RF-7).
    /// </summary>
    public sealed class PannelloProgressi : MonoBehaviour
    {
        const float DurataAvviso = 4;

        [SerializeField] TMP_Text testo;

        GestoreScenario _gestore;
        string _avviso;
        float _fineAvviso;

        /// <summary>Da chiamare a ogni scenario caricato, prima che inizi. Nella scena il pannello è spento.</summary>
        public void Collega(GestoreScenario gestore)
        {
            _gestore = gestore;
            gestore.Cambiato += Aggiorna;
        }

        /// <summary>Aiuto sui comandi, per pochi secondi. Non è un giudizio su ciò che si fa.</summary>
        public void Avvisa(string aiuto)
        {
            _avviso = aiuto;
            _fineAvviso = Time.time + DurataAvviso;
            Aggiorna();
        }

        void Update()
        {
            if (_avviso == null || Time.time < _fineAvviso) return;
            _avviso = null;
            Aggiorna();
        }

        void Aggiorna()
        {
            var m = _gestore.Motore;
            gameObject.SetActive(m.InCorso);
            if (!m.InCorso) return;
            testo.text = _avviso ?? (m.Fase == MotoreScenario.Controllo ? _gestore.Scenario.AvvioControllo : m.Situazione.Avvio) ?? "";
        }
    }
}

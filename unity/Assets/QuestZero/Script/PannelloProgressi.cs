using TMPro;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Sul controller sinistro: spento per tutta la partita, salvo l'aiuto sui comandi. Nella partita
    /// guidata ricorda la fase e i suoi passi (RF-48). Cosa brucia si capisce
    /// guardando; punti, errori e passi stanno solo nella scheda finale (RF-2, RF-5, RF-6, RF-7).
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
            gestore.GuidaCambiata += Aggiorna;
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
            var scritta = (_gestore.InCorso ? _avviso : null) ?? _gestore.Guida?.Promemoria;
            gameObject.SetActive(scritta != null);
            if (scritta != null) testo.text = scritta;
        }
    }
}

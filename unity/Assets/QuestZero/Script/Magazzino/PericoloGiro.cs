using System;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Uno dei pericoli del giro di controllo. In scena ce n'è uno per ogni posto possibile; si vede solo quello che
    /// la variante nomina. Segnalato, si risolve sotto gli occhi di chi gioca (RF-2).
    /// </summary>
    public sealed class PericoloGiro : ParteIncendio
    {
        [Tooltip("Voce di punti nella regia: multipresa, rifiuti, portaBloccata, estintoreCoperto")]
        [SerializeField] string chiave;
        [SerializeField] string sigla;
        [SerializeField] string obiettivo;
        [Tooltip("Ciò che si vede solo se il pericolo è qui")]
        [SerializeField] GameObject segno;
        [SerializeField] Azionabile sensore;

        public string Chiave => chiave;
        public string Sigla => sigla;
        /// <summary>Il pericolo di questa partita è qui e nessuno l'ha ancora segnalato.</summary>
        public bool Presente => segno.activeSelf;
        public event Action Risolto;

        void Awake() => sensore.Usato += Segnala;

        public void Segnala()
        {
            var g = Incendio.Gestore;
            if (!Presente || g.Motore.Percorso != Scenario.MotoreScenario.Controllo) return;
            g.Completa(obiettivo);
            segno.SetActive(false);
            sensore.gameObject.SetActive(false);
            Risolto?.Invoke();
        }

        protected override void Ripristina()
        {
            var v = Incendio.Gestore.Motore?.Variante;
            var qui = v != null && v.Punti.TryGetValue(chiave, out var dove) && dove == sigla;
            segno.SetActive(qui);
            sensore.gameObject.SetActive(qui);
        }
    }
}

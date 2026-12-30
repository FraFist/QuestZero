using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Uno dei pericoli del giro di controllo. In scena ce n'è uno per ogni posto possibile; si vede solo quello che
    /// la variante nomina. Si sistema con le mani: staccando la spina, togliendo il cuneo, spostando le scatole (RF-2).
    /// </summary>
    public sealed class PericoloGiro : ParteIncendio
    {
        [Tooltip("Voce di punti nella regia: multipresa, rifiuti, portaBloccata, estintoreCoperto")]
        [SerializeField] string chiave;
        [SerializeField] string sigla;
        [SerializeField] string obiettivo;
        [Tooltip("Ciò che si vede solo se il pericolo è qui")]
        [SerializeField] GameObject segno;
        [SerializeField] PezzoMobile[] pezzi;
        [Tooltip("Metri di cui spostare ogni pezzo, se non c'è uno spazio da liberare")]
        [SerializeField] float metri = 0.1f;
        [Tooltip("Spazio da liberare, attorno a questo oggetto; vuoto se conta solo la distanza")]
        [SerializeField] Bounds spazio;
        [Tooltip("Si spegne quando il pericolo è sistemato: il fumo della ciabatta")]
        [SerializeField] GameObject fumo;

        [Tooltip("Ciò che sta qui quando il pericolo è altrove: al suo posto si vede solo il pericolo")]
        [SerializeField] GameObject[] nascosti = new GameObject[0];

        bool _sistemato;

        public string Chiave => chiave;
        public string Sigla => sigla;
        public PezzoMobile[] Pezzi => pezzi;
        /// <summary>Il pericolo di questa partita è qui e nessuno l'ha ancora sistemato.</summary>
        public bool Presente => segno.activeSelf && !_sistemato;

        public bool DaSpostare(PezzoMobile p) => Ingombra(p);

        /// <summary>«Fallo per me»: il pericolo sparisce.</summary>
        public void SistemaDaSolo()
        {
            _sistemato = true;
            segno.SetActive(false);
            Scambia();
        }

        void Scambia()
        {
            foreach (var o in nascosti) o.SetActive(!segno.activeSelf);
        }

        void Update()
        {
            var g = Incendio.Gestore;
            if (!Presente || !g.InCorso || pezzi.Any(Ingombra)) return;
            _sistemato = true;
            if (fumo != null) fumo.SetActive(false);
            if (g.Motore.Percorso == Scenario.MotoreScenario.Controllo) g.Completa(obiettivo);
        }

        /// <summary>Prenderlo non basta: conta dove lo si lascia. La spina invece è staccata appena esce dalla presa.</summary>
        bool Ingombra(PezzoMobile p) => p.InMano && chiave != "multipresa" || (spazio.size == Vector3.zero
            ? p.Spostato < metri
            : spazio.Contains(transform.InverseTransformPoint(p.Centro)));

        protected override void Ripristina()
        {
            var v = Incendio.Gestore.Motore?.Variante;
            _sistemato = false;
            segno.SetActive(v != null && v.Punti.TryGetValue(chiave, out var dove) && dove == sigla);
            Scambia();
            foreach (var p in pezzi) p.Rimetti();
            if (fumo != null) fumo.SetActive(true);
        }
    }
}

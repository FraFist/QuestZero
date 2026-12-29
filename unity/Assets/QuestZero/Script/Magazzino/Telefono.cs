using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Telefono aziendale alla cintura: toccandolo si apre la chiamata ai soccorsi. Compare con l'incendio.</summary>
    public sealed class Telefono : ParteIncendio
    {
        [SerializeField] Azionabile sensore;
        [SerializeField] GameObject corpo;
        [SerializeField] PannelloScelta chiamata;

        bool _aperto;

        void Awake()
        {
            sensore.Usato += () => _aperto = !_aperto;
            chiamata.Condizione = () => _aperto;
        }

        protected override void Ripristina() => _aperto = false;

        void LateUpdate()
        {
            var g = Incendio.Gestore;
            var serve = g != null && g.InCorso && g.Motore.Percorso != Scenario.MotoreScenario.Controllo && !g.Motore.Completato("chiamare-soccorsi");
            corpo.SetActive(serve);
            if (!serve)
            {
                _aperto = false;
                return;
            }
            // Alla cintura, a sinistra e un po' avanti: segue il corpo, non lo sguardo in su e in giù.
            var testa = Giocatore.Attuale.Testa;
            var avanti = Vector3.ProjectOnPlane(testa.forward, Vector3.up);
            if (avanti.sqrMagnitude < 0.01f) return;
            var giro = Quaternion.LookRotation(avanti);
            transform.SetPositionAndRotation(testa.position + giro * new Vector3(-0.24f, -0.62f, 0.26f), giro * Quaternion.Euler(50, 0, 0));
        }
    }
}

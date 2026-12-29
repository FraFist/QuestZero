using System;
using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Frasi da dire, una per pulsante: solo dove il corso le prevede, cioè nella telefonata ai soccorsi.
    /// Non dice se una frase va bene: l'esito sta nella scheda finale. Compare solo quando la scelta è possibile e, se c'è una
    /// Condizione, quando chi gioca è nel posto giusto.
    /// </summary>
    public sealed class PannelloScelta : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] Pannello pannello;
        [SerializeField] string scelta;
        [Tooltip("Si apre davanti a chi gioca, un po' di lato; altrimenti resta dov'è in scena")]
        [SerializeField] bool davanti;

        bool _visibile;

        public string Scelta => scelta;
        public bool Visibile => _visibile;
        public Func<bool> Condizione { get; set; }

        void Start()
        {
            gestore.Cambiato += Aggiorna;
            pannello.Nascondi();
        }

        void OnDestroy() => gestore.Cambiato -= Aggiorna;

        void Update()
        {
            if (Serve() != _visibile) Aggiorna();
        }

        bool Serve() => gestore.InCorso && gestore.Motore.Disponibile(scelta) && (Condizione == null || Condizione());

        void Aggiorna()
        {
            if (!Serve())
            {
                _visibile = false;
                pannello.Nascondi();
                return;
            }
            var s = gestore.Scenario.Scelte.First(x => x.Id == scelta);
            var voci = gestore.Motore.Opzioni(scelta)
                // Le frasi dette restano al loro posto, spente: nessun segno che dica se andavano bene.
                .Select(o => (gestore.Motore.Presa(scelta, o.Id) ? $"<alpha=#66>{o.Etichetta} (detto)" : o.Etichetta, (Action)(() => gestore.Scegli(scelta, o.Id)))).ToList();
            if (s.Multipla) voci.Add(("Ho finito", () => gestore.Conferma(scelta)));
            pannello.Mostra(s.Etichetta, "", voci.ToArray());
            if (davanti && !_visibile) pannello.PortaDavanti(Giocatore.Attuale.Testa, 33);
            _visibile = true;
        }
    }
}

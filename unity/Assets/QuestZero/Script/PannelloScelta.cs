using System;
using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Punto di decisione con un pulsante per opzione. Compare solo quando la scelta è possibile e, se c'è una
    /// Condizione, quando chi gioca è nel posto giusto: davanti al fuoco, accanto al collega, al punto di raccolta.
    /// </summary>
    public sealed class PannelloScelta : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] Pannello pannello;
        [SerializeField] string scelta;
        [Tooltip("Si apre davanti a chi gioca, un po' di lato; altrimenti resta dov'è in scena")]
        [SerializeField] bool davanti;

        bool _visibile;
        string _conseguenza = "";

        public string Scelta => scelta;
        public bool Visibile => _visibile;
        public Func<bool> Condizione { get; set; }

        void Start()
        {
            gestore.Cambiato += Aggiorna;
            gestore.Iniziato += Azzera;
            gestore.SceltaFatta += SuScelta;
            pannello.Nascondi();
        }

        void OnDestroy()
        {
            gestore.Cambiato -= Aggiorna;
            gestore.Iniziato -= Azzera;
            gestore.SceltaFatta -= SuScelta;
        }

        void Azzera() => _conseguenza = "";

        void SuScelta(string quale, QuestZero.Scenario.Opzione opzione)
        {
            if (quale == scelta) _conseguenza = opzione.Conseguenza;
        }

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
            var voci = gestore.Motore.OpzioniDisponibili(scelta)
                .Select(o => (o.Etichetta, (Action)(() => gestore.Scegli(scelta, o.Id)))).ToList();
            if (s.Multipla) voci.Add(("Ho finito", () => gestore.Conferma(scelta)));
            pannello.Mostra(s.Etichetta, s.Multipla ? _conseguenza : "", voci.ToArray());
            if (davanti && !_visibile) pannello.PortaDavanti(Giocatore.Attuale.Testa, 38);
            _visibile = true;
        }
    }
}

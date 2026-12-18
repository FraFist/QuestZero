using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Punto di decisione con un pulsante per opzione. Compare solo quando la scelta è possibile.</summary>
    public sealed class PannelloScelta : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] Pannello pannello;
        [SerializeField] string scelta;

        void Start()
        {
            gestore.Cambiato += Aggiorna;
            pannello.Nascondi();
        }

        void OnDestroy() => gestore.Cambiato -= Aggiorna;

        void Aggiorna()
        {
            if (!gestore.Motore.Disponibile(scelta))
            {
                pannello.Nascondi();
                return;
            }
            var s = gestore.Scenario.Scelte.First(x => x.Id == scelta);
            pannello.Mostra(s.Etichetta, "",
                s.Opzioni.Select(o => (o.Etichetta, (System.Action)(() => gestore.Scegli(scelta, o.Id)))).ToArray());
        }
    }
}

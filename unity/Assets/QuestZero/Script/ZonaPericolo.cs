using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Zona di pericolo: segnala solo l'ingresso, una volta per entrata. La posizione della testa
    /// si confronta qui e non viene né salvata né inviata (RNF-13).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ZonaPericolo : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] string zona;

        BoxCollider _area;
        bool _dentro;

        public bool Attiva { get; set; } = true;
        /// <summary>Metri da togliere su ogni lato: il fumo può essere più largo del punto in cui si sbaglia.</summary>
        public float Stringi { get; set; }

        void Awake() => _area = GetComponent<BoxCollider>();

        void Update()
        {
            var dentro = Attiva && gestore.InCorso && Contiene(Giocatore.Attuale.Testa.position);
            if (dentro && !_dentro) gestore.EntraInZona(zona);
            _dentro = dentro;
        }

        bool Contiene(Vector3 punto)
        {
            var p = transform.InverseTransformPoint(punto) - _area.center;
            return Mathf.Abs(p.x) <= _area.size.x / 2 - Stringi && Mathf.Abs(p.z) <= _area.size.z / 2 - Stringi;
        }
    }
}

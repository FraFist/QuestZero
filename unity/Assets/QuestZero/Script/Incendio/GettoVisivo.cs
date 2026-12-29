using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Come si vede il getto di un mezzo: nuvola larga (polvere), corta e bianca (CO2), fiocchi (schiuma), filo
    /// d'acqua (naspo), più ciò che resta sulle superfici. Al massimo 60 particelle in volo e 40 depositate.
    /// </summary>
    public sealed class GettoVisivo : MonoBehaviour
    {
        [SerializeField] Material materiale;
        [Tooltip("Metri al secondo")]
        [SerializeField] float velocita = 9;
        [Tooltip("Particelle al secondo")]
        [SerializeField] float quante = 70;
        [Tooltip("Metri: dimensione all'ugello e alla fine del getto")]
        [SerializeField] Vector2 dimensione = new Vector2(0.06f, 0.7f);
        [Tooltip("Apertura del cono in gradi")]
        [SerializeField] float apertura = 7;
        [SerializeField] float gravita;
        [Tooltip("Allunga le particelle lungo il getto: per l'acqua")]
        [SerializeField] bool filo;
        [SerializeField] Color colore = Color.white;

        [Header("Dove arriva")]
        [Tooltip("Ciò che resta appiccicato (schiuma, polvere, acqua). Vuoto: niente, come la CO2")]
        [SerializeField] Material deposito;
        [SerializeField] Color coloreDeposito = Color.white;
        [SerializeField] Vector2 dimensioneDeposito = new Vector2(0.2f, 0.45f);
        [SerializeField] float secondiDeposito = 40;
        [Tooltip("Sbuffi di vapore quando colpisce il fuoco: acqua e schiuma")]
        [SerializeField] Material vapore;

        public Material Materiale => materiale;

        ParticleSystem _getto, _depositi, _vapore;
        float _resto, _restoDeposito, _restoVapore;

        void Awake()
        {
            _getto = Particelle.Crea(transform, "Getto", materiale, 60, gravita);
            Particelle.Sfuma(_getto, 0.06f, 0.6f);
            Particelle.Cresci(_getto, dimensione.x / dimensione.y, 1);
            if (filo)
            {
                var r = _getto.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.05f;
                r.lengthScale = 1;
            }
            if (deposito != null)
            {
                _depositi = Particelle.Crea(transform, "Deposito", deposito, 40);
                Particelle.Piatte(_depositi);
                Particelle.Sfuma(_depositi, 0.01f, 0.8f);
            }
            if (vapore != null)
            {
                _vapore = Particelle.Crea(transform, "Vapore", vapore, 16);
                Particelle.Sfuma(_vapore, 0.2f, 0.4f);
                Particelle.Cresci(_vapore, 0.4f, 1);
            }
        }

        /// <summary>Un fotogramma di getto. "forza" sotto 1 per gli ultimi sbuffi.</summary>
        public void Spruzza(Vector3 da, Vector3 verso, float metri, float secondi, float forza = 1)
        {
            var e = new ParticleSystem.EmitParams();
            var largo = Mathf.Tan(apertura * Mathf.Deg2Rad);
            for (var n = Particelle.Quante(ref _resto, quante * forza, secondi); n > 0; n--)
            {
                var d = (verso + Random.insideUnitSphere * largo).normalized;
                e.position = da + d * Random.Range(0, velocita * Mathf.Min(secondi, 0.1f)); // niente grumi a scatti
                e.velocity = d * (velocita * Random.Range(0.85f, 1.1f));
                e.startSize = dimensione.y * Random.Range(0.7f, 1.1f);
                e.startLifetime = Mathf.Max(0.08f, metri / velocita);
                e.rotation = filo ? 0 : Random.Range(0, 360f);
                e.startColor = colore;
                _getto.Emit(e, 1);
            }
        }

        public void Deposita(Vector3 punto, Vector3 normale, float secondi)
        {
            if (_depositi == null) return;
            var e = new ParticleSystem.EmitParams();
            for (var n = Particelle.Quante(ref _restoDeposito, 5, secondi); n > 0; n--)
            {
                var lato = Vector3.ProjectOnPlane(Random.insideUnitSphere * 0.35f, normale);
                e.position = punto + lato + normale * Random.Range(0.01f, 0.03f);
                var su = Mathf.Abs(normale.y) > 0.9f ? Vector3.forward : Vector3.up;
                e.rotation3D = (Quaternion.LookRotation(-normale, su) * Quaternion.Euler(0, 0, Random.Range(0, 360f))).eulerAngles;
                e.startSize = Random.Range(dimensioneDeposito.x, dimensioneDeposito.y);
                e.startLifetime = secondiDeposito;
                e.startColor = coloreDeposito;
                _depositi.Emit(e, 1);
            }
        }

        public void Vapore(Vector3 punto, float secondi)
        {
            if (_vapore == null) return;
            var e = new ParticleSystem.EmitParams();
            for (var n = Particelle.Quante(ref _restoVapore, 7, secondi); n > 0; n--)
            {
                e.position = punto + Random.insideUnitSphere * 0.3f;
                e.velocity = Vector3.up * Random.Range(1, 1.6f);
                e.startSize = Random.Range(0.8f, 1.6f);
                e.startLifetime = 1.8f;
                e.rotation = Random.Range(0, 360f);
                e.startColor = new Color(0.9f, 0.9f, 0.92f, 0.3f);
                _vapore.Emit(e, 1);
            }
        }

        public void Pulisci()
        {
            if (_getto == null) return; // chiamato prima del nostro Awake: non c'è ancora niente
            _getto.Clear();
            if (_depositi != null) _depositi.Clear();
            if (_vapore != null) _vapore.Clear();
        }
    }
}

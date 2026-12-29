using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il limite della polvere al chiuso: intorno al punto colpito si alza una nuvola in cui si vede a 2–3 metri, che
    /// a getto fermo si dirada in 6 secondi. Le fiamme restano un bagliore, così si può mirare. Non è un errore e non è
    /// fumo: niente zona di pericolo, niente effetto sul fuoco. Una sola per scena, creata al primo
    /// getto; la vista si riduce con la nebbia (vedi FumoAmbiente) e gli sbuffi sono al massimo 10.
    /// </summary>
    public sealed class NuvolaPolvere : ParteIncendio
    {
        const float LontanoDagliOcchi = 1.5f; // uno sbuffo in faccia dà fastidio e pesa

        /// <summary>Colore spento: la nebbia non prende luce, un bianco pieno abbaglierebbe al buio.</summary>
        public static readonly Color Colore = new Color(0.6f, 0.58f, 0.53f);

        static NuvolaPolvere _attuale;

        ParticleSystem _sbuffi;
        float _quantita, _resto;
        int _ultimoGetto = -1;

        /// <summary>0 = aria pulita, 1 = nuvola piena.</summary>
        public static float Quantita => _attuale != null ? _attuale._quantita : 0;

        /// <summary>Un fotogramma di getto di polvere che arriva in "punto".</summary>
        public static void Alza(Vector3 punto, Material materiale, float secondi)
        {
            if (_attuale == null)
            {
                _attuale = new GameObject("NuvolaPolvere").AddComponent<NuvolaPolvere>();
                _attuale.Prepara(materiale);
            }
            _attuale.Cresci(punto, secondi);
        }

        /// <summary>Densità della nebbia per chi guarda da qui.</summary>
        public static float AgliOcchi(Vector3 occhi) => _attuale == null ? 0
            : Mira.PolvereAgliOcchi(Vector3.Distance(occhi, _attuale.transform.position), _attuale._quantita);

        void Prepara(Material materiale)
        {
            _sbuffi = Particelle.Crea(transform, "Sbuffi", materiale, 10);
            Particelle.Sfuma(_sbuffi, 0.12f, 0.4f);
            Particelle.Cresci(_sbuffi, 0.5f, 1);
            var r = _sbuffi.GetComponent<ParticleSystemRenderer>();
            r.maxParticleSize = 0.7f;
            r.sortingOrder = -5; // sotto le fiamme, che così si vedono attraverso
        }

        void Cresci(Vector3 punto, float secondi)
        {
            transform.position = _quantita < 0.05f ? punto : Vector3.MoveTowards(transform.position, punto, 3 * secondi);
            _quantita = Mira.Polvere(_quantita, true, secondi);
            _ultimoGetto = Time.frameCount;

            var occhi = Giocatore.Attuale != null ? Giocatore.Attuale.Testa.position : punto + Vector3.up * 100;
            var e = new ParticleSystem.EmitParams();
            for (var n = Particelle.Quante(ref _resto, 8, secondi); n > 0; n--)
            {
                var lato = Random.insideUnitSphere;
                e.position = punto + new Vector3(lato.x * 2.2f, 0.6f + Mathf.Abs(lato.y) * 1.2f, lato.z * 2.2f);
                if (Vector3.Distance(e.position, occhi) < LontanoDagliOcchi) continue;
                e.velocity = new Vector3(lato.x * 0.2f, 0.12f, lato.z * 0.2f);
                e.startSize = Random.Range(2.2f, 3);
                e.startLifetime = Random.Range(3.5f, 6);
                e.rotation = Random.Range(0, 360f);
                e.startColor = new Color(0.9f, 0.88f, 0.8f, 0.25f);
                _sbuffi.Emit(e, 1);
            }
        }

        void LateUpdate()
        {
            if (_quantita > 0 && Time.frameCount > _ultimoGetto) _quantita = Mira.Polvere(_quantita, false, Time.deltaTime);
        }

        protected override void Ripristina()
        {
            _quantita = _resto = 0;
            if (_sbuffi != null) _sbuffi.Clear();
        }
    }
}

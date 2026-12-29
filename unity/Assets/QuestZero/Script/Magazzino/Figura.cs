using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Persona animata: colleghi e Vigili del Fuoco. I clip camminano sul posto, lo spostamento lo dà chi la guida.</summary>
    public sealed class Figura : MonoBehaviour
    {
        public const float PassoClip = 1.3f; // m/s del clip Cammina

        [SerializeField] Animator animatore;
        [SerializeField] SkinnedMeshRenderer[] volti;

        string _stato;
        float _paura, _pauraOra, _battito;

        public string Stato => _stato;

        public Transform Osso(HumanBodyBones quale) => animatore.GetBoneTransform(quale);

        /// <summary>Che cosa sta facendo adesso.</summary>
        public string Stato => _stato;

        public void Fai(string stato, float velocita = 1)
        {
            animatore.speed = velocita;
            if (_stato == stato) return;
            var subito = _stato == null;
            _stato = stato;
            if (subito) animatore.Play(stato, 0, Random.value); // in un gruppo non si muovono tutti insieme
            else animatore.CrossFadeInFixedTime(stato, 0.3f);
        }

        /// <summary>Da 0 a 1.</summary>
        public void Paura(float quanta) => _paura = quanta * 100;

        // Una figura spenta e riaccesa riparte dal primo stato.
        void OnDisable() => _stato = null;

        void Update()
        {
            _pauraOra = Mathf.MoveTowards(_pauraOra, _paura, Time.deltaTime * 120);
            _battito -= Time.deltaTime;
            if (_battito < -0.12f) _battito = Random.Range(3f, 5f);
            foreach (var v in volti)
            {
                if (!v.isVisible) continue;
                Forma(v, "Occhi_Chiusi", _battito < 0 ? 100 : 0);
                Forma(v, "Paura", _pauraOra);
            }
        }

        static void Forma(SkinnedMeshRenderer v, string nome, float quanto)
        {
            var i = v.sharedMesh.GetBlendShapeIndex(nome);
            if (i >= 0) v.SetBlendShapeWeight(i, quanto);
        }
    }
}

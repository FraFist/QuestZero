using System;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// All'inizio di ogni tentativo accende solo il fuoco dell'incendio scelto e lo porta nel punto della variante
    /// ("innesco" nella regia). I punti sono oggetti vuoti con la sigla della pianta come nome: BI1, RF2, QZ1…
    /// </summary>
    public sealed class SceltaFuoco : ParteIncendio
    {
        [Serializable]
        struct Voce
        {
            [Tooltip("ID della regia, es. ciabatta-imballaggi")]
            public string situazione;
            public FuocoVr fuoco;
        }

        [SerializeField] Voce[] fuochi = new Voce[0];
        [Tooltip("Padre degli oggetti vuoti con le sigle")]
        [SerializeField] Transform punti;

        /// <summary>Dove sta una sigla della pianta.</summary>
        public Vector3 Posto(string sigla)
        {
            var p = string.IsNullOrEmpty(sigla) || punti == null ? null : punti.Find(sigla);
            return p != null ? p.position : Vector3.zero;
        }

        void Awake()
        {
            foreach (var v in fuochi) v.fuoco.gameObject.SetActive(false);
        }

        protected override void Ripristina()
        {
            var motore = Incendio.Gestore.Motore;
            foreach (var v in fuochi)
            {
                v.fuoco.gameObject.SetActive(false);
                if (motore == null || v.situazione != motore.Situazione.Id) continue;
                if (punti != null && motore.Variante != null && motore.Variante.Punti.TryGetValue("innesco", out var sigla))
                {
                    var posto = punti.Find(sigla);
                    if (posto != null) v.fuoco.transform.SetPositionAndRotation(posto.position, posto.rotation);
                    else Debug.LogError($"Manca il punto {sigla} per il fuoco di {v.situazione}", this);
                }
                v.fuoco.gameObject.SetActive(true);
            }
        }
    }
}

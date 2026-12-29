using System;
using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Appello al punto di raccolta: si tocca il nome di chi c'è, un secondo tocco toglie il segno. Segnare chi è
    /// rimasto dentro è un errore (RF-2).
    /// </summary>
    public sealed class Tabellone : ParteIncendio
    {
        const float Ripensamento = 2;

        [Serializable]
        public struct Riga
        {
            public string nome;
            public Azionabile sensore;
            public GameObject segno;
            [Tooltip("Il collega da aiutare: c'è solo se è uscito")]
            public bool collega;
        }

        [SerializeField] Riga[] righe;

        float _assente;

        public Riga[] Righe => righe;

        void Awake()
        {
            foreach (var r in righe) r.sensore.Usato += () => r.segno.SetActive(!r.segno.activeSelf);
        }

        protected override void Ripristina()
        {
            _assente = 0;
            foreach (var r in righe) r.segno.SetActive(false);
        }

        public static bool Presente(Riga r) => !r.collega || Incendio.Gestore.Motore.Completato("assistere-collega");

        /// <summary>«Fallo per me»: segnati quelli che ci sono.</summary>
        public void SegnaPresenti()
        {
            foreach (var r in righe) r.segno.SetActive(Presente(r));
        }

        void Update()
        {
            var g = Incendio.Gestore;
            if (!g.InCorso || !g.Motore.Completato("raggiungere-uscita")) return;
            if (righe.Any(r => r.segno.activeSelf && !Presente(r)))
            {
                var prima = _assente;
                _assente += Time.deltaTime;
                if (prima < Ripensamento && _assente >= Ripensamento) g.SegnalaErrore("appello-sbagliato");
            }
            else _assente = 0;
            if (righe.Where(Presente).All(r => r.segno.activeSelf)) g.Completa("fare-appello");
        }
    }
}

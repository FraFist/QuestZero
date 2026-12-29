using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Quando gli altoparlanti ordinano di uscire si accendono a terra frecce verdi, ferme, fino all'uscita libera
    /// più vicina a piedi. Senza lampeggi (RNF-17).
    /// </summary>
    public sealed class FrecceEsodo : ParteIncendio
    {
        const float Distanza = 1.8f, Fuori = 4;

        [SerializeField] PercorsiFuga percorsi;
        [SerializeField] Transform[] uscite;
        [SerializeField] SceltaFuoco fuoco;
        [Tooltip("Una freccia ciascuna, guarda avanti lungo Z")]
        [SerializeField] Transform[] frecce;

        readonly Vector3[] _angoli = new Vector3[64], _migliori = new Vector3[64];
        bool _accese;
        float _prossima;

        public int Visibili => frecce.Count(f => f.gameObject.activeSelf);

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.Messaggio += Accendi;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore != null) Incendio.Gestore.Messaggio -= Accendi;
        }

        protected override void Ripristina() => Spegni();
        protected override void Fine() => Spegni();

        void Accendi(string _)
        {
            _accese = true;
            Traccia();
        }

        void Spegni()
        {
            _accese = false;
            foreach (var f in frecce) f.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!_accese) return;
            if (Incendio.Gestore.Motore.Completato("raggiungere-uscita")) { Spegni(); return; }
            // Restano ferme: si rifanno solo se chi gioca ha preso un'altra strada.
            if (Time.time < _prossima) return;
            _prossima = Time.time + 1;
            var p = Piedi();
            if (frecce.Where(f => f.gameObject.activeSelf).All(f => Vector3.Distance(f.position, p) > Fuori)) Traccia();
        }

        static Vector3 Piedi()
        {
            var t = Giocatore.Attuale.Testa.position;
            return new Vector3(t.x, Giocatore.Attuale.transform.position.y, t.z);
        }

        void Traccia()
        {
            var v = Incendio.Gestore.Motore.Variante;
            string invasa = null, innesco = null;
            v?.Punti.TryGetValue("uscitaInvasa", out invasa);
            v?.Punti.TryGetValue("innesco", out innesco);
            var brucia = fuoco.Posto(innesco);
            var corta = float.MaxValue;
            var quanti = 0;
            foreach (var u in uscite)
            {
                if (u.name == invasa) continue;
                var n = percorsi.Cerca(Piedi(), u.position, _angoli);
                if (n < 2) continue;
                float metri = Mira.PercorsoNelFuoco(_angoli, n, brucia, 2) ? 1000 : 0; // attraverso le fiamme solo se non c'è altro
                for (var i = 1; i < n; i++) metri += Vector3.Distance(_angoli[i - 1], _angoli[i]);
                if (metri >= corta) continue;
                corta = metri;
                quanti = n;
                System.Array.Copy(_angoli, _migliori, n);
            }
            var usate = 0;
            var manca = 1f;
            for (var i = 1; i < quanti; i++)
            {
                var tratto = _migliori[i] - _migliori[i - 1];
                var lungo = tratto.magnitude;
                while (manca < lungo && usate < frecce.Length)
                {
                    var f = frecce[usate++];
                    f.position = _migliori[i - 1] + tratto / lungo * manca + Vector3.up * 0.02f;
                    var piano = Vector3.ProjectOnPlane(tratto, Vector3.up);
                    if (piano.sqrMagnitude > 0.0001f) f.rotation = Quaternion.LookRotation(piano);
                    f.gameObject.SetActive(true);
                    manca += Distanza;
                }
                manca -= lungo;
            }
            for (var i = usate; i < frecce.Length; i++) frecce[i].gameObject.SetActive(false);
        }
    }
}

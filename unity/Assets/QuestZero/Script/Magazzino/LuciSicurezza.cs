using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace QuestZero.Vr
{
    /// <summary>
    /// Tolta la tensione si spengono lampade e schermi della zona e restano le lampade di sicurezza; col quadro
    /// generale vale per tutto l'edificio (RF-2). Le luci sono precalcolate, una serie per quadro: qui si cambia serie,
    /// senza luci in tempo reale.
    /// </summary>
    public sealed class LuciSicurezza : ParteIncendio
    {
        [System.Serializable]
        public struct Serie
        {
            public string quadro;
            public Texture2D[] mappe;
        }

        [System.Serializable]
        public struct Acceso
        {
            public Renderer cosa;
            public string quadro;
            public Material acceso, spento;
        }

        [SerializeField] AmbienteMagazzino ambiente;
        [SerializeField] Texture2D[] normali;
        [SerializeField] Serie[] serie;
        [SerializeField] LuciSpente punti;
        [Tooltip("Lampade e schermi fissi")]
        [SerializeField] Acceso[] accesi;

        readonly HashSet<string> _spenti = new HashSet<string>();
        LightmapData[] _mappe;
        SphericalHarmonicsL2[] _luce;
        int[] _posti;

        /// <summary>Quadro che alimenta questo punto; null all'aperto.</summary>
        public static string QuadroDi(Vector3 p)
        {
            if (p.x < 0 || p.x > 34.8f || p.z > 0 || p.z < -34.8f) return null;
            if (p.y < 3.9f && p.z > -7.06f && p.x > 17.56f) return p.x < 29.56f ? "QR" : "QM";
            return p.x < 17.56f ? "QZ1" : "QZ2";
        }

        public bool Spento(string quadro) => quadro != null && (_spenti.Contains("QG") || _spenti.Contains(quadro));

        protected override void OnEnable()
        {
            base.OnEnable();
            QuadroElettrico.Abbassato += Spegni;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            QuadroElettrico.Abbassato -= Spegni;
            Ripristina();
        }

        void Spegni(string quadro)
        {
            _spenti.Add(quadro);
            Mostra();
        }

        protected override void Ripristina()
        {
            if (_spenti.Count == 0) return;
            _spenti.Clear();
            Mostra();
        }

        void Mostra()
        {
            foreach (var a in accesi)
                if (a.cosa != null) a.cosa.sharedMaterial = Spento(a.quadro) ? a.spento : a.acceso;
            if (ambiente != null) ambiente.TogliTensione(p => Spento(QuadroDi(p)));

            // Due zone spente insieme non hanno una serie loro: conta la più grande, o il buio di tutte.
            var quale = _spenti.Contains("QG") || _spenti.Contains("QZ1") && _spenti.Contains("QZ2") ? "QG"
                : _spenti.OrderBy(q => q.StartsWith("QZ") ? 0 : 1).FirstOrDefault();
            var i = System.Array.FindIndex(serie, s => s.quadro == quale);
            Mappe(i);
            Punti(i);
        }

        void Mappe(int quale)
        {
            var ora = LightmapSettings.lightmaps;
            if (_mappe == null) _mappe = ora;
            if (_mappe.Length != ora.Length) return; // la scena si sta chiudendo
            LightmapSettings.lightmaps = _mappe.Select(m =>
            {
                var n = System.Array.IndexOf(normali, m.lightmapColor);
                return n < 0 || quale < 0 ? m : new LightmapData { lightmapColor = serie[quale].mappe[n] };
            }).ToArray();
        }

        void Punti(int quale)
        {
            var sonde = LightmapSettings.lightProbes;
            if (sonde == null || punti == null) return;
            if (_luce == null)
            {
                _luce = sonde.bakedProbes;
                var dove = new Dictionary<Vector3Int, int>();
                for (var i = 0; i < punti.punti.Length; i++) dove[Chiave(punti.punti[i])] = i;
                _posti = sonde.positions.Select(p => dove.TryGetValue(Chiave(p), out var i) ? i : -1).ToArray();
            }
            if (_luce.Length != sonde.count) return;
            var nuova = (SphericalHarmonicsL2[])_luce.Clone();
            if (quale >= 0)
            {
                var v = punti.serie[quale].valori;
                for (var i = 0; i < nuova.Length; i++)
                    if (_posti[i] >= 0)
                        for (var c = 0; c < 27; c++) nuova[i][c / 9, c % 9] = v[_posti[i] * 27 + c];
            }
            sonde.bakedProbes = nuova;
        }

        static Vector3Int Chiave(Vector3 p) => Vector3Int.RoundToInt(p * 20);
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace QuestZero.Vr
{
    /// <summary>
    /// Tubo di gomma disegnato lungo una linea di punti nel mondo. La forma si ricalcola negli stessi vettori, senza
    /// allocare memoria: 6 lati, 12 triangoli per tratto, un solo disegno.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TuboFlessibile : MonoBehaviour
    {
        const int Lati = 6;

        [Tooltip("Metri. Dai modelli: 0,0164 polvere e schiuma, 0,0184 CO2, 0,032 naspo")]
        [SerializeField] float diametro = 0.0164f;
        [Tooltip("Quanti punti al massimo")]
        [SerializeField] int massimo = 16;

        Mesh _mesh;
        Vector3[] _punti, _vertici, _normali;
        MeshRenderer _disegno;

        public Vector3[] Punti
        {
            get
            {
                Prepara();
                return _punti;
            }
        }

        /// <summary>Spessore: il naspo è più sottile finché l'acqua non entra.</summary>
        public float Gonfio { get; set; } = 1;

        public bool Visibile
        {
            set
            {
                Prepara();
                _disegno.enabled = value;
            }
        }

        void Prepara()
        {
            if (_mesh != null) return;
            _punti = new Vector3[massimo];
            _vertici = new Vector3[massimo * Lati];
            _normali = new Vector3[massimo * Lati];
            var triangoli = new int[(massimo - 1) * Lati * 6];
            for (int i = 0, k = 0; i < massimo - 1; i++)
                for (var j = 0; j < Lati; j++)
                {
                    int a = i * Lati + j, b = i * Lati + (j + 1) % Lati, c = a + Lati, d = b + Lati;
                    triangoli[k++] = a; triangoli[k++] = b; triangoli[k++] = c;
                    triangoli[k++] = b; triangoli[k++] = d; triangoli[k++] = c;
                }
            _mesh = new Mesh { name = "Tubo" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertici;
            _mesh.normals = _normali;
            _mesh.triangles = triangoli;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _disegno = GetComponent<MeshRenderer>();
            _disegno.shadowCastingMode = ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>Disegna i primi "quanti" punti di <see cref="Punti"/>.</summary>
        public void Disegna(int quanti)
        {
            Prepara();
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var scala = transform.lossyScale; // il padre può essere scalato
            var raggio = diametro / 2 * Gonfio;
            var lato = Vector3.right;
            var min = _punti[0];
            var max = _punti[0];
            for (var i = 0; i < massimo; i++)
            {
                var n = Mathf.Min(i, quanti - 1); // i punti in più si schiacciano sull'ultimo
                var lungo = _punti[Mathf.Min(n + 1, quanti - 1)] - _punti[Mathf.Max(n - 1, 0)];
                lungo = lungo.sqrMagnitude < 1e-8f ? Vector3.forward : lungo.normalized;
                lato = Vector3.ProjectOnPlane(lato, lungo);
                if (lato.sqrMagnitude < 1e-4f)
                    lato = Vector3.ProjectOnPlane(Mathf.Abs(lungo.y) < 0.9f ? Vector3.up : Vector3.right, lungo);
                lato.Normalize();
                var altro = Vector3.Cross(lungo, lato);
                min = Vector3.Min(min, _punti[n]);
                max = Vector3.Max(max, _punti[n]);
                for (var j = 0; j < Lati; j++)
                {
                    var angolo = j * 2 * Mathf.PI / Lati;
                    var fuori = lato * Mathf.Cos(angolo) + altro * Mathf.Sin(angolo);
                    var v = _punti[n] + fuori * raggio;
                    _vertici[i * Lati + j] = new Vector3(v.x / scala.x, v.y / scala.y, v.z / scala.z);
                    _normali[i * Lati + j] = fuori;
                }
            }
            _mesh.SetVertices(_vertici);
            _mesh.SetNormals(_normali);
            var b = new Bounds();
            b.SetMinMax(min - Vector3.one * diametro, max + Vector3.one * diametro);
            _mesh.bounds = b;
        }

        /// <summary>
        /// Curva morbida tra due estremi, che pende di più se il tubo è lungo rispetto alla distanza. Riempie
        /// "quanti" punti da "primo" in poi.
        /// </summary>
        public void Curva(int primo, int quanti, Vector3 a, Vector3 direzioneA, Vector3 b, Vector3 direzioneB, float lunghezza)
        {
            var p = Punti;
            var tesa = Vector3.Distance(a, b);
            var pende = Vector3.down * (Mathf.Max(0, lunghezza - tesa) * 0.6f);
            var braccio = Mathf.Max(lunghezza, tesa) / 3;
            Vector3 c1 = a + direzioneA * braccio + pende, c2 = b - direzioneB * braccio + pende;
            for (var i = 0; i < quanti; i++)
            {
                var t = quanti < 2 ? 1 : i / (quanti - 1f);
                var u = 1 - t;
                p[primo + i] = a * (u * u * u) + c1 * (3 * u * u * t) + c2 * (3 * u * t * t) + b * (t * t * t);
            }
        }
    }
}

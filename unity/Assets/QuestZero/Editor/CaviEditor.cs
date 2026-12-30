using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>
    /// Ritocchi alle forme importate di prese e ciabatte: i cavi che finivano a terra nel nulla salgono al piano del banco,
    /// i tubi che finivano in aria spariscono (RF-2).
    /// </summary>
    static class CaviEditor
    {
        const string Cartella = "Assets/QuestZero/Generati/Cavi";

        /// <summary>
        /// Ogni cavo sale dalla sua spina e segue la sua strada, data nel sistema del posto "o", fino all'apparecchio. Il cavo
        /// di alimentazione del modello sparisce: lo fa tutto intero chi mette la presa, di un colore solo.
        /// </summary>
        public static void Ordina(Transform ciabatta, string nome, Transform o, Vector3[][] strade, bool bruciata = false)
        {
            bool Alimentazione(Bounds b) => b.size.x > 0.4f && b.max.y < 0.03f;
            bool Via(Bounds b) => Alimentazione(b) || b.min.y < 0.02f && b.max.y > 0.05f;
            var inizi = new List<Vector3>();
            Rifai(ciabatta, nome, Via, (da, b) =>
            {
                if (!Alimentazione(b)) inizi.Add(da);
                return null;
            }, bruciata, true);
            inizi.Sort((a, b) => a.x.CompareTo(b.x));
            if (inizi.Count != strade.Length) Debug.LogError($"Cavi: {nome} ha {inizi.Count} spine e {strade.Length} apparecchi");
            Rifai(ciabatta, nome, Via, (da, b) =>
            {
                if (Alimentazione(b)) return null;
                Vector3 Qui(Vector3 p) => ciabatta.InverseTransformPoint(o.TransformPoint(p));
                var posto = o.InverseTransformPoint(ciabatta.TransformPoint(da));
                var strada = strade[inizi.FindIndex(p => p == da)];
                var davanti = Mathf.Min(posto.z, 0) - 0.05f;
                var su = new List<Vector3> { da, da + Vector3.up * 0.05f, Qui(new Vector3(posto.x, 0.25f, davanti)) };
                if (strada.Length > 3) su.AddRange(new[] { 0.14f, 0.05f }.Select(giu => Qui(new Vector3(posto.x, strada[0].y - giu, davanti))));
                return su.Concat(strada.Select(Qui)).ToArray();
            }, bruciata);
            var capo = IncendioEditor.Trova(ciabatta, "Cavo");
            var p = ciabatta.InverseTransformPoint(capo.position);
            capo.position = ciabatta.TransformPoint(new Vector3(p.x + 0.475f, 0.018f, 0)); // dove il cavo entra nella ciabatta
        }

        /// <summary>Toglie il tubo che esce sopra la scatola e, della presa, il cavo che scendeva a terra per conto suo.</summary>
        public static void SenzaTubo(Transform o, string modello, float sopra) => Rifai(o, modello + "_senza_tubo", b => b.center.y > sopra || b.size.y > 0.2f, null);

        /// <summary>Le cassette della minuteria sembravano piene di terra: restano vuote.</summary>
        public static void Svuota(Transform o) => Rifai(o, "Scaffaletto_vuoto", b => b.size.z > 0.6f && b.size.x > 0.3f && b.size.x < 0.39f && b.size.y > 0.05f && b.size.y < 0.1f, null);

        static void Rifai(Transform radice, string nome, System.Func<Bounds, bool> via, System.Func<Vector3, Bounds, Vector3[]> nuovo, bool ombra = false, bool prova = false)
        {
            Directory.CreateDirectory(Cartella);
            var fatti = 0;
            foreach (var f in radice.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null))
            {
                var mio = radice.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var m = f.sharedMesh;
                var v = m.vertices.Select(p => mio.MultiplyPoint3x4(p)).ToArray();
                var n = m.normals;
                var uv = m.uv;
                var gruppo = Pezzi(v, m);
                var ingombri = new Dictionary<int, Bounds>();
                for (var i = 0; i < v.Length; i++)
                {
                    if (!ingombri.TryGetValue(gruppo[i], out var b)) b = new Bounds(v[i], Vector3.zero);
                    b.Encapsulate(v[i]);
                    ingombri[gruppo[i]] = b;
                }
                var tolti = new HashSet<int>(ingombri.Where(x => via(x.Value)).Select(x => x.Key));
                if (tolti.Count == 0) continue;
                if (!prova) fatti += tolti.Count;

                var punti = v.ToList();
                var normali = n.Select(x => mio.MultiplyVector(x).normalized).ToList();
                var colori = uv.ToList();
                var sotto = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s)).ToArray();
                var tenuti = sotto.Select(t => new List<int>()).ToArray();
                var parte = new Dictionary<int, int>();
                for (var s = 0; s < sotto.Length; s++)
                    for (var t = 0; t < sotto[s].Length; t += 3)
                    {
                        if (tolti.Contains(gruppo[sotto[s][t]])) parte[gruppo[sotto[s][t]]] = s;
                        else tenuti[s].AddRange(new[] { sotto[s][t], sotto[s][t + 1], sotto[s][t + 2] });
                    }
                if (nuovo != null)
                    foreach (var g in tolti)
                    {
                        var suoi = Enumerable.Range(0, v.Length).Where(i => gruppo[i] == g).ToArray();
                        var primo = suoi.OrderBy(i => Mathf.Abs(v[i].z)).First(); // il cavo parte dalla spina, sull'asse della ciabatta
                        var bocca = suoi.Where(i => Vector3.Distance(v[i], v[primo]) < 0.008f).ToArray();
                        var da = bocca.Aggregate(Vector3.zero, (a, i) => a + v[i]) / bocca.Length;
                        var strada = nuovo(da, ingombri[g]);
                        if (strada != null) Tubo(strada, 0.0042f, uv[ombra ? primo : suoi.OrderByDescending(i => Mathf.Abs(v[i].z)).First()], // il capo lontano: vicino alla spina è in ombra
                             punti, normali, colori, tenuti[parte[g]]);
                    }
                if (prova) continue;
                var indietro = mio.inverse;
                var fatto = new Mesh { name = nome + "_" + f.name };
                fatto.vertices = punti.Select(p => indietro.MultiplyPoint3x4(p)).ToArray();
                fatto.normals = normali.Select(x => indietro.MultiplyVector(x).normalized).ToArray();
                fatto.uv = colori.ToArray();
                fatto.subMeshCount = tenuti.Length;
                for (var s = 0; s < tenuti.Length; s++) fatto.SetTriangles(tenuti[s], s);
                fatto.RecalculateTangents();
                fatto.RecalculateBounds();
                f.sharedMesh = Salva(fatto);
            }
            if (prova) return;
            Debug.Log($"Cavi: {nome}, {fatti} pezzi rifatti");
            if (fatti == 0) Debug.LogError("Cavi: niente da rifare in " + nome);
        }

        internal static Mesh Salva(Mesh m)
        {
            var file = $"{Cartella}/{m.name}.asset";
            var c = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if (c == null)
            {
                AssetDatabase.CreateAsset(m, file);
                return m;
            }
            EditorUtility.CopySerialized(m, c);
            return c;
        }

        /// <summary>Un cavo fermo tra due punti, appoggiato a terra.</summary>
        public static void Filo(Transform padre, string nome, Vector3[] strada, Material materiale)
        {
            Directory.CreateDirectory(Cartella);
            var o = new GameObject("Cavo fermo").transform;
            o.SetParent(padre, false);
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            Tubo(strada, 0.0055f, Vector2.zero, p, n, uv, t);
            var m = new Mesh { name = "Filo_" + nome };
            m.SetVertices(p);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            o.gameObject.AddComponent<MeshFilter>().sharedMesh = Salva(m);
            o.gameObject.AddComponent<MeshRenderer>().sharedMaterial = materiale;
        }

        static void Tubo(Vector3[] strada, float raggio, Vector2 colore, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            const int Lati = 8, Passi = 7;
            var linea = new List<Vector3>();
            for (var i = 0; i + 1 < strada.Length; i++)
            {
                Vector3 a = strada[Mathf.Max(0, i - 1)], b = strada[i], c = strada[i + 1], d = strada[Mathf.Min(strada.Length - 1, i + 2)];
                // Tangenti lunghe quanto il tratto più corto: il cavo non si gonfia dalla parte opposta prima di una curva.
                Vector3 parte = (c - a).normalized * Mathf.Min(i > 0 ? Vector3.Distance(a, b) : float.MaxValue, Vector3.Distance(b, c));
                Vector3 arriva = (d - b).normalized * Mathf.Min(i + 2 < strada.Length ? Vector3.Distance(c, d) : float.MaxValue, Vector3.Distance(b, c));
                for (var k = 0; k < Passi; k++)
                {
                    var x = k / (float)Passi;
                    float x2 = x * x, x3 = x2 * x;
                    linea.Add((2 * x3 - 3 * x2 + 1) * b + (x3 - 2 * x2 + x) * parte + (3 * x2 - 2 * x3) * c + (x3 - x2) * arriva);
                }
            }
            linea.Add(strada[strada.Length - 1]);
            var inizio = v.Count;
            var lato = Vector3.right;
            for (var i = 0; i < linea.Count; i++)
            {
                var verso = (linea[Mathf.Min(i + 1, linea.Count - 1)] - linea[Mathf.Max(i - 1, 0)]).normalized;
                lato = Vector3.ProjectOnPlane(lato, verso).normalized;
                if (lato == Vector3.zero) lato = Vector3.Cross(verso, Mathf.Abs(verso.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                var alto = Vector3.Cross(verso, lato);
                for (var k = 0; k < Lati; k++)
                {
                    var g = k * Mathf.PI * 2 / Lati;
                    var fuori = lato * Mathf.Cos(g) + alto * Mathf.Sin(g);
                    v.Add(linea[i] + fuori * raggio);
                    n.Add(fuori);
                    uv.Add(colore);
                }
            }
            for (var i = 0; i + 1 < linea.Count; i++)
                for (var k = 0; k < Lati; k++)
                {
                    int a = inizio + i * Lati + k, b = inizio + i * Lati + (k + 1) % Lati;
                    // Il fronte guarda fuori, dove guarda la normale.
                    var giro = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[a + Lati] - v[a]), n[a] + n[b]) > 0;
                    t.AddRange(giro ? new[] { a, b, a + Lati, b, b + Lati, a + Lati } : new[] { a, a + Lati, b, b, a + Lati, b + Lati });
                }
        }

        /// <summary>A quale pezzo staccato appartiene ogni vertice; i vertici doppi nello stesso punto contano come uno.</summary>
        static int[] Pezzi(Vector3[] v, Mesh m)
        {
            var padre = Enumerable.Range(0, v.Length).ToArray();
            int Capo(int i)
            {
                while (padre[i] != i) i = padre[i] = padre[padre[i]];
                return i;
            }
            var visti = new Dictionary<Vector3Int, int>();
            for (var i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 50000);
                if (visti.TryGetValue(k, out var j)) padre[Capo(i)] = Capo(j);
                else visti[k] = i;
            }
            for (var s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (var i = 0; i < t.Length; i += 3)
                {
                    padre[Capo(t[i])] = Capo(t[i + 1]);
                    padre[Capo(t[i + 1])] = Capo(t[i + 2]);
                }
            }
            return Enumerable.Range(0, v.Length).Select(Capo).ToArray();
        }
    }
}

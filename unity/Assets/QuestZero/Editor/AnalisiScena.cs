using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>Conta oggetti, triangoli, luci e materiali di una scena, per i numeri prima e dopo l'alleggerimento.</summary>
    public static class AnalisiScena
    {
        /// <summary>Da riga di comando: -executeMethod ...AnalisiScena.DaRigaDiComando -scena percorso -rapporto file.txt</summary>
        public static void DaRigaDiComando()
        {
            var scena = EditorSceneManager.OpenScene(Argomento("-scena"));
            System.IO.File.WriteAllText(Argomento("-rapporto"), Rapporto(scena));
        }

        public static string Argomento(string nome)
        {
            var a = System.Environment.GetCommandLineArgs();
            var i = System.Array.IndexOf(a, nome);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public static string Rapporto(Scene scena)
        {
            var s = new StringBuilder();
            s.AppendLine($"Scena {scena.path}");
            foreach (var radice in scena.GetRootGameObjects())
            {
                Riga(s, radice.transform, 0);
                foreach (Transform figlio in radice.transform)
                {
                    Riga(s, figlio, 1);
                    foreach (Transform nipote in figlio) Riga(s, nipote, 2);
                }
            }
            var luci = Tutti<Light>(scena).ToList();
            s.AppendLine($"\nLuci: {luci.Count}");
            foreach (var l in luci)
                s.AppendLine($"  {Percorso(l.transform)} {l.type} {l.lightmapBakeType} ombre={l.shadows} int={l.intensity} raggio={l.range} attiva={l.isActiveAndEnabled} pos={l.transform.position}");
            var disegni = Tutti<MeshRenderer>(scena).ToList();
            s.AppendLine($"\nMateriali: {disegni.SelectMany(r => r.sharedMaterials).Distinct().Count()}");
            foreach (var g in disegni.SelectMany(r => r.sharedMaterials).GroupBy(m => m).OrderByDescending(g => g.Count()))
                s.AppendLine($"  {g.Count(),5} {(g.Key == null ? "MANCANTE" : $"{g.Key.name} [{g.Key.shader.name}] coda={g.Key.renderQueue}")}");
            s.AppendLine("\nMesh più pesanti (triangoli totali):");
            foreach (var g in disegni.Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null)
                         .GroupBy(f => f.sharedMesh).OrderByDescending(g => g.Count() * Triangoli(g.Key)).Take(30))
                s.AppendLine($"  {g.Count(),5} x {Triangoli(g.Key),7} {g.Key.name}");
            return s.ToString();
        }

        static void Riga(StringBuilder s, Transform t, int livello)
        {
            var r = t.GetComponentsInChildren<MeshRenderer>(true);
            var tri = r.Select(x => x.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null).Sum(f => Triangoli(f.sharedMesh));
            s.AppendLine($"{new string(' ', livello * 2)}{t.name}: attivo={t.gameObject.activeSelf} disegni={r.Length} triangoli={tri} collisori={t.GetComponentsInChildren<Collider>(true).Length} fissi={r.Count(x => x.gameObject.isStatic)} pos={t.position}");
        }

        public static long Triangoli(Mesh m)
        {
            long n = 0;
            for (var i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
            return n;
        }

        static IEnumerable<T> Tutti<T>(Scene scena) where T : Component =>
            scena.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<T>(true));

        public static string Percorso(Transform t) => t.parent == null ? t.name : Percorso(t.parent) + "/" + t.name;
    }
}

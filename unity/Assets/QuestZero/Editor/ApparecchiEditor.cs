using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>
    /// Ciò che è attaccato alle ciabatte: ogni cavo arriva a un apparecchio che si riconosce (RF-2). Schermi, stampante e
    /// bilancia ci sono già sui banchi; qui si aggiungono i caricabatterie di avvitatori, palmari e radio.
    /// </summary>
    static class ApparecchiEditor
    {
        enum C { Nero, Grigio, Giallo, Schermo, Verde, Bianco, Rosso, Scuro }
        static readonly string[] Colori = { "#1b1c1f", "#5b6066", "#e0a313", "#3f9fc4", "#38c25a", "#d8d8d2", "#c2321f", "#0d0e10" };
        const float Piano = 0.905f, Riga = 0.31f, Foro = 0.2f, PianoMensola = 0.86f;

        /// <summary>Un posto dove finisce un cavo, visto dalla ciabatta: il foro nel piano e l'attacco dell'apparecchio.</summary>
        struct Attacco
        {
            public Vector3 Foro, Fine;
            public int Posto; // quale caricabatterie, -1 se l'apparecchio è già del banco
        }

        static Vector3 SulBanco(string sigla, float x, float y, float z) => sigla == "OP" ? new Vector3(x * 1.238f + 0.8f, y, z) : new Vector3(x, y, z);

        static List<Attacco> Tutti(string sigla)
        {
            var r = new List<Attacco>();
            if (sigla == "CR")
            {
                for (var i = 0; i < 6; i++) r.Add(new Attacco { Fine = new Vector3(-0.36f + 0.15f * i, PianoMensola + 0.014f, 0.04f), Posto = i });
                return r;
            }
            var grande = sigla.StartsWith("BI") || sigla == "OP";
            var foro = SulBanco(sigla, grande ? -0.66f : -0.53f, Piano, Foro);
            Attacco Del(float x, float y, float z, Vector3 f) => new Attacco { Fine = SulBanco(sigla, x, y, z), Foro = f, Posto = -1 };
            if (grande) r.Add(Del(0.66f, Piano + 0.01f, 0.168f, SulBanco(sigla, 0.66f, Piano, 0.27f))); // schermo
            if (sigla == "BE")
            {
                r.Add(Del(0.55f, Piano + 0.05f, 0.172f, new Vector3(0.55f, Piano, 0.26f))); // stampante di etichette
                r.Add(Del(-0.58f, Piano + 0.025f, 0.172f, foro)); // bilancia
            }
            if (sigla == "BR") r.Add(Del(-0.05f, Piano + 0.01f, 0.205f, new Vector3(-0.05f, Piano, 0.28f))); // schermo
            var primo = r.Count;
            for (var i = 0; i < (grande ? 5 : 4); i++)
                r.Add(new Attacco { Fine = SulBanco(sigla, (grande ? -0.92f : -0.73f) + 0.13f * i, Piano + 0.014f, Riga - 0.062f), Foro = foro, Posto = i });
            if (sigla == "BR") r.Add(Del(-0.54f, Piano + 0.01f, -0.04f, foro)); // lettore di codici
            return r;
        }

        /// <summary>Quanti cavi ha la ciabatta di sempre: gli altri apparecchi ci sono solo quando è sovraccarica.</summary>
        static int Solite(string sigla) => sigla == "BI3" || sigla == "BR" ? 2 : 3;

        /// <summary>Le strade dei cavi, da sinistra a destra come le spine.</summary>
        public static Vector3[][] Strade(string sigla, bool sovraccarica)
        {
            var scelti = Tutti(sigla).Take(sovraccarica ? 6 : Solite(sigla)).OrderBy(a => a.Fine.x).ToArray();
            return scelti.Select((a, i) =>
            {
                if (sigla == "CR") return new[] { new Vector3(a.Fine.x, PianoMensola - 0.07f, -0.02f), new Vector3(a.Fine.x, PianoMensola + 0.03f, -0.015f), a.Fine };
                var insieme = scelti.Where(b => b.Foro == a.Foro).ToList();
                var f = a.Foro + Vector3.right * ((insieme.IndexOf(a) - (insieme.Count - 1) / 2f) * 0.0095f);
                var sotto = Piano - 0.05f - 0.004f * (i % 3);
                return new[] { new Vector3(f.x, sotto, f.z - 0.05f), new Vector3(f.x, Piano - 0.02f, f.z), new Vector3(f.x, Piano + 0.018f, f.z + (a.Fine.z > f.z ? 0.006f : -0.006f)), a.Fine };
            }).ToArray();
        }

        /// <summary>I caricabatterie di sempre, oppure quelli in più della ciabatta sovraccarica.</summary>
        public static void Metti(Transform padre, string sigla, bool inPiu)
        {
            var o = new GameObject("Apparecchi").transform;
            o.SetParent(padre, false);
            var tutti = Tutti(sigla);
            foreach (var a in inPiu ? tutti.Skip(Solite(sigla)).Take(6 - Solite(sigla)) : tutti.Take(Solite(sigla)))
                if (a.Posto >= 0) Oggetto(o, new[] { "avvitatore", "palmare", "radio" }[a.Posto % 3], new Vector3(a.Fine.x, a.Fine.y - 0.014f, a.Fine.z + 0.062f));
            if (inPiu) return;
            if (sigla == "CR") Oggetto(o, "mensola", new Vector3(0.015f, PianoMensola, 0.11f));
            foreach (var f in tutti.Where(a => a.Foro != Vector3.zero).Select(a => a.Foro).Distinct()) Oggetto(o, "passacavo", f);
        }

        static void Oggetto(Transform padre, string nome, Vector3 posto)
        {
            var o = new GameObject(nome).transform;
            o.SetParent(padre, false);
            o.localPosition = posto;
            var f = new Forme();
            switch (nome)
            {
                case "avvitatore": // base con la batteria infilata sopra
                    f.Scatola(0, 0.022f, 0, 0.105f, 0.044f, 0.125f, 0.008f, C.Nero);
                    f.Scatola(0, 0.030f, -0.0625f, 0.07f, 0.016f, 0.004f, 0.0015f, C.Giallo);
                    f.Scatola(0.036f, 0.046f, -0.045f, 0.012f, 0.004f, 0.012f, 0.0015f, C.Verde);
                    f.Scatola(0, 0.066f, 0.012f, 0.078f, 0.05f, 0.09f, 0.01f, C.Giallo);
                    f.Scatola(0, 0.096f, 0.012f, 0.066f, 0.022f, 0.076f, 0.007f, C.Nero);
                    break;
                case "palmare": // culla con il palmare in piedi
                    f.Scatola(0, 0.018f, 0, 0.1f, 0.036f, 0.12f, 0.008f, C.Grigio);
                    f.Scatola(0.036f, 0.036f, -0.045f, 0.012f, 0.004f, 0.012f, 0.0015f, C.Verde);
                    f.Gira(new Vector3(0, 0.02f, 0.012f), 14);
                    f.Scatola(0, 0.085f, 0, 0.074f, 0.16f, 0.024f, 0.008f, C.Nero);
                    f.Scatola(0, 0.1f, -0.0125f, 0.06f, 0.098f, 0.003f, 0.001f, C.Schermo);
                    foreach (var x in new[] { -1, 1 }) f.Scatola(x * 0.03f, 0.157f, 0, 0.02f, 0.02f, 0.028f, 0.007f, C.Giallo);
                    break;
                case "radio": // ricetrasmittente nella sua base
                    f.Scatola(0, 0.02f, 0, 0.09f, 0.04f, 0.11f, 0.008f, C.Nero);
                    f.Scatola(0.03f, 0.04f, -0.04f, 0.012f, 0.004f, 0.012f, 0.0015f, C.Rosso);
                    f.Scatola(0, 0.085f, 0.01f, 0.056f, 0.11f, 0.034f, 0.009f, C.Grigio);
                    f.Scatola(0, 0.118f, -0.0075f, 0.036f, 0.018f, 0.003f, 0.001f, C.Schermo);
                    for (var i = 0; i < 4; i++) f.Scatola(0, 0.078f + i * 0.007f, -0.0075f, 0.034f, 0.003f, 0.003f, 0.001f, C.Scuro);
                    f.Scatola(0.016f, 0.147f, 0.01f, 0.014f, 0.018f, 0.014f, 0.005f, C.Nero);
                    f.Scatola(-0.016f, 0.185f, 0.01f, 0.012f, 0.1f, 0.012f, 0.005f, C.Nero);
                    break;
                case "mensola": // sul muro, con due staffe
                    f.Scatola(0, -0.012f, 0, 0.94f, 0.024f, 0.18f, 0.004f, C.Bianco);
                    foreach (var x in new[] { -0.36f, 0.36f })
                    {
                        f.Scatola(x, -0.09f, 0.08f, 0.025f, 0.14f, 0.012f, 0.003f, C.Grigio);
                        f.Scatola(x, -0.031f, 0, 0.025f, 0.012f, 0.16f, 0.003f, C.Grigio);
                    }
                    break;
                case "passacavo":
                    f.Scatola(0, 0.002f, 0, 0.078f, 0.008f, 0.05f, 0.0035f, C.Grigio);
                    f.Scatola(0, 0.0055f, 0, 0.062f, 0.003f, 0.034f, 0.001f, C.Scuro);
                    break;
                default: throw new System.ArgumentException(nome);
            }
            o.gameObject.AddComponent<MeshFilter>().sharedMesh = CaviEditor.Salva(f.Mesh("Apparecchio_" + nome));
            o.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Tavolozza();
        }

        /// <summary>Un materiale solo per tutti: ogni pezzo prende il suo colore da una casella della figura.</summary>
        static Material Tavolozza()
        {
            var m = MontaggioQuest.Materiale("Apparecchi", Color.white);
            const string file = "Assets/QuestZero/Generati/Cavi/Tavolozza.asset";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            if (t == null)
            {
                t = new Texture2D(Colori.Length, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.CreateAsset(t, file);
            }
            for (var i = 0; i < Colori.Length; i++)
            {
                ColorUtility.TryParseHtmlString(Colori[i], out var c);
                t.SetPixel(i, 0, c);
            }
            t.Apply();
            EditorUtility.SetDirty(t);
            m.SetTexture("_BaseMap", t);
            return m;
        }

        /// <summary>Scatole con gli spigoli arrotondati, unite in un pezzo solo.</summary>
        sealed class Forme
        {
            readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();
            Matrix4x4 _m = Matrix4x4.identity;

            public void Gira(Vector3 perno, float gradi) => _m = Matrix4x4.TRS(perno, Quaternion.Euler(gradi, 0, 0), Vector3.one) * Matrix4x4.Translate(-perno);

            public void Scatola(float x, float y, float z, float largo, float alto, float fondo, float r, C colore)
            {
                var meta = new Vector3(largo, alto, fondo) / 2;
                var dentro = meta - Vector3.one * r;
                for (var asse = 0; asse < 3; asse++)
                    foreach (var verso in new[] { -1, 1 })
                    {
                        int u = (asse + 1) % 3, w = (asse + 2) % 3, da = _v.Count;
                        float[] Passi(int a) => new[] { -meta[a], -meta[a] + r * 0.4f, -dentro[a], dentro[a], meta[a] - r * 0.4f, meta[a] };
                        foreach (var a in Passi(u))
                            foreach (var b in Passi(w))
                            {
                                var p = Vector3.zero;
                                p[asse] = verso * meta[asse];
                                p[u] = a;
                                p[w] = b;
                                var cuore = Vector3.Max(-dentro, Vector3.Min(dentro, p));
                                var n = (p - cuore).normalized;
                                _v.Add(_m.MultiplyPoint3x4(new Vector3(x, y, z) + cuore + n * r));
                                _n.Add(_m.MultiplyVector(n));
                                _uv.Add(new Vector2(((int)colore + 0.5f) / Colori.Length, 0.5f));
                            }
                        for (var i = 0; i < 5; i++)
                            for (var j = 0; j < 5; j++)
                            {
                                int a = da + i * 6 + j, b = a + 1, c = a + 6, d = c + 1;
                                _t.AddRange(verso > 0 ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                            }
                    }
            }

            public Mesh Mesh(string nome)
            {
                var m = new Mesh { name = nome };
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetUVs(0, _uv);
                m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}

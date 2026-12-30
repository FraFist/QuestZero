using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using QuestZero.Scenario;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>
    /// Mette nel magazzino leggero gli oggetti dello scenario, dalle coordinate di docs/scenari/punti.json. Ciò che sta
    /// fermo (Arreda) si unisce al resto e prende le luci precalcolate; ciò che si usa (Monta) va nell'oggetto "Gioco".
    /// Lo chiama MagazzinoQuest.Genera: non si lancia da solo.
    /// </summary>
    public static class MontaggioQuest
    {
        const string Radice = "Assets/QuestZero", Materiali = Radice + "/Materiali/Scenario";
        const float Muro = 0.065f; // metà spessore delle pareti

        // Fronte -Z: 0 guarda a sud, 90 a ovest, 180 a nord, 270 a est.
        static readonly (string Sigla, Vector3 Posto, float Gradi)[] Pulsanti =
        {
            ("AL1", new Vector3(8.7f, 0, -9.06f - Muro), 0), ("AL2", new Vector3(3.45f, 0, -9.06f - Muro), 0),
            ("AL3", new Vector3(34.195f, 0, -12.2f), 90), ("AL4", new Vector3(28.6f, 0, -34.76f + Muro), 180),
            ("AL5", new Vector3(3.1f, 4.08f, -0.06f - Muro), 0), ("AL6", new Vector3(34.8f - Muro, 4.08f, -1), 90),
            ("AL7", new Vector3(17.56f + Muro, 0, -3), 270),
        };

        static readonly (string Sigla, Vector3 Posto, float Gradi)[] Quadri =
        {
            ("QG", new Vector3(Muro, 0, -7.6f), 270), ("QR", new Vector3(20.2f, 0, -7.06f + Muro), 180),
            ("QZ1", new Vector3(Muro, 0, -28), 270), ("QZ2", new Vector3(34.8f - Muro, 0, -30), 90),
            ("QM", new Vector3(34.8f - Muro, 0, -3.4f), 90),
        };

        static readonly (string Sigla, Vector3 Posto, float Gradi)[] Naspi =
        {
            ("N1", new Vector3(Muro, 1.2f, -15.6f), 270), ("N2", new Vector3(34.8f - Muro, 1.2f, -27.6f), 90),
        };

        // Dove si mette il mucchio che ostacola il passaggio, davanti ai rifiuti che stanno al loro posto.
        // I rifiuti del giro stanno davanti a un'uscita di sicurezza, quella più vicina al cumulo con la stessa sigla.
        static readonly (string Sigla, string Uscita)[] Ingombri = { ("RF1", "U3"), ("RF2", "U2"), ("RF3", "U5"), ("RF4", "U4") };
        /// <summary>Il passaggio da liberare: dalla soglia a due metri dentro, largo più della porta.</summary>
        static readonly Bounds Passaggio = new Bounds(new Vector3(0, 1, 0.1f), new Vector3(2, 2.4f, 2));

        static PezzoMobile[] Rifiuti(Transform t, string _) => new[]
        {
            Scatole(t, new Vector3(-0.52f, 0, 0.1f), 8, 0.8f), Scatole(t, new Vector3(0.45f, 0, 0.2f), 125, 0.72f),
            Scatole(t, new Vector3(0.05f, 0, -0.5f), 200, 0.62f), Scatola(t, "B", new Vector3(0, 0, 0.45f), 30),
        };

        static PezzoMobile[] SottoSerranda(Transform t) => new[]
        {
            Scatole(t, Vector3.zero, 0, 0.7f), Scatole(t, new Vector3(1.35f, 0, 0.1f), 70, 0.8f), Scatola(t, "A", new Vector3(2.5f, 0, -0.1f), 15),
        };

        static void DavantiA(Transform o, Transform uscita) =>
            o.SetPositionAndRotation(new Vector3(uscita.position.x, 0, uscita.position.z) - uscita.forward * 0.6f, uscita.rotation);

        /// <summary>Rimette davanti alle uscite e sotto la serranda i rifiuti di una scena già pronta: niente luci da ricalcolare.</summary>
        public static void RifaiPericoli()
        {
            var scena = EditorSceneManager.OpenScene("Assets/QuestZero/Scene/incendio-magazzino.unity");
            var pericoli = Object.FindObjectsByType<PericoloGiro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var uscite = GameObject.Find("Uscite dello scenario").transform;
            foreach (var p in pericoli.Where(p => p.Chiave == "rifiuti" || p.Chiave == "portaBloccata" && p.Sigla == "PT2"))
            {
                var segno = p.transform.Find("Segno");
                foreach (Transform f in segno.Cast<Transform>().ToArray()) Object.DestroyImmediate(f.gameObject);
                var so = new SerializedObject(p);
                if (p.Chiave == "rifiuti")
                {
                    DavantiA(p.transform, uscite.Find(Ingombri.First(i => i.Sigla == p.Sigla).Uscita));
                    so.FindProperty("spazio").boundsValue = Passaggio;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                IncendioEditor.Imposta(p, "pezzi", p.Chiave == "rifiuti" ? Rifiuti(segno, p.Sigla) : SottoSerranda(segno));
                Debug.Log($"Pericolo rifatto: {p.name} in {p.transform.position}");
            }
            EditorSceneManager.SaveScene(scena);
            AssetDatabase.SaveAssets();
        }

        static readonly string[] Ciabatte = { "BI1", "BI2", "BI3", "OP", "BE", "BR", "CR" };
        static readonly Dictionary<string, float> Giro = new Dictionary<string, float> { ["BR"] = 90, ["CR"] = 270,
            ["RF1"] = 180, ["RF2"] = 180, ["RF4"] = 180, // il fronte del mucchio verso chi arriva
            ["SA1"] = 90, ["SA2"] = 90, ["SA3"] = 90, ["SA4"] = 90, ["SA5"] = 90, ["SA6"] = 90 }; // le file corrono da nord a sud

        static readonly Dictionary<string, (Vector3 Posto, float Gradi)> PostiEstintori = new Dictionary<string, (Vector3, float)>();

        // Postazioni che nella pianta di Paola non ci sono, con il verso: la parete sta alle spalle.
        static readonly Dictionary<string, float> EstintoriNuovi = new Dictionary<string, float> { ["PE8"] = 180, ["PE9"] = 90, ["PE10"] = 270 };

        static JObject LeggiPunti() => JObject.Parse(File.ReadAllText("../docs/scenari/punti.json"));

        static Vector3 Posto(JToken p, float quota = 0) => new Vector3((float)p["x"], quota, -(float)p["d"]);

        // --- Ciò che sta fermo ---

        public static void Arreda(Transform magazzino, AmbienteMagazzino vivo)
        {
            Directory.CreateDirectory(Materiali);
            var punti = LeggiPunti();
            PostiEstintori.Clear();
            foreach (var t in magazzino.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (t == null) continue;
                var segnaposto = System.Text.RegularExpressions.Regex.IsMatch(t.name, "^(AL[1-7]|PE[1-7]|N[12]|QG|QR|QZ[12]|N[12]_Naspo_a_parete(_Targa)?)$");
                if (!segnaposto) continue;
                if (t.name.StartsWith("PE")) PostiEstintori[t.name] = (t.position, t.eulerAngles.y);
                foreach (Transform f in t.Cast<Transform>().ToArray()) Object.DestroyImmediate(f.gameObject);
                foreach (var c in t.GetComponents<Component>().Where(c => !(c is Transform)).ToArray()) Object.DestroyImmediate(c);
            }

            foreach (var p in EstintoriNuovi) PostiEstintori[p.Key] = (Posto(punti[p.Key]), p.Value);
            // La pianta e punti.json devono dire la stessa cosa.
            foreach (var p in PostiEstintori.Where(p => punti[p.Key] != null && Vector3.Distance(p.Value.Posto, Posto(punti[p.Key], p.Value.Posto.y)) > 0.05f))
                Debug.LogWarning($"{p.Key} in scena è in {p.Value.Posto}, in punti.json in {Posto(punti[p.Key])}");

            var fermi = Figlio(magazzino, "Arredi dello scenario");
            Banco(magazzino, fermi, "BE", punti["BE"]);
            Banco(magazzino, fermi, "BR", punti["BR"]);
            foreach (var s in Ciabatte)
            {
                var o = Figlio(fermi, "Presa " + s);
                o.SetPositionAndRotation(Posto(punti[s]), Quaternion.Euler(0, Giro.TryGetValue(s, out var g) ? g : 0, 0));
                // La canalina che porta la corrente alla presa: dal pavimento al piano del banco, o lungo il muro.
                Forma(o, PrimitiveType.Cube, s == "CR" ? new Vector3(ColonnaPresa(s), 1.3f, 0.19f) : new Vector3(ColonnaPresa(s), 0.41f, 0.1f),
                    s == "CR" ? new Vector3(0.14f, 2.6f, 0.2f) : new Vector3(0.14f, 0.82f, 0.08f), "Grigio chiaro", new Color(0.62f, 0.64f, 0.66f));
            }
            Rifiuti(magazzino);
            Taniche(magazzino);
            Scaffali(magazzino, fermi);

            foreach (var p in PostiEstintori) Postazione(fermi, p.Key, p.Value.Posto, p.Value.Gradi);
            foreach (var p in Pulsanti) Cartello(fermi, "iso_F005", p.Posto + Vector3.up * 1.75f, p.Gradi, 0.24f, 0.24f);
            foreach (var p in Naspi) Cartello(fermi, "iso_F002", p.Posto + Vector3.up * 0.75f, p.Gradi, 0.3f, 0.3f);
            foreach (var p in Quadri) Cartello(fermi, "iso_W012", p.Posto + Vector3.up * 2.05f, p.Gradi, 0.2f, 0.2f);
            foreach (var u in Uscite(magazzino))
                Cartello(fermi, "uscita_luminosa", u.position + Vector3.up * 2.62f + u.forward * 0.42f, u.eulerAngles.y, 0.9f, 0.45f);
            // Lampade di sicurezza, con la loro batteria: sopra le uscite e ai lati delle porte tagliafuoco.
            foreach (var u in Uscite(magazzino)) Sicurezza(fermi, u.position + Vector3.up * 3.05f + u.forward * 0.4f, u.eulerAngles.y);
            Sicurezza(fermi, new Vector3(9.2f, 2.75f, -9.2f), 180);
            Sicurezza(fermi, new Vector3(9.2f, 2.75f, -8.9f), 0);
            Sicurezza(fermi, new Vector3(20.6f, 2.75f, -7.2f), 180);
            Sicurezza(fermi, new Vector3(20.6f, 2.75f, -6.9f), 0);
            foreach (var d in new[] { 14f, 24.5f })
            {
                Sicurezza(fermi, new Vector3(0.06f, 3, -d), 270);
                Sicurezza(fermi, new Vector3(34.74f, 3, -d), 90);
            }
            // Punto di raccolta
            Cartello(fermi, "raccolta", new Vector3(-10.5f, 2.49f, 8.5f), -45, 1.4f, 0.7f);
            Esterno(magazzino);
            Superfici(magazzino, fermi);
            Macchine(magazzino, fermi);
            Banchi(magazzino, fermi, vivo);
            Uffici(magazzino, fermi, vivo);
            Metallo(magazzino, fermi);
            Montacarichi(fermi, vivo);
            Avvolgibili(fermi, vivo);
            Riempi(magazzino, fermi, "arredi");
            Riempi(magazzino, fermi, "arredi_estetica");
        }

        /// <summary>Gli arredi di docs/scenari/arredi.json e arredi_estetica.json: stesse coordinate di punti.json, un urto a scatola per chi sta a terra.</summary>
        static void Riempi(Transform magazzino, Transform fermi, string elenco)
        {
            var o = Figlio(fermi, elenco);
            var quanti = 0;
            foreach (var p in JObject.Parse(File.ReadAllText($"../docs/scenari/{elenco}.json")).Properties().Where(p => p.Value is JObject))
            {
                var a = (JObject)p.Value;
                var nome = (string)a["modello"];
                var posto = Posto(a, (float)a["y"]);
                if ((string)a["sostituisce"] is string via)
                {
                    var vecchia = fermi.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x != null && x.name == via);
                    if (vecchia != null) Object.DestroyImmediate(vecchia.gameObject);
                    else Debug.LogError($"{p.Name}: non trovo {via} da sostituire");
                }
                var t = (string)a["versione"] == "lontano" ? Leggero(o, nome, posto, (float)a["gradi"]) : Pezzo(o, nome, posto, (float)a["gradi"], 1);
                t.name = p.Name + " " + nome;
                quanti++;
                if ((string)a["acceso"] is string parte)
                {
                    IncendioEditor.Trova(t, parte); // se manca lo dice subito
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name != parte).ToArray()) Object.DestroyImmediate(r);
                }
                if (a["tinta"] != null) Tinta(t, (string)a["tinta"]);
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if (nome == "Decalcomanie") r.sharedMaterial = Ritagliato(r.sharedMaterial);
                    else if (r.name == "Cielo") r.sharedMaterial = Luminoso(r.sharedMaterial, 0.8f);
                if (!(a["blocco"] is JArray b) || nome == "Cartelli_Zona" || nome == "Bacheca_Sicurezza") continue;
                var misure = Ingombro(t.gameObject);
                var urto = Figlio(o, "Urto " + p.Name).gameObject.AddComponent<BoxCollider>();
                urto.transform.position = new Vector3((float)b[0] + (float)b[2] / 2, misure.center.y, -(float)b[1] - (float)b[3] / 2);
                urto.size = new Vector3((float)b[2], misure.size.y, (float)b[3]);
            }
            Debug.Log($"Arredi, {elenco}: {quanti}");
        }

        static Material Copia(Material m, string nome)
        {
            var percorso = Path.GetDirectoryName(AssetDatabase.GetAssetPath(m)).Replace('\\', '/') + "/" + nome + ".mat";
            var c = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (c != null) return c;
            c = new Material(m);
            AssetDatabase.CreateAsset(c, percorso);
            return c;
        }

        /// <summary>Lo stesso modello in un altro colore, con una copia del materiale.</summary>
        static void Tinta(Transform t, string colore)
        {
            if (!ColorUtility.TryParseHtmlString(colore, out var c)) throw new System.FormatException("Tinta sbagliata: " + colore);
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name != "Vetro"))
            {
                var m = Copia(r.sharedMaterial, r.sharedMaterial.name + "_" + colore.Substring(1));
                m.SetColor("_BaseColor", c);
                EditorUtility.SetDirty(m);
                r.sharedMaterial = m;
            }
        }

        /// <summary>Il cielo dietro le finestre alte: splende un po', se no i muri sembrano ciechi.</summary>
        static Material Luminoso(Material m, float quanto)
        {
            var c = Copia(m, m.name + "_Cielo");
            c.EnableKeyword("_EMISSION");
            c.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
            c.SetColor("_EmissionColor", Color.white * quanto);
            c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>Plafoniera sul muro verso cui guarda; la luce conta solo nelle serie con la tensione tolta.</summary>
        static void Sicurezza(Transform padre, Vector3 posto, float gradi)
        {
            var o = Figlio(padre, "Lampada di sicurezza");
            o.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
            Forma(o, PrimitiveType.Cube, Vector3.zero, new Vector3(0.36f, 0.13f, 0.06f), "Grigio chiaro", new Color(0.62f, 0.64f, 0.66f));
            Forma(o, PrimitiveType.Cube, new Vector3(0, -0.01f, -0.035f), new Vector3(0.31f, 0.09f, 0.03f), "Lampada di sicurezza", new Color(0.92f, 0.97f, 0.9f), 1.2f);
            var l = Figlio(o, MagazzinoQuest.LuceSicurezza).gameObject.AddComponent<Light>();
            l.transform.localPosition = new Vector3(0, -0.25f, -0.95f);
            l.type = LightType.Point;
            l.color = new Color(0.9f, 1, 0.92f);
            l.intensity = 1.5f;
            l.range = 11;
            l.enabled = false;
        }

        /// <summary>Dove sta la presa di ogni ciabatta: sulla canalina, un po' più grande del vero perché si riconosca.</summary>
        const float ScalaPresa = 1.4f;
        static float ColonnaPresa(string sigla) => sigla == "OP" ? -0.42f : -0.55f; // non dietro la gamba del banco
        static Vector3 PostoPresa(string sigla) => new Vector3(ColonnaPresa(sigla), 0.2998f * ScalaPresa, sigla == "CR" ? 0.09f : 0.06f) /* dietro al cavo della ciabatta */;

        static Transform Presa(string sigla)
        {
            var o = IncendioEditor.Modello("Presa_Parete", out _).transform;
            CaviEditor.SenzaTubo(o, "Presa_Parete", 0.05f);
            IncendioEditor.Trova(o, "Cavo").position = o.TransformPoint(new Vector3(0, -0.008f, -0.092f)); // il cavo parte dalla spina
            return o;
        }

        // Una ciabatta e delle scatole diverse per posto, come consiglia la nota dei modelli.
        static readonly Dictionary<string, string> Tipo = new Dictionary<string, string>
        {
            ["BI1"] = "A", ["BI2"] = "B", ["BI3"] = "C", ["OP"] = "D", ["BE"] = "B", ["BR"] = "C", ["CR"] = "D",
        };

        /// <summary>Ciabatta e scatole di un posto, intere e bruciate: dopo l'incendio restano i resti.</summary>
        static void Bruciabile(Transform gioco, string sigla, JToken punto)
        {
            var o = Figlio(gioco, "Ciabatta " + sigla);
            o.SetPositionAndRotation(Posto(punto), Quaternion.Euler(0, Giro.TryGetValue(sigla, out var g) ? g : 0, 0));
            var stretto = sigla == "BE" || sigla == "BR" || sigla == "CR";
            var posto = new Vector3((stretto ? 0.38f : 0.42f) + (Tipo[sigla] == "C" ? 0.11f : 0), 0, 0); // la ciabatta deve restare in vista
            var scala = stretto ? 0.62f : 0.78f;
            var intero = Figlio(o, "Intero");
            var tipo = Tipo[sigla];
            var scatole = "Scatoloni_" + tipo;
            var ciabatta = Pezzo(intero, "Ciabatta_" + tipo, Vector3.zero, 0, 1);
            var strade = ApparecchiEditor.Strade(sigla, false);
            CaviEditor.Ordina(ciabatta, $"Ciabatta_{tipo}_{sigla}", o, strade);
            ApparecchiEditor.Metti(o, sigla, false);
            var presa = Presa(sigla);
            presa.name = "Presa inserita";
            presa.SetParent(o, false);
            presa.localPosition = PostoPresa(sigla);
            presa.localScale = Vector3.one * ScalaPresa;
            // Un solo cavo dalla presa alla ciabatta, senza capi liberi.
            Vector3 uno = o.InverseTransformPoint(IncendioEditor.Trova(presa, "Cavo").position), due = o.InverseTransformPoint(IncendioEditor.Trova(ciabatta, "Cavo").position);
            CaviEditor.Filo(presa, sigla, new[] { uno, uno + new Vector3(0, -0.14f, -0.03f), Vector3.Lerp(uno, due, 0.6f) + new Vector3(0, 0.03f - Vector3.Lerp(uno, due, 0.6f).y, -0.03f), due }.Select(x => presa.InverseTransformPoint(o.TransformPoint(x))).ToArray(), Materiale("Scuro", new Color(0.09f, 0.09f, 0.1f)));
            Pezzo(intero, scatole, posto, 0, scala);
            var bruciato = Figlio(o, "Bruciato");
            CaviEditor.Ordina(Pezzo(bruciato, $"Ciabatta_{tipo}_Bruciata", Vector3.zero, 0, 1), $"Ciabatta_{tipo}_Bruciata_{sigla}", o, strade, true);
            Pezzo(bruciato, scatole + "_Bruciati", posto, 0, scala);
            bruciato.gameObject.SetActive(false);
            var b = o.gameObject.AddComponent<OggettoBruciabile>();
            IncendioEditor.Imposta(b, "sigla", sigla);
            IncendioEditor.Imposta(b, "intero", intero.gameObject);
            IncendioEditor.Imposta(b, "bruciato", bruciato.gameObject);
            var spia = IncendioEditor.Trova(ciabatta, "Interruttore", true);
            IncendioEditor.Imposta(b, "spia", spia == null ? null : spia.GetComponent<Renderer>());
            IncendioEditor.Imposta(b, "accesa", SpiaRossa(true));
            IncendioEditor.Imposta(b, "spenta", SpiaRossa(false));
        }

        // --- Cartone, taniche, scaffali e quadri che bruciano ---

        static OggettoBruciabile Resti(Transform o, string sigla, Transform intero, Transform bruciato, Transform versato = null)
        {
            var b = o.gameObject.AddComponent<OggettoBruciabile>();
            IncendioEditor.Imposta(b, "sigla", sigla);
            if (intero != null) IncendioEditor.Imposta(b, "intero", intero.gameObject);
            if (versato != null)
            {
                IncendioEditor.Imposta(b, "versato", versato.gameObject);
                versato.gameObject.SetActive(false);
            }
            if (bruciato != null)
            {
                IncendioEditor.Imposta(b, "bruciato", bruciato.gameObject);
                bruciato.gameObject.SetActive(false);
            }
            return b;
        }

        /// <summary>Toglie forma e urti di un segnaposto della pianta, qui sostituito da un oggetto vero.</summary>
        static void Togli(Transform t)
        {
            foreach (var c in t.GetComponentsInChildren<Component>(true).Where(c => c is Renderer || c is Collider || c is TextMesh).OrderBy(c => c is TextMesh ? 0 : 1).ToArray())
                if (c != null) Object.DestroyImmediate(c);
            foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(f);
        }

        static void Rifiuti(Transform magazzino)
        {
            foreach (var t in magazzino.GetComponentsInChildren<Transform>(true).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^(RF1_Rifiuti|RF[1-4])$")).ToArray())
                Togli(t);
        }

        static void Taniche(Transform magazzino)
        {
            foreach (var t in magazzino.GetComponentsInChildren<Transform>(true).Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^MT[12]_(pallet_in_attesa|Pallet)$")).ToArray())
                Togli(t);
        }

        /// <summary>Mucchio di cartone e rifiuti: grande dove c'è spazio, piccolo vicino a U4.</summary>
        static void Cumulo(Transform gioco, string sigla, JToken punto)
        {
            var o = Figlio(gioco, "Cartone " + sigla);
            o.SetPositionAndRotation(Posto(punto), Quaternion.Euler(0, Giro.TryGetValue(sigla, out var g) ? g : 0, 0));
            var modello = sigla == "RF4" ? "Cumulo_Cartone_Piccolo" : "Cumulo_Cartone_Grande";
            var intero = Figlio(o, "Intero");
            Pezzo(intero, modello, Vector3.zero, 0, 1);
            var bruciato = Figlio(o, "Bruciato");
            Pezzo(bruciato, modello + "_Bruciato", Vector3.zero, 0, 1);
            var c = o.gameObject.AddComponent<BoxCollider>();
            c.center = new Vector3(0, 0.2f, 0);
            c.size = sigla == "RF4" ? new Vector3(1.35f, 0.4f, 0.85f) : new Vector3(1.9f, 0.4f, 0.95f);
            Resti(o, sigla, intero, bruciato);
        }

        /// <summary>Due pallet di taniche; quando comincia l'incendio una è caduta e il solvente è a terra davanti.</summary>
        static void Pallet(Transform gioco, string sigla, JToken punto)
        {
            var o = Figlio(gioco, "Taniche " + sigla);
            o.position = Posto(punto);
            var primo = new Vector3(-0.2f, 0, 0.85f);
            Transform Stato(string nome, string modello)
            {
                var s = Figlio(o, nome);
                Pezzo(s, modello, primo, 0, 1);
                return s;
            }
            var intero = Stato("Intero", "Pallet_Taniche");
            var versato = Stato("Versato", "Pallet_Taniche_Rovesciate");
            var bruciato = Stato("Bruciato", "Pallet_Taniche_Bruciate");
            // Il secondo pallet resta com'è.
            var altro = Pezzo(o, "Pallet_Taniche", new Vector3(0.9f, 0, 0.75f), 90, 1);
            foreach (var (centro, misure) in new[] { (new Vector3(-0.2f, 0.45f, 0.85f), new Vector3(1.2f, 0.9f, 0.8f)), (new Vector3(0.9f, 0.45f, 0.75f), new Vector3(0.8f, 0.9f, 1.2f)) })
            {
                var c = o.gameObject.AddComponent<BoxCollider>();
                c.center = centro;
                c.size = misure;
            }
            Resti(o, sigla, intero, bruciato, versato);
        }

        // Fila, inizio (x, d) e misure in pianta della Rev07.
        static readonly string[] File_ = { "SA1", "SA2", "SA3", "SA4", "SA5", "SA6" };
        static readonly Dictionary<string, Rect> Pianta = new Dictionary<string, Rect>
        {
            ["SA1"] = new Rect(0.5f, 17, 1.3f, 9), ["SA2"] = new Rect(6.7f, 17, 2.5f, 13), ["SA3"] = new Rect(13.8f, 17, 1.5f, 13),
            ["SA4"] = new Rect(18.8f, 17, 1.5f, 13), ["SA5"] = new Rect(27, 17, 2.5f, 13), ["SA6"] = new Rect(33, 17, 1.3f, 9),
        };

        static readonly string[] Merce = { "Pallet_Colli_Grandi", "Pallet_Film_Nero", "Pallet_Colli_Misti", "Pallet_Sacchi", "Pallet_Film_Chiaro", "Pallet_Colli_Misti", "Pallet_Cassette", "Pallet_Colli_Grandi" };

        /// <summary>Le campate di una fila: dove sta ognuna e se è quella che può bruciare (al centro).</summary>
        static IEnumerable<(Vector3 Posto, float Gradi, float Lungo, bool Ultima, bool Brucia, int Seme)> Campate(string fila)
        {
            var p = Pianta[fila];
            var n = Mathf.RoundToInt(p.height / 2.7f);
            var lungo = p.height / n;
            var doppia = p.width > 2;
            for (var lato = 0; lato < (doppia ? 2 : 1); lato++)
                for (var i = 0; i < n; i++)
                {
                    var x = p.x + (doppia ? p.width * (lato * 2 + 1) / 4 : p.width / 2);
                    // Il montante in più sta all'estremo +X del modello: girato di 90° guarda verso -Z, a sud.
                    yield return (new Vector3(x, 0, -(p.y + (i + 0.5f) * lungo)), 90, lungo, i == n - 1, i == n / 2, i * 7 + lato * 3 + (int)p.x);
                }
        }

        static void Scaffale(Transform padre, (Vector3 Posto, float Gradi, float Lungo, bool Ultima, bool Brucia, int Seme) c, bool bruciata, bool soloBruciabili)
        {
            var o = Figlio(padre, "Campata");
            o.position = c.Posto;
            o.rotation = Quaternion.Euler(0, c.Gradi, 0);
            var s = Leggero(o, bruciata ? "Scaffale_Campata_Bruciata" : "Scaffale_Campata", Vector3.zero, 0);
            s.localScale = new Vector3(c.Lungo / 2.7f, 1, 1);
            for (var livello = 0; livello < 3; livello++)
                for (var posto = 0; posto < 2; posto++)
                {
                    var n = c.Seme + livello * 2 + posto;
                    if (!soloBruciabili && n % 6 == 5) continue; // un posto su sei è vuoto
                    var merce = soloBruciabili ? (n % 2 == 0 ? "Pallet_Colli_Grandi" : "Pallet_Colli_Misti") : Merce[n * 5 % Merce.Length];
                    var alto = livello == 0 ? 0.225f : livello == 1 ? 1.765f : 3.215f;
                    Leggero(o, merce + (bruciata ? "_Bruciato" : ""), new Vector3((posto * 2 - 1) * 0.65f * c.Lungo / 2.7f, alto, 0), n % 3 == 0 ? 180 : 0);
                }
        }

        /// <summary>La versione leggera di un modello, un pezzo solo, con il materiale di quella vicina.</summary>
        static Transform Leggero(Transform padre, string nome, Vector3 posto, float gradi)
        {
            var cartella = $"{Radice}/Modelli/{nome}";
            var modello = AssetDatabase.LoadAssetAtPath<GameObject>($"{cartella}/{nome}_lontano.fbx");
            if (modello == null) throw new FileNotFoundException("Manca la versione leggera di " + nome);
            var o = Figlio(padre, nome);
            o.localPosition = posto;
            o.localRotation = Quaternion.Euler(0, gradi, 0);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(modello, o);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var materiale = IncendioEditor.MaterialeModello(cartella, nome);
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(_ => materiale).ToArray();
            return o;
        }

        /// <summary>Scaffali e merce al posto delle forme squadrate; gli urti restano quelli della pianta.</summary>
        static void Scaffali(Transform magazzino, Transform fermi)
        {
            var file = magazzino.GetComponentsInChildren<Transform>(true).Where(t => File_.Contains(t.name) && t.GetComponentInChildren<BoxCollider>(true) != null).ToArray();
            if (file.Length != File_.Length) throw new System.InvalidOperationException($"Scaffali trovati: {string.Join(", ", file.Select(t => t.name))}");
            foreach (var r in file.SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(true)).ToArray()) Object.DestroyImmediate(r);
            // Travi, colli ed etichette della vecchia rifinitura sono fusi in un pezzo per materiale: via solo quelli delle file.
            foreach (var f in magazzino.GetComponentsInChildren<MeshFilter>(true).Where(f => f.transform.parent.name.StartsWith("04_Dettagli")).ToArray())
                TogliDaFile(f);
            var o = Figlio(fermi, "Scaffali");
            foreach (var fila in File_)
                foreach (var c in Campate(fila).Where(c => !c.Brucia)) Scaffale(o, c, false, false);
        }

        static void TogliDaFile(MeshFilter f)
        {
            var m = Object.Instantiate(f.sharedMesh);
            var v = m.vertices;
            var tolti = 0;
            for (var s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                var resta = new List<int>();
                for (var i = 0; i < t.Length; i += 3)
                {
                    var c = f.transform.TransformPoint((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3);
                    if (Pianta.Values.Any(r => c.x > r.xMin - 0.3f && c.x < r.xMax + 0.3f && -c.z > r.yMin - 0.3f && -c.z < r.yMax + 0.3f)) tolti++;
                    else resta.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
                }
                m.SetTriangles(resta, s);
            }
            Debug.Log($"Rifinitura {f.name}: tolti {tolti} triangoli su {f.sharedMesh.triangles.Length / 3}");
            m.RecalculateBounds();
            if (m.triangles.Length == 0) Object.DestroyImmediate(f.gameObject);
            else f.sharedMesh = m;
        }

        /// <summary>Carrelli e colonnine della ricarica: al posto dei blocchi, i modelli con lo stesso ingombro.</summary>
        static void Macchine(Transform magazzino, Transform fermi)
        {
            var o = Figlio(fermi, "Macchine");
            var tutti = magazzino.GetComponentsInChildren<Transform>(true);
            foreach (var vecchio in tutti.Where(t => t != null && (t.name.EndsWith("_Stoccatore") || t.name == "Colonnina_ricarica")).ToArray())
            {
                var pezzi = vecchio.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
                if (pezzi.Length == 0) continue;
                var b = pezzi[0].bounds;
                foreach (var r in pezzi) b.Encapsulate(r.bounds);
                var carrello = vecchio.name.EndsWith("_Stoccatore");
                // Il davanti: le forche del carrello (+Z del modello), lo schermo della colonnina (-Z).
                var davanti = pezzi.Where(r => r.name.StartsWith(carrello ? "Forca" : "Display")).ToArray();
                var verso = davanti.Length == 0 ? Vector3.forward : Vector3.ProjectOnPlane(davanti.Aggregate(Vector3.zero, (s, r) => s + r.bounds.center) / davanti.Length - b.center, Vector3.up);
                var gradi = Mathf.Round(Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg / 90) * 90 + (carrello ? 0 : 180);
                foreach (var r in pezzi) Object.DestroyImmediate(r);
                Pezzo(o, carrello ? "Carrello_Elevatore" : "Colonnina_Ricarica", new Vector3(b.center.x, b.min.y, b.center.z), gradi, 1);
                Debug.Log($"Macchina {vecchio.name}: ingombro {b.size}, gradi {gradi}, {davanti.Length} pezzi davanti");
            }
        }

        /// <summary>I banchi veri hanno già sopra monitor, nastro e scatole: via piano, gambe e attrezzi a blocchi. Restano i collider.</summary>
        static void Banchi(Transform magazzino, Transform fermi, AmbienteMagazzino vivo)
        {
            var o = Figlio(fermi, "Banchi veri");
            foreach (var sigla in new[] { "BI1", "BI2", "BI3", "OP" })
            {
                var pezzi = magazzino.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.transform.parent != null && r.enabled &&
                    (r.transform.parent.name == sigla || r.GetComponentsInParent<Transform>(true).Any(t => t.name == sigla + "_Attrezzatura"))).ToArray();
                var piano = pezzi.FirstOrDefault(r => r.name == "Piano" && r.transform.parent.name == sigla);
                if (piano == null) throw new System.InvalidOperationException("Banco non trovato: " + sigla);
                var b = piano.bounds;
                var m = Pezzo(o, "Banco_Imballaggi", new Vector3(b.center.x, 0, b.center.z), 0, 1);
                Schermo(vivo, m, "Banco_Imballaggi", b.center);
                foreach (var r in pezzi) Object.DestroyImmediate(r);
                m.localScale = new Vector3(b.size.x / 2.1f, 1, b.size.z);
                Debug.Log($"Banco {sigla}: {b.center}, {b.size}, {pezzi.Length} pezzi tolti");
            }
        }

        /// <summary>Uscite con maniglione a due ante, che si aprono verso fuori (il maniglione è dal lato -Z del modello, dentro).</summary>
        static void PorteUscita(AmbienteMagazzino a, Transform gioco, Transform magazzino)
        {
            var padre = Figlio(gioco, "Porte d'uscita");
            foreach (var (sigla, x, z, gradi, largo) in new[]
            {
                ("U1", 0f, -13.9f, 270f, 1.06f), ("U2", 34.8f, -13.9f, 90f, 1.06f), ("U3", 3.85f, -34.76f, 180f, 1f), ("U4", 31.35f, -34.76f, 180f, 1f),
                ("U5", 10.8f, -0.06f, 0f, 0.94f), ("U6", 27.8f, -0.06f, 0f, 0.94f), ("U7", 18.85f, -0.06f, 0f, 0.94f),
            })
            {
                var qui = new Vector3(x, 0, z);
                var vecchia = a.oggetti.Where(p => p.movimenti.Length == 1 && p.movimenti[0].rotazione && p.movimenti[0].parte != null && p.movimenti[0].parte.gameObject.activeSelf)
                    .OrderBy(p => Vector3.Distance(Vector3.ProjectOnPlane(p.movimenti[0].parte.position, Vector3.up), qui)).First();
                var lontana = Vector3.Distance(Vector3.ProjectOnPlane(vecchia.movimenti[0].parte.position, Vector3.up), qui);
                if (lontana > 1.3f) throw new System.InvalidOperationException($"Porta {sigla} non trovata, la più vicina è a {lontana:0.0} m");
                vecchia.movimenti[0].parte.gameObject.SetActive(false);
                foreach (var t in magazzino.GetComponentsInChildren<Transform>(true).Where(t => t.name == sigla + "_Telaio").ToArray())
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(r);
                var o = Pezzo(padre, "Uscita_Emergenza", Vector3.zero, 0, 1);
                o.name = "Uscita " + sigla;
                var movimenti = new[] { ("Anta_Destra", 90f), ("Anta_Sinistra", -90f) }.Select(v =>
                {
                    var anta = IncendioEditor.Trova(o, v.Item1);
                    var b = Ingombro(anta.gameObject);
                    var c = anta.gameObject.AddComponent<BoxCollider>();
                    c.center = b.center - anta.position;
                    c.size = b.size;
                    anta.gameObject.AddComponent<XRSimpleInteractable>().colliders.Add(c);
                    return new AmbienteMagazzino.Movimento { parte = anta, rotazione = true, rotAperta = new Vector3(0, v.Item2, 0), ingombro = c };
                }).ToArray();
                o.localScale = new Vector3(largo, 1, 1);
                o.SetPositionAndRotation(qui, Quaternion.Euler(0, gradi, 0));
                if (vecchia.iniziale) foreach (var m in movimenti) m.parte.localRotation = Quaternion.Euler(m.rotAperta);
                vecchia.movimenti = movimenti;
                vecchia.sensori = movimenti.Select(m => (Collider)m.ingombro).ToArray();
                Debug.Log($"Porta {sigla}: la vecchia era a {lontana:0.0} m, all'inizio aperta {vecchia.iniziale}");
            }
            EditorUtility.SetDirty(a);
        }

        /// <summary>Lo schermo del modello prende il posto di quello vecchio: acceso è luminoso, senza corrente è nero.</summary>
        static void Schermo(AmbienteMagazzino vivo, Transform modello, string nome, Vector3 banco)
        {
            var nuovo = IncendioEditor.Trova(modello, "Schermo").GetComponent<MeshRenderer>();
            Material Tinta(string quale, System.Action<Material> cambia)
            {
                var file = $"{Materiali}/{nome} {quale}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(file);
                if (m != null) return m;
                m = new Material(nuovo.sharedMaterial);
                cambia(m);
                AssetDatabase.CreateAsset(m, file);
                return m;
            }
            // «Led» nel nome: gli schermi che nessuno accende a mano si spengono insieme alle lampade della zona.
            var acceso = Tinta("schermo Led", m =>
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                m.SetColor("_EmissionColor", Color.white * 0.8f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            });
            var spento = Tinta("schermo spento", m => m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.025f)));
            nuovo.sharedMaterial = acceso;
            if (vivo == null) return;
            // Il comando per accenderlo sta con le porte, lontano dal banco: si cerca il più vicino.
            var s = vivo.oggetti.Where(x => x.schermo != null).OrderBy(x => Vector3.Distance(x.schermo.bounds.center, banco)).First();
            var lontano = Vector3.Distance(s.schermo.bounds.center, banco);
            Debug.Log($"Schermo di {nome}: il vecchio «{s.schermo.name}» in {s.schermo.transform.parent.name} era a {lontano:0.0} m");
            if (lontano > 1.4f) throw new System.InvalidOperationException("Schermo non trovato per " + nome);
            var intorno = s.schermo.transform.parent.GetComponentsInChildren<MeshRenderer>(true).Where(r => r != nuovo && r != s.schermo && r.GetComponent<TextMesh>() == null
                && (r.name.StartsWith("Schermo") || r.name.StartsWith("Barra") || r.name.StartsWith("Tasti"))).ToArray();
            Object.DestroyImmediate(s.schermo);
            foreach (var r in intorno) Object.DestroyImmediate(r);
            s.schermo = nuovo;
            s.acceso = acceso;
            s.spento = spento;
            nuovo.sharedMaterial = s.iniziale ? acceso : spento;
            EditorUtility.SetDirty(vivo);
        }

        static Bounds Misure(IEnumerable<MeshRenderer> pezzi)
        {
            var b = pezzi.First().bounds;
            foreach (var r in pezzi) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Verso del fronte: dal centro di tutto al centro dei pezzi che stanno davanti, a quarti di giro.</summary>
        static float Fronte(Bounds tutto, Bounds davanti)
        {
            var v = tutto.center - davanti.center; // il fronte dei modelli è -Z
            return Mathf.Round(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg / 90) * 90;
        }

        /// <summary>Computer, sedie, armadi, minuteria e lavaocchi: via i blocchi, restano i collider e i comandi.</summary>
        static void Uffici(Transform magazzino, Transform fermi, AmbienteMagazzino vivo)
        {
            var o = Figlio(fermi, "Uffici veri");
            MeshRenderer[] Pezzi(Transform t) => t.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && r.GetComponent<TextMesh>() == null).ToArray();
            foreach (var r in magazzino.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Tasti_in_rilievo").ToArray()) Object.DestroyImmediate(r); // le tastiere nuove li hanno
            var sedie = 0;
            foreach (var t in magazzino.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                var computer = t.name.EndsWith("_Computer");
                var sedia = t.name.EndsWith("_Seduta");
                if (!computer && !sedia && t.name != "Armadio manutenzione" && t.name != "Archivio_ante_scorrevoli" && t.name != "Minuteria_dettagliata" && t.name != "Lavaocchi") continue;
                var pezzi = Pezzi(t);
                if (pezzi.Length < 2) continue;
                var b = Misure(pezzi);
                var terra = new Vector3(b.center.x, b.min.y, b.center.z);
                if (computer)
                {
                    var m = Pezzo(o, "Postazione_Computer", Vector3.zero, 0, 1);
                    m.SetPositionAndRotation(t.TransformPoint(new Vector3(0, 0, 0.06f)), t.rotation);
                    Schermo(vivo, m, "Postazione_Computer", b.center);
                }
                else if (sedia)
                {
                    var s = Pezzo(o, "Sedia_Ufficio", terra, t.eulerAngles.y + 180, 1);
                    s.name = t.name;
                    IncendioEditor.Trova(s, "Seduta").localRotation = Quaternion.Euler(0, new[] { 14, -11, 18 }[sedie++ % 3], 0);
                }
                else if (t.name == "Armadio manutenzione")
                    Pezzo(o, "Armadio_Metallico", terra, Fronte(b, Misure(pezzi.Where(r => r.name == "Anta"))), 1);
                else if (t.name == "Archivio_ante_scorrevoli")
                    Pezzo(o, "Armadio_Archivio", terra, 90, 1);
                else if (t.name == "Lavaocchi")
                {
                    var palo = pezzi.First(r => r.name == "Supporto").bounds;
                    Pezzo(o, "Lavaocchi", new Vector3(palo.center.x, b.min.y, palo.center.z), Fronte(palo, pezzi.First(r => r.name == "Vasca").bounds), 1);
                }
                else
                    foreach (var scaffale in pezzi.Where(r => r.name.StartsWith("Ripiano")).GroupBy(r => (Mathf.RoundToInt(r.bounds.center.x * 4), Mathf.RoundToInt(r.bounds.center.z * 4))))
                    {
                        var c = Misure(scaffale);
                        var etichetta = pezzi.Where(r => r.name.StartsWith("Etichetta")).OrderBy(r => Vector3.Distance(r.bounds.center, c.center)).First().bounds;
                        etichetta.center = new Vector3(c.center.x, 0, etichetta.center.z);
                        CaviEditor.Svuota(Pezzo(o, "Scaffaletto_Minuteria", new Vector3(c.center.x, b.min.y, c.center.z), Fronte(c, etichetta), 1));
                    }
                Debug.Log($"Arredo vero {t.name}: {b.center}, {b.size}, {pezzi.Length} pezzi tolti");
                foreach (var r in pezzi) Object.DestroyImmediate(r);
            }
        }

        /// <summary>Gradini di lamiera con i fianchi, parapetti gialli a moduli.</summary>
        static void Metallo(Transform magazzino, Transform fermi)
        {
            var o = Figlio(fermi, "Scale e parapetti");
            var tutti = magazzino.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
            var ferro = new Color(0.3f, 0.33f, 0.35f);
            var gradino = Pezzo(o, "Gradino_Metallo", Vector3.zero, 0, 1);
            foreach (var rampa in tutti.Where(r => r.name.StartsWith("Rampa")).GroupBy(r => (r.transform.parent, r.name.Substring(0, 6))).ToArray())
            {
                var passi = rampa.OrderBy(r => r.bounds.max.y).ToArray();
                foreach (var r in passi)
                    Object.Instantiate(gradino, new Vector3(r.bounds.center.x, r.bounds.max.y - 0.17f, r.bounds.center.z), Quaternion.identity, o).name = "Gradino";
                Vector3 giu = passi[0].bounds.center, su = passi[^1].bounds.center;
                giu.y = passi[0].bounds.max.y;
                su.y = passi[^1].bounds.max.y;
                foreach (var lato in new[] { -1, 1 })
                {
                    var f = Forma(o, PrimitiveType.Cube, Vector3.zero, new Vector3(0.04f, 0.28f, Vector3.Distance(giu, su) + 0.3f), "Ferro scala", ferro);
                    f.transform.SetPositionAndRotation((giu + su) / 2 + new Vector3(lato * (passi[0].bounds.extents.x + 0.005f), -0.14f, 0), Quaternion.LookRotation(su - giu));
                }
                foreach (var r in passi) Object.DestroyImmediate(r);
            }
            Object.DestroyImmediate(gradino.gameObject);

            var modulo = Pezzo(o, "Parapetto_Modulo", Vector3.zero, 0, 1);
            var tratti = 0;
            foreach (var sopra in tutti.Where(r => r != null && r.name == "Corrente superiore" && System.Text.RegularExpressions.Regex.IsMatch(r.transform.parent.name, "^(Bordo|Foro|Vuoto)")).ToArray())
            {
                var b = sopra.bounds;
                var lungoX = b.size.x > b.size.z;
                var lungo = lungoX ? b.size.x : b.size.z;
                var quanti = Mathf.Max(1, Mathf.RoundToInt(lungo / 1.15f));
                var verso = lungoX ? Vector3.right : Vector3.back; // +X del modello, girato di 90°
                for (var i = 0; i < quanti; i++)
                {
                    var p = Object.Instantiate(modulo, o);
                    p.name = "Parapetto";
                    p.localScale = new Vector3(lungo / quanti / 1.15f, 1, 1);
                    p.SetPositionAndRotation(b.center + verso * ((i + 0.5f) * lungo / quanti - lungo / 2) + Vector3.up * (b.max.y - b.center.y - 1.1f), Quaternion.Euler(0, lungoX ? 0 : 90, 0));
                    if (i < quanti - 1) Object.DestroyImmediate(IncendioEditor.Trova(p, "Montante_Finale").gameObject);
                    tratti++;
                }
                var padre = sopra.transform.parent;
                foreach (var r in padre.GetComponentsInChildren<MeshRenderer>(true).Where(r => System.Text.RegularExpressions.Regex.IsMatch(r.name, "^(Corrente|Fermapiede|Montante)")
                    && b.SqrDistance(new Vector3(r.bounds.center.x, b.center.y, r.bounds.center.z)) < 0.03f).ToArray()) Object.DestroyImmediate(r);
            }
            Object.DestroyImmediate(modulo.gameObject);
            Debug.Log($"Parapetti: {tratti} moduli");
        }

        /// <summary>Cabina e ante d'acciaio: si muovono con i pezzi di prima, che tengono collider e comandi.</summary>
        static void Montacarichi(Transform fermi, AmbienteMagazzino vivo)
        {
            var dentro = vivo.cabina.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
            var suolo = dentro.First(r => r.name == "Pavimento").bounds;
            var cabina = Pezzo(fermi, "Montacarichi_Cabina", Vector3.zero, 0, 1);
            cabina.SetPositionAndRotation(new Vector3(suolo.center.x, suolo.max.y, suolo.center.z), Quaternion.Euler(0, 90, 0));
            cabina.SetParent(vivo.cabina, true);
            var via = dentro.Where(r => System.Text.RegularExpressions.Regex.IsMatch(r.name, "^(Parete|Soffitto|Pavimento|Lampada|Giunto|Lamiera|Paracolpi|Profilo|Scanalatura|Zoccolo)")).ToArray();
            foreach (var r in via) Object.DestroyImmediate(r);
            var ante = vivo.anteCabina.Concat(vivo.piani.SelectMany(p => p.ante)).Select(a => a.parte).Distinct().ToArray();
            var fatte = 0;
            foreach (var parte in ante)
                foreach (var r in parte.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Anta telescopica")).ToArray())
                {
                    var b = r.bounds;
                    var a = Pezzo(fermi, "Montacarichi_Anta", Vector3.zero, 0, 1);
                    a.SetPositionAndRotation(new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.Euler(0, 90, 0));
                    a.SetParent(parte, true);
                    Object.DestroyImmediate(r);
                    fatte++;
                }
            Debug.Log($"Montacarichi: {via.Length} pezzi della cabina tolti, {fatte} ante vere su {ante.Length}");
        }

        /// <summary>Serranda di PT2 e portone merci: cassonetto, guide e lamelle vere sopra i pezzi di prima, che tengono movimento, urti e comandi.</summary>
        static void Avvolgibili(Transform fermi, AmbienteMagazzino vivo)
        {
            foreach (var o in vivo.oggetti)
            {
                var lamelle = o.movimenti.Where(x => x.lamella != null).OrderBy(x => x.chiusa.y).ToArray();
                if (lamelle.Length == 0) continue;
                var serranda = o.nome.Contains("PT2");
                var padre = lamelle[0].parte.parent;
                var vecchi = padre.GetComponentsInChildren<MeshRenderer>(true).ToArray();
                var comando = vecchi.First(x => x.name.StartsWith("Comando")).bounds.center - padre.position;
                var m = Pezzo(fermi, serranda ? "Serranda_PT2" : "Portone_Merci", Vector3.zero, 0, 1);
                m.position = padre.position;
                // Il comando dice da che parte sta il fronte: quello del portone guarda l'interno, a nord.
                var fronte = serranda ? comando.z : 1;
                var pulsantiera = IncendioEditor.Trova(m, "Comando");
                if ((Ingombro(pulsantiera.gameObject).center.z - m.position.z) * fronte < 0) m.rotation = Quaternion.Euler(0, 180, 0);
                var pc = Ingombro(pulsantiera.gameObject).center - m.position;
                if (serranda)
                {
                    // Lo stesso cartello dell'altro lato: si capisce che è lo stesso comando.
                    var scatola = Ingombro(pulsantiera.gameObject);
                    var muro = fronte < 0 ? scatola.max.z - 0.006f : scatola.min.z + 0.006f;
                    Cartello(fermi, "chiudi_porta", new Vector3(scatola.center.x, scatola.max.y + 0.13f, muro), fronte < 0 ? 0 : 180, 0.36f, 0.15f);
                }
                foreach (var x in vecchi.Where(x => x.name.StartsWith("Cassonetto") || x.name == "Guida laterale")) Object.DestroyImmediate(x);
                if (serranda && Vector3.Distance(pc, comando) < 0.2f)
                    foreach (var x in vecchi.Where(x => x != null && (x.name == "Comando" || x.name == "Tasto"))) Object.DestroyImmediate(x);
                else Object.DestroyImmediate(pulsantiera.gameObject); // resta il comando di prima, che è già al posto giusto

                var modello = IncendioEditor.Trova(m, "Lamella");
                var misure = Ingombro(modello.gameObject);
                var barra = IncendioEditor.Trova(m, "Barra_Finale");
                barra.position += padre.TransformVector(lamelle[0].parte.localPosition - lamelle[0].chiusa);
                barra.SetParent(lamelle[0].parte, true);
                foreach (var x in lamelle)
                {
                    var b = x.lamella.bounds;
                    var accesa = x.lamella.enabled;
                    var nuova = Object.Instantiate(modello.gameObject, m).transform;
                    nuova.name = "Lamella vera";
                    nuova.position += b.center - misure.center;
                    nuova.SetParent(x.parte, true);
                    Object.DestroyImmediate(x.lamella);
                    x.lamella = nuova.GetComponentInChildren<MeshRenderer>(true);
                    x.lamella.enabled = accesa;
                    if (Vector3.Distance(x.lamella.bounds.size, misure.size) > 0.02f) Debug.LogError($"Avvolgibili: {x.parte.name} misura {x.lamella.bounds.size}, doveva {misure.size}");
                }
                Object.DestroyImmediate(modello.gameObject);
                Debug.Log($"Avvolgibili: {o.nome}, {lamelle.Length} lamelle, comando {pc} al posto di {comando}, giro {m.eulerAngles.y}");
            }
            // Pulsantiere ai piani: il tasto che si preme resta il sensore di prima.
            foreach (var x in vivo.vano.root.GetComponentsInChildren<MeshRenderer>(true).Where(x => x.name == "Pulsantiera di chiamata").ToArray())
            {
                var b = x.bounds;
                var p = Pezzo(fermi, "Montacarichi_Pulsantiera_Piano", Vector3.zero, 0, 1);
                p.SetPositionAndRotation(new Vector3(b.max.x, b.center.y, b.center.z), Quaternion.Euler(0, 90, 0));
                Debug.Log($"Pulsantiera al piano: {Ingombro(p.gameObject)} al posto di {b}");
                Object.DestroyImmediate(x);
            }
        }

        const string CartellaSuperfici = Radice + "/Modelli/Superfici";
        static Material Superficie(string nome, bool ritagliata = false)
        {
            var m = IncendioEditor.MaterialeModello(CartellaSuperfici, nome);
            return ritagliata ? Ritagliato(m) : m;
        }

        static Material Ritagliato(Material m)
        {
            if (m.IsKeywordEnabled("_ALPHATEST_ON")) return m;
            var i = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap")));
            if (!i.mipMapsPreserveCoverage)
            {
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.SaveAndReimport();
            }
            m.SetFloat("_AlphaClip", 1);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Cemento, pannelli e strisce gialle ai lati dei percorsi; il verde resta davanti alle uscite e sulla corsia dei carrelli (LUCI-E-MATERIALI.md).</summary>
        static void Superfici(Transform magazzino, Transform fermi)
        {
            var o = Figlio(fermi, "Superfici");
            var tutti = magazzino.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject.activeInHierarchy).ToArray();
            foreach (var r in tutti.Where(r => r.name.StartsWith("Pavimento_34"))) Riveste(o, r, Superficie("Pavimento_Cemento"), 5.8f);
            var muri = tutti.Where(r => r != null && System.Text.RegularExpressions.Regex.IsMatch(r.name, "^(Parete_|Architrave_|Architrave (PT|servizi))")).ToArray();
            foreach (var r in muri)
            {
                var b = r.bounds;
                Riveste(o, r, Superficie("Muro_Pannelli"), 2);
                if (b.min.y > 0.1f) continue;
                // Zoccolo alto un metro, appena sporgente dal muro.
                b.SetMinMax(new Vector3(b.min.x, 0, b.min.z), new Vector3(b.max.x, 1, b.max.z));
                b.Expand(new Vector3(b.size.x < b.size.z ? 0.012f : 0, 0, b.size.x < b.size.z ? 0 : 0.012f));
                Rivestito(o, b, Superficie("Muro_Zoccolo"), new Vector2(4, 1));
            }
            // Il piano di sopra: cemento di sotto e sui bordi, vinile dove si cammina.
            var solai = tutti.Where(r => r != null && r.enabled && Mathf.Abs(r.bounds.center.y - 3.955f) < 0.02f && Mathf.Abs(r.bounds.size.y - 0.25f) < 0.02f && r.bounds.size.x * r.bounds.size.z > 0.1f).ToArray();
            Debug.Log($"Solai: {string.Join(", ", solai.Select(r => r.name))}");
            foreach (var r in solai)
            {
                var b = r.bounds;
                Riveste(o, r, Superficie("Pavimento_Cemento"), 4.1f);
                Lastra(o, new Vector3(b.min.x, b.max.y + 0.003f, b.min.z), Vector3.right * b.size.x, Vector3.forward * b.size.z, Vector3.up, Superficie("Pavimento_Vinile"), Vector2.one * 2);
            }
            foreach (var r in tutti.Where(r => r != null && r.enabled && System.Text.RegularExpressions.Regex.IsMatch(r.name, "^(Ufficio (E|O|S1|S2)|Architrave ufficio)$")).ToArray())
                Riveste(o, r, Superficie("Muro_Pannelli"), 2);
            Ufficio(o);
            Servizi(o);
            foreach (var r in tutti.Where(r => r != null && r.name.StartsWith("Copertura"))) Riveste(o, r, Superficie("Soffitto_Lamiera"), 2);

            var segni = tutti.Where(r => r != null && System.Text.RegularExpressions.Regex.IsMatch(r.name, "^(Pedoni_[1-8]|Asse_carrelli|Attraversamento_[1-9]|Passaggio soppalco)$")).ToArray();
            Debug.Log($"Superfici: {muri.Length} muri, segni {string.Join(", ", segni.Select(r => r.name))}");
            foreach (var r in segni) Object.DestroyImmediate(r);
            var striscia = Superficie("Striscia_Gialla", true);
            var verde = Superficie("Passaggio_Verde", true);
            var percorsi = new[]
            {
                new Rect(0, 13, 34.8f, 1.8f), new Rect(3, 10.2f, 1.7f, 24.6f), new Rect(30.5f, 10.2f, 1.7f, 24.6f),
                new Rect(10, 9, 1.6f, 4), new Rect(3, 31.4f, 13.4f, 1.6f), new Rect(15.85f, 13, 1.55f, 20),
            };
            Bordi(o, percorsi, 0.012f, striscia);
            Bordi(o, new[] { new Rect(21.5f, 14.9f, 4.5f, 19.9f) }, 0.012f, striscia);
            Bordi(o, new[] { new Rect(0.25f, 10.45f, 34.2f, 1.7f) }, 4.092f, striscia);
            // Il verde: lungo 2,4 m, largo quanto il percorso.
            foreach (var x in new[] { 1.25f, 33.55f, 22.7f, 24.8f }) Steso(o, new Rect(x - 1.05f, 13.12f, 2.1f, 1.56f), 0.014f, verde, new Vector2(1, 1), false);
            foreach (var x in new[] { 3.85f, 31.35f }) Steso(o, new Rect(x - 0.73f, 32.35f, 1.46f, 2.2f), 0.014f, verde, new Vector2(1, 1), true);
            Steso(o, new Rect(10.8f - 0.73f, 0.2f, 1.46f, 2.2f), 0.014f, verde, new Vector2(1, 1), true); // U5: il passaggio che i rifiuti RF3 non devono chiudere
        }

        /// <summary>L'ufficio del soppalco: moquette, muri con la fascia blu in basso e controsoffitto a pannelli.</summary>
        static void Ufficio(Transform o)
        {
            const float ovest = 7.103f, est = 15.697f, nord = -0.123f, sud = -5.997f, giu = 4.08f, su = 6.78f;
            var muro = Superficie("Muro_Ufficio");
            var metri = new Vector2(4, 2.7f);
            Lastra(o, new Vector3(ovest, giu + 0.007f, sud), Vector3.right * (est - ovest), Vector3.forward * (nord - sud), Vector3.up, Superficie("Moquette_Ufficio"), Vector2.one * 2);
            Lastra(o, new Vector3(ovest, 6.757f, sud), Vector3.right * (est - ovest), Vector3.forward * (nord - sud), Vector3.down, Superficie("Controsoffitto"), Vector2.one * 1.2f);
            Lastra(o, new Vector3(ovest, giu, nord), Vector3.right * (est - ovest), Vector3.up * (su - giu), Vector3.back, muro, metri);
            Lastra(o, new Vector3(ovest, giu, sud), Vector3.forward * (nord - sud), Vector3.up * (su - giu), Vector3.right, muro, metri);
            Lastra(o, new Vector3(est, giu, sud), Vector3.forward * (nord - sud), Vector3.up * (su - giu), Vector3.left, muro, metri);
            Lastra(o, new Vector3(ovest, giu, sud), Vector3.right * (10 - ovest), Vector3.up * (su - giu), Vector3.forward, muro, metri);
            Lastra(o, new Vector3(11.6f, giu, sud), Vector3.right * (est - 11.6f), Vector3.up * (su - giu), Vector3.forward, muro, metri);
            Lastra(o, new Vector3(10, 6.22f, sud), Vector3.right * 1.6f, Vector3.up * (su - 6.22f), Vector3.forward, muro, metri, new Vector2(0, 6.22f - giu)); // sopra la porta
        }

        /// <summary>Piastrelle dei servizi fino a 2,1 m, un centimetro davanti al muro.</summary>
        static void Servizi(Transform o)
        {
            const float ovest = 0.072f, est = 3.988f, nord = -0.132f, sud = -8.988f, alto = 2.1f;
            var m = Superficie("Piastrelle_Servizi");
            var metri = Vector2.one * 1.2f;
            Lastra(o, new Vector3(ovest, 0, nord), Vector3.right * (est - ovest), Vector3.up * alto, Vector3.back, m, metri);
            Lastra(o, new Vector3(ovest, 0, sud), Vector3.forward * (nord - sud), Vector3.up * alto, Vector3.right, m, metri);
            Lastra(o, new Vector3(est, 0, sud), Vector3.forward * (nord - sud), Vector3.up * alto, Vector3.left, m, metri);
            Lastra(o, new Vector3(ovest, 0, sud), Vector3.right * (1.2f - ovest), Vector3.up * alto, Vector3.forward, m, metri);
            Lastra(o, new Vector3(2.8f, 0, sud), Vector3.right * (est - 2.8f), Vector3.up * alto, Vector3.forward, m, metri);
        }

        /// <summary>Un foglio piano da un angolo lungo due lati, visibile dalla parte di "verso"; la texture si ripete ogni "metri".</summary>
        static void Lastra(Transform padre, Vector3 angolo, Vector3 lungo, Vector3 alto, Vector3 verso, Material m, Vector2 metri, Vector2 inizio = default)
        {
            var mesh = new Mesh { name = "Lastra" };
            mesh.vertices = new[] { angolo, angolo + lungo, angolo + lungo + alto, angolo + alto };
            mesh.normals = Enumerable.Repeat(verso, 4).ToArray();
            // Chi guarda il muro vede la texture diritta, non allo specchio.
            var specchio = Vector3.Dot(Vector3.Cross(alto, lungo), verso) < 0;
            var fine = inizio + new Vector2(lungo.magnitude, alto.magnitude);
            float da = (specchio ? fine.x : inizio.x) / metri.x, fino = (specchio ? inizio.x : fine.x) / metri.x;
            mesh.uv = new[] { new Vector2(da, inizio.y / metri.y), new Vector2(fino, inizio.y / metri.y), new Vector2(fino, fine.y / metri.y), new Vector2(da, fine.y / metri.y) };
            mesh.triangles = specchio ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
            var o = Figlio(padre, "Lastra");
            o.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            o.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>Strisce sul bordo dell'unione dei rettangoli: niente righe dove due percorsi si incontrano né lungo i muri.</summary>
        static void Bordi(Transform padre, Rect[] aree, float quota, Material m)
        {
            const float largo = 0.1f;
            foreach (var a in aree)
                for (var lato = 0; lato < 4; lato++)
                {
                    var lungoX = lato < 2;
                    var fisso = lato == 0 ? a.yMin : lato == 1 ? a.yMax : lato == 2 ? a.xMin : a.xMax;
                    if (fisso < 0.2f || fisso > 34.6f) continue;
                    var tratti = new List<Vector2> { lungoX ? new Vector2(a.xMin, a.xMax) : new Vector2(a.yMin, a.yMax) };
                    foreach (var b in aree)
                    {
                        if (b == a) continue;
                        if (fisso < (lungoX ? b.yMin : b.xMin) - 0.01f || fisso > (lungoX ? b.yMax : b.xMax) + 0.01f) continue;
                        float da = lungoX ? b.xMin : b.yMin, fino = lungoX ? b.xMax : b.yMax;
                        tratti = tratti.SelectMany(t => new[] { new Vector2(t.x, Mathf.Min(t.y, da)), new Vector2(Mathf.Max(t.x, fino), t.y) }).Where(t => t.y - t.x > 0.05f).Distinct().ToList();
                    }
                    var dentro = lato % 2 == 0 ? fisso : fisso - largo;
                    foreach (var t in tratti)
                        Steso(padre, lungoX ? new Rect(t.x, dentro, t.y - t.x, largo) : new Rect(dentro, t.x, largo, t.y - t.x), quota, m, new Vector2((t.y - t.x) / 4, 1), !lungoX);
                }
        }

        /// <summary>Un foglio steso a terra, in coordinate di pianta; girato = la texture corre lungo d.</summary>
        static void Steso(Transform padre, Rect r, float quota, Material m, Vector2 ripeti, bool girato)
        {
            var mesh = new Mesh { name = "Steso" };
            mesh.vertices = new[] { new Vector3(r.xMin, quota, -r.yMin), new Vector3(r.xMax, quota, -r.yMin), new Vector3(r.xMax, quota, -r.yMax), new Vector3(r.xMin, quota, -r.yMax) };
            mesh.normals = Enumerable.Repeat(Vector3.up, 4).ToArray();
            mesh.uv = girato ? new[] { Vector2.zero, new Vector2(0, ripeti.y), ripeti, new Vector2(ripeti.x, 0) }
                : new[] { Vector2.zero, new Vector2(ripeti.x, 0), ripeti, new Vector2(0, ripeti.y) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            var o = Figlio(padre, "Segno a terra");
            o.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            o.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>Al posto di un blocco liscio, lo stesso blocco con la superficie vera alla misura giusta.</summary>
        static void Riveste(Transform padre, MeshRenderer vecchio, Material m, float metri)
        {
            var b = vecchio.bounds;
            Object.DestroyImmediate(vecchio);
            Rivestito(padre, b, m, Vector2.one * metri);
        }

        static void Rivestito(Transform padre, Bounds b, Material m, Vector2 metri)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            foreach (var verso in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var su = verso.y != 0 ? Vector3.forward : Vector3.up;
                var destra = Vector3.Cross(su, verso);
                var i = v.Count;
                foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) })
                {
                    var p = b.center + Vector3.Scale(b.extents, verso + destra * x + su * y);
                    v.Add(p);
                    n.Add(verso);
                    uv.Add((verso.y != 0 ? new Vector2(p.x, p.z) : verso.x != 0 ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) / metri);
                }
                var giusto = Vector3.Dot(Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]), verso) > 0;
                t.AddRange(giusto ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            var mesh = new Mesh { name = "Rivestito" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            var o = Figlio(padre, "Rivestito");
            o.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            o.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>Piazzale, facciata, recinzione e dintorni (ESTERNO.md) al posto della lastra provvisoria, che resta come pavimento.</summary>
        static void Esterno(Transform magazzino)
        {
            var vecchio = magazzino.GetComponentsInChildren<Transform>(true).First(t => t.name == "02_Piazzale");
            foreach (var r in vecchio.GetComponentsInChildren<Renderer>(true).Where(r => r.GetComponent<TextMesh>() == null)) Object.DestroyImmediate(r);
            foreach (var t in vecchio.GetComponentsInChildren<TextMesh>(true)) t.gameObject.SetActive(false);

            const string cartella = Radice + "/Modelli/Esterno";
            // La rete ferma chi cammina e la ricerca dei percorsi la deve poter leggere.
            var modello = (ModelImporter)AssetImporter.GetAtPath(cartella + "/Esterno.fbx");
            if (!modello.isReadable)
            {
                modello.isReadable = true;
                modello.SaveAndReimport();
            }
            var o = Figlio(magazzino, "Esterno");
            var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(cartella + "/Esterno.fbx"), o);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // Unity gira di mezzo giro i modelli importati: il piazzale deve stare attorno all'edificio (x e -z positivi).
            m.transform.localRotation = Quaternion.identity;
            var recinto = m.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(x => x.name.StartsWith("Rete_Recinzione"))).ToArray();
            if (Misure(recinto).center.x < 0) m.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var centro = Misure(recinto).center;
            if (centro.x < 5 || centro.z > -5) throw new System.InvalidOperationException("Esterno fuori posto: " + centro);
            Bounds rete = default;
            foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(x =>
                {
                    var nome = x.name.Split('.')[0];
                    var y = IncendioEditor.MaterialeModello(cartella, nome);
                    if (nome == "Rete_Recinzione" && !y.IsKeywordEnabled("_ALPHATEST_ON"))
                    {
                        var i = (TextureImporter)AssetImporter.GetAtPath($"{cartella}/{nome}_Colore.png");
                        i.alphaIsTransparency = true;
                        i.mipMapsPreserveCoverage = true;
                        i.SaveAndReimport();
                        y.SetFloat("_AlphaClip", 1);
                        y.SetFloat("_Cutoff", 0.5f);
                        y.SetFloat("_Cull", 0);
                        y.EnableKeyword("_ALPHATEST_ON");
                        y.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                        EditorUtility.SetDirty(y);
                    }
                    return y;
                }).ToArray();
                if (!r.sharedMaterials.Any(x => x.name == "Rete_Recinzione")) continue;
                // Un pezzo solo può fare il giro del piazzale: si ferma sulla sua forma, non sul suo ingombro.
                r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (rete.size == Vector3.zero) rete = r.bounds;
                rete.Encapsulate(r.bounds);
            }
            foreach (var l in magazzino.GetComponentsInChildren<Light>(true).Where(l => l.type == LightType.Directional)) l.transform.rotation = Quaternion.Euler(44, 235, 0);
            Debug.Log($"Esterno: {m.GetComponentsInChildren<MeshRenderer>(true).Length} pezzi, recinto {rete}");
        }

        /// <summary>Il cielo con i capannoni all'orizzonte.</summary>
        public static Material Cielo()
        {
            var file = Materiali + "/Cielo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m != null) return m;
            const string immagine = Radice + "/Modelli/Esterno/Cielo_Panorama.png";
            var i = (TextureImporter)AssetImporter.GetAtPath(immagine);
            i.maxTextureSize = 4096;
            i.mipmapEnabled = false;
            i.wrapModeU = TextureWrapMode.Repeat;
            i.wrapModeV = TextureWrapMode.Clamp;
            i.SaveAndReimport();
            m = new Material(Shader.Find("Skybox/Panoramic"));
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(immagine));
            m.SetFloat("_Mapping", 1);
            m.SetFloat("_Rotation", 0);
            m.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
            AssetDatabase.CreateAsset(m, file);
            return m;
        }

        /// <summary>La campata al centro di ogni fila può bruciare: non si unisce alle altre.</summary>
        static void Campata(Transform gioco, string sigla)
        {
            var o = Figlio(gioco, "Scaffale " + sigla);
            o.position = Campate(sigla).First(c => c.Brucia).Posto;
            var intero = Figlio(o, "Intero");
            var bruciato = Figlio(o, "Bruciato");
            foreach (var c in Campate(sigla).Where(c => c.Brucia))
            {
                Scaffale(intero, c, false, true);
                Scaffale(bruciato, c, true, true);
            }
            Resti(o, sigla, intero, bruciato);
        }

        static void QuadroBruciabile(Transform quadro, string sigla)
        {
            var nero = IncendioEditor.Modello("Quadro_Zona_Bruciato", out _);
            var neri = nero.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name);
            var pezzi = quadro.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Spia" && neri.ContainsKey(f.name)).ToArray();
            Debug.Log($"Quadro {sigla} bruciato: {string.Join(", ", pezzi.Select(p => p.name))}");
            var b = Resti(quadro, sigla, null, null);
            IncendioEditor.Imposta(b, "pezzi", pezzi.Cast<Object>().ToArray());
            IncendioEditor.Imposta(b, "formeBruciate", pezzi.Select(p => (Object)neri[p.name].sharedMesh).ToArray());
            IncendioEditor.Imposta(b, "materialiBruciati", pezzi.Select(p => (Object)neri[p.name].GetComponent<Renderer>().sharedMaterial).ToArray());
            Object.DestroyImmediate(nero);
        }

        static void Banco(Transform magazzino, Transform padre, string sigla, JToken punto)
        {
            var o = Figlio(padre, "Banco " + sigla);
            o.position = new Vector3(7.75f, 0, -4.5f);
            var modello = Pezzo(o, sigla == "BR" ? "Banco_Ricevimento" : "Banco_Etichette", Vector3.zero, 0, 1);
            if (sigla == "BR") Schermo(null, modello, "Banco_Ricevimento", Vector3.zero);
            var c = o.gameObject.AddComponent<BoxCollider>();
            c.center = new Vector3(0, 0.42f, 0);
            c.size = new Vector3(1.6f, 0.86f, 0.8f);
            o.SetPositionAndRotation(Posto(punto), Quaternion.Euler(0, Giro.TryGetValue(sigla, out var g) ? g : 0, 0));
        }

        /// <summary>Quanti estintori ci sono nella postazione, e dove sta il numero "i": uno per colonnina, a 52 cm da terra.</summary>
        static int Quanti(string sigla) => sigla == "PE7" ? 1 : 2;
        static Vector3 Mensola(int i, int quanti) => new Vector3((i - (quanti - 1) / 2f) * 0.38f, 0.524f, -0.03f);

        /// <summary>Una colonnina per estintore: piantana, mensola e cartello visibile da due lati.</summary>
        static void Postazione(Transform padre, string sigla, Vector3 posto, float gradi)
        {
            var o = Figlio(padre, "Postazione " + sigla);
            for (var i = 0; i < Quanti(sigla); i++)
            {
                var m = Pezzo(o, "Colonnina_Estintore", Vector3.zero, 0, 1);
                var punto = IncendioEditor.Trova(m, "PostoEstintore");
                if (punto.position.z > 0) m.localRotation = Quaternion.Euler(0, 180, 0); // l'estintore sta davanti alla piantana
                m.position += Mensola(i, Quanti(sigla)) - punto.position;
                // L'urto è solo la piantana: una scatola attorno a tutto coprirebbe l'estintore a chi lo prende.
                var urto = Figlio(o, "Piantana").gameObject.AddComponent<BoxCollider>();
                urto.center = new Vector3(m.position.x, 1.03f, Mensola(i, 1).z + 0.14f);
                urto.size = new Vector3(0.3f, 2.06f, 0.05f);
            }
            o.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
        }

        /// <summary>Le uscite della pianta: oggetti vuoti appena dentro la soglia, con la freccia blu verso fuori.</summary>
        static IEnumerable<Transform> Uscite(Transform magazzino)
        {
            var vecchi = magazzino.Find("Uscite dello scenario");
            if (vecchi != null) return vecchi.Cast<Transform>();
            var padre = Figlio(magazzino, "Uscite dello scenario");
            foreach (var t in magazzino.GetComponentsInChildren<Transform>(true).Where(t => t.parent.name == "Riferimenti_oggetti_esistenti" &&
                         System.Text.RegularExpressions.Regex.IsMatch(t.name, "^U[1-7]$")).ToArray())
            {
                var p = t.position;
                var fuori = p.x < 0.5f ? Vector3.left : p.x > 34.3f ? Vector3.right : p.z > -0.5f ? Vector3.forward : Vector3.back;
                Figlio(padre, t.name).SetPositionAndRotation(p - fuori * 0.5f, Quaternion.LookRotation(fuori));
            }
            return padre.Cast<Transform>();
        }

        // --- Ciò che si usa ---

        public static void Monta(Scene scena, Transform ambiente, Transform magazzino, AmbienteMagazzino vivo, GestoreScenario gestore)
        {
            foreach (var nome in new[] { "Gioco", "Scelta getto" })
                if (ambiente.Find(nome) != null) Object.DestroyImmediate(ambiente.Find(nome).gameObject);
            foreach (var s in ambiente.GetComponentsInChildren<PannelloScelta>(true)) Object.DestroyImmediate(s.gameObject); // niente domande
            foreach (var o in scena.GetRootGameObjects().Where(o => o.name == "Estintore in mano")) Object.DestroyImmediate(o);
            var vecchi = gestore.GetComponent<EffettiMagazzino>();
            if (vecchi != null) Object.DestroyImmediate(vecchi);

            var gioco = Figlio(ambiente, "Gioco");
            var uscite = Uscite(magazzino).OrderBy(u => u.name).ToArray();
            var punti = Punti(gioco);

            foreach (var p in PostiEstintori)
            {
                var agenti = gestore.GetComponent<GestoreScenario>() != null ? Agenti(gestore, p.Key) : new string[0];
                for (var i = 0; i < agenti.Length; i++)
                {
                    var nome = agenti[i] == "co2" ? "Estintore_CO2" : agenti[i] == "polvere" ? "Estintore_Polvere" : "Estintore_Schiuma";
                    var e = Prefab(nome, gioco);
                    e.name = nome + " " + p.Key;
                    var giro = Quaternion.Euler(0, p.Value.Gradi, 0);
                    e.transform.SetPositionAndRotation(p.Value.Posto + giro * Mensola(i, agenti.Length), giro);
                    if (agenti.Length != Quanti(p.Key)) Debug.LogError($"{p.Key}: {agenti.Length} estintori per {Quanti(p.Key)} colonnine");
                    Lontano(e, nome);
                }
            }
            foreach (var p in Naspi) Prefab("Naspo", gioco, "Naspo " + p.Sigla).transform.SetPositionAndRotation(p.Posto, Quaternion.Euler(0, p.Gradi, 0));
            foreach (var p in Pulsanti) Pulsante(gioco, p.Sigla, p.Posto + Vector3.up * 1.35f, p.Gradi);
            foreach (var p in Quadri) Quadro(gioco, p.Sigla, p.Posto + Vector3.up * 1.4f, p.Gradi);

            var sigle = LeggiPunti();
            foreach (var s in Ciabatte) Bruciabile(gioco, s, sigle[s]);
            foreach (var s in new[] { "RF1", "RF2", "RF3", "RF4" }) Cumulo(gioco, s, sigle[s]);
            foreach (var s in new[] { "MT1", "MT2", "MT3" }) Pallet(gioco, s, sigle[s]);
            foreach (var s in File_) Campata(gioco, s);
            foreach (var s in new[] { "QZ1", "QZ2", "QM" }) QuadroBruciabile(gioco.Find("Quadro " + s), s);

            // Effetti e percorsi
            var effetti = Prefab("Effetti_Incendio", gioco);
            var conseguenze = effetti.GetComponent<ConseguenzeIncendio>();
            var percorsi = effetti.GetComponent<PercorsiFuga>();
            IncendioEditor.Imposta(effetti.GetComponent<SceltaFuoco>(), "punti", punti);
            IncendioEditor.Imposta(conseguenze, "uscite", uscite);
            var pt1 = PortaPT1(vivo, gioco);
            PorteUscita(vivo, gioco, magazzino);
            IncendioEditor.Imposta(percorsi, "apribili", vivo.oggetti.SelectMany(o => o.movimenti).Select(m => m.parte).Where(p => p != null).Distinct().ToArray());
            // Tutto il piazzale fino al punto di raccolta: il collega ci arriva a piedi.
            var zona = new SerializedObject(percorsi);
            zona.FindProperty("zona").boundsValue = new Bounds(new Vector3(15.4f, 3, -16.5f), new Vector3(54, 9, 52));
            zona.ApplyModifiedPropertiesWithoutUndo();
            var fumoMagazzino = Fumo(gioco, gestore, "Fumo magazzino", new Vector3(17.4f, 4.25f, -21.9f), new Vector3(34.7f, 8.4f, 25.6f), 90);
            var fumoImballaggi = Fumo(gioco, gestore, "Fumo imballaggi", new Vector3(11.81f, 1.91f, -4.55f), new Vector3(11.3f, 3.8f, 8.9f), 45);
            var fumoRicarica = Fumo(gioco, gestore, "Fumo ricarica", new Vector3(23.56f, 1.91f, -3.55f), new Vector3(11.8f, 3.8f, 6.9f), 45);
            IncendioEditor.Imposta(conseguenze, "fumo", fumoMagazzino);
            var fumoUscita = Prefab("Fumo_Uscita", gioco).GetComponent<FumoAmbiente>();
            Zona(fumoUscita, gestore, "uscita-invasa-dal-fumo");
            fumoUscita.gameObject.SetActive(false);

            // Persone
            var collega = CreaCollega(gioco, punti, percorsi);
            CreaTelefono(gioco);
            CreaRaccolta(gioco);
            CreaSuoni(gioco);
            CreaFrecce(gioco, percorsi, uscite, effetti.GetComponent<SceltaFuoco>());

            var pericoli = CreaPericoli(gioco, vivo).ToArray();
            var regia = gioco.gameObject.AddComponent<RegiaMagazzino>();
            IncendioEditor.Imposta(regia, "ambiente", vivo);
            IncendioEditor.Imposta(regia, "collega", collega);
            IncendioEditor.Imposta(regia, "pericoli", pericoli);
            IncendioEditor.Imposta(regia, "uscite", uscite);
            IncendioEditor.Imposta(regia, "conseguenze", conseguenze);
            IncendioEditor.Imposta(regia, "fumoMagazzino", fumoMagazzino);
            IncendioEditor.Imposta(regia, "fumoImballaggi", fumoImballaggi);
            IncendioEditor.Imposta(regia, "fumoRicarica", fumoRicarica);
            IncendioEditor.Imposta(regia, "fumoUscita", fumoUscita);
            IncendioEditor.Imposta(regia, "fumoCabina", FumoCabina(vivo));
            var dati = new SerializedObject(regia);
            var porte = dati.FindProperty("porte");
            porte.arraySize = 2;
            Porta(porte.GetArrayElementAtIndex(0), "PT1", pt1, new Bounds(new Vector3(11.81f, 2, -4.53f), new Vector3(11.5f, 4, 9.06f)), new Vector3(10.8f, 0, -9.06f),
                PulsantePorta(gioco, "PT1", 12.05f, -9.06f));
            Porta(porte.GetArrayElementAtIndex(1), "PT2", new[] { Indice(vivo, new Vector3(23.75f, 1, -7.06f)) }, new Bounds(new Vector3(23.56f, 2, -3.53f), new Vector3(12, 4, 7.06f)), new Vector3(23.75f, 0, -7.06f),
                PulsantePorta(gioco, "PT2", 21.35f, -7.06f));
            vivo.oggetti[Indice(vivo, new Vector3(23.75f, 1, -7.06f))].secondi = 3; // la serranda scende piano
            var spie = porte.GetArrayElementAtIndex(0).FindPropertyRelative("spie");
            spie.arraySize = 2;
            for (var i = 0; i < 2; i++)
                spie.GetArrayElementAtIndex(i).objectReferenceValue = IncendioEditor.Trova(gioco.Find(NomePT1).Find(i == 0 ? "Magnete destro" : "Magnete sinistro"), "Spia").GetComponent<Renderer>();
            dati.FindProperty("spiaSpenta").objectReferenceValue = Materiale("Spia verde spenta", new Color(0.02f, 0.12f, 0.05f));
            dati.ApplyModifiedPropertiesWithoutUndo();

            IncendioEditor.Imposta(gestore, "guida", AssetDatabase.LoadAssetAtPath<TextAsset>(Radice + "/Scenari/incendio-magazzino.guida.json"));
            GuidaEditor.Crea(gioco, regia, percorsi, collega, pericoli);
            CollegaRumori(gioco);
            var chiamata = vivo.piani[0].chiamata.bounds.center;
            Cartello(gioco, "iso_P020", new Vector3(chiamata.x - 0.06f, 1.75f, chiamata.z), 90, 0.26f, 0.26f);
        }

        static void Porta(SerializedProperty p, string sigla, int[] ante, Bounds locale, Vector3 soglia, Azionabile[] pulsanti)
        {
            var b = p.FindPropertyRelative("pulsanti");
            b.arraySize = pulsanti.Length;
            for (var i = 0; i < pulsanti.Length; i++) b.GetArrayElementAtIndex(i).objectReferenceValue = pulsanti[i];
            p.FindPropertyRelative("sigla").stringValue = sigla;
            if (ante.Distinct().Count() != ante.Length) throw new System.InvalidOperationException($"{sigla}: le ante devono essere diverse");
            var a = p.FindPropertyRelative("ante");
            a.arraySize = ante.Length;
            for (var i = 0; i < ante.Length; i++) a.GetArrayElementAtIndex(i).intValue = ante[i];
            p.FindPropertyRelative("locale").boundsValue = locale;
            p.FindPropertyRelative("soglia").vector3Value = soglia;
        }

        /// <summary>Il pulsante che sgancia la porta tagliafuoco, sui due lati del muro.</summary>
        static Azionabile[] PulsantePorta(Transform gioco, string sigla, float x, float z) => new[] { -1, 1 }.Select(lato =>
        {
            var o = Figlio(gioco, "Pulsante porta " + sigla);
            o.SetPositionAndRotation(new Vector3(x, 1.2f, z + lato * Muro), Quaternion.Euler(0, lato < 0 ? 0 : 180, 0));
            var p = Pezzo(o, "Pulsante_Chiusura_Porta", Vector3.zero, 0, 1.6f);
            CaviEditor.SenzaTubo(p, "Pulsante_Chiusura_Porta", 0.08f);
            Cartello(gioco, "chiudi_porta", o.position + Vector3.up * 0.26f, o.eulerAngles.y, 0.36f, 0.15f);
            return Sensore(o, new Vector3(0, 0, -0.05f), new Vector3(0.2f, 0.26f, 0.14f));
        }).ToArray();

        /// <summary>La porta più vicina a un punto: in elenco hanno quasi tutte lo stesso nome.</summary>
        /// <summary>Al posto dell'anta unica della scena mette la porta a due ante, nello stesso vano di 1,60 m.</summary>
        static int[] PortaPT1(AmbienteMagazzino a, Transform gioco)
        {
            var prima = Indice(a, new Vector3(10, 1, -9.86f));
            var vecchia = a.oggetti[prima];
            vecchia.movimenti[0].parte.gameObject.SetActive(false);
            var o = IncendioEditor.Modello("Porta_Tagliafuoco", out _).transform;
            o.name = NomePT1;
            o.SetParent(gioco, false);
            var nuove = new[] { ("Anta_Destra", 90f), ("Anta_Sinistra", -90f) }.Select(x =>
            {
                var anta = IncendioEditor.Trova(o, x.Item1);
                var b = Ingombro(anta.gameObject); // da chiusa, le misure sono quelle vere
                var c = anta.gameObject.AddComponent<BoxCollider>();
                c.center = b.center - anta.position;
                c.size = b.size;
                Debug.Log($"{x.Item1}: centro {b.center}, misure {b.size}");
                anta.gameObject.AddComponent<XRSimpleInteractable>().colliders.Add(c);
                return new AmbienteMagazzino.Oggetto
                {
                    nome = vecchia.nome, sensori = new Collider[] { c }, iniziale = true, secondi = vecchia.secondi,
                    movimenti = new[] { new AmbienteMagazzino.Movimento { parte = anta, rotazione = true, rotAperta = new Vector3(0, x.Item2, 0), ingombro = c } },
                };
            }).ToArray();
            // Il maniglione guarda gli imballaggi: si spinge e le ante si aprono verso il magazzino, nel verso della fuga.
            o.SetPositionAndRotation(new Vector3(10.8f, 0, -9.06f), Quaternion.Euler(0, 180, 0));
            foreach (var n in nuove) n.movimenti[0].parte.localRotation = Quaternion.Euler(n.movimenti[0].rotAperta);
            foreach (var (nome, x) in new[] { ("Magnete destro", 0.81f), ("Magnete sinistro", -0.81f) })
            {
                var m = Pezzo(o, "Elettromagnete_Porta", new Vector3(x, 0, 0.69f), x > 0 ? 90 : 270, 1);
                m.name = nome;
            }
            a.oggetti[prima] = nuove[0];
            a.oggetti = a.oggetti.Append(nuove[1]).ToArray();
            EditorUtility.SetDirty(a);
            return new[] { prima, a.oggetti.Length - 1 };
        }

        const string NomePT1 = "Porta tagliafuoco PT1";

        static int Indice(AmbienteMagazzino a, Vector3 dove)
        {
            var i = Enumerable.Range(0, a.oggetti.Length).Where(n => a.oggetti[n].nome.Contains("porta") || a.oggetti[n].nome.Contains("serranda"))
                .OrderBy(n => a.oggetti[n].sensori.Min(s => Vector3.Distance(s.bounds.center, dove))).First();
            Debug.Log($"Porta più vicina a {dove}: {i} «{a.oggetti[i].nome}»");
            return i;
        }

        static string[] Agenti(GestoreScenario gestore, string sigla)
        {
            var so = new SerializedObject(gestore);
            var scenario = DefinizioneScenario.Leggi(((TextAsset)so.FindProperty("catalogo").objectReferenceValue).text,
                ((TextAsset)so.FindProperty("regia").objectReferenceValue).text);
            return scenario.Postazioni[sigla].ToArray();
        }

        static Transform Punti(Transform gioco)
        {
            var padre = Figlio(gioco, "Punti");
            foreach (var p in LeggiPunti().Properties().Where(p => p.Value is JObject))
            {
                var o = Figlio(padre, p.Name);
                var quadro = Quadri.FirstOrDefault(q => q.Sigla == p.Name);
                if (quadro.Sigla != null) o.SetPositionAndRotation(quadro.Posto + Vector3.up * 1.02f + Quaternion.Euler(0, quadro.Gradi, 0) * Vector3.back * 0.14f, Quaternion.Euler(0, quadro.Gradi, 0)); // davanti al quadro, non nel muro
                else o.SetPositionAndRotation(Posto(p.Value), Quaternion.Euler(0, Giro.TryGetValue(p.Name, out var g) ? g : 0, 0));
            }
            return padre;
        }

        static void Pulsante(Transform gioco, string sigla, Vector3 posto, float gradi)
        {
            var o = IncendioEditor.Modello("Pulsante_Allarme", out _);
            o.name = "Pulsante allarme " + sigla;
            o.transform.SetParent(gioco, false);
            o.transform.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
            o.transform.localScale = Vector3.one * 1.35f;
            var spia = IncendioEditor.Trova(o.transform, "Spia").GetComponent<Renderer>();
            var spenta = Materiale("Spia rossa spenta", new Color(0.18f, 0.02f, 0.02f));
            spia.sharedMaterial = spenta;
            var p = o.AddComponent<PulsanteAllarme>();
            IncendioEditor.Imposta(p, "sensore", Sensore(o.transform, new Vector3(0, 0, -0.03f), new Vector3(0.16f, 0.16f, 0.1f)));
            IncendioEditor.Imposta(p, "vetrino", IncendioEditor.Trova(o.transform, "Vetrino"));
            IncendioEditor.Imposta(p, "spia", spia);
            IncendioEditor.Imposta(p, "accesa", Materiale("Spia rossa accesa", new Color(1, 0.1f, 0.05f), 3));
            IncendioEditor.Imposta(p, "spenta", spenta);
        }

        static void Quadro(Transform gioco, string sigla, Vector3 posto, float gradi)
        {
            var generale = sigla == "QG";
            var o = IncendioEditor.Modello(generale ? "Quadro_Generale" : "Quadro_Zona", out _);
            o.name = "Quadro " + sigla;
            o.transform.SetParent(gioco, false);
            o.transform.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
            var spia = IncendioEditor.Trova(o.transform, "Spia").GetComponent<Renderer>();
            var accesa = Materiale("Spia verde accesa", new Color(0.1f, 1, 0.2f), 3);
            spia.sharedMaterial = accesa;
            var q = o.AddComponent<QuadroElettrico>();
            IncendioEditor.Imposta(q, "sigla", sigla);
            IncendioEditor.Imposta(q, "sensore", Sensore(o.transform, new Vector3(0, 0, -0.12f), new Vector3(0.62f, 0.84f, 0.26f)));
            IncendioEditor.Imposta(q, "leva", IncendioEditor.Trova(o.transform, "InterruttoreGenerale"));
            IncendioEditor.Imposta(q, "levaGiu", generale ? new Vector3(-66, 0, 0) : new Vector3(0, 0, 90));
            IncendioEditor.Imposta(q, "spia", spia);
            IncendioEditor.Imposta(q, "sportello", IncendioEditor.Trova(o.transform, "Sportello"));
            IncendioEditor.Imposta(q, "accesa", accesa);
            IncendioEditor.Imposta(q, "spenta", Materiale("Spia verde spenta", new Color(0.03f, 0.12f, 0.04f)));
        }

        /// <summary>Oltre pochi metri un estintore da 11.000 triangoli diventa la sua versione leggera.</summary>
        static void Lontano(GameObject e, string nome)
        {
            var vicino = e.GetComponentsInChildren<Renderer>(true);
            var modello = AssetDatabase.LoadAssetAtPath<GameObject>($"{Radice}/Modelli/{nome}/{nome}_lontano.fbx");
            if (modello == null)
            {
                Debug.LogWarning("Manca la versione leggera di " + nome);
                return;
            }
            var l = (GameObject)PrefabUtility.InstantiatePrefab(modello, e.transform);
            l.name = "Lontano";
            l.transform.localPosition = Vector3.zero;
            l.transform.localRotation = Quaternion.identity;
            var m = vicino.First(r => r.name == "Corpo").sharedMaterial;
            var lontani = l.GetComponentsInChildren<Renderer>(true);
            foreach (var r in lontani) r.sharedMaterial = m;
            var g = e.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(0.14f, vicino), new LOD(0.012f, lontani) });
            g.RecalculateBounds();
        }

        static FumoAmbiente Fumo(Transform gioco, GestoreScenario gestore, string nome, Vector3 centro, Vector3 misure, float secondi)
        {
            var f = Prefab("Fumo_Zona", gioco, nome).GetComponent<FumoAmbiente>();
            f.transform.position = centro;
            var c = f.GetComponent<BoxCollider>();
            c.center = Vector3.zero;
            c.size = misure;
            IncendioEditor.Imposta(f, "secondiPerRiempire", secondi);
            Zona(f, gestore, "zona-fumo-denso");
            return f;
        }

        static void Zona(FumoAmbiente fumo, GestoreScenario gestore, string zona)
        {
            fumo.gameObject.layer = 2; // i raggi delle mani la attraversano
            var c = fumo.GetComponent<BoxCollider>();
            var o = Figlio(fumo.transform, "Pericolo");
            o.gameObject.layer = 2;
            var area = o.gameObject.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = c.center;
            area.size = c.size;
            var z = o.gameObject.AddComponent<ZonaPericolo>();
            IncendioEditor.Imposta(z, "gestore", gestore);
            IncendioEditor.Imposta(z, "zona", zona);
            IncendioEditor.Imposta(fumo, "zona", z);
        }

        static GameObject FumoCabina(AmbienteMagazzino vivo)
        {
            var o = Figlio(vivo.cabina, "Fumo in cabina").gameObject;
            o.transform.localPosition = new Vector3(0.1f, 0.3f, 0);
            var p = o.AddComponent<ParticleSystem>();
            var m = p.main;
            m.startLifetime = 4;
            m.startSpeed = 0.15f;
            m.startSize = 1.1f;
            m.startColor = new Color(0.07f, 0.07f, 0.07f, 0.75f);
            m.maxParticles = 40;
            var e = p.emission;
            e.rateOverTime = 14;
            var s = p.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(0.7f, 0.2f, 1.1f);
            s.rotation = new Vector3(-90, 0, 0);
            o.GetComponent<ParticleSystemRenderer>().sharedMaterial = IncendioEditor.Mat("Fumo");
            o.SetActive(false);
            return o;
        }

        // --- Pericoli del giro ---

        static IEnumerable<PericoloGiro> CreaPericoli(Transform gioco, AmbienteMagazzino vivo)
        {
            var padre = Figlio(gioco, "Pericoli del giro");
            var punti = LeggiPunti();
            PericoloGiro Nuovo(string chiave, string sigla, string obiettivo, Vector3 posto, float gradi, float metri, Bounds spazio, System.Func<Transform, PezzoMobile[]> crea)
            {
                var o = Figlio(padre, chiave + " " + sigla);
                o.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
                var segno = Figlio(o, "Segno");
                var p = o.gameObject.AddComponent<PericoloGiro>();
                IncendioEditor.Imposta(p, "chiave", chiave);
                IncendioEditor.Imposta(p, "sigla", sigla);
                IncendioEditor.Imposta(p, "obiettivo", obiettivo);
                IncendioEditor.Imposta(p, "segno", segno.gameObject);
                IncendioEditor.Imposta(p, "pezzi", crea(segno));
                IncendioEditor.Imposta(p, "metri", metri);
                var fumo = segno.Find("Fumo");
                if (fumo != null) IncendioEditor.Imposta(p, "fumo", fumo.gameObject);
                var so = new SerializedObject(p);
                so.FindProperty("spazio").boundsValue = spazio;
                so.ApplyModifiedPropertiesWithoutUndo();
                segno.gameObject.SetActive(false);
                return p;
            }
            foreach (var s in Ciabatte)
            {
                var qui = Nuovo("multipresa", s, "segnalare-multipresa", Posto(punti[s]), Giro.TryGetValue(s, out var g) ? g : 0, 0.1f, default, t =>
                {
                    CaviEditor.Ordina(Pezzo(t, "Ciabatta_A_Sovraccarica", new Vector3(0.02f, 0, -0.2f), 8, 1), "Ciabatta_A_Sovraccarica_" + s, t, ApparecchiEditor.Strade(s, true));
                    ApparecchiEditor.Metti(t, s, true);
                    FumoLeggero(t, new Vector3(0.02f, 0.08f, -0.2f));
                    var ciabatta = t.Find("Ciabatta_A_Sovraccarica");
                    var presa = Presa(s);
                    var tolta = IncendioEditor.Trova(presa, "Spina");
                    var spina = Mobile(t, "Spina", PostoPresa(s), 0, o => tolta.SetParent(o, true));
                    spina.transform.localScale = Vector3.one * ScalaPresa;
                    presa.SetParent(t, false);
                    presa.localPosition = PostoPresa(s);
                    presa.localScale = Vector3.one * ScalaPresa;
                    // Si afferra la spina, non il cavo che scende a terra.
                    var afferra = spina.GetComponent<BoxCollider>();
                    afferra.center = new Vector3(0, -0.008f, -0.07f);
                    afferra.size = new Vector3(0.08f, 0.08f, 0.09f);
                    var filo = Figlio(t, "Filo").gameObject;
                    var linea = filo.AddComponent<LineRenderer>();
                    linea.widthMultiplier = 0.011f;
                    linea.sharedMaterial = Materiale("Scuro", new Color(0.09f, 0.09f, 0.1f));
                    linea.generateLightingData = true;
                    var cavo = filo.AddComponent<Cavo>();
                    IncendioEditor.Imposta(cavo, "da", IncendioEditor.Trova(ciabatta, "Cavo"));
                    IncendioEditor.Imposta(cavo, "a", IncendioEditor.Trova(spina.transform, "Cavo"));
                    IncendioEditor.Imposta(cavo, "lungo", 1.05f);
                    return new[] { spina };
                });
                // Qui c'è già la ciabatta di sempre: una sola per posto.
                var normale = gioco.Find("Ciabatta " + s);
                IncendioEditor.Imposta(qui, "nascosti", new Object[] { normale.Find("Intero").GetChild(0).gameObject, normale.Find("Presa inserita").gameObject });
                yield return qui;
            }
            foreach (var r in Ingombri)
            {
                var nuovo = Nuovo("rifiuti", r.Sigla, "segnalare-rifiuti", Vector3.zero, 0, 0, Passaggio, t => Rifiuti(t, r.Sigla));
                DavantiA(nuovo.transform, GameObject.Find("Uscite dello scenario").transform.Find(r.Uscita));
                yield return nuovo;
            }
            // Il cuneo del modello, sotto l'anta aperta, diventa una cosa da prendere.
            var zeppa = IncendioEditor.Trova(gioco.Find(NomePT1), "Cuneo");
            var sotto = Ingombro(zeppa.gameObject).center;
            Debug.Log($"Cuneo in {sotto}, figlio di {zeppa.parent.name}");
            zeppa.SetParent(null, true);
            foreach (var c in new[] { ("PT1", new Vector3(sotto.x, 0, sotto.z), 0f), ("PT2", new Vector3(22.2f, 0, -7.06f), 0f) })
            {
                var serranda = c.Item1 == "PT2";
                yield return Nuovo("portaBloccata", c.Item1, "segnalare-porta-tagliafuoco", c.Item2, c.Item3, 0.3f, serranda ? new Bounds(new Vector3(1.55f, 1, 0), new Vector3(4.6f, 2.4f, 0.9f)) : default, t => serranda ? SottoSerranda(t) : new[]
                {
                        Mobile(t, "Cuneo", Vector3.zero, 0, o =>
                        {
                            zeppa.position -= new Vector3(sotto.x, 0, sotto.z);
                            zeppa.SetParent(o, true);
                        }),
                });
            }
            foreach (var p in PostiEstintori.Where(p => new[] { "PE1", "PE2", "PE3", "PE4", "PE5" }.Contains(p.Key)))
                yield return Nuovo("estintoreCoperto", p.Key, "segnalare-estintore-coperto", p.Value.Posto + Quaternion.Euler(0, p.Value.Gradi, 0) * Vector3.back * 0.62f, p.Value.Gradi, 0,
                    new Bounds(new Vector3(0, 1, 0.05f), new Vector3(1.4f, 2.4f, 1)), t => new[]
                    {
                        Scatola(t, "A", new Vector3(-0.3f, 0, 0.08f), 6), Scatola(t, "B", new Vector3(0.28f, 0, 0.02f), -12), Scatola(t, "A", new Vector3(0, 0, -0.4f), 84),
                    });
        }

        static PezzoMobile Scatole(Transform padre, Vector3 posto, float gradi, float scala) =>
            Mobile(padre, "Scatole", posto, gradi, o =>
            {
                // Il modello non è centrato: il centro serve per girarlo e prenderlo bene.
                var p = Pezzo(o, "Scatoloni_A", Vector3.zero, 0, scala);
                var b = Ingombro(p.gameObject);
                p.localPosition = new Vector3(-b.center.x, 0, -b.center.z);
            });

        internal static PezzoMobile Scatola(Transform padre, string tipo, Vector3 posto, float gradi) =>
            Mobile(padre, "Scatola", posto, gradi, o => Pezzo(o, "Scatola_" + tipo, Vector3.zero, 0, 1.25f));

        static Bounds Ingombro(GameObject o)
        {
            var parti = o.GetComponentsInChildren<Renderer>(true);
            var b = parti[0].bounds;
            foreach (var r in parti) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Cosa da prendere con la mano. Si costruisce nell'origine, così le misure sono quelle vere.</summary>
        static PezzoMobile Mobile(Transform padre, string nome, Vector3 posto, float gradi, System.Action<Transform> crea, bool attaccoLibero = true)
        {
            var o = new GameObject(nome);
            crea(o.transform);
            var b = Ingombro(o);
            var c = o.AddComponent<BoxCollider>();
            c.center = b.center;
            c.size = Vector3.Max(b.size, Vector3.one * 0.03f);
            var corpo = o.AddComponent<Rigidbody>();
            corpo.isKinematic = true;
            corpo.mass = 3;
            var p = o.AddComponent<PresaVicina>();
            p.colliders.Add(c);
            p.movementType = XRBaseInteractable.MovementType.Instantaneous;
            p.throwOnDetach = false;
            p.attachEaseInTime = 0;
            p.useDynamicAttach = attaccoLibero; // resta girato com'era quando lo si prende
            p.farAttachMode = InteractableFarAttachMode.Near;
            o.transform.SetParent(padre, false);
            o.transform.localPosition = posto;
            o.transform.localRotation = Quaternion.Euler(0, gradi, 0);
            return o.AddComponent<PezzoMobile>();
        }

        static void FumoLeggero(Transform padre, Vector3 posto)
        {
            var o = Figlio(padre, "Fumo").gameObject;
            o.transform.localPosition = posto;
            var p = o.AddComponent<ParticleSystem>();
            var m = p.main;
            m.startLifetime = 2.2f;
            m.startSpeed = 0.22f;
            m.startSize = 0.16f;
            m.startColor = new Color(0.6f, 0.6f, 0.6f, 0.35f);
            m.maxParticles = 12;
            var e = p.emission;
            e.rateOverTime = 4;
            var s = p.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 6;
            s.radius = 0.02f;
            s.rotation = new Vector3(-90, 0, 0);
            o.GetComponent<ParticleSystemRenderer>().sharedMaterial = IncendioEditor.Mat("Fumo");
        }

        // --- Persone, telefono, Vigili del Fuoco ---

        static Collega CreaCollega(Transform gioco, Transform punti, PercorsiFuga percorsi)
        {
            var c = PersoneEditor.Persona(gioco, "Collega", "Collega", true);
            c.transform.position = punti.Find("C1").position;
            var forma = c.gameObject.AddComponent<CapsuleCollider>();
            forma.center = new Vector3(0, 0.88f, 0);
            forma.height = 1.76f;
            forma.radius = 0.24f;
            var persona = c.gameObject.AddComponent<PersonaColpibile>();
            var s = c.gameObject.AddComponent<Collega>();
            IncendioEditor.Imposta(s, "punti", punti);
            IncendioEditor.Imposta(s, "percorsi", percorsi);
            IncendioEditor.Imposta(s, "persona", persona);
            IncendioEditor.Imposta(s, "corpo", forma);
            IncendioEditor.Imposta(s, "figura", c);
            // Chi cammina non deve trovarsi il collega nella mappa come un muro.
            var apribili = new SerializedObject(percorsi);
            var a = apribili.FindProperty("apribili");
            a.arraySize++;
            a.GetArrayElementAtIndex(a.arraySize - 1).objectReferenceValue = c.transform;
            apribili.ApplyModifiedPropertiesWithoutUndo();
            return s;
        }

        // Gli stessi nomi sul gilet e sul tabellone.
        const string NomeCollega = "Conti";
        static readonly string[] Usciti = { "Rossi", "Bianchi", "Ferrari" };

        /// <summary>Testo nel mondo 3D, alto e largo al massimo quanto detto. Si legge da -Z.</summary>
        static TextMeshPro Scritta(Transform padre, string testo, Vector3 posto, float gradi, float largo, float alto, Color colore)
        {
            var o = new GameObject("Scritta", typeof(RectTransform));
            o.transform.SetParent(padre, false);
            o.transform.localPosition = posto;
            o.transform.localRotation = Quaternion.Euler(0, gradi, 0);
            o.transform.localScale = Vector3.one * 0.01f;
            var t = o.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = new Vector2(largo, alto) * 100;
            t.text = testo;
            t.color = colore;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 1;
            t.fontSizeMax = 200;
            return t;
        }

        static void CreaTelefono(Transform gioco)
        {
            const float scala = 1.3f; // un po' più grande del vero: sul visore le frasi si devono leggere
            var o = Figlio(gioco, "Telefono");
            var corpo = IncendioEditor.Modello("Telefono_Aziendale", out _);
            var vetro = IncendioEditor.Trova(corpo.transform, "Schermo").GetComponent<Renderer>().bounds;
            var cassa = Ingombro(corpo);
            corpo.name = "Telefono in mano";
            var c = corpo.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.center = cassa.center + new Vector3(0, 0, cassa.extents.z + 0.006f); // dietro lo schermo: davanti ci sono i tasti
            c.size = new Vector3(cassa.size.x, cassa.size.y, 0.03f);
            corpo.AddComponent<Rigidbody>().isKinematic = true;
            var presa = corpo.AddComponent<PresaVicina>();
            presa.colliders.Add(c);
            presa.movementType = XRBaseInteractable.MovementType.Instantaneous;
            presa.throwOnDetach = false;
            presa.farAttachMode = InteractableFarAttachMode.Near;
            var attacco = Figlio(corpo.transform, "Impugnatura");
            attacco.localPosition = new Vector3(0, -0.05f, 0.02f);
            attacco.localRotation = Quaternion.Euler(-20, 0, 0);
            presa.attachTransform = attacco;

            const float largo = 360;
            var tela = new GameObject("Schermo vivo", typeof(RectTransform)).AddComponent<Canvas>();
            tela.renderMode = RenderMode.WorldSpace;
            tela.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rt = (RectTransform)tela.transform;
            rt.SetParent(corpo.transform, false);
            rt.localPosition = new Vector3(vetro.center.x, vetro.center.y, vetro.min.z - 0.0008f);
            rt.localScale = Vector3.one * (vetro.size.x / largo);
            var alto = largo * vetro.size.y / vetro.size.x;
            rt.sizeDelta = new Vector2(largo, alto);
            rt.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.12f);
            var grigio = new Color(0.16f, 0.21f, 0.28f);
            var numero = Etichetta(rt, "Numero", new Rect(10, 8, largo - 20, 76), 46);
            var tastiera = Riquadro(rt, "Tastiera", new Rect(0, 90, largo, alto - 190));
            var elenco = Riquadro(rt, "Frasi", new Rect(0, 90, largo, alto - 190));
            var passo = (alto - 190) / 5;
            var cifre = new List<Button>();
            for (var i = 0; i < 10; i++)
            {
                var n = i == 9 ? 0 : i + 1;
                var colonna = i == 9 ? 1 : i % 3;
                cifre.Add(Tasto(tastiera, n.ToString(), new Rect(10 + colonna * 115, (i == 9 ? 3 : i / 3) * passo, 110, passo - 8), grigio, 44));
            }
            var cancella = Tasto(tastiera, "Canc", new Rect(240, 3 * passo, 110, passo - 8), grigio, 30);
            var chiama = Tasto(tastiera, "Chiama", new Rect(10, 4 * passo, largo - 20, passo - 8), new Color(0.12f, 0.55f, 0.24f), 38);
            var frasi = new List<Button>();
            for (var i = 0; i < 6; i++) frasi.Add(Tasto(elenco, "Frase " + (i + 1), new Rect(8, i * (alto - 190) / 6, largo - 16, (alto - 190) / 6 - 7), grigio, 30));
            var riaggancia = Tasto(rt, "Riaggancia", new Rect(10, alto - 92, largo - 20, 82), new Color(0.72f, 0.1f, 0.08f), 36);
            elenco.gameObject.SetActive(false);

            corpo.transform.localScale = Vector3.one * scala;
            corpo.transform.SetParent(o, false);
            var t = o.gameObject.AddComponent<Telefono>();
            IncendioEditor.Imposta(t, "presa", presa);
            IncendioEditor.Imposta(t, "corpo", corpo);
            IncendioEditor.Imposta(t, "tastiera", tastiera.gameObject);
            IncendioEditor.Imposta(t, "elenco", elenco.gameObject);
            IncendioEditor.Imposta(t, "schermo", numero);
            IncendioEditor.Imposta(t, "cifre", cifre.ToArray());
            IncendioEditor.Imposta(t, "frasi", frasi.ToArray());
            IncendioEditor.Imposta(t, "cancella", cancella);
            IncendioEditor.Imposta(t, "chiama", chiama);
            IncendioEditor.Imposta(t, "riaggancia", riaggancia);
        }

        /// <summary>Riquadro dentro uno schermo: x e y partono dall'angolo in alto a sinistra.</summary>
        internal static RectTransform Riquadro(Transform padre, string nome, Rect dove)
        {
            var r = (RectTransform)new GameObject(nome, typeof(RectTransform)).transform;
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(dove.x, -dove.y);
            r.sizeDelta = dove.size;
            return r;
        }

        internal static TMP_Text Etichetta(Transform padre, string nome, Rect dove, float massimo)
        {
            var t = Riquadro(padre, nome, dove).gameObject.AddComponent<TextMeshProUGUI>();
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14;
            t.fontSizeMax = massimo;
            t.raycastTarget = false;
            return t;
        }

        internal static Button Tasto(Transform padre, string scritta, Rect dove, Color colore, float massimo)
        {
            var r = Riquadro(padre, "Telefono " + scritta, dove);
            r.gameObject.AddComponent<Image>().color = colore;
            var b = r.gameObject.AddComponent<Button>();
            var c = b.colors;
            c.highlightedColor = new Color(0.8f, 0.9f, 1);
            c.pressedColor = new Color(0.55f, 0.65f, 0.8f);
            c.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f); // frase già detta
            b.colors = c;
            Etichetta(r, "Testo", new Rect(8, 4, dove.width - 16, dove.height - 8), massimo).text = scritta;
            return b;
        }

        static void CreaRaccolta(Transform gioco)
        {
            var o = Figlio(gioco, "Punto di raccolta");
            o.position = new Vector3(-8, 0, 6);
            var strada = Quaternion.LookRotation(Vector3.left);
            Transform Tappa(string nome, float x)
            {
                var t = Figlio(o, nome);
                t.SetPositionAndRotation(new Vector3(x, 0.02f, 7.6f), strada);
                return t;
            }
            var mezzo = Figlio(o, "Mezzo dei Vigili del Fuoco");
            var camion = Pezzo(mezzo, "Camion_VVF", Vector3.zero, 0, 1);
            var ruote = new[] { "Ruota_AntSx", "Ruota_AntDx", "Ruota_PostSx", "Ruota_PostDx" }.Select(n => IncendioEditor.Trova(camion, n)).ToArray();
            var forma = mezzo.gameObject.AddComponent<BoxCollider>();
            forma.center = new Vector3(0, 1.65f, 0);
            forma.size = new Vector3(2.6f, 3.2f, 8.2f);
            var squadra = Figlio(mezzo, "Squadra");
            Figura Vigile(string modello, Vector3 dove, float gradi)
            {
                var v = PersoneEditor.Persona(squadra, modello, modello, modello == "Vigile_Caposquadra");
                v.transform.localPosition = dove;
                v.transform.localRotation = Quaternion.Euler(0, gradi, 0);
                return v;
            }
            // Scendono dal lato del punto di raccolta.
            var capo = Vigile("Vigile_Caposquadra", new Vector3(-2, 0, 3.4f), -20);
            var altri = new[] { Vigile("Vigile_A", new Vector3(-2.2f, 0, 2), -40), Vigile("Vigile_B", new Vector3(-2.1f, 0, 0.7f), -65) };
            var r = o.gameObject.AddComponent<PuntoRaccolta>();
            var mano = Figlio(capo.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand), "Mano");
            mano.localPosition = Vector3.zero;
            IncendioEditor.Imposta(r, "caposquadra", capo);
            IncendioEditor.Imposta(r, "mano", mano);

            var colleghi = Figlio(o, "Colleghi usciti");
            var usciti = new List<Figura>();
            for (var i = 0; i < Usciti.Length; i++)
            {
                var p = PersoneEditor.Persona(colleghi, "Collega_" + Usciti[i], "Collega uscito " + Usciti[i], false);
                p.transform.localPosition = new Vector3(-3.4f - i * 0.5f, 0, -1.4f + i * 1.3f);
                p.transform.localRotation = Quaternion.Euler(0, 95 + i * 25, 0);
                usciti.Add(p);
            }
            var elenchi = new SerializedObject(r);
            void Elenco(string campo, Object[] cose)
            {
                var e = elenchi.FindProperty(campo);
                e.arraySize = cose.Length;
                for (var i = 0; i < cose.Length; i++) e.GetArrayElementAtIndex(i).objectReferenceValue = cose[i];
            }
            Elenco("altriVigili", altri);
            Elenco("usciti", usciti.ToArray());
            Elenco("ruote", ruote);
            elenchi.ApplyModifiedPropertiesWithoutUndo();
            IncendioEditor.Imposta(r, "colleghi", colleghi.gameObject);
            colleghi.gameObject.SetActive(false);
            IncendioEditor.Imposta(r, "planimetria", CreaTabellone(o));
            IncendioEditor.Imposta(r, "mezzo", mezzo);
            IncendioEditor.Imposta(r, "squadra", squadra.gameObject);
            IncendioEditor.Imposta(r, "inizioCorsa", Tappa("Inizio corsa", 38));
            IncendioEditor.Imposta(r, "arrivoGiusto", Tappa("Arrivo", 1));
            IncendioEditor.Imposta(r, "arrivoSbagliato", Tappa("Arrivo sbagliato", 24));
            mezzo.gameObject.SetActive(false);
        }

        /// <summary>Tabellone con i nomi e, accanto, la planimetria da staccare e consegnare.</summary>
        static PezzoMobile CreaTabellone(Transform raccolta)
        {
            var o = Pezzo(raccolta, "Tabellone_Appello", new Vector3(-1.5f, 0, 2.2f), 0, 1);
            o.name = "Tabellone dell'appello";
            var t = o.gameObject.AddComponent<Tabellone>();
            var so = new SerializedObject(t);
            var righe = so.FindProperty("righe");
            var nomi = Usciti.Append(NomeCollega).ToArray();
            IncendioEditor.Trova(o, "Presente_Tu").gameObject.SetActive(true); // è già segnato e non si tocca
            righe.arraySize = nomi.Length;
            for (var i = 0; i < nomi.Length; i++)
            {
                var targa = IncendioEditor.Trova(o, "Nome_" + nomi[i]);
                var segno = IncendioEditor.Trova(o, "Presente_" + nomi[i]).gameObject;
                segno.SetActive(false);
                var riga = righe.GetArrayElementAtIndex(i);
                riga.FindPropertyRelative("nome").stringValue = nomi[i];
                riga.FindPropertyRelative("sensore").objectReferenceValue = Sensore(o, o.InverseTransformPoint(targa.position), new Vector3(0.86f, 0.09f, 0.05f));
                riga.FindPropertyRelative("segno").objectReferenceValue = segno;
                riga.FindPropertyRelative("collega").boolValue = nomi[i] == NomeCollega;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var posto = o.InverseTransformPoint(IncendioEditor.Trova(o, "PostoPlanimetria").position);
            return Mobile(o, "Planimetria", posto + Vector3.back * 0.004f, 0, f => Pezzo(f, "Planimetria", Vector3.zero, 0, 1));
        }

        static void CreaSuoni(Transform gioco)
        {
            var o = Figlio(gioco, "Suoni").gameObject;
            var s = o.AddComponent<SuoniMagazzino>();
            var sirena = o.AddComponent<AudioSource>();
            sirena.playOnAwake = false;
            IncendioEditor.Imposta(s, "sirena", sirena);
            var voce = o.AddComponent<AudioSource>();
            voce.playOnAwake = false;
            IncendioEditor.Imposta(s, "altoparlanti", voce);
            IncendioEditor.Imposta(s, "allarmeRicevuto", AssetDatabase.LoadAssetAtPath<AudioClip>($"{Radice}/Suoni/voce-allarme.wav"));
            IncendioEditor.Imposta(s, "evacuazione", AssetDatabase.LoadAssetAtPath<AudioClip>($"{Radice}/Suoni/voce-evacuazione.wav"));

            var r = Figlio(gioco, "Rumori").gameObject.AddComponent<RumoriMagazzino>();
            var so = new SerializedObject(r);
            var clip = AssetDatabase.FindAssets("t:AudioClip", new[] { Radice + "/Suoni" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("/voce-")).OrderBy(p => p).ToArray();
            var suoni = so.FindProperty("suoni");
            suoni.arraySize = clip.Length;
            for (var i = 0; i < clip.Length; i++) suoni.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clip[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>I rumori guardano cose montate dopo di loro.</summary>
        static void CollegaRumori(Transform gioco)
        {
            var r = gioco.GetComponentInChildren<RumoriMagazzino>(true);
            IncendioEditor.Imposta(r, "ambiente", Object.FindFirstObjectByType<AmbienteMagazzino>(FindObjectsInactive.Include));
            IncendioEditor.Imposta(r, "telefono", gioco.GetComponentInChildren<Telefono>(true));
            IncendioEditor.Imposta(r, "collega", gioco.GetComponentInChildren<Collega>(true));
            IncendioEditor.Imposta(r, "raccolta", gioco.GetComponentInChildren<PuntoRaccolta>(true));
            IncendioEditor.Imposta(r, "tabellone", gioco.GetComponentInChildren<Tabellone>(true));
        }

        static void CreaFrecce(Transform gioco, PercorsiFuga percorsi, Transform[] uscite, SceltaFuoco fuoco)
        {
            var o = Figlio(gioco, "Frecce verdi");
            var frecce = new Transform[24];
            for (var i = 0; i < frecce.Length; i++)
            {
                frecce[i] = Figlio(o, "Freccia");
                foreach (var lato in new[] { -1, 1 })
                    Forma(frecce[i], PrimitiveType.Cube, new Vector3(lato * 0.13f, 0, 0), new Vector3(0.13f, 0.008f, 0.42f), "Freccia accesa", new Color(0.05f, 0.75f, 0.3f), 2)
                        .localRotation = Quaternion.Euler(0, -lato * 45, 0);
                frecce[i].gameObject.SetActive(false);
            }
            var f = o.gameObject.AddComponent<FrecceEsodo>();
            IncendioEditor.Imposta(f, "percorsi", percorsi);
            IncendioEditor.Imposta(f, "uscite", uscite);
            IncendioEditor.Imposta(f, "fuoco", fuoco);
            IncendioEditor.Imposta(f, "frecce", frecce);
        }

        // --- Pezzi comuni ---

        internal static Transform Figlio(Transform padre, string nome)
        {
            var o = new GameObject(nome).transform;
            o.SetParent(padre, false);
            return o;
        }

        static GameObject Prefab(string nome, Transform padre, string comeSiChiama = null)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Radice}/Incendio/Prefab/{nome}.prefab"), padre);
            o.name = comeSiChiama ?? nome;
            return o;
        }

        static Transform Pezzo(Transform padre, string modello, Vector3 posto, float gradi, float scala)
        {
            var o = IncendioEditor.Modello(modello, out _).transform;
            o.SetParent(padre, false);
            o.localPosition = posto;
            o.localRotation = Quaternion.Euler(0, gradi, 0);
            o.localScale = Vector3.one * scala;
            foreach (var r in o.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Interruttore"))
                r.sharedMaterial = SpiaRossa(!modello.Contains("Bruciat"));
            return o;
        }

        static Material SpiaRossa(bool accesa) => accesa
            ? Materiale("Spia rossa accesa", new Color(1, 0.1f, 0.05f), 3)
            : Materiale("Spia rossa spenta", new Color(0.18f, 0.02f, 0.02f));

        static void Ingombro(Transform radice, Transform o)
        {
            foreach (var r in o.GetComponentsInChildren<MeshRenderer>(true))
                if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<BoxCollider>();
        }

        static Azionabile Sensore(Transform padre, Vector3 centro, Vector3 misure, bool trigger = false)
        {
            var o = Figlio(padre, "Sensore");
            var c = o.gameObject.AddComponent<BoxCollider>();
            c.center = centro;
            c.size = misure;
            c.isTrigger = trigger;
            o.gameObject.AddComponent<XRSimpleInteractable>().colliders.Add(c);
            return o.gameObject.AddComponent<Azionabile>();
        }

        internal static Transform Forma(Transform padre, PrimitiveType tipo, Vector3 posto, Vector3 misure, string materiale, Color colore, float luce = 0)
        {
            var o = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(padre, false);
            o.transform.localPosition = posto;
            o.transform.localScale = misure;
            o.GetComponent<Renderer>().sharedMaterial = Materiale(materiale, colore, luce);
            return o.transform;
        }

        internal static Material Materiale(string nome, Color colore, float luce = 0)
        {
            var file = $"{Materiali}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), file);
            m.SetColor("_BaseColor", colore);
            m.SetFloat("_Smoothness", 0.3f);
            if (luce > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", colore * luce);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Cartello: figura e fondo sottile. Il fronte guarda -Z, come i modelli.</summary>
        static void Cartello(Transform padre, string figura, Vector3 posto, float gradi, float largo, float alto, bool acceso = false)
        {
            var immagine = $"{Radice}/Grafica/Segnali/{figura}.png";
            var i = (TextureImporter)AssetImporter.GetAtPath(immagine);
            if (i.maxTextureSize != 512 || !i.mipmapEnabled)
            {
                i.maxTextureSize = 512;
                i.mipmapEnabled = true;
                i.wrapMode = TextureWrapMode.Clamp;
                i.SaveAndReimport();
            }
            var file = $"{Materiali}/Cartello {figura}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), file);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(immagine);
            m.SetTexture("_BaseMap", t);
            m.SetFloat("_Smoothness", 0.25f);
            // Il segnale di uscita è illuminato da dentro, come quelli veri: si legge anche nel fumo.
            if (acceso || figura == "uscita_luminosa")
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", t);
                m.SetColor("_EmissionColor", Color.white * 0.9f);
            }
            if (i.DoesSourceTextureHaveAlpha())
            {
                m.SetFloat("_AlphaClip", 1);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            EditorUtility.SetDirty(m);
            var o = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.name = "Cartello " + figura;
            o.transform.SetParent(padre, false);
            o.transform.localPosition = posto + Quaternion.Euler(0, gradi, 0) * Vector3.back * 0.012f;
            o.transform.localRotation = Quaternion.Euler(0, gradi, 0);
            o.transform.localScale = new Vector3(largo, alto, 1);
            o.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}

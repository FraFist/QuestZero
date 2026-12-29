using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using QuestZero.Scenario;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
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
        static readonly (string Sigla, Vector3 Posto, float Gradi)[] Ingombri =
        {
            ("RF1", new Vector3(8.6f, 0, -32.9f), 20), ("RF2", new Vector3(32, 0, -14.6f), 75),
            ("RF3", new Vector3(9.9f, 0, -1.5f), 160), ("RF4", new Vector3(28, 0, -32.9f), 200),
        };

        static readonly string[] Ciabatte = { "BI1", "BI2", "BI3", "OP", "BE", "BR", "CR" };
        static readonly Dictionary<string, float> Giro = new Dictionary<string, float> { ["BR"] = 90, ["CR"] = 270 };

        static readonly Dictionary<string, (Vector3 Posto, float Gradi)> PostiEstintori = new Dictionary<string, (Vector3, float)>();

        static JObject LeggiPunti() => JObject.Parse(File.ReadAllText("../docs/scenari/punti.json"));

        static Vector3 Posto(JToken p, float quota = 0) => new Vector3((float)p["x"], quota, -(float)p["d"]);

        // --- Ciò che sta fermo ---

        public static void Arreda(Transform magazzino)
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

            var fermi = Figlio(magazzino, "Arredi dello scenario");
            Banco(magazzino, fermi, "BE", punti["BE"]);
            Banco(magazzino, fermi, "BR", punti["BR"]);
            foreach (var s in Ciabatte)
            {
                var o = Figlio(fermi, "Presa " + s);
                o.SetPositionAndRotation(Posto(punti[s]), Quaternion.Euler(0, Giro.TryGetValue(s, out var g) ? g : 0, 0));
                Pezzo(o, "Ciabatta_A", Vector3.zero, 0, 1);
                var stretto = s == "BE" || s == "BR" || s == "CR";
                Pezzo(o, "Scatoloni_A", new Vector3(stretto ? 0.38f : 0.42f, 0, 0), 0, stretto ? 0.62f : 0.78f);
            }
            var rf4 = Figlio(fermi, "RF4");
            rf4.position = Posto(punti["RF4"]);
            Ingombro(rf4, Pezzo(rf4, "Scatoloni_A", new Vector3(-0.25f, 0, 0.1f), 180, 1));

            foreach (var p in PostiEstintori) Postazione(fermi, p.Key, p.Value.Posto, p.Value.Gradi);
            foreach (var p in Pulsanti) Cartello(fermi, "iso_F005", p.Posto + Vector3.up * 1.75f, p.Gradi, 0.24f, 0.24f);
            foreach (var p in Naspi) Cartello(fermi, "iso_F002", p.Posto + Vector3.up * 0.75f, p.Gradi, 0.3f, 0.3f);
            foreach (var p in Quadri) Cartello(fermi, "iso_W012", p.Posto + Vector3.up * 2.05f, p.Gradi, 0.2f, 0.2f);
            foreach (var u in Uscite(magazzino))
                Cartello(fermi, "uscita_luminosa", u.position + Vector3.up * 2.62f + u.forward * 0.42f, u.eulerAngles.y, 0.9f, 0.45f);
            // Punto di raccolta
            var palo = Forma(fermi, PrimitiveType.Cylinder, new Vector3(-8, 1.25f, 8.9f), new Vector3(0.07f, 1.25f, 0.07f), "Grigio chiaro", new Color(0.62f, 0.64f, 0.66f));
            palo.gameObject.AddComponent<CapsuleCollider>();
            Cartello(fermi, "raccolta", new Vector3(-8, 2.2f, 8.85f), 0, 1.4f, 0.7f);
        }

        static void Banco(Transform magazzino, Transform padre, string sigla, JToken punto)
        {
            var o = Figlio(padre, "Banco " + sigla);
            o.position = new Vector3(7.75f, 0, -4.5f);
            foreach (var nome in new[] { "BI1", "BI1_Attrezzatura" })
            {
                var vero = magazzino.GetComponentsInChildren<Transform>(true).First(t => t.name == nome && t.GetComponentInChildren<MeshRenderer>(true) != null);
                var copia = Object.Instantiate(vero.gameObject, vero.position, vero.rotation, o);
                foreach (var x in copia.GetComponentsInChildren<XRSimpleInteractable>(true)) Object.DestroyImmediate(x);
                foreach (var c in copia.GetComponentsInChildren<Collider>(true).Where(c => c.isTrigger)) Object.DestroyImmediate(c);
            }
            o.SetPositionAndRotation(Posto(punto), Quaternion.Euler(0, Giro.TryGetValue(sigla, out var g) ? g : 0, 0));
            o.localScale = new Vector3(0.76f, 1, 0.8f);
        }

        /// <summary>Colonnina con gli estintori appoggiati: base, pannello rosso e cartello visibile da due lati.</summary>
        static void Postazione(Transform padre, string sigla, Vector3 posto, float gradi)
        {
            var o = Figlio(padre, "Postazione " + sigla);
            o.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
            var largo = sigla == "PE1" || sigla == "PE6" || sigla == "PE7" ? 0.84f : 1.2f;
            var rosso = new Color(0.62f, 0.05f, 0.05f);
            Ingombro(o, Forma(o, PrimitiveType.Cube, new Vector3(0, 0.05f, -0.05f), new Vector3(largo, 0.1f, 0.36f), "Rosso antincendio", rosso));
            Ingombro(o, Forma(o, PrimitiveType.Cube, new Vector3(0, 0.8f, 0.14f), new Vector3(largo, 1.4f, 0.03f), "Rosso antincendio", rosso));
            foreach (var lato in new[] { -1, 1 })
                Forma(o, PrimitiveType.Cube, new Vector3(lato * (largo / 2 - 0.03f), 1.2f, 0.17f), new Vector3(0.05f, 2.4f, 0.04f), "Grigio chiaro", new Color(0.62f, 0.64f, 0.66f));
            Cartello(o, "iso_F001", new Vector3(0, 2.1f, 0.13f), 0, 0.42f, 0.42f);
            Cartello(o, "iso_F001", new Vector3(0, 2.1f, 0.2f), 180, 0.42f, 0.42f);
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
            // Un pannello di scelta già fatto fa da stampo: grafica e pulsanti restano quelli della scena.
            var stampo = Object.Instantiate(ambiente.GetComponentInChildren<PannelloScelta>(true).gameObject);
            foreach (var nome in new[] { "Gioco", "Scelta getto" })
                if (ambiente.Find(nome) != null) Object.DestroyImmediate(ambiente.Find(nome).gameObject);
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
                    e.transform.SetPositionAndRotation(p.Value.Posto + giro * new Vector3((i - (agenti.Length - 1) / 2f) * 0.36f, 0.1f, -0.03f), giro);
                    Lontano(e, nome);
                }
            }
            foreach (var p in Naspi) Prefab("Naspo", gioco, "Naspo " + p.Sigla).transform.SetPositionAndRotation(p.Posto, Quaternion.Euler(0, p.Gradi, 0));
            foreach (var p in Pulsanti) Pulsante(gioco, p.Sigla, p.Posto + Vector3.up * 1.35f, p.Gradi);
            foreach (var p in Quadri) Quadro(gioco, p.Sigla, p.Posto + Vector3.up * 1.45f, p.Gradi);

            // Effetti e percorsi
            var effetti = Prefab("Effetti_Incendio", gioco);
            var conseguenze = effetti.GetComponent<ConseguenzeIncendio>();
            var percorsi = effetti.GetComponent<PercorsiFuga>();
            IncendioEditor.Imposta(effetti.GetComponent<SceltaFuoco>(), "punti", punti);
            IncendioEditor.Imposta(conseguenze, "uscite", uscite);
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
            var collega = CreaCollega(gioco, punti, percorsi, Scelta(stampo, gioco, "dialogo-collega"));
            CreaTelefono(gioco, Scelta(stampo, gioco, "informazioni-chiamata"));
            CreaRaccolta(gioco, Scelta(stampo, gioco, "esito-appello"), Scelta(stampo, gioco, "aiuto-vigili-del-fuoco"));
            CreaSuoni(gioco);

            var pericoli = CreaPericoli(gioco, vivo).ToArray();
            var regia = gioco.gameObject.AddComponent<RegiaMagazzino>();
            IncendioEditor.Imposta(regia, "ambiente", vivo);
            IncendioEditor.Imposta(regia, "collega", collega);
            IncendioEditor.Imposta(regia, "valutazione", Scelta(stampo, gioco, "intervenire-o-evacuare"));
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
            Porta(porte.GetArrayElementAtIndex(0), "PT1", Indice(vivo, new Vector3(10, 1, -9.86f)), new Bounds(new Vector3(11.81f, 2, -4.53f), new Vector3(11.5f, 4, 9.06f)), new Vector3(10.8f, 0, -9.06f));
            Porta(porte.GetArrayElementAtIndex(1), "PT2", Indice(vivo, new Vector3(23.75f, 1, -7.06f)), new Bounds(new Vector3(23.56f, 2, -3.53f), new Vector3(12, 4, 7.06f)), new Vector3(23.75f, 0, -7.06f));
            dati.ApplyModifiedPropertiesWithoutUndo();

            var chiamata = vivo.piani[0].chiamata.bounds.center;
            Cartello(gioco, "iso_P020", new Vector3(chiamata.x - 0.06f, 1.75f, chiamata.z), 90, 0.26f, 0.26f);
            Object.DestroyImmediate(stampo);
        }

        static void Porta(SerializedProperty p, string sigla, int indice, Bounds locale, Vector3 soglia)
        {
            p.FindPropertyRelative("sigla").stringValue = sigla;
            p.FindPropertyRelative("indice").intValue = indice;
            p.FindPropertyRelative("locale").boundsValue = locale;
            p.FindPropertyRelative("soglia").vector3Value = soglia;
        }

        /// <summary>La porta più vicina a un punto: in elenco hanno quasi tutte lo stesso nome.</summary>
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
                if (quadro.Sigla != null) o.SetPositionAndRotation(quadro.Posto + Vector3.up * 1.02f, Quaternion.Euler(0, quadro.Gradi, 0));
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
            var o = IncendioEditor.Modello("Quadro_Zona", out _);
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

        static PannelloScelta Scelta(GameObject stampo, Transform gioco, string scelta)
        {
            var o = Object.Instantiate(stampo, gioco);
            o.name = "Scelta " + scelta;
            var s = o.GetComponent<PannelloScelta>();
            o.GetComponentInChildren<Pannello>(true).name = "Pannello " + scelta;
            IncendioEditor.Imposta(s, "scelta", scelta);
            IncendioEditor.Imposta(s, "davanti", true);
            return s;
        }

        // --- Pericoli del giro ---

        static IEnumerable<PericoloGiro> CreaPericoli(Transform gioco, AmbienteMagazzino vivo)
        {
            var padre = Figlio(gioco, "Pericoli del giro");
            var punti = LeggiPunti();
            PericoloGiro Nuovo(string chiave, string sigla, string obiettivo, Vector3 posto, float gradi, Vector3 centro, Vector3 misure, System.Action<Transform> crea)
            {
                var o = Figlio(padre, chiave + " " + sigla);
                o.SetPositionAndRotation(posto, Quaternion.Euler(0, gradi, 0));
                var segno = Figlio(o, "Segno");
                crea(segno);
                var sensore = Sensore(o, centro, misure);
                var p = o.gameObject.AddComponent<PericoloGiro>();
                IncendioEditor.Imposta(p, "chiave", chiave);
                IncendioEditor.Imposta(p, "sigla", sigla);
                IncendioEditor.Imposta(p, "obiettivo", obiettivo);
                IncendioEditor.Imposta(p, "segno", segno.gameObject);
                IncendioEditor.Imposta(p, "sensore", sensore);
                segno.gameObject.SetActive(false);
                sensore.gameObject.SetActive(false);
                return p;
            }
            foreach (var s in Ciabatte)
                yield return Nuovo("multipresa", s, "segnalare-multipresa", Posto(punti[s]), Giro.TryGetValue(s, out var g) ? g : 0,
                    new Vector3(-0.3f, 0.12f, -0.1f), new Vector3(1.1f, 0.26f, 0.7f), t =>
                    {
                        Pezzo(t, "Ciabatta_A", new Vector3(-0.1f, 0.035f, -0.16f), 24, 1);
                        Pezzo(t, "Ciabatta_A", new Vector3(-0.42f, 0.02f, 0.1f), -70, 0.9f);
                    });
            foreach (var r in Ingombri)
                yield return Nuovo("rifiuti", r.Sigla, "segnalare-rifiuti", r.Posto, r.Gradi, new Vector3(0, 0.5f, 0), new Vector3(1.9f, 1, 1.2f), t =>
                {
                    Pezzo(t, "Scatoloni_A", new Vector3(-0.35f, 0, 0.1f), 0, 1);
                    Pezzo(t, "Scatoloni_A", new Vector3(0.45f, 0, -0.25f), 125, 0.8f);
                });
            foreach (var c in new[] { ("PT1", new Vector3(10.09f, 0, -10.5f), 90f), ("PT2", new Vector3(22.2f, 0, -7.06f), 0f) })
            {
                var serranda = c.Item1 == "PT2";
                yield return Nuovo("portaBloccata", c.Item1, "segnalare-porta-tagliafuoco", c.Item2, c.Item3,
                    new Vector3(0, serranda ? 0.35f : 0.08f, 0), serranda ? new Vector3(1.2f, 0.7f, 0.8f) : new Vector3(0.4f, 0.16f, 0.3f), t =>
                    {
                        if (serranda) Pezzo(t, "Scatoloni_A", new Vector3(-0.25f, 0, 0.1f), 0, 0.9f);
                        else Forma(t, PrimitiveType.Cube, new Vector3(0, 0.035f, 0), new Vector3(0.24f, 0.05f, 0.09f), "Legno cuneo", new Color(0.7f, 0.42f, 0.12f)).localRotation = Quaternion.Euler(0, 0, 14);
                    });
            }
            foreach (var p in PostiEstintori.Where(p => string.CompareOrdinal(p.Key, "PE5") <= 0))
                yield return Nuovo("estintoreCoperto", p.Key, "segnalare-estintore-coperto", p.Value.Posto + Quaternion.Euler(0, p.Value.Gradi, 0) * Vector3.back * 0.62f, p.Value.Gradi,
                    new Vector3(0, 0.4f, -0.15f), new Vector3(1.3f, 0.8f, 0.95f), t =>
                    {
                        Pezzo(t, "Scatoloni_A", new Vector3(-0.28f, 0, 0.1f), 0, 1);
                        Pezzo(t, "Scatoloni_A", new Vector3(0.15f, 0, -0.42f), 172, 0.85f);
                    });
        }

        // --- Persone, telefono, Vigili del Fuoco ---

        sealed class Corpo
        {
            public Transform Radice, Busto, Testa, BraccioS, BraccioD, GambaS, GambaD;
        }

        /// <summary>Figura provvisoria con le giunture che servono; il modello definitivo avrà gli stessi pezzi.</summary>
        static Corpo Persona(Transform padre, string nome, Color tuta, Color gilet, Color casco)
        {
            var c = new Corpo { Radice = Figlio(padre, nome) };
            var pelle = new Color(0.78f, 0.57f, 0.44f);
            var scuro = new Color(0.09f, 0.09f, 0.1f);
            var fascia = new Color(0.85f, 0.87f, 0.85f);
            Transform Tondo(Transform p, Vector3 dove, Vector3 misura, string mat, Color col) => Forma(p, PrimitiveType.Capsule, dove, misura, mat, col);
            c.Busto = IncendioEditor.Vuoto(c.Radice, "Busto", new Vector3(0, 0.94f, 0));
            Tondo(c.Busto, new Vector3(0, 0.27f, 0), new Vector3(0.36f, 0.33f, 0.24f), nome + " gilet", gilet);
            Tondo(c.Busto, new Vector3(0, 0.02f, 0), new Vector3(0.33f, 0.17f, 0.23f), nome + " tuta", tuta);
            foreach (var y in new[] { 0.14f, 0.3f })
                Forma(c.Busto, PrimitiveType.Cylinder, new Vector3(0, y, 0), new Vector3(0.37f, 0.022f, 0.25f), "Fascia riflettente", fascia);
            c.Testa = IncendioEditor.Vuoto(c.Busto, "Testa", new Vector3(0, 0.6f, 0));
            Tondo(c.Testa, new Vector3(0, 0, 0), new Vector3(0.11f, 0.08f, 0.11f), "Pelle", pelle);
            Forma(c.Testa, PrimitiveType.Sphere, new Vector3(0, 0.13f, 0.01f), new Vector3(0.18f, 0.23f, 0.2f), "Pelle", pelle);
            Forma(c.Testa, PrimitiveType.Sphere, new Vector3(0, 0.125f, 0.11f), new Vector3(0.03f, 0.04f, 0.04f), "Pelle", pelle);
            foreach (var x in new[] { -0.038f, 0.038f })
                Forma(c.Testa, PrimitiveType.Sphere, new Vector3(x, 0.145f, 0.1f), Vector3.one * 0.026f, "Scuro", scuro);
            Forma(c.Testa, PrimitiveType.Sphere, new Vector3(0, 0.215f, 0), new Vector3(0.235f, 0.19f, 0.265f), nome + " casco", casco);
            Forma(c.Testa, PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0.03f), new Vector3(0.245f, 0.006f, 0.31f), nome + " casco", casco);
            Transform Braccio(float x, string n)
            {
                var b = IncendioEditor.Vuoto(c.Busto, n, new Vector3(x, 0.49f, 0));
                Tondo(b, new Vector3(0, -0.14f, 0), new Vector3(0.105f, 0.17f, 0.11f), nome + " tuta", tuta);
                Tondo(b, new Vector3(0, -0.39f, 0.02f), new Vector3(0.085f, 0.15f, 0.09f), nome + " tuta", tuta);
                Forma(b, PrimitiveType.Sphere, new Vector3(0, -0.56f, 0.03f), new Vector3(0.075f, 0.11f, 0.09f), "Pelle", pelle);
                return b;
            }
            Transform Gamba(float x, string n)
            {
                var b = IncendioEditor.Vuoto(c.Radice, n, new Vector3(x, 0.9f, 0));
                Tondo(b, new Vector3(0, -0.2f, 0), new Vector3(0.155f, 0.25f, 0.17f), nome + " tuta", tuta);
                Tondo(b, new Vector3(0, -0.58f, 0), new Vector3(0.125f, 0.25f, 0.14f), nome + " tuta", tuta);
                Forma(b, PrimitiveType.Cylinder, new Vector3(0, -0.62f, 0), new Vector3(0.132f, 0.02f, 0.147f), "Fascia riflettente", fascia);
                Tondo(b, new Vector3(0, -0.85f, 0.05f), new Vector3(0.11f, 0.14f, 0.1f), "Scuro", scuro).localRotation = Quaternion.Euler(90, 0, 0);
                return b;
            }
            c.BraccioS = Braccio(-0.22f, "BraccioS");
            c.BraccioD = Braccio(0.22f, "BraccioD");
            c.GambaS = Gamba(-0.09f, "GambaS");
            c.GambaD = Gamba(0.09f, "GambaD");
            return c;
        }

        static Collega CreaCollega(Transform gioco, Transform punti, PercorsiFuga percorsi, PannelloScelta dialogo)
        {
            var c = Persona(gioco, "Collega", new Color(0.09f, 0.16f, 0.3f), new Color(0.85f, 0.95f, 0.08f), new Color(0.95f, 0.95f, 0.93f));
            c.Radice.position = punti.Find("C1").position;
            var forma = c.Radice.gameObject.AddComponent<CapsuleCollider>();
            forma.center = new Vector3(0, 0.88f, 0);
            forma.height = 1.76f;
            forma.radius = 0.24f;
            var persona = c.Radice.gameObject.AddComponent<PersonaColpibile>();
            var s = c.Radice.gameObject.AddComponent<Collega>();
            IncendioEditor.Imposta(s, "punti", punti);
            IncendioEditor.Imposta(s, "percorsi", percorsi);
            IncendioEditor.Imposta(s, "dialogo", dialogo);
            IncendioEditor.Imposta(s, "persona", persona);
            IncendioEditor.Imposta(s, "corpo", forma);
            IncendioEditor.Imposta(s, "busto", c.Busto);
            IncendioEditor.Imposta(s, "testa", c.Testa);
            IncendioEditor.Imposta(s, "braccioS", c.BraccioS);
            IncendioEditor.Imposta(s, "braccioD", c.BraccioD);
            IncendioEditor.Imposta(s, "gambaS", c.GambaS);
            IncendioEditor.Imposta(s, "gambaD", c.GambaD);
            // Chi cammina non deve trovarsi il collega nella mappa come un muro.
            var apribili = new SerializedObject(percorsi);
            var a = apribili.FindProperty("apribili");
            a.arraySize++;
            a.GetArrayElementAtIndex(a.arraySize - 1).objectReferenceValue = c.Radice;
            apribili.ApplyModifiedPropertiesWithoutUndo();
            return s;
        }

        static void CreaTelefono(Transform gioco, PannelloScelta chiamata)
        {
            var o = Figlio(gioco, "Telefono");
            var corpo = Figlio(o, "Corpo");
            Forma(corpo, PrimitiveType.Cube, Vector3.zero, new Vector3(0.078f, 0.155f, 0.01f), "Scuro", new Color(0.09f, 0.09f, 0.1f));
            Cartello(corpo, "telefono", new Vector3(0, 0, -0.0055f), 0, 0.072f, 0.142f, true);
            var t = o.gameObject.AddComponent<Telefono>();
            IncendioEditor.Imposta(t, "sensore", Sensore(corpo, Vector3.zero, new Vector3(0.12f, 0.19f, 0.05f), true));
            IncendioEditor.Imposta(t, "corpo", corpo.gameObject);
            IncendioEditor.Imposta(t, "chiamata", chiamata);
        }

        static void CreaRaccolta(Transform gioco, PannelloScelta appello, PannelloScelta aiuto)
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
            var rosso = new Color(0.72f, 0.04f, 0.03f);
            var bianco = new Color(0.92f, 0.92f, 0.9f);
            var vetro = new Color(0.08f, 0.11f, 0.14f);
            Forma(mezzo, PrimitiveType.Cube, new Vector3(0, 1.75f, -1.1f), new Vector3(2.4f, 2.2f, 4.6f), "Rosso mezzo", rosso);
            Forma(mezzo, PrimitiveType.Cube, new Vector3(0, 1.6f, 2.3f), new Vector3(2.35f, 1.9f, 1.9f), "Rosso mezzo", rosso);
            Forma(mezzo, PrimitiveType.Cube, new Vector3(0, 2.05f, 3.24f), new Vector3(2.1f, 0.75f, 0.06f), "Vetro mezzo", vetro);
            Forma(mezzo, PrimitiveType.Cube, new Vector3(0, 0.75f, 3.3f), new Vector3(2.35f, 0.35f, 0.12f), "Bianco mezzo", bianco);
            foreach (var x in new[] { -1.21f, 1.21f })
            {
                Forma(mezzo, PrimitiveType.Cube, new Vector3(x, 1.35f, 0), new Vector3(0.02f, 0.22f, 6.4f), "Bianco mezzo", bianco);
                Forma(mezzo, PrimitiveType.Cube, new Vector3(x, 2.05f, 2.5f), new Vector3(0.02f, 0.7f, 1.1f), "Vetro mezzo", vetro);
                for (var i = 0; i < 3; i++)
                    Forma(mezzo, PrimitiveType.Cube, new Vector3(x, 2.05f, -2.6f + i * 1.45f), new Vector3(0.03f, 1.1f, 1.3f), "Grigio chiaro", new Color(0.62f, 0.64f, 0.66f));
                foreach (var z in new[] { -2.2f, 2.2f })
                    Forma(mezzo, PrimitiveType.Cylinder, new Vector3(x * 0.88f, 0.5f, z), new Vector3(1, 0.15f, 1), "Scuro", new Color(0.09f, 0.09f, 0.1f)).localRotation = Quaternion.Euler(0, 0, 90);
                // Blu fisso: niente lampeggio (RNF-17).
                Forma(mezzo, PrimitiveType.Cylinder, new Vector3(x * 0.7f, 2.66f, 2.3f), new Vector3(0.3f, 0.1f, 0.3f), "Luce blu", new Color(0.05f, 0.2f, 1), 2);
            }
            var forma = mezzo.gameObject.AddComponent<BoxCollider>();
            forma.center = new Vector3(0, 1.5f, 0);
            forma.size = new Vector3(2.4f, 2.8f, 6.8f);
            var squadra = Figlio(mezzo, "Squadra");
            foreach (var p in new[] { new Vector3(1.9f, 0, 3.2f), new Vector3(2.1f, 0, 2) })
            {
                var v = Persona(squadra, "Vigile", new Color(0.05f, 0.06f, 0.09f), new Color(0.08f, 0.09f, 0.13f), new Color(0.75f, 0.05f, 0.04f));
                v.Radice.localPosition = p;
                v.Radice.localRotation = Quaternion.Euler(0, 20, 0);
            }
            var r = o.gameObject.AddComponent<PuntoRaccolta>();
            IncendioEditor.Imposta(r, "appello", appello);
            IncendioEditor.Imposta(r, "aiuto", aiuto);
            IncendioEditor.Imposta(r, "mezzo", mezzo);
            IncendioEditor.Imposta(r, "squadra", squadra.gameObject);
            IncendioEditor.Imposta(r, "inizioCorsa", Tappa("Inizio corsa", 38));
            IncendioEditor.Imposta(r, "arrivoGiusto", Tappa("Arrivo", 1));
            IncendioEditor.Imposta(r, "arrivoSbagliato", Tappa("Arrivo sbagliato", 24));
            mezzo.gameObject.SetActive(false);
        }

        static void CreaSuoni(Transform gioco)
        {
            var o = Figlio(gioco, "Suoni").gameObject;
            var s = o.AddComponent<SuoniMagazzino>();
            var suoni = o.AddComponent<AudioSource>();
            suoni.playOnAwake = false;
            suoni.volume = 0.6f;
            var sirena = o.AddComponent<AudioSource>();
            sirena.playOnAwake = false;
            sirena.volume = 0.25f; // si deve ancora sentire il collega e leggere con calma
            IncendioEditor.Imposta(s, "suoni", suoni);
            IncendioEditor.Imposta(s, "sirena", sirena);
        }

        // --- Pezzi comuni ---

        static Transform Figlio(Transform padre, string nome)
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
                r.sharedMaterial = Materiale("Spia rossa accesa", new Color(1, 0.1f, 0.05f), 3);
            return o;
        }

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

        static Transform Forma(Transform padre, PrimitiveType tipo, Vector3 posto, Vector3 misure, string materiale, Color colore, float luce = 0)
        {
            var o = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(padre, false);
            o.transform.localPosition = posto;
            o.transform.localScale = misure;
            o.GetComponent<Renderer>().sharedMaterial = Materiale(materiale, colore, luce);
            return o.transform;
        }

        static Material Materiale(string nome, Color colore, float luce = 0)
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

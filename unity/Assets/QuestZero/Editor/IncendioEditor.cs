using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.EditorTools
{
    /// <summary>
    /// Crea materiali e prefab di fuochi, fumo, estintori e naspo. Si può rilanciare: riscrive gli stessi file, quindi
    /// chi li ha già in scena si aggiorna. Usa i modelli 3D se li trova, altrimenti forme provvisorie.
    /// Da riga di comando: -executeMethod QuestZero.Vr.EditorTools.IncendioEditor.Crea
    /// </summary>
    public static class IncendioEditor
    {
        const string Radice = "Assets/QuestZero/Incendio";
        const string Prefabbricati = Radice + "/Prefab";

        [MenuItem("QuestZero/Incendio/Crea materiali e prefab")]
        public static void Crea()
        {
            Directory.CreateDirectory(Radice + "/Materiali");
            Directory.CreateDirectory(Prefabbricati);
            Importa();
            Materiali();

            var fuochi = new[]
            {
                ("ciabatta-imballaggi", Fuoco("Fuoco_Ciabatta", new Vector2(0.25f, 0.9f), new Vector2(0.45f, 2), 0.05f, true,
                    new Vector3(0.6f, 0, 0.1f), new Vector3(-0.6f, 0, 0.15f), new Vector3(0.2f, 0.75f, 0), new Vector3(-0.9f, 0, -0.3f))),
                ("cartone-uscita", Fuoco("Fuoco_Cartone", new Vector2(0.4f, 1.2f), new Vector2(0.9f, 2.6f), null, true,
                    new Vector3(0.9f, 0, 0), new Vector3(-0.9f, 0, 0.2f), new Vector3(1.6f, 0, 0.2f), new Vector3(-1.6f, 0, 0))),
                ("scaffalatura-estesa", Fuoco("Fuoco_Scaffalatura", new Vector2(1, 1.6f), new Vector2(2, 3.2f), null, true,
                    new Vector3(1.4f, 0, 0), new Vector3(-1.4f, 0, 0), new Vector3(0, 1.6f, 0), new Vector3(1.4f, 1.6f, 0),
                    new Vector3(-1.4f, 1.6f, 0), new Vector3(0, 3.2f, 0), new Vector3(2.6f, 0, 0), new Vector3(-2.6f, 0, 0))),
                ("solvente-versato", Fuoco("Fuoco_Solvente", new Vector2(0.7f, 1.2f), new Vector2(0.4f, 1.6f), null, true,
                    new Vector3(1, 0, 0.4f), new Vector3(-0.9f, 0, -0.5f))),
                ("quadro-elettrico", Fuoco("Fuoco_Quadro", new Vector2(0.18f, 0.35f), new Vector2(0.4f, 1.3f), 0.35f, false,
                    new Vector3(0, 0.5f, 0))),
            };
            Fumo("Fumo_Zona", new Vector3(12, 5, 10), 1.2f, 45, false);
            Fumo("Fumo_Uscita", new Vector3(4, 3.5f, 4), 0.4f, 8, true);
            Estintore("polvere", "Estintore_Polvere", true, false);
            Estintore("co2", "Estintore_CO2", false, true);
            Estintore("schiuma", "Estintore_Schiuma", true, false);
            Naspo();
            Effetti(fuochi);
            AssetDatabase.SaveAssets();
            Debug.Log("Incendio: materiali e prefab creati in " + Prefabbricati);
        }

        // --- Importazione ---

        static void Importa()
        {
            foreach (var f in Directory.GetFiles(Radice + "/Texture", "*.png"))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/'));
                t.alphaIsTransparency = true;
                t.maxTextureSize = 512;
                t.wrapMode = f.Contains("strato_fumo") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                t.SaveAndReimport();
            }
            foreach (var f in Directory.GetFiles(Radice + "/Suoni", "*.wav"))
            {
                var a = (AudioImporter)AssetImporter.GetAtPath(f.Replace('\\', '/'));
                var s = a.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                a.defaultSampleSettings = s;
                a.SaveAndReimport();
            }
        }

        static void Materiali()
        {
            // Copie dei due materiali per particelle già nel progetto: Fuoco somma la luce, Fumo la copre.
            Materiale("Fiamme", "Fuoco", "fiamme", Color.white);
            Materiale("Punti", "Fuoco", "punto", Color.white);
            Materiale("Arco", "Fuoco", "punto", Color.white);
            Materiale("Fumo", "Fumo", "fumo", Color.white);
            Materiale("Strato", "Fumo", "strato_fumo", Color.white);
            Materiale("Velo", "Fumo", null, Color.white);
            Materiale("Bruciato", "Fumo", "bruciato", Color.white);
            Materiale("Pozza", "Fumo", "pozza", new Color(0.16f, 0.15f, 0.12f, 0.8f));
            Materiale("Schiuma", "Fumo", "schiuma", Color.white);
            Materiale("Gocce", "Fumo", "goccia", Color.white);
            Materiale("Vetro", "Fumo", null, new Color(0.8f, 0.9f, 0.95f, 0.12f));
            Pieno("Rosso_Estintore", new Color(0.62f, 0.03f, 0.03f), 0.6f); // vicino al RAL 3000
            Pieno("Nero_Gomma", new Color(0.03f, 0.03f, 0.03f), 0.25f);
            Pieno("Metallo", new Color(0.6f, 0.6f, 0.62f), 0.7f);
        }

        static Material Materiale(string nome, string da, string texture, Color colore)
        {
            var percorso = $"{Radice}/Materiali/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            var modello = Carica<Material>($"Assets/QuestZero/Materiali/{da}.mat");
            if (m == null)
            {
                m = new Material(modello);
                AssetDatabase.CreateAsset(m, percorso);
            }
            else m.CopyPropertiesFromMaterial(modello);
            m.SetTexture("_BaseMap", texture == null ? null : Carica<Texture2D>($"{Radice}/Texture/{texture}.png"));
            m.SetColor("_BaseColor", colore);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Pieno(string nome, Color colore, float liscio)
        {
            var percorso = $"{Radice}/Materiali/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, percorso);
            }
            m.SetColor("_BaseColor", colore);
            m.SetFloat("_Smoothness", liscio);
            EditorUtility.SetDirty(m);
        }

        internal static Material Mat(string nome) => Carica<Material>($"{Radice}/Materiali/{nome}.mat");
        static AudioClip Suono(string nome) => Carica<AudioClip>($"{Radice}/Suoni/{nome}.wav");

        static T Carica<T>(string percorso) where T : Object
        {
            var o = AssetDatabase.LoadAssetAtPath<T>(percorso);
            if (o == null) throw new FileNotFoundException("Manca " + percorso);
            return o;
        }

        // --- Fuochi e fumo ---

        static GameObject Fuoco(string nome, Vector2 raggio, Vector2 altezza, float? puntoElettrico, bool segno, params Vector3[] propagazione)
        {
            var o = new GameObject(nome);
            var f = o.AddComponent<FuocoVr>();
            Imposta(f, "raggio", raggio);
            Imposta(f, "altezza", altezza);
            Imposta(f, "lasciaBruciato", segno);
            Imposta(f, "fiamme", Mat("Fiamme"));
            Imposta(f, "fumo", Mat("Fumo"));
            Imposta(f, "punti", Mat("Punti"));
            Imposta(f, "bruciato", Mat("Bruciato"));
            Imposta(f, "suonoFuoco", Suono("fuoco"));
            Imposta(f, "suonoScarica", Suono("scarica"));
            Imposta(f, "propagazione", propagazione.Select((p, i) => (Object)Vuoto(o.transform, "Propagazione" + (i + 1), p)).ToArray());
            if (puntoElettrico != null) Imposta(f, "puntoElettrico", Vuoto(o.transform, "PuntoElettrico", Vector3.up * puntoElettrico.Value));
            if (nome == "Fuoco_Solvente")
            {
                var pozza = o.AddComponent<PozzaSolvente>();
                Imposta(pozza, "liquido", Mat("Pozza"));
                var liquido = Modello("Pozza_Grande", out _);
                liquido.transform.SetParent(o.transform, false);
                Imposta(pozza, "modello", liquido.transform);
            }
            return Salva(o);
        }

        static void Fumo(string nome, Vector3 zona, float quotaMinima, float secondi, bool invasa)
        {
            var o = new GameObject(nome);
            var b = o.AddComponent<BoxCollider>();
            b.isTrigger = true;
            b.size = zona;
            b.center = Vector3.up * zona.y / 2;
            var f = o.AddComponent<FumoAmbiente>();
            Imposta(f, "quotaMinima", quotaMinima);
            Imposta(f, "secondiPerRiempire", secondi);
            Imposta(f, "invasa", invasa);
            Imposta(f, "strato", Mat("Strato"));
            Salva(o);
        }

        static void Effetti((string Situazione, GameObject Prefab)[] fuochi)
        {
            var o = new GameObject("Effetti_Incendio");
            var scelta = o.AddComponent<SceltaFuoco>();
            var dati = new SerializedObject(scelta);
            var elenco = dati.FindProperty("fuochi");
            elenco.arraySize = fuochi.Length;
            for (var i = 0; i < fuochi.Length; i++)
            {
                var f = (GameObject)PrefabUtility.InstantiatePrefab(fuochi[i].Prefab, o.transform);
                elenco.GetArrayElementAtIndex(i).FindPropertyRelative("situazione").stringValue = fuochi[i].Situazione;
                elenco.GetArrayElementAtIndex(i).FindPropertyRelative("fuoco").objectReferenceValue = f.GetComponent<FuocoVr>();
            }
            dati.ApplyModifiedPropertiesWithoutUndo();

            var arco = new GameObject("Arco");
            arco.transform.SetParent(o.transform, false);
            arco.AddComponent<LineRenderer>().sharedMaterial = Mat("Arco");
            var conseguenze = o.AddComponent<ConseguenzeIncendio>();
            Imposta(conseguenze, "arco", arco.AddComponent<ArcoElettrico>());
            Imposta(conseguenze, "percorsi", o.AddComponent<PercorsiFuga>());
            Imposta(o.AddComponent<VeloVista>(), "velo", Mat("Velo"));
            Salva(o);
        }

        // --- Estintori ---

        static void Estintore(string agente, string nome, bool manometro, bool cono)
        {
            var o = Modello(nome, out var vero);
            var t = o.transform;
            if (!vero) FormaEstintore(t, manometro, cono);

            var corpo = o.AddComponent<Rigidbody>();
            corpo.mass = 9;
            corpo.isKinematic = true;
            var forma = o.AddComponent<CapsuleCollider>();
            var misura = Trova(t, "Corpo").GetComponent<Renderer>().bounds;
            var cima = Mathf.Max(misura.max.y, Trova(t, "Leva").GetComponentInChildren<Renderer>().bounds.max.y);
            forma.center = new Vector3(0, cima / 2, 0);
            forma.height = cima;
            forma.radius = misura.extents.z;

            var ugello = Trova(t, "Ugello");
            var getto = Getto(ugello, agente);
            var erogatore = o.AddComponent<Erogatore>();
            Imposta(erogatore, "agente", agente);
            Imposta(erogatore, "ugello", ugello);
            Imposta(erogatore, "getto", getto);
            Imposta(erogatore, "suono", Suono("getto_" + agente));
            Imposta(erogatore, "portataPredefinita", agente == "co2" ? 2f : 4f);

            var spina = Trova(t, "Spina");
            var lancia = Trova(t, "Lancia");
            var presa = Impugnabile(o, Trova(t, "Presa"), forma, Trova(t, "Presa"));
            var presaSpina = Toccabile(spina, spina.position + Vector3.back * 0.02f, 0.035f) /* sull'anello */;
            var presaLancia = Toccabile(Trova(t, "PresaLancia"), Trova(t, "PresaLancia").position, 0.05f);

            var e = o.AddComponent<EstintoreVr>();
            Imposta(e, "erogatore", erogatore);
            Imposta(e, "presa", presa);
            Imposta(e, "presaSpina", presaSpina);
            Imposta(e, "presaLancia", presaLancia);
            Imposta(e, "spina", spina);
            Imposta(e, "sigillo", Trova(t, "Sigillo", true)?.gameObject);
            Imposta(e, "leva", Trova(t, "Leva"));
            Imposta(e, "lancia", lancia);
            Imposta(e, "ago", Trova(t, "Ago", true));
            Imposta(e, "tuboFermo", Trova(t, "Tubo", true)?.gameObject);
            Imposta(e, "tubo", Tubo(t, cono ? 0.0184f : 0.0164f, 16));
            Imposta(e, "attaccoTubo", Trova(t, "AttaccoTubo"));
            Imposta(e, "lunghezzaTubo", cono ? 0.6f : 0.55f);
            Imposta(e, "suonoSpina", Suono("spina"));
            Salva(o);
        }

        static GettoVisivo Getto(Transform ugello, string agente)
        {
            var o = new GameObject("Getto");
            o.transform.SetParent(ugello, false);
            var g = o.AddComponent<GettoVisivo>();
            void Dati(string materiale, float velocita, float quante, Vector2 dimensione, float apertura, float gravita, Color colore)
            {
                Imposta(g, "materiale", Mat(materiale));
                Imposta(g, "velocita", velocita);
                Imposta(g, "quante", quante);
                Imposta(g, "dimensione", dimensione);
                Imposta(g, "apertura", apertura);
                Imposta(g, "gravita", gravita);
                Imposta(g, "colore", colore);
            }
            void Deposito(string materiale, Color colore, Vector2 dimensione, float secondi)
            {
                Imposta(g, "deposito", Mat(materiale));
                Imposta(g, "coloreDeposito", colore);
                Imposta(g, "dimensioneDeposito", dimensione);
                Imposta(g, "secondiDeposito", secondi);
            }
            switch (agente)
            {
                case "polvere":
                    Dati("Fumo", 8, 55, new Vector2(0.06f, 0.9f), 7, 0, new Color(0.95f, 0.93f, 0.85f, 0.45f));
                    Deposito("Fumo", new Color(0.9f, 0.88f, 0.8f, 0.6f), new Vector2(0.25f, 0.6f), 90);
                    break;
                case "co2":
                    Dati("Fumo", 5, 50, new Vector2(0.1f, 0.6f), 8, 0, new Color(1, 1, 1, 0.55f));
                    break;
                case "schiuma":
                    Dati("Schiuma", 9, 60, new Vector2(0.04f, 0.17f), 5, 0.15f, new Color(1, 1, 1, 0.95f));
                    Deposito("Schiuma", new Color(1, 1, 1, 0.95f), new Vector2(0.25f, 0.5f), 60);
                    Imposta(g, "vapore", Mat("Fumo"));
                    break;
                default:
                    Dati("Gocce", 13, 90, new Vector2(0.03f, 0.08f), 3, 0.15f, new Color(0.8f, 0.9f, 1, 0.55f));
                    Imposta(g, "filo", true);
                    Deposito("Pozza", new Color(0.5f, 0.6f, 0.7f, 0.35f), new Vector2(0.3f, 0.6f), 25);
                    Imposta(g, "vapore", Mat("Fumo"));
                    break;
            }
            return g;
        }

        // --- Naspo ---

        static void Naspo()
        {
            var o = Modello("Naspo", out var vero);
            var t = o.transform;
            if (!vero) FormaNaspo(t);
            var lancia = Trova(t, "Lancia");
            var ugello = Trova(t, "Ugello");

            var corpo = lancia.gameObject.AddComponent<Rigidbody>();
            corpo.mass = 1.5f;
            corpo.isKinematic = true;
            var forma = lancia.gameObject.AddComponent<SphereCollider>();
            forma.radius = 0.07f;
            forma.center = lancia.InverseTransformPoint(Vector3.Lerp(lancia.position, ugello.position, 0.4f));
            var presa = Impugnabile(lancia.gameObject, Trova(t, "PresaLancia", true) ?? lancia, forma, ugello);

            var erogatore = lancia.gameObject.AddComponent<Erogatore>();
            Imposta(erogatore, "agente", "naspo");
            Imposta(erogatore, "ugello", ugello);
            Imposta(erogatore, "getto", Getto(ugello, "naspo"));
            Imposta(erogatore, "suono", Suono("getto_acqua"));
            Imposta(erogatore, "portataPredefinita", 5f);

            var valvola = Trova(t, "Valvola");
            var sportello = Trova(t, "Sportello", true);
            var n = o.AddComponent<NaspoVr>();
            Imposta(n, "erogatore", erogatore);
            Imposta(n, "presaLancia", presa);
            Imposta(n, "presaValvola", Toccabile(valvola, valvola.position, 0.08f));
            if (sportello != null) Imposta(n, "presaSportello", Toccabile(sportello, Centro(sportello), 0.15f));
            Imposta(n, "bobina", Trova(t, "Bobina"));
            Imposta(n, "valvola", valvola);
            Imposta(n, "sportello", sportello);
            Imposta(n, "tubo", Tubo(t, 0.032f, 80));
            var uscita = Trova(t, "UscitaTubo");
            uscita.SetParent(t, true); // nel modello sta sulla bobina e girerebbe con lei
            Imposta(n, "uscitaTubo", uscita);
            Imposta(n, "tuboFermo", new[] { "Tubo_lancia", "Bobina_capo" }.Select(x => Trova(t, x, true))
                .Where(x => x != null).Select(x => (Object)x.gameObject).ToArray());
            Imposta(n, "suonoValvola", Suono("valvola"));
            Salva(o);
        }

        // --- Pezzi comuni ---

        /// <summary>Il modello 3D con questo nome, ovunque sia nel progetto; altrimenti un oggetto vuoto.</summary>
        internal static GameObject Modello(string nome, out bool vero)
        {
            var percorso = AssetDatabase.FindAssets(nome + " t:Model", new[] { "Assets/QuestZero" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => string.Equals(Path.GetFileNameWithoutExtension(p), nome, StringComparison.OrdinalIgnoreCase));
            vero = percorso != null;
            if (!vero)
            {
                Debug.LogWarning($"Modello {nome} non trovato: uso forme provvisorie");
                return new GameObject(nome);
            }
            var padre = new GameObject(nome); // la radice resta a scala 1 qualunque sia l'importazione
            var m = (GameObject)PrefabUtility.InstantiatePrefab(Carica<GameObject>(percorso), padre.transform);
            m.transform.localRotation = Quaternion.identity; // Unity importa il modello girato di 180°: qui il fronte è -Z
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var cartella = Path.GetDirectoryName(percorso).Replace('\\', '/');
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(x => r.name == "Vetro" ? Mat("Vetro")
                    : x != null && x.name.StartsWith("QZ_") ? Comune(x.name) : MaterialeModello(cartella, nome)).ToArray();
            return padre;
        }

        /// <summary>Materiali senza texture comuni a più modelli: vetro, spie, luci, specchio. Le luci sono fisse (RNF-17).</summary>
        static Material Comune(string nome)
        {
            if (nome.StartsWith("QZ_Vetro")) return Mat("Vetro");
            var file = $"Assets/QuestZero/Materiali/Scenario/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var c = nome.Contains("Verde") ? new Color(0.1f, 1, 0.2f) : nome.Contains("Ross") ? new Color(1, 0.1f, 0.05f)
                : nome.Contains("Blu") ? new Color(0.05f, 0.2f, 1) : new Color(0.89f, 0.91f, 0.92f);
            m.SetColor("_BaseColor", c);
            if (nome.Contains("Specchio"))
            {
                m.SetFloat("_Metallic", 1);
                m.SetFloat("_Smoothness", 0.97f);
            }
            else
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 2);
            }
            AssetDatabase.CreateAsset(m, file);
            return m;
        }

        /// <summary>Materiale URP dalle tre texture del modello: colore, normali, maschera (metallo, occlusione, lucido).</summary>
        internal static Material MaterialeModello(string cartella, string nome)
        {
            var percorso = $"{cartella}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (m != null) return m;
            Texture2D Prendi(string quale, Action<TextureImporter> imposta)
            {
                var f = $"{cartella}/{nome}_{quale}.png";
                var t = (TextureImporter)AssetImporter.GetAtPath(f);
                if (t == null) throw new FileNotFoundException("Manca " + f);
                imposta(t);
                t.SaveAndReimport();
                return Carica<Texture2D>(f);
            }
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", Prendi("Colore", t => t.sRGBTexture = true));
            m.SetTexture("_BumpMap", Prendi("Normali", t => t.textureType = TextureImporterType.NormalMap));
            var maschera = Prendi("Maschera", t => t.sRGBTexture = false);
            m.SetTexture("_MetallicGlossMap", maschera);
            m.SetTexture("_OcclusionMap", maschera);
            m.SetFloat("_Smoothness", 1); // il lucido sta nella maschera
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
            AssetDatabase.CreateAsset(m, percorso);
            return m;
        }

        static PresaVicina Impugnabile(GameObject o, Transform dove, Collider forma, Transform puntaCome)
        {
            var attacco = Vuoto(o.transform, "Impugnatura", o.transform.InverseTransformPoint(dove.position));
            attacco.rotation = Quaternion.LookRotation(puntaCome.forward, Mathf.Abs(puntaCome.forward.y) > 0.9f ? Vector3.back : Vector3.up);
            var p = o.AddComponent<PresaVicina>();
            p.attachTransform = attacco;
            p.movementType = XRBaseInteractable.MovementType.Instantaneous;
            p.throwOnDetach = false;
            p.useDynamicAttach = false;
            p.farAttachMode = InteractableFarAttachMode.Near; // anche preso con il raggio, arriva in mano
            p.colliders.Add(forma);
            return p;
        }

        static PresaFissa Toccabile(Transform o, Vector3 centro, float raggio)
        {
            var c = o.gameObject.AddComponent<SphereCollider>();
            c.center = o.InverseTransformPoint(centro);
            c.radius = raggio;
            var p = o.gameObject.AddComponent<PresaFissa>();
            p.colliders.Add(c);
            return p;
        }

        static TuboFlessibile Tubo(Transform padre, float diametro, int punti)
        {
            var o = new GameObject("TuboFlessibile");
            o.transform.SetParent(padre, false);
            o.AddComponent<MeshFilter>();
            o.AddComponent<MeshRenderer>().sharedMaterial = Mat("Nero_Gomma");
            var t = o.AddComponent<TuboFlessibile>();
            Imposta(t, "diametro", diametro);
            Imposta(t, "massimo", punti);
            return t;
        }

        static Vector3 Centro(Transform o)
        {
            var r = o.GetComponentInChildren<Renderer>();
            return r == null ? o.position : r.bounds.center;
        }

        internal static Transform Vuoto(Transform padre, string nome, Vector3 posto)
        {
            var o = new GameObject(nome).transform;
            o.SetParent(padre, false);
            o.localPosition = posto;
            return o;
        }

        internal static Transform Trova(Transform padre, string nome, bool facoltativo = false)
        {
            // Blender può aggiungere .001 ai doppioni.
            var o = padre.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x != padre && x.name == nome)
                    ?? padre.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x != padre && x.name.StartsWith(nome + "."));
            if (o == null && !facoltativo) throw new InvalidOperationException($"In {padre.name} manca la parte {nome}");
            return o;
        }

        static GameObject Salva(GameObject o)
        {
            var salvato = PrefabUtility.SaveAsPrefabAsset(o, $"{Prefabbricati}/{o.name}.prefab");
            Object.DestroyImmediate(o);
            return salvato;
        }

        internal static void Imposta(Object su, string campo, object valore)
        {
            var dati = new SerializedObject(su);
            var p = dati.FindProperty(campo) ?? throw new ArgumentException($"{su.GetType().Name} non ha il campo {campo}");
            switch (valore)
            {
                case null: p.objectReferenceValue = null; break;
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                case Color c: p.colorValue = c; break;
                case Vector2 v: p.vector2Value = v; break;
                case Vector3 v: p.vector3Value = v; break;
                case Object o: p.objectReferenceValue = o; break;
                case IReadOnlyList<Object> elenco:
                    p.arraySize = elenco.Count;
                    for (var n = 0; n < elenco.Count; n++) p.GetArrayElementAtIndex(n).objectReferenceValue = elenco[n];
                    break;
                default: throw new ArgumentException("Tipo non previsto: " + valore.GetType());
            }
            dati.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- Forme provvisorie, con gli stessi nomi e assi dei modelli 3D: fronte -Z ---

        static void FormaEstintore(Transform t, bool manometro, bool cono)
        {
            Pezzo(t, "Corpo", PrimitiveType.Cylinder, new Vector3(0, 0.23f, 0), new Vector3(0.16f, 0.21f, 0.16f), "Rosso_Estintore");
            Pezzo(t, "Collo", PrimitiveType.Cylinder, new Vector3(0, 0.47f, 0), new Vector3(0.05f, 0.03f, 0.05f), "Metallo");
            Pezzo(t, "Maniglia", PrimitiveType.Cube, new Vector3(0, 0.5f, -0.05f), new Vector3(0.025f, 0.012f, 0.14f), "Nero_Gomma");
            var leva = Vuoto(t, "Leva", new Vector3(0.03f, 0.535f, 0));
            Pezzo(leva, "LevaForma", PrimitiveType.Cube, new Vector3(-0.03f, 0, -0.05f), new Vector3(0.025f, 0.01f, 0.14f), "Metallo");
            var spina = Vuoto(t, "Spina", new Vector3(0, 0.518f, -0.03f));
            Pezzo(spina, "SpinaForma", PrimitiveType.Sphere, new Vector3(0.03f, 0, -0.02f), Vector3.one * 0.03f, "Metallo");
            if (manometro)
            {
                var ago = Vuoto(t, "Ago", new Vector3(0, 0.47f, -0.045f));
                Pezzo(ago, "AgoForma", PrimitiveType.Cube, new Vector3(0, 0.008f, 0), new Vector3(0.002f, 0.016f, 0.002f), "Nero_Gomma");
            }
            Vuoto(t, "Presa", new Vector3(0, 0.51f, -0.04f)).localRotation = Quaternion.LookRotation(Vector3.back);
            var attacco = Vuoto(t, "AttaccoTubo", new Vector3(-0.04f, 0.47f, 0));
            attacco.localRotation = Quaternion.LookRotation(Vector3.left);
            var lancia = Vuoto(t, "Lancia", new Vector3(-0.11f, 0.3f, 0));
            var lungo = cono ? 0.24f : 0.14f;
            Pezzo(lancia, "LanciaForma", PrimitiveType.Cylinder, new Vector3(0, -lungo / 2, 0),
                new Vector3(cono ? 0.07f : 0.025f, lungo / 2, cono ? 0.07f : 0.025f), "Nero_Gomma");
            Vuoto(lancia, "PresaLancia", new Vector3(0, -lungo / 3, 0));
            Vuoto(lancia, "Ugello", new Vector3(0, -lungo, 0)).localRotation = Quaternion.LookRotation(Vector3.down);
        }

        static void FormaNaspo(Transform t)
        {
            Pezzo(t, "Cassetta", PrimitiveType.Cube, new Vector3(0, 0, -0.02f), new Vector3(0.65f, 0.65f, 0.04f), "Rosso_Estintore");
            var bobina = Vuoto(t, "Bobina", new Vector3(0, 0, -0.12f));
            var disco = Pezzo(bobina, "BobinaForma", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.05f, 0.5f), "Nero_Gomma");
            disco.localRotation = Quaternion.Euler(90, 0, 0);
            var valvola = Vuoto(t, "Valvola", new Vector3(-0.25f, 0.24f, -0.12f));
            Pezzo(valvola, "ValvolaForma", PrimitiveType.Cube, Vector3.zero, new Vector3(0.03f, 0.12f, 0.03f), "Metallo");
            Vuoto(t, "UscitaTubo", new Vector3(0, -0.25f, -0.15f)).localRotation = Quaternion.LookRotation(Vector3.back);
            var lancia = Vuoto(t, "Lancia", new Vector3(0.22f, 0.1f, -0.2f));
            Pezzo(lancia, "LanciaForma", PrimitiveType.Cylinder, new Vector3(0, -0.12f, 0), new Vector3(0.05f, 0.12f, 0.05f), "Nero_Gomma");
            Vuoto(lancia, "Ugello", new Vector3(0, -0.25f, 0)).localRotation = Quaternion.LookRotation(Vector3.down);
        }

        static Transform Pezzo(Transform padre, string nome, PrimitiveType tipo, Vector3 posto, Vector3 misura, string materiale)
        {
            var o = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.name = nome;
            o.transform.SetParent(padre, false);
            o.transform.localPosition = posto;
            o.transform.localScale = misura;
            o.GetComponent<Renderer>().sharedMaterial = Mat(materiale);
            return o.transform;
        }
    }
}

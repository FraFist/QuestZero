using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestZero.Scenario;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Riprese del video di presentazione: una cinepresa su percorsi preparati, un fotogramma alla volta. Non sono prove:
    /// senza QZ_CLIP (la cartella dove scrivere) non fanno nulla. QZ_PROVINO=1 salva solo una foto al secondo,
    /// QZ_SOLO=02,18 gira solo quelle clip.
    /// </summary>
    public class CinepresaTests : ProvaInScena
    {
        static string Cartella => Environment.GetEnvironmentVariable("QZ_CLIP");
        static readonly bool Provino = Environment.GetEnvironmentVariable("QZ_PROVINO") == "1";
        static readonly string[] Solo = (Environment.GetEnvironmentVariable("QZ_SOLO") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        static int Fps => Provino ? 30 : 60;

        /// <summary>Pianta: x verso est, d verso sud, h dal pavimento.</summary>
        static Vector3 P(float x, float d, float h) => new Vector3(x, h, -d);
        static Vector3[] Via(params Vector3[] p) => p;
        static float Dolce(float t) => Mathf.SmoothStep(0, 1, t);

        /// <summary>Parte e si ferma piano, in mezzo va costante.</summary>
        static float Passo(float u)
        {
            const float a = 0.22f;
            u = Mathf.Clamp01(u);
            var piano = u * 0.5f;
            if (u < a) return piano + u * u / (4 * a * (1 - a));
            if (u < 1 - a) return piano + (u - a / 2) / (2 * (1 - a));
            return piano + 0.5f - (1 - u) * (1 - u) / (4 * a * (1 - a));
        }

        /// <summary>Curva morbida per i punti, a velocità costante.</summary>
        sealed class Curva
        {
            const int N = 200;
            readonly Vector3[] _p, _c = new Vector3[N + 1];
            readonly float[] _l = new float[N + 1];

            public Curva(Vector3[] p)
            {
                _p = p;
                for (var i = 0; i <= N; i++)
                {
                    _c[i] = Punto(i / (float)N);
                    if (i > 0) _l[i] = _l[i - 1] + Vector3.Distance(_c[i], _c[i - 1]);
                }
            }

            Vector3 Punto(float u)
            {
                if (_p.Length == 1) return _p[0];
                var x = u * (_p.Length - 1);
                var i = Mathf.Min((int)x, _p.Length - 2);
                var t = x - i;
                Vector3 b = _p[i], c = _p[i + 1], a = i > 0 ? _p[i - 1] : 2 * b - c, d = i + 2 < _p.Length ? _p[i + 2] : 2 * c - b;
                return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }

            public Vector3 A(float u)
            {
                var m = u * _l[N];
                for (var i = 1; i <= N; i++)
                    if (_l[i] >= m) return _l[i] - _l[i - 1] < 1e-6f ? _c[i] : Vector3.Lerp(_c[i - 1], _c[i], (m - _l[i - 1]) / (_l[i] - _l[i - 1]));
                return _c[N];
            }

            public Vector3 Libera(float u) => Punto(u);
        }

        /// <summary>Muove la cinepresa prima di tutto il resto: ciò che si tiene in mano la segue nello stesso fotogramma.</summary>
        [DefaultExecutionOrder(-2000)]
        sealed class Regia : MonoBehaviour
        {
            public float T, Durata;
            public Curva Dove, Mira;
            public Transform Insegue; // al posto della mira
            public float Alta;
            public bool Occhi; // il giocatore sta dove sta la cinepresa
            public Action<float> Ogni;
            Vector3 _mira;
            bool _partita;

            void Update()
            {
                if (Dove == null) return;
                if (_partita) T += 1f / Fps;
                _partita = true;
                var u = Passo(T / Durata);
                transform.position = Dove.A(u);
                var mira = Insegue != null ? Insegue.position + Vector3.up * Alta : Mira.Libera(u);
                _mira = Insegue != null && T > 0 ? Vector3.Lerp(_mira, mira, 1 - Mathf.Exp(-4f / Fps)) : mira;
                transform.rotation = Quaternion.LookRotation(_mira - transform.position);
                if (Occhi) Porta(transform.position, transform.rotation);
                Ogni?.Invoke(T);
            }

            public void Azzera()
            {
                T = 0;
                _partita = false;
                Ogni = null;
                Insegue = null;
                Update();
                _partita = false;
            }
        }

        /// <summary>Scatta alla fine, quando tutto si è mosso.</summary>
        [DefaultExecutionOrder(20000)]
        sealed class Scatto : MonoBehaviour
        {
            Camera _c;
            RenderTexture _rt;
            Texture2D _foto;
            Process _ffmpeg;
            string _nome;
            int _n;
            public int Dentro;
            public float Salto, Giro;
            Vector3 _prima;
            FileStream _suono;
            Quaternion _primaGiro;
            int L => Provino ? 640 : 2880;
            int A => Provino ? 360 : 1620;

            public void Comincia(string nome, float campo)
            {
                var vera = Giocatore.Attuale.Testa.GetComponent<Camera>();
                _c = _c != null ? _c : gameObject.AddComponent<Camera>();
                Vector3 dov = transform.position;
                var gir = transform.rotation;
                _c.CopyFrom(vera); // copia anche il posto
                transform.SetPositionAndRotation(dov, gir);
                _c.enabled = false;
                _c.fieldOfView = campo;
                _c.nearClipPlane = 0.05f;
                _rt = _rt != null ? _rt : new RenderTexture(L, A, 24) { antiAliasing = 4 };
                _foto = _foto != null ? _foto : new Texture2D(L, A, TextureFormat.RGB24, false);
                _c.targetTexture = _rt;
                _nome = Path.Combine(Cartella, nome);
                _n = Dentro = 0;
                Salto = Giro = 0;
                for (var i = 0; i < 3; i++) _c.Render(); // al primo giro i materiali nuovi non hanno ancora i colori
                if (Provino) return;
                foreach (var a in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) a.enabled = false;
                (TryGetComponent<AudioListener>(out var mio) ? mio : gameObject.AddComponent<AudioListener>()).enabled = true;
                _suono = AudioRenderer.Start() ? File.Create(_nome + ".raw") : null;
                _ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg",
                    $"-v error -y -f rawvideo -pix_fmt rgb24 -s {L}x{A} -r {Fps} -i - -vf vflip,scale=1920:1080:flags=lanczos -c:v libx264 -preset fast -b:v 32M -maxrate 45M -bufsize 60M -pix_fmt yuv420p -movflags +faststart \"{_nome}.muto.mp4\"")
                { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            }

            void LateUpdate()
            {
                if (_nome == null) return;
                var tocca = Physics.OverlapSphere(transform.position, 0.1f, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(x => x.GetComponentInParent<Giocatore>() == null && x.GetComponentInParent<PresaVicina>() == null);
                if (tocca != null && Dentro++ == 0) Debug.Log($"CLIP dentro {tocca.name} al fotogramma {_n}");
                if (_n > 0)
                {
                    Salto = Mathf.Max(Salto, Vector3.Distance(_prima, transform.position) * Fps);
                    Giro = Mathf.Max(Giro, Quaternion.Angle(_primaGiro, transform.rotation) * Fps);
                }
                _prima = transform.position;
                _primaGiro = transform.rotation;
                if (!Provino || _n % Fps == 0)
                {
                    _c.Render();
                    RenderTexture.active = _rt;
                    _foto.ReadPixels(new Rect(0, 0, L, A), 0, 0);
                    RenderTexture.active = null;
                    if (Provino)
                    {
                        _foto.Apply();
                        File.WriteAllBytes($"{_nome}_{_n / Fps:00}.jpg", _foto.EncodeToJPG(88));
                    }
                    else
                    {
                        var dati = _foto.GetRawTextureData();
                        _ffmpeg.StandardInput.BaseStream.Write(dati, 0, dati.Length);
                    }
                }
                if (_suono != null)
                {
                    using var campioni = new Unity.Collections.NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * 2, Unity.Collections.Allocator.Temp);
                    if (AudioRenderer.Render(campioni))
                    {
                        var dati = new byte[campioni.Length * 4];
                        Buffer.BlockCopy(campioni.ToArray(), 0, dati, 0, dati.Length);
                        _suono.Write(dati, 0, dati.Length);
                    }
                }
                _n++;
            }

            public void Fine()
            {
                Debug.Log($"CLIP {Path.GetFileName(_nome)}: {_n / (float)Fps:0.0} s, velocità massima {Salto:0.00} m/s, giro massimo {Giro:0} gradi/s, fotogrammi dentro qualcosa {Dentro}");
                var nome = _nome;
                _nome = null;
                if (_ffmpeg == null) return;
                _ffmpeg.StandardInput.Close();
                _ffmpeg.WaitForExit(120000);
                _ffmpeg = null;
                if (_suono == null)
                {
                    File.Copy(nome + ".muto.mp4", nome + ".mp4", true);
                    return;
                }
                AudioRenderer.Stop();
                Debug.Log($"CLIP suono {_suono.Length} byte, {AudioSettings.outputSampleRate} Hz, {AudioSettings.speakerMode}");
                _suono.Dispose();
                _suono = null;
                using var unione = Process.Start(new ProcessStartInfo("ffmpeg",
                    $"-v error -y -i \"{nome}.muto.mp4\" -f f32le -ar {AudioSettings.outputSampleRate} -ac 2 -i \"{nome}.raw\" -c:v copy -c:a aac -b:a 192k -shortest \"{nome}.mp4\"") { UseShellExecute = false, CreateNoWindow = true });
                unione.WaitForExit(60000);
            }
        }

        Regia _r;
        Scatto _s;
        Transform Cam => _r.transform;

        static void Porta(Vector3 occhi, Quaternion giro)
        {
            var g = Giocatore.Attuale;
            var t = g.Testa;
            g.transform.position += new Vector3(occhi.x - t.position.x, 0, occhi.z - t.position.z);
            t.SetPositionAndRotation(occhi, giro);
        }

        /// <summary>Niente mani, telefono e comandi del giocatore nell'inquadratura; la testa la muove la regia.</summary>
        void Prepara(bool nascondi = true)
        {
            if (_r != null) return;
            var o = new GameObject("Cinepresa");
            Object.DontDestroyOnLoad(o);
            _r = o.AddComponent<Regia>();
            _s = o.AddComponent<Scatto>();
            var g = Giocatore.Attuale;
            foreach (var d in g.GetComponentsInChildren<TrackedPoseDriver>(true)) d.enabled = false;
            if (nascondi) Nascondi(true);
        }

        static void Nascondi(bool si, params string[] tranne)
        {
            foreach (var r in Giocatore.Attuale.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = si;
            foreach (var c in Giocatore.Attuale.GetComponentsInChildren<Canvas>(true)) if (c.GetComponentInParent<Telefono>() != null) c.enabled = !si;
        }

        /// <summary>Una clip: la cinepresa percorre la strada, intanto succede l'azione.</summary>
        IEnumerator Gira(string nome, float secondi, Vector3[] dove, Vector3[] mira, Func<IEnumerator> azione = null, bool occhi = false, float campo = 50, Transform insegue = null, float alta = 1.3f)
        {
            Prepara();
            Nascondi(true);
            var gira = Solo.Length == 0 || Solo.Any(nome.StartsWith);
            _r.Dove = new Curva(dove);
            _r.Mira = new Curva(mira);
            _r.Durata = secondi;
            _r.Occhi = occhi;
            Giocatore.Attuale.PuoMuoversi = false;
            _r.Azzera();
            _r.Insegue = insegue;
            _r.Alta = alta;
            yield return null;
            if (gira) Time.captureFramerate = Fps;
            if (gira) _s.Comincia(nome, campo);
            Debug.Log($"CLIP {nome} comincia, gira {gira}");
            Coroutine c = null;
            var finita = azione == null;
            IEnumerator Fai()
            {
                yield return azione();
                finita = true;
            }
            if (azione != null) c = _r.StartCoroutine(Fai());
            while (_r.T < secondi) yield return null;
            if (gira) _s.Fine();
            Time.captureFramerate = 0;
            _r.Dove = null;
            var limite = Time.realtimeSinceStartup + 20;
            while (!finita && Time.realtimeSinceStartup < limite) yield return null;
            if (!finita) Debug.Log($"CLIP {nome}: azione non finita");
            _r.Ogni = null;
            Giocatore.Attuale.PuoMuoversi = true;
        }

        // --- La mano che si vede ---

        static Material _guanto;

        static Transform Guanto(bool sinistra = false)
        {
            var o = new GameObject(sinistra ? "Guanto sinistro" : "Guanto").transform;
#if UNITY_EDITOR
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (_guanto == null)
            {
                _guanto = new Material(lit) { color = new Color(0.13f, 0.14f, 0.16f) };
                _guanto.SetFloat("_Smoothness", 0.25f);
                _guanto.SetFloat("_Cull", 0);
            }
            var m = new GameObject("Mano");
            m.transform.SetParent(o, false);
            m.transform.localScale = new Vector3(sinistra ? -0.9f : 0.9f, 0.9f, 0.9f);
            m.AddComponent<MeshFilter>().sharedMesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/QuestZero/Generati/Guida/Mano.asset");
            m.AddComponent<MeshRenderer>().sharedMaterial = _guanto;
#endif
            return o;
        }

        /// <summary>Distanza dal polso alla punta delle dita.</summary>
        const float Dita = 0.155f;

        /// <summary>Il guanto con la punta delle dita su un punto, col braccio che arriva dal basso della cinepresa.</summary>
        void Punta(Transform guanto, Vector3 punto, float lato = 0.3f, float basso = 0.6f)
        {
            var spalla = Cam.TransformPoint(lato, -basso, -0.05f);
            var verso = (punto - spalla).normalized;
            guanto.SetPositionAndRotation(punto - verso * Dita, Quaternion.LookRotation(verso, Cam.up));
        }

        static IEnumerator Per(float secondi, Action<float> fa)
        {
            for (var t = 0f; t < secondi; t += Time.deltaTime)
            {
                fa(Dolce(t / secondi));
                yield return null;
            }
            fa(1);
        }

        static XRDirectInteractor Presa(Vector3 dove, Quaternion giro)
        {
            var o = new GameObject("Mano della regia");
            o.transform.SetPositionAndRotation(dove, giro);
            o.AddComponent<SphereCollider>().isTrigger = true;
            o.GetComponent<SphereCollider>().radius = 0.01f;
            return o.AddComponent<XRDirectInteractor>();
        }

        static XRInteractionManager Regista => Object.FindFirstObjectByType<XRInteractionManager>();
        static void Afferra(XRDirectInteractor m, XRBaseInteractable o) => Regista.SelectEnter((IXRSelectInteractor)m, (IXRSelectInteractable)o);
        static void Molla(XRDirectInteractor m, XRBaseInteractable o)
        {
            if (o.isSelected) Regista.SelectExit((IXRSelectInteractor)m, (IXRSelectInteractable)o);
        }

        /// <summary>La mano entra, prende il pezzo, lo porta altrove, lo lascia ed esce.</summary>
        IEnumerator Sposta(PezzoMobile p, Vector3 dove, float portando = 1.6f, float arco = 0.25f, float lato = 0.25f)
        {
            var presa = p.GetComponent<PresaVicina>();
            var g = Guanto();
            var qui = p.Centro + Vector3.up * (p.GetComponentInChildren<Collider>().bounds.extents.y * 0.7f);
            var da = Cam.TransformPoint(lato, -0.45f, 0.35f);
            yield return Per(0.7f, u => Punta(g, Vector3.Lerp(da, qui, u), lato));
            var attacco = presa.attachTransform != null ? presa.attachTransform : p.transform;
            var m = Presa(attacco.position, attacco.rotation);
            yield return null;
            Afferra(m, presa);
            yield return null;
            var inizio = m.transform.position;
            var scarto = qui - inizio;
            yield return Per(portando, u =>
            {
                m.transform.position = Vector3.Lerp(inizio, dove, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * arco);
                Punta(g, m.transform.position + scarto, lato);
            });
            Molla(m, presa);
            var fine = m.transform.position + scarto;
            yield return Per(0.6f, u => Punta(g, Vector3.Lerp(fine, Cam.TransformPoint(lato, -0.5f, 0.3f), u), lato));
            Object.Destroy(m.gameObject);
            Object.Destroy(g.gameObject);
        }

        /// <summary>Un dito su qualcosa, poi la mano si ritira.</summary>
        IEnumerator Tocca(Vector3 punto, Action allora, float andata = 1.1f, float lato = 0.25f)
        {
            var g = Guanto();
            var da = Cam.TransformPoint(lato, -0.45f, 0.35f);
            yield return Per(andata, u => Punta(g, Vector3.Lerp(da, punto, u), lato));
            allora();
            yield return Per(0.3f, u => Punta(g, punto, lato));
            yield return Per(0.5f, u => Punta(g, Vector3.Lerp(punto, Cam.TransformPoint(lato, -0.55f, 0.3f), u), lato));
            Object.Destroy(g.gameObject);
        }

        static IEnumerator Aspetta(float s)
        {
            yield return new WaitForSeconds(s);
        }

        static void SeRichiesto()
        {
            if (string.IsNullOrEmpty(Cartella)) Assert.Ignore("Serve QZ_CLIP");
        }

        [UnityTearDown]
        public IEnumerator Spegni()
        {
            Time.captureFramerate = 0;
            if (_r != null) Object.Destroy(_r.gameObject);
            _r = null;
            yield return null;
        }

        static AmbienteMagazzino Ambiente => Object.FindFirstObjectByType<AmbienteMagazzino>();

        static void Porte(Func<AmbienteMagazzino.Oggetto, bool> quali, bool aperte)
        {
            foreach (var o in Ambiente.oggetti.Where(x => x.movimenti.Length > 0 && quali(x)))
                if (o.Aperto != aperte) Ambiente.Usa(o);
        }

        // --- 1. Il magazzino ---

        [UnityTest, Timeout(3600000)]
        public IEnumerator A_Ambienti()
        {
            SeRichiesto();
            GestoreScenario.VarianteDiProva = "scaffale-3";
            yield return Comincia();
            Porte(o => o.nome.Contains("portone") || o.nome.Contains("PT2"), true);
            Vai(33, 30, Vector3.back);
            Physics.SyncTransforms();
            yield return Aspetta(5);
            yield return Gira("01a-esterno-portone", 9, Via(P(26, 42, 2.7f), P(24.6f, 38, 2.1f), P(23.75f, 34, 1.8f), P(23.75f, 30.5f, 1.75f)),
                Via(P(23.2f, 33, 2.8f), P(23.6f, 26, 2), P(23.75f, 14, 1.7f)));
            yield return Gira("01b-corsia", 9, Via(P(11.6f, 32, 1.75f), P(11.6f, 22, 1.75f)), Via(P(11.6f, 20, 2.1f), P(11.6f, 9, 1.9f)));
            yield return Gira("01c-dall-alto", 8, Via(P(8, 13.4f, 6.9f), P(20, 13.4f, 6.9f)), Via(P(12.5f, 25, 1.5f), P(19, 25, 1.5f)));
            yield return Gira("01d-ufficio", 7, Via(P(14.3f, 5.3f, 5.75f), P(12.3f, 5, 5.65f)), Via(P(10, 2.2f, 5), P(8.8f, 2.1f, 5)));
            yield return Gira("01f-ricarica-carrelli", 8, Via(P(24.4f, 8.2f, 1.85f), P(23.9f, 5.9f, 1.75f)), Via(P(23.75f, 3, 1), P(22.4f, 2.6f, 0.9f)));
        }

        // --- 2. Prima dell'emergenza, poi il cartone ---

        [UnityTest, Timeout(3600000)]
        public IEnumerator B_Cartone()
        {
            SeRichiesto();
            var p = new Partita(this, "uscita-sud");
            yield return Comincia();
            Vai(8, 12.6f * -1, Vector3.forward);
            yield return Gira("01e-imballaggio", 8, Via(P(16.4f, 8.1f, 1.75f), P(15, 7, 1.65f)), Via(P(13.4f, 4, 0.95f), P(12.6f, 3.9f, 0.95f)));
            var pericoli = Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).Where(x => x.Presente).ToDictionary(x => x.Chiave);
            var spina = pericoli["multipresa"].Pezzi[0];
            var c = spina.Centro;
            Debug.Log("CLIP spina in " + c);
            yield return Gira("02a-ciabatta-spina-staccata", 7, Via(c + new Vector3(-0.6f, 0.36f, -0.85f), c + new Vector3(-0.42f, 0.24f, -0.62f)), Via(c + new Vector3(0.08f, -0.08f, 0), c + new Vector3(0.04f, -0.04f, 0)),
                () => Prima(1.8f, Sposta(spina, c + new Vector3(0.1f, 0.12f, -0.4f), 1.5f, 0.05f, 0.5f)), campo: 45);
            var pacchi = pericoli["rifiuti"].Pezzi;
            Debug.Log("CLIP pacchi " + string.Join(" ", pacchi.Select(x => x.Centro)));
            var n = 0;
            IEnumerator Libera()
            {
                yield return Aspetta(0.8f);
                foreach (var x in pacchi) yield return Sposta(x, x.Centro + new Vector3(n++ % 2 == 0 ? -1.5f : 1.5f, 0.1f, -0.5f), 0.9f, 0.35f);
            }
            yield return Gira("02b-uscita-liberata", 11.5f, Via(P(10.9f, 4.6f, 1.75f), P(10.8f, 3.3f, 1.65f)), Via(P(10.8f, 1, 0.8f), P(10.8f, 0.6f, 0.9f)), Libera, campo: 58);
            yield return p.Giro();
            yield return Aspetta(5);
            yield return Gira("05b-incendio-cartone", 8, Via(P(13.4f, 31.7f, 0.9f), P(12.4f, 31.5f, 0.7f)), Via(P(11.25f, 33.85f, 0.5f)));
            yield return p.Allarme();
            yield return p.Chiamata();
            // Estintore, tutto di seguito.
            var schiuma = GameObject.Find("Estintore_Schiuma PE8").transform.position;
            var o = Object.FindObjectsByType<EstintoreVr>(FindObjectsSortMode.None).Where(x => x.Agente == "polvere").OrderBy(x => Vector3.Distance(x.transform.position, schiuma)).First().gameObject;
            Debug.Log($"CLIP getto con {o.name}, a {Vector3.Distance(o.transform.position, schiuma):0.0} m dalla schiuma");
            var e0 = o.transform.position;
            yield return Gira("06a-prende-estintore-e-toglie-la-sicura", 8, Via(e0 + new Vector3(-0.75f, 0.75f, 1.5f), e0 + new Vector3(-0.5f, 0.65f, 1.15f)),
                Via(e0 + new Vector3(-0.1f, 0.45f, 0)), () => PrendeEToglie(o), true, 45);
            yield return DaDietro("06d-estintore-sul-cartone", o, null, new Vector3(0.1f, 0, 1), 2.4f, 1.2f, 99);
            Debug.Log($"CLIP fuoco acceso {Gestore.FuocoAcceso} {Gestore.Intensita:0.00}");
            yield return Attendi(() => !Gestore.FuocoAcceso || true, 1);
            var collega = p.Collega;
            var k = collega.transform.position;
            yield return Aspetta(3);
            yield return Gira("08b-collega-avvisato", 7, Via(k + new Vector3(0.4f, 1.65f, 1.7f), k + new Vector3(0.2f, 1.62f, 0.95f)), Via(k + Vector3.up * 1.35f), () => Spalla(collega), true, 55);
            if (!collega.Calmo) collega.Calma();
            yield return Gira("08c-collega-accompagnato", 9, Via(P(11.6f, 25.4f, 1.6f), P(11.6f, 16.5f, 1.6f)), Via(k), null, true, 50, collega.transform, 1.2f);
            yield return p.Esci();
            var t = Object.FindFirstObjectByType<Tabellone>().transform;
            Debug.Log($"CLIP tabellone {t.position} raccolta {Object.FindFirstObjectByType<PuntoRaccolta>().transform.position}");
            yield return Gira("08d-punto-di-raccolta", 8, Via(P(-2.5f, -1.5f, 1.8f), P(-4.8f, -3.4f, 1.7f)), Via(P(-8.5f, -6.5f, 1.2f), P(-9, -7.4f, 1.3f)));
            var righe = Object.FindFirstObjectByType<Tabellone>().Righe.Where(Tabellone.Presente).ToArray();
            Debug.Log("CLIP segni " + string.Join(" ", righe.Select(x => x.segno.activeSelf)));
            foreach (var x in righe) x.segno.SetActive(false);
            IEnumerator Segna()
            {
                yield return Aspetta(1);
                foreach (var riga in righe) yield return Tocca(Casella(riga), () => Usa(riga.sensore), 0.55f, 0.5f);
            }
            yield return Gira("08e-appello", 9, Via(t.position + new Vector3(0, 1.42f, -1.1f), t.position + new Vector3(0, 1.42f, -0.92f)), Via(t.position + new Vector3(0, 1.4f, 0)), Segna, true, 48);
            foreach (var riga in righe) if (!riga.segno.activeSelf) Usa(riga.sensore);
            yield return Gira("08f-arrivo-vigili-del-fuoco", 10, Via(P(-5, -2.6f, 1.7f), P(-6.6f, -2.8f, 1.7f)), Via(P(9, -7.6f, 1.6f), P(4, -7.6f, 1.5f), P(1.5f, -7.6f, 1.4f)));
            var v = Object.FindFirstObjectByType<PuntoRaccolta>().Mezzo;
            Debug.Log($"CLIP mezzo {v.position} attivo {v.gameObject.activeSelf}");
            yield return p.Consegna();
            yield return Aspetta(1.5f);
            yield return Scheda("09b-scheda-finale");
        }

        static Vector3 Casella(Tabellone.Riga r)
        {
            var f = r.segno.GetComponentInChildren<MeshFilter>(true);
            return f.transform.TransformPoint(f.sharedMesh.bounds.center);
        }

        /// <summary>Il pannello del risultato, davanti agli occhi.</summary>
        IEnumerator Scheda(string nome)
        {
            var pannello = Object.FindObjectsByType<Pannello>(FindObjectsSortMode.None).First(x => x.isActiveAndEnabled).transform;
            var dove = pannello.position;
            var verso = pannello.forward;
            yield return Gira(nome, 7, Via(dove - verso * 1.25f, dove - verso * 0.95f), Via(dove), null, false, 50);
        }

        IEnumerator Prima(float attesa, IEnumerator cosa)
        {
            yield return Aspetta(attesa);
            yield return cosa;
        }

        IEnumerator Spalla(Collega c)
        {
            yield return Aspetta(2.4f);
            var g = Guanto();
            var da = Cam.TransformPoint(0.25f, -0.45f, 0.35f);
            yield return Per(1, u => Punta(g, Vector3.Lerp(da, c.Spalla + Vector3.up * 0.03f, u)));
            var tocco = new GameObject("Tocco").transform;
            Giocatore.ManiDiProva.Add(tocco);
            yield return Per(1.2f, u =>
            {
                tocco.position = c.Spalla + Vector3.up * 0.05f;
                Punta(g, c.Spalla + Vector3.up * 0.03f);
            });
            Giocatore.ManiDiProva.Remove(tocco);
            var qui = c.Spalla;
            yield return Per(0.7f, u => Punta(g, Vector3.Lerp(qui, Cam.TransformPoint(0.25f, -0.55f, 0.3f), u)));
            Object.Destroy(tocco.gameObject);
            Object.Destroy(g.gameObject);
        }

        static readonly Vector3 InMano = new Vector3(0.25f, -0.17f, 0.62f);
        XRDirectInteractor _tiene, _lancia;
        PresaVicina _preso;
        Transform _guantoD, _guantoS;

        /// <summary>L'estintore esce piano dalla staffa, resta davanti alla cinepresa e l'altra mano sfila la sicura.</summary>
        IEnumerator PrendeEToglie(GameObject o)
        {
            var corpo = o.transform;
            var manico = o.GetComponent<PresaVicina>().attachTransform;
            var spina = o.GetComponent<EstintoreVr>().Spina;
            var g = Guanto();
            yield return Aspetta(1);
            yield return Per(1, u => Punta(g, Vector3.Lerp(Cam.TransformPoint(0.45f, -0.6f, 0.5f), manico.position, u)));
            var qui = corpo.position;
            var li = qui + Cam.forward * -0.35f + Vector3.up * 0.2f;
            yield return Per(1.4f, u =>
            {
                corpo.position = Vector3.Lerp(qui, li, u);
                Punta(g, manico.position);
            });
            var s = Guanto(true);
            _r.Ogni = _ => Punta(g, manico.position);
            yield return Per(1, u => Punta(s, Vector3.Lerp(Cam.TransformPoint(-0.4f, -0.5f, 0.4f), spina.position, u), -0.35f));
            yield return Aspetta(0.25f);
            // La sicura segue le dita; il gioco la registra quando è fuori.
            var foro = spina.position;
            var fuori = Cam.TransformPoint(Cam.InverseTransformPoint(foro) + new Vector3(-0.16f, 0.01f, -0.1f));
            yield return Per(0.9f, u =>
            {
                spina.position = Vector3.Lerp(foro, fuori, u);
                Punta(s, spina.position, -0.35f);
            });
            o.GetComponent<EstintoreVr>().SpinaDaSola();
            yield return Per(0.8f, u => Punta(s, Vector3.Lerp(fuori, Cam.TransformPoint(-0.4f, -0.6f, 0.4f), u), -0.35f));
            yield return new WaitUntil(() => _r.T >= _r.Durata);
            _r.Ogni = null;
            Object.Destroy(s.gameObject);
            Object.Destroy(g.gameObject);
        }

        /// <summary>Il centro del fuoco, in basso: si spegne puntando lì.</summary>
        static Vector3 Centro => FuocoVr.Attuale.transform.position + Vector3.up * 0.15f;

        /// <summary>Quasi in prima persona: il mezzo in basso a destra, tenuto dai guanti, il fuoco in mezzo e il getto che parte da qui.</summary>
        IEnumerator DaDietro(string nome, GameObject o, PresaVicina naspo, Vector3 lato, float lontano, float quando, float quanto, float alta = 1.35f)
        {
            _preso = naspo != null ? naspo : o.GetComponent<PresaVicina>();
            Prepara();
            var c = FuocoVr.Attuale.transform.position;
            lato = lato.normalized;
            var via = Via(c + lato * lontano + Vector3.up * alta, c + lato * (lontano - 0.2f) + Vector3.up * (alta - 0.03f));
            var mira = Via(c + Vector3.up * 0.45f);
            // Chi gioca resta lontano: niente velo della polvere davanti agli occhi.
            Cam.SetPositionAndRotation(via[0], Quaternion.LookRotation(mira[0] - via[0]));
            if (naspo == null)
            {
                _tiene = Presa(_preso.attachTransform.position, _preso.attachTransform.rotation);
                Afferra(_tiene, _preso);
                yield return null;
                if (!o.GetComponent<EstintoreVr>().SpinaTolta) o.GetComponent<EstintoreVr>().SpinaDaSola();
                var lancia = o.GetComponentsInChildren<PresaFissa>().First(x => x.name != "Spina");
                _lancia = Presa(lancia.transform.position, Quaternion.identity);
                yield return null;
                Afferra(_lancia, lancia);
                _guantoS = Guanto(true);
            }
            _guantoD = Guanto();
            Tiene();
            foreach (var x in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (x.name == "Getto" && x.renderMode == ParticleSystemRenderMode.Stretch) x.gameObject.AddComponent<CodaInAvanti>();
                else if (x.name == "Deposito") x.enabled = false; // la macchia resterebbe sospesa sul volume degli scatoloni
            foreach (var x in Object.FindObjectsByType<Telefono>(FindObjectsInactive.Include, FindObjectsSortMode.None)) // quello alla cintura di chi gioca
            {
                foreach (var y in x.GetComponentsInChildren<Renderer>(true)) y.enabled = false;
                foreach (var y in x.GetComponentsInChildren<Canvas>(true)) y.enabled = false;
            }
            yield return Aspetta(0.6f);
            Tiene();
            Debug.Log($"CLIP getto: mezzo in {_preso.transform.position}, fuoco in {c}, raggio {FuocoVr.Attuale.Raggio:0.00}, cinepresa {via[0]}");
            IEnumerator Spruzza()
            {
                _r.Ogni = _ => Tiene();
                yield return Getto(quando, quanto);
                yield return new WaitUntil(() => _r.T >= _r.Durata);
            }
            yield return Gira(nome, 8, via, mira, Spruzza, false, 50);
            Debug.Log($"CLIP getto, in mano alla fine {_preso.isSelected}");
            Posa();
        }

        /// <summary>Il mezzo segue la cinepresa, puntato al centro del fuoco.</summary>
        void Tiene()
        {
            var avanti = Vector3.ProjectOnPlane(Cam.forward, Vector3.up);
            if (_lancia == null)
            {
                var qui = Cam.TransformPoint(0.2f, -0.2f, 0.62f);
                var verso = Quaternion.LookRotation(Centro - qui);
                _tiene.transform.SetPositionAndRotation(qui, verso);
                _guantoD.SetPositionAndRotation(qui - verso * Vector3.forward * 0.1f + Vector3.up * 0.02f, verso);
                return;
            }
            var manico = Cam.TransformPoint(0.4f, -0.21f, 0.72f);
            _tiene.transform.SetPositionAndRotation(manico, Quaternion.LookRotation(avanti));
            _guantoD.SetPositionAndRotation(manico - avanti.normalized * 0.1f + Vector3.up * 0.03f, Quaternion.LookRotation(avanti));
            var punta = Cam.TransformPoint(0.1f, -0.21f, 0.85f);
            var dritto = Quaternion.LookRotation(Centro - punta);
            _lancia.transform.SetPositionAndRotation(punta, dritto);
            _guantoS.SetPositionAndRotation(punta - dritto * Vector3.forward * 0.12f + Vector3.up * 0.02f, dritto);
        }

        void Posa()
        {
            if (_lancia != null) Object.Destroy(_lancia.gameObject);
            if (_guantoS != null) Object.Destroy(_guantoS.gameObject);
            _lancia = null;
            _guantoS = null;
            Molla(_tiene, _preso);
            Object.Destroy(_tiene.gameObject);
            Object.Destroy(_guantoD.gameObject);
        }

        /// <summary>Il getto parte, resta puntato alla base e si ferma quando è spento o dopo i secondi dati.</summary>
        IEnumerator Getto(float quando, float quanto)
        {
            yield return new WaitUntil(() => _r.T > quando);
            _preso.activated.Invoke(new ActivateEventArgs());
            yield return new WaitUntil(() => _r.T > quando + quanto || !Gestore.FuocoAcceso || _r.T >= _r.Durata);
            Debug.Log($"CLIP getto da {quando:0.0} a {_r.T:0.0}, acceso {Gestore.FuocoAcceso} {Gestore.Intensita:0.00}, bersaglio {Erogatore.Attivo?.Bersaglio}");
            _preso.deactivated.Invoke(new DeactivateEventArgs());
        }

        // --- 3 e 4. La ciabatta: scoperta, allarme, 115, quadro ---

        [UnityTest, Timeout(3600000)]
        public IEnumerator C_Ciabatta()
        {
            SeRichiesto();
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return Gira("03-scoperta-del-fuoco", 10, Via(P(12.6f, 8, 1.7f), P(10.2f, 6.9f, 1.55f)), Via(P(8.6f, 4.5f, 1.1f), P(7.75f, 4.4f, 0.8f)));
            yield return Gira("05a-incendio-ciabatta", 7, Via(P(9.7f, 6.1f, 1), P(9.1f, 6, 0.75f)), Via(P(7.75f, 4.5f, 0.6f)));
            var al = GameObject.Find("Pulsante allarme AL1");
            var b = al.GetComponentInChildren<Azionabile>();
            var c = b.GetComponent<Collider>().bounds.center;
            yield return Gira("04a-pulsante-di-allarme", 6, Via(c + new Vector3(0.24f, 0.08f, -0.54f), c + new Vector3(0.17f, 0.05f, -0.42f)), Via(c), () => Prima(1.6f, Tocca(c, () => Usa(b), 1.1f, 0.6f)), true, 50);
            if (!Gestore.Motore.Completato("dare-allarme")) yield return p.Allarme();
            yield return Gira("04b-chiamata-al-115", 14, Via(P(11.8f, 12.4f, 1.62f), P(11.5f, 12.7f, 1.62f)), Via(P(12.2f, 24, 1.45f), P(11.9f, 24, 1.45f)), () => Telefona(p), true, 50);
            var q = Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None).First(x => x.Sigla == "QZ1");
            var leva = q.GetComponentInChildren<Azionabile>();
            var qc = leva.GetComponent<Collider>().bounds.center;
            var maniglia = (Transform)typeof(QuadroElettrico).GetField("leva", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(q);
            Debug.Log("CLIP quadro " + qc + maniglia.position);
            IEnumerator Leva()
            {
                yield return Aspetta(1);
                yield return Tocca(qc, () => Usa(leva), 1.1f, 0.6f);
                yield return Aspetta(0.2f);
                yield return Tocca(maniglia.position, () => Usa(leva), 1.1f, 0.6f);
            }
            yield return Gira("04c-leva-del-quadro", 7.5f, Via(qc + new Vector3(1.7f, 0.35f, -0.7f), qc + new Vector3(0.95f, 0.18f, -0.3f)), Via(qc + Vector3.up * 0.1f), Leva, true, 50);
            Porte(o => false, true);
            var ante = Partita.Ante(Ambiente);
            IEnumerator Chiude()
            {
                yield return Aspetta(1.6f);
                foreach (var a in ante)
                {
                    if (a.Aperto) Ambiente.Usa(a);
                    yield return Aspetta(0.5f);
                }
            }
            yield return Gira("08a-porta-tagliafuoco", 7, Via(P(11.4f, 13.8f, 1.7f), P(10.9f, 12.6f, 1.65f)), Via(P(10.7f, 9.1f, 1.3f)), Chiude);
        }

        IEnumerator Telefona(Partita p)
        {
            var telefono = Object.FindFirstObjectByType<Telefono>();
            var presa = telefono.GetComponentInChildren<PresaVicina>();
            foreach (var r in telefono.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
            foreach (var x in telefono.GetComponentsInChildren<Canvas>(true)) x.enabled = true;
            var m = Presa(presa.attachTransform.position, presa.attachTransform.rotation);
            Afferra(m, presa);
            var su = 0f;
            _r.Ogni = _ => m.transform.SetPositionAndRotation(Vector3.Lerp(Cam.TransformPoint(0, -0.6f, 0.36f), Cam.TransformPoint(0, -0.03f, 0.31f), su), Cam.rotation * Quaternion.Euler(Mathf.Lerp(50, -4, su), 0, 0));
            yield return Per(1.2f, u => su = u);
            IEnumerator Preme(string testo, float attesa)
            {
                yield return Aspetta(attesa);
                Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(x => x.GetComponentInChildren<TMP_Text>()?.text == testo).onClick.Invoke();
            }
            yield return Preme("1", 0.6f);
            yield return Preme("1", 0.3f);
            yield return Preme("5", 0.4f);
            yield return Preme("Chiama", 0.5f);
            for (var i = 0; i < 6 && _r.T < _r.Durata; i++)
            {
                yield return new WaitUntil(() => telefono.Chiede != null || _r.T >= _r.Durata);
                if (telefono.Chiede == null) break;
                yield return Aspetta(1.8f);
                if (telefono.Chiede == null) break;
                yield return Preme(p.Vera(telefono), 0.5f);
            }
            yield return new WaitUntil(() => _r.T >= _r.Durata);
            _r.Ogni = null;
            Object.Destroy(m.gameObject);
        }

        // --- 5. Gli altri incendi ---

        [UnityTest, Timeout(3600000)]
        public IEnumerator D_Scaffalatura()
        {
            SeRichiesto();
            var p = new Partita(this, "scaffale-3");
            yield return p.Giro();
            yield return Aspetta(8);
            yield return Gira("05c-incendio-scaffalatura", 8, Via(P(11.5f, 19.6f, 1.3f), P(11.8f, 20.8f, 1.1f)), Via(P(14, 23.4f, 1.5f), P(14, 23.4f, 1.6f)), campo: 58);
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator E_Solvente()
        {
            SeRichiesto();
            var p = new Partita(this, "merci-ovest");
            yield return p.Giro();
            yield return Aspetta(5);
            yield return Gira("05d-incendio-solvente", 8, Via(P(16.9f, 10.7f, 0.95f), P(17.6f, 10.5f, 0.75f)), Via(P(19.5f, 10.1f, 0.55f)));
            yield return p.Allarme();
            yield return Naspo("N1", P(17.7f, 10.3f, 0.95f), "07a-acqua-sul-solvente", new Vector3(-1, 0, -0.1f), 2.5f, 5);
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator J_PolvereSulSolvente()
        {
            SeRichiesto();
            var p = new Partita(this, "merci-ovest");
            yield return p.Giro();
            yield return p.Allarme();
            var c = FuocoVr.Attuale.transform.position;
            var o = Object.FindObjectsByType<EstintoreVr>(FindObjectsSortMode.None).Where(x => x.Agente == "polvere").OrderBy(x => Vector3.Distance(x.transform.position, c)).First().gameObject;
            yield return DaDietro("06b-polvere-sul-solvente", o, null, new Vector3(-1, 0, -0.1f), 2.4f, 1.2f, 99);
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator F_Quadro()
        {
            SeRichiesto();
            var p = new Partita(this, "quadro-ovest");
            yield return Comincia();
            Porte(o => o.nome.Contains("porta"), true);
            yield return Aspetta(2);
            var pericoli = Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).Where(x => x.Presente).ToDictionary(x => x.Chiave);
            var cuneo = pericoli["portaBloccata"].Pezzi;
            Debug.Log("CLIP cuneo " + string.Join(" ", cuneo.Select(x => x.name + x.Centro)));
            var c0 = cuneo[0].Centro;
            IEnumerator Zeppa()
            {
                yield return Aspetta(1.3f);
                yield return Sposta(cuneo[0], c0 + new Vector3(0.9f, 0.25f, -0.9f), 1.2f, 0.1f, 0.5f);
                foreach (var a in Partita.Ante(Ambiente)) if (a.Aperto) Ambiente.Usa(a);
            }
            yield return Gira("02d-porta-tagliafuoco-bloccata", 9, Via(c0 + new Vector3(1.6f, 1.35f, -2.6f), c0 + new Vector3(1.2f, 1.05f, -1.8f)), Via(c0 + new Vector3(0.3f, 0.7f, 0), c0 + new Vector3(0.25f, 0.45f, 0)), Zeppa, campo: 55);
            var scatole = pericoli["estintoreCoperto"].Pezzi;
            Debug.Log("CLIP scatole " + string.Join(" ", scatole.Select(x => x.Centro)));
            var s0 = scatole[0].Centro;
            var quante = 0;
            IEnumerator Scopre()
            {
                yield return Aspetta(0.8f);
                foreach (var x in scatole) yield return Sposta(x, x.Centro + new Vector3(1.3f + 0.45f * quante++, 0.1f, -0.4f), 1, 0.35f);
            }
            yield return Gira("02c-estintore-coperto", 10, Via(new Vector3(s0.x + 0.4f, 1.6f, s0.z - 2.8f), new Vector3(s0.x + 0.2f, 1.5f, s0.z - 2)), Via(new Vector3(s0.x, 0.75f, s0.z)), Scopre, campo: 55);
            yield return p.Giro();
            yield return Aspetta(5);
            yield return Aspetta(5);
            yield return Gira("05e-incendio-quadro", 8, Via(P(1.9f, 28.7f, 1.5f), P(1.45f, 28.45f, 1.5f)), Via(P(0.1f, 28, 1.55f)));
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator G_NaspoSulCartone()
        {
            SeRichiesto();
            var p = new Partita(this, "uscita-sud");
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata();
            yield return Naspo("N1", P(11, 32.2f, 0.95f), "06c-naspo-sul-cartone", new Vector3(0.1f, 0, 1), 2.4f, 99);
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator H_SchiumaConTensione()
        {
            SeRichiesto();
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Allarme();
            var o = GameObject.Find("Estintore_Schiuma PE2");
            Prepara();
            yield return DaDietro("07b-schiuma-con-la-corrente", o, null, new Vector3(0.6f, 0, -0.8f), 2.4f, 1.5f, 5, 1.1f);
        }

        /// <summary>Il tubo si srotola fuori campo, lungo la strada; si riprende l'arrivo e il getto.</summary>
        IEnumerator Naspo(string quale, Vector3 arrivo, string nome, Vector3 lato, float lontano, float quanto)
        {
            var n = GameObject.Find("Naspo " + quale).GetComponent<NaspoVr>();
            var presa = n.GetComponentInChildren<PresaVicina>();
            Porta(n.transform.position + new Vector3(n.transform.position.x < 5 ? 1.2f : -1.2f, 0.45f, 0), Quaternion.identity);
            yield return null;
            var m = Presa(presa.attachTransform.position, Quaternion.identity);
            Afferra(m, presa);
            yield return null;
            var valvola = n.GetComponentsInChildren<PresaFissa>().First(x => x.transform == n.Valvola || x.transform.IsChildOf(n.Valvola));
            var altra = Presa(n.Valvola.position, Quaternion.identity);
            yield return null;
            Afferra(altra, valvola);
            yield return null;
            Object.Destroy(altra.gameObject);
            var angoli = new Vector3[64];
            var quanti = Object.FindFirstObjectByType<PercorsiFuga>().Cerca(n.transform.position.x < 5 ? P(1.4f, -n.transform.position.z, 0) : P(33.4f, -n.transform.position.z, 0), new Vector3(arrivo.x, 0, arrivo.z), angoli);
            for (var i = 1; i < quanti; i++)
            {
                var tratto = angoli[i] - angoli[i - 1];
                for (var d = 0f; d < tratto.magnitude; d += 0.3f)
                {
                    var qui = angoli[i - 1] + tratto.normalized * d;
                    Porta(new Vector3(qui.x, 1.62f, qui.z), Quaternion.LookRotation(tratto));
                    m.transform.position = Giocatore.Attuale.Testa.TransformPoint(InMano);
                    yield return null;
                }
            }
            Debug.Log($"CLIP naspo in mano {presa.isSelected}, valvola {n.ValvolaAperta}, srotolati {n.Srotolato:0.0} m");
            _tiene = m;
            Prepara();
            yield return DaDietro(nome, null, presa, lato, lontano, 1.2f, quanto);
        }

        // --- 9. La guida ---

        /// <summary>Il cartello di fronte, che riempie il centro: la cinepresa gli va incontro piano.</summary>
        IEnumerator Cartello(string nome, GuidaScena guida)
        {
            var c = guida.Cartello;
            var dove = c.TransformPoint(c.rect.center);
            var verso = c.forward;
            Debug.Log($"CLIP cartello largo {c.rect.width * c.lossyScale.x:0.00} alto {c.rect.height * c.lossyScale.y:0.00}");
            yield return Gira(nome, 7, Via(dove - verso * 1.15f, dove - verso * 0.9f), Via(dove), null, false, 45);
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator I_Guida()
        {
            SeRichiesto();
            var p = new Partita(this, "banco-1", guidata: true);
            yield return p.Apri();
            Prepara();
            var guida = Object.FindFirstObjectByType<GuidaScena>();
            Porta(P(3.85f, 21, 1.65f), Quaternion.LookRotation(P(5, 12, 1.2f) - P(3.85f, 21, 1.65f)));
            Prepara();
            yield return Aspetta(1);
            for (var i = 0; i < 3 && Gestore.Guida.Grado != GradoAiuto.Strada; i++)
            {
                Gestore.Guida.ChiediAiuto();
                yield return Aspetta(1);
            }
            yield return Aspetta(1);
            Debug.Log($"CLIP guida: frecce {guida.FrecceVisibili}, cartello {guida.Cartello.position}, oggetto {(guida.Oggetto == null ? "nessuno" : guida.Oggetto.position.ToString())}");
            yield return Cartello("09a-guida-cartello", guida);
            guida.Cartello.GetComponentInParent<Canvas>().enabled = false; // qui si guardano le frecce
            yield return Gira("09c-guida-frecce-a-terra", 9, Via(P(3.85f, 21, 1.65f), P(4.1f, 16.6f, 1.65f)), Via(P(4.6f, 13, 1.1f), P(5.8f, 11, 0.9f)), null, true, 58);
        }
    }

    /// <summary>Solo per le riprese: la scia dell'acqua comincia dalla bocca della lancia e non dietro.</summary>
    class CodaInAvanti : MonoBehaviour
    {
        readonly System.Collections.Generic.HashSet<uint> _visti = new();
        readonly ParticleSystem.Particle[] _p = new ParticleSystem.Particle[256];

        void LateUpdate()
        {
            var ps = GetComponent<ParticleSystem>();
            var scia = GetComponent<ParticleSystemRenderer>().velocityScale;
            var n = ps.GetParticles(_p);
            for (var i = 0; i < n; i++)
                if (_visti.Add(_p[i].randomSeed)) _p[i].position += _p[i].velocity * scia * 0.35f;
            ps.SetParticles(_p, n);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using QuestZero.Scenario;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>
    /// Ciò che si vede nella partita guidata (RF-48): un cartello vicino all'oggetto, il suo contorno acceso, le frecce
    /// per arrivarci, il cerchio, le mani che mostrano il gesto e il pulsante sul polso. Quale cartello e quanto aiuto
    /// lo decide la Guida; qui si trova l'oggetto e si riferiscono i gesti. Nella partita normale resta tutto spento.
    /// </summary>
    public sealed class GuidaScena : MonoBehaviour
    {
        const float Lontano = 3, RaggioCerchio = 0.55f;

        [SerializeField] RegiaMagazzino regia;
        [SerializeField] PercorsiFuga percorsi;
        [SerializeField] FrecceEsodo esodo;
        [SerializeField] Collega collega;
        [SerializeField] Telefono telefono;
        [SerializeField] PuntoRaccolta raccolta;
        [SerializeField] Tabellone tabellone;
        [SerializeField] PericoloGiro[] pericoli;

        [Header("Cartello")]
        [SerializeField] RectTransform cartello;
        [SerializeField] TMP_Text testo, perche, comando;
        [SerializeField] Image sfondo;
        [SerializeField] Color normale = new Color(0.03f, 0.13f, 0.24f, 0.96f), sbaglio = new Color(0.36f, 0.12f, 0.02f, 0.96f);

        [Header("Segni")]
        [SerializeField] Material contorno;
        [SerializeField] Transform[] frecce;
        [SerializeField] Transform cerchio;
        [SerializeField] Transform manoS, manoD;
        [SerializeField] PezzoMobile scatola;

        [Header("Polso")]
        [SerializeField] RectTransform polso;
        [SerializeField] Button pulsante;

        readonly Vector3[] _angoli = new Vector3[64];
        readonly List<Renderer> _accesi = new List<Renderer>();
        PulsanteAllarme[] _allarmi;
        QuadroElettrico[] _quadri;
        EstintoreVr[] _estintori;
        NaspoVr[] _naspi;
        GestoreScenario _g;
        Transform _polsoVero, _oggetto;
        Cartello _mostrato;
        Vector3 _davanti, _sosta;
        string _mezzo;
        bool _vicino, _procede, _telefonoPreso, _scatolaPresa, _sostaTrovata, _inPratica, _avanza;
        float _prossimo, _strada, _posato;

        public Transform Oggetto => _oggetto;
        public Vector3 Sosta => _sosta;
        public int ContorniAccesi => _accesi.Count;
        public int FrecceVisibili => frecce.Count(f => f.gameObject.activeSelf);
        public Button Pulsante => pulsante;
        public RectTransform Cartello => cartello;

        void Awake()
        {
            _allarmi = transform.parent.GetComponentsInChildren<PulsanteAllarme>(true);
            _quadri = transform.parent.GetComponentsInChildren<QuadroElettrico>(true);
            _estintori = transform.parent.GetComponentsInChildren<EstintoreVr>(true);
            _naspi = transform.parent.GetComponentsInChildren<NaspoVr>(true);
            pulsante.onClick.AddListener(Premuto);
            Piatte();
        }

        Transform _segnale;

        /// <summary>Frecce piatte, disegnate come segni della guida e non come oggetti del magazzino, più una sopra l'oggetto.</summary>
        void Piatte()
        {
            var forma = new Mesh
            {
                name = "Segno della guida",
                vertices = new[] { new Vector3(-0.3f, 0, -0.3f), new Vector3(-0.3f, 0, 0.3f), new Vector3(0.3f, 0, 0.3f), new Vector3(0.3f, 0, -0.3f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            forma.RecalculateBounds();
            var tinta = Resources.Load<Shader>("FrecciaGuida");
            for (var i = 0; i < frecce.Length; i++) Piatta(frecce[i], forma, new Material(tinta), i * 0.12f);
            _segnale = new GameObject("Segnale della guida").transform;
            _segnale.SetParent(transform, false);
            var sopra = new Material(tinta);
            sopra.SetFloat("_Davanti", (float)UnityEngine.Rendering.CompareFunction.Always); // si vede anche dietro uno scaffale
            Piatta(_segnale, forma, sopra, 0);
            _segnale.gameObject.SetActive(false);
        }

        static void Piatta(Transform t, Mesh forma, Material tinta, float ritardo)
        {
            foreach (Transform vecchia in t) vecchia.gameObject.SetActive(false);
            tinta.SetFloat("_Fase", ritardo);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = forma;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = tinta;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Il segno sopra l'oggetto da raggiungere: guarda sempre chi gioca e da lontano non rimpicciolisce troppo.</summary>
        void Segnale()
        {
            var serve = _mostrato != null && _oggetto != null && _mostrato.Evidenzia is not ("telefono" or "spina" or "base-fuoco" or "punto-spento" or "cerchio-pratica" or "uscita") &&
                        !(_g.Pratica == null && _g.Guida.Spiega);
            if (_segnale.gameObject.activeSelf != serve) _segnale.gameObject.SetActive(serve);
            if (!serve) return;
            var c = Centro();
            var metri = InPiano(c, Testa);
            _segnale.position = c + Vector3.up * (_mostrato.Evidenzia == "collega" ? 0.75f : 0.5f);
            var verso = Vector3.ProjectOnPlane(Testa - _segnale.position, Vector3.up);
            if (verso.sqrMagnitude > 0.01f) _segnale.rotation = Quaternion.LookRotation(Vector3.down, verso);
            _segnale.localScale = Vector3.one * Mathf.Clamp(metri / 7, 0.45f, 2.5f);
        }

        void OnEnable()
        {
            _g = Incendio.Gestore;
            _g.GuidaCambiata += Aggiorna;
            _g.FattoPerMe += AlSuoPosto;
            _g.Finito += SuFinito;
            _g.StaProcedendo = () => _procede;
            Aggiorna();
        }

        void OnDisable()
        {
            Spegni();
            if (_g == null) return;
            _g.GuidaCambiata -= Aggiorna;
            _g.FattoPerMe -= AlSuoPosto;
            _g.Finito -= SuFinito;
            _g.StaProcedendo = null;
        }

        void SuFinito(Risultato _) => Aggiorna();

        void Premuto()
        {
            if (_g.Pratica != null) _g.SaltaPratica();
            else _g.Guida?.FalloPerMe();
        }

        string Punto(string chiave)
        {
            var v = _g.Motore?.Variante;
            return v != null && v.Punti.TryGetValue(chiave, out var p) ? p : null;
        }

        static Vector3 Testa => Giocatore.Attuale.Testa.position;
        static Vector3 Piedi => new Vector3(Testa.x, Giocatore.Attuale.transform.position.y, Testa.z);
        static float InPiano(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // --- Che cosa si mostra ---

        void Aggiorna()
        {
            var c = _g.Cartello;
            if (c == null)
            {
                Spegni();
                return;
            }
            var nuovo = _mostrato?.Id != c.Id || _mostrato?.Evidenzia != c.Evidenzia;
            _mostrato = c;
            var spiega = _g.Pratica == null && _g.Guida.Spiega;
            var grado = _g.Pratica != null ? GradoAiuto.TestoSemplice : _g.Guida.Grado;
            var semplice = grado >= GradoAiuto.TestoSemplice && !spiega;
            testo.text = c.Testo;
            perche.text = semplice && !string.IsNullOrEmpty(c.Semplice) ? c.Semplice : c.Perche ?? "";
            comando.text = _g.Pratica != null && c.Comando != null ? ComandiPc.Gesto(c.Id, c.Evidenzia, c.Comando) : ""; // solo nella pratica: la guida non insegna i tasti
            sfondo.color = spiega ? sbaglio : normale;
            if (nuovo)
            {
                _vicino = false;
                _prossimo = _strada = 0;
                _sostaTrovata = false;
                _telefonoPreso = _scatolaPresa = false;
            }
            Trova();
            if (nuovo || spiega) Posa();
            cartello.gameObject.SetActive(true);
            polso.gameObject.SetActive(_g.Pratica != null || grado == GradoAiuto.FalloPerMe && !spiega);
            pulsante.GetComponentInChildren<TMP_Text>(true).text = _g.Pratica != null ? "Salta" : "Fallo per me";
            if (ComandiPc.Attivo) pulsante.GetComponentInChildren<TMP_Text>(true).text += " (F)";
        }

        void Spegni()
        {
            _mostrato = null;
            _oggetto = null;
            Contorno(null);
            cartello.gameObject.SetActive(false);
            polso.gameObject.SetActive(false);
            cerchio.gameObject.SetActive(false);
            manoS.gameObject.SetActive(false);
            manoD.gameObject.SetActive(false);
            scatola.gameObject.SetActive(false);
            _inPratica = false;
            foreach (var f in frecce) f.gameObject.SetActive(false);
            if (esodo != null) esodo.Guidata(false);
        }

        EstintoreVr InMano => _estintori.FirstOrDefault(e => e.InMano);
        NaspoVr NaspoInMano => _naspi.FirstOrDefault(n => n.InMano);

        /// <summary>Quello previsto dalla versione; se non lo dice, il più vicino.</summary>
        NaspoVr NaspoGiusto => _naspi.FirstOrDefault(n => n.name.EndsWith(" " + Punto("naspo"))) ?? Vicino(_naspi);

        T Vicino<T>(IEnumerable<T> tra) where T : Component =>
            tra.OrderBy(x => InPiano(x.transform.position, Testa) + Mathf.Abs(x.transform.position.y - Testa.y) * 4).FirstOrDefault();

        /// <summary>L'oggetto del cartello, il più vicino se ce n'è più di uno.</summary>
        void Trova()
        {
            Component o = null;
            switch (_mostrato.Evidenzia)
            {
                case "multipresa": case "rifiuti": case "portaBloccata": case "estintoreCoperto":
                    var p = pericoli.FirstOrDefault(x => x.Chiave == _mostrato.Evidenzia && x.Presente);
                    if (p != null) o = Vicino(p.Pezzi.Where(p.DaSpostare)) ?? p.Pezzi[0];
                    break;
                case "quadro": o = _quadri.FirstOrDefault(q => q.Sigla == Punto("quadro")); break;
                case "quadro-generale": o = _quadri.First(q => q.Sigla == "QG"); break;
                case "pulsante-allarme": o = Vicino(_allarmi); break;
                case "porta": o = regia.PulsantePorta(Punto("porta"), Testa); break;
                case "collega": o = collega; break;
                case "telefono": o = telefono.Corpo; break;
                case "mezzo":
                    o = _mostrato.Mezzo == "naspo" ? (Component)NaspoGiusto
                        : _estintori.FirstOrDefault(e => e.Agente == _mostrato.Mezzo && e.name.EndsWith(" " + Punto("estintori"))) ?? Vicino(_estintori.Where(e => e.Agente == _mostrato.Mezzo));
                    break;
                case "spina": o = InMano ?? Vicino(_estintori.Where(e => !e.SpinaTolta && e.Mosso)); break;
                case "valvola": o = NaspoInMano ?? Vicino(_naspi); break;
                case "base-fuoco": case "punto-spento": o = FuocoVr.Attuale; break;
                case "tabellone": o = tabellone; break;
                case "planimetria": o = raccolta.Planimetria; break;
                case "caposquadra": if (raccolta.Arrivati) o = raccolta.Mano; break;
                case "scatola-pratica": o = scatola; break;
                case "cerchio-pratica": o = cerchio; break;
            }
            _oggetto = o == null ? null : o is EstintoreVr e1 && _mostrato.Evidenzia == "spina" ? e1.Spina : o is NaspoVr n1 && _mostrato.Evidenzia == "valvola" ? n1.Valvola : o.transform;
            var spiega = _g.Pratica == null && _g.Guida.Spiega;
            var senza = spiega || _oggetto == null || _mostrato.Evidenzia is "base-fuoco" or "punto-spento" or "cerchio-pratica";
            Contorno(senza ? null : _mostrato.Evidenzia == "caposquadra" ? raccolta.Planimetria.transform : _oggetto);
        }

        /// <summary>Un guscio acceso attorno all'oggetto: un materiale in più sulle sue forme, tolto quando non serve.</summary>
        void Contorno(Transform di)
        {
            var nuovi = di == null ? new List<Renderer>() : di.GetComponentsInChildren<Renderer>()
                .Where(r => (r is MeshRenderer || r is SkinnedMeshRenderer) && r.GetComponent<TMP_Text>() == null && r.name != "Vetro" && !(r.GetComponentInParent<TuboFlessibile>() != null)).ToList();
            if (nuovi.Count == _accesi.Count && nuovi.TrueForAll(_accesi.Contains)) return;
            foreach (var r in _accesi)
                if (r != null && !nuovi.Contains(r)) r.sharedMaterials = r.sharedMaterials.Where(m => m != contorno).ToArray();
            foreach (var r in nuovi)
                if (!_accesi.Contains(r)) r.sharedMaterials = r.sharedMaterials.Append(contorno).ToArray();
            _accesi.Clear();
            _accesi.AddRange(nuovi);
        }

        /// <summary>Il centro di ciò che si vede.</summary>
        Vector3 Centro()
        {
            if (_oggetto == null) return _davanti;
            if (_mostrato.Evidenzia == "collega") return collega.Spalla;
            var r = _oggetto.GetComponentInChildren<Renderer>();
            return _accesi.Count > 0 && _accesi[0] != null ? _accesi[0].bounds.center : r != null && !(r is ParticleSystemRenderer) ? r.bounds.center : _oggetto.position;
        }

        /// <summary>
        /// Da lontano il cartello si legge dove si è; arrivati, sta accanto all'oggetto, dal lato libero, e non si muove
        /// più: non segue la testa e non copre l'oggetto né il fuoco.
        /// </summary>
        void Posa()
        {
            _posato = Time.time;
            var avanti = Vector3.ProjectOnPlane(Giocatore.Attuale.Testa.forward, Vector3.up).normalized;
            if (avanti == Vector3.zero) avanti = Vector3.forward;
            _davanti = Testa + avanti * 1.6f;
            var spiega = _g.Pratica == null && _g.Guida.Spiega;
            var sulCorpo = _mostrato.Evidenzia is "telefono" or "spina" || spiega;
            var p = _davanti + Quaternion.Euler(0, 90, 0) * avanti * -0.25f;
            _vicino = _oggetto != null && !sulCorpo && InPiano(Centro(), Testa) < Lontano + 0.7f;
            if (_vicino)
            {
                var centro = Centro();
                var verso = Vector3.ProjectOnPlane(centro - Testa, Vector3.up).normalized;
                var lato = Quaternion.Euler(0, 90, 0) * verso;
                var scosta = _mostrato.Evidenzia == "base-fuoco" ? 1.3f : 0.62f;
                foreach (var s in new[] { 1, -1, 0 })
                {
                    p = centro + lato * (scosta * s) - verso * 0.3f;
                    p.y = s == 0 ? centro.y + 0.75f : Mathf.Clamp(centro.y + 0.2f, Piedi.y + 1.25f, Piedi.y + 1.65f);
                    if (!Physics.CheckSphere(p, 0.2f, ~0, QueryTriggerInteraction.Ignore) && !Physics.Linecast(Testa, p, ~0, QueryTriggerInteraction.Ignore)) break;
                }
            }
            else
            {
                var via = p - Testa;
                if (Physics.SphereCast(Testa, 0.25f, via, out var muro, via.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    p = Testa + via.normalized * Mathf.Max(0.5f, muro.distance);
            }
            cartello.position = p;
            var guarda = Vector3.ProjectOnPlane(p - Testa, Vector3.up);
            if (guarda.sqrMagnitude > 0.01f) cartello.rotation = Quaternion.LookRotation(guarda);
            cartello.localScale = Vector3.one * (0.00085f * Mathf.Clamp(InPiano(p, Testa) / 1.6f, 0.45f, 1.5f));
        }

        // --- A ogni fotogramma ---

        void Update()
        {
            if (_g.Pratica != null) InPratica();
            else if (_inPratica) FinePratica();
            if (_g.InCorso && _g.Motore.Guidata) Riferisci();
            if (_mostrato == null) return;
            if (Time.time < _prossimo) return;
            _prossimo = Time.time + 0.5f;
            Trova();
            var spiega = _g.Pratica == null && _g.Guida.Spiega;
            var lontano = InPiano(cartello.position, Testa);
            var arrivato = !_vicino && _oggetto != null && InPiano(Centro(), Testa) < Lontano;
            if (Time.time - _posato > 1 && !spiega && (lontano > 4.5f || lontano < 0.35f || arrivato && _mostrato.Evidenzia is not ("telefono" or "spina"))) Posa();
            Frecce(spiega);
            Cerchio();
            _procede = _avanza || Erogatore.Attivo != null || telefono.InLinea || NuvolaPolvere.AgliOcchi(Testa) > 0.3f;
        }

        void Frecce(bool spiega)
        {
            var uscita = _mostrato.Evidenzia == "uscita";
            esodo.Guidata(true); // le frecce verdi sono dell'edificio: qui bastano quelle della guida
            var usate = 0;
            var quanti = 0;
            var strada = 0f;
            if (_oggetto != null && _mostrato.Evidenzia is not ("telefono" or "spina" or "cerchio-pratica" or "scatola-pratica"))
            {
                var c = Centro();
                var fuoco = FuocoVr.Attuale != null && FuocoVr.Attuale.Visibile ? FuocoVr.Attuale : null;
                quanti = percorsi.Indica(Piedi, new Vector3(c.x, c.y > 3.7f ? 4.08f : 0, c.z), _angoli, fuoco != null ? fuoco.transform.position : null, fuoco != null ? fuoco.Raggio : 0);
                for (var i = 1; i < quanti; i++) strada += Vector3.Distance(_angoli[i - 1], _angoli[i]);
            }
            else if (uscita && esodo.Uscita(Piedi, _angoli, out quanti) != null)
                for (var i = 1; i < quanti; i++) strada += Vector3.Distance(_angoli[i - 1], _angoli[i]);
            else if (_mostrato.Evidenzia == "cerchio-pratica") strada = InPiano(cerchio.position, Testa);
            _avanza = _strada > 0 && strada > 0 && _strada - strada > 0.25f;
            _strada = strada;
            if (!spiega && strada > (uscita ? 1 : Lontano) && quanti > 1)
            {
                // Restano ferme finché si va dove dicono.
                if (_avanza && frecce.Any(f => f.gameObject.activeSelf && Vector3.Distance(f.position, Piedi) < 2.5f)) return;
                usate = FrecceEsodo.Disponi(_angoli, quanti, frecce);
            }
            for (var i = usate; i < frecce.Length; i++) frecce[i].gameObject.SetActive(false);
        }

        /// <summary>Dove mettersi per spruzzare: a portata, con il fuoco in vista e l'uscita libera alle spalle.</summary>
        void Cerchio()
        {
            if (_g.Pratica != null) return;
            var serve = _mostrato.Evidenzia == "base-fuoco" && _oggetto != null;
            if (serve && !_sostaTrovata) serve = _sostaTrovata = TrovaSosta();
            cerchio.gameObject.SetActive(serve);
            if (serve) cerchio.position = _sosta + Vector3.up * 0.02f;
        }

        bool TrovaSosta()
        {
            var agente = _mezzo ?? "polvere";
            var fuoco = FuocoVr.Attuale;
            var c = fuoco.transform.position;
            var portata = _g.PortataMassima(agente);
            if (portata <= 0) portata = 3;
            var solvente = _g.Situazione.Id == "solvente-versato" && agente != "co2";
            var migliore = float.MaxValue;
            foreach (var metri in solvente ? new[] { 3.3f, Mathf.Max(3.3f, portata * 0.85f) } : new[] { portata * 0.8f, portata * 0.65f })
                for (var i = 0; i < 24; i++)
                {
                    var p = c + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * (metri + 0.3f); // la mano è più avanti dei piedi
                    p.y = c.y > 3 ? 4.08f : 0;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.6f, 0.28f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var mira = c + Vector3.up * 0.15f - (p + Vector3.up * 1.2f);
                    if (Physics.SphereCast(p + Vector3.up * 1.2f, 0.12f, mira, out _, mira.magnitude - 1.1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var via = esodo.Uscita(p, _angoli, out var n);
                    if (via == null || Mira.PercorsoNelFuoco(_angoli, n, c, fuoco.Raggio + 0.8f)) continue;
                    var quanti = percorsi.Cerca(Piedi, p, _angoli);
                    if (quanti < 2 || Mira.PercorsoNelFuoco(_angoli, quanti, c, fuoco.Raggio)) continue;
                    var strada = 0f;
                    for (var k = 1; k < quanti; k++) strada += Vector3.Distance(_angoli[k - 1], _angoli[k]);
                    if (strada >= migliore) continue;
                    migliore = strada;
                    _sosta = p;
                }
            return migliore < float.MaxValue;
        }

        /// <summary>I gesti a metà di un passo, che il motore non vede.</summary>
        void Riferisci()
        {
            var guida = _g.Guida;
            var mezzo = InMano != null ? InMano.Agente : NaspoInMano != null ? "naspo" : null;
            if (mezzo != _mezzo)
            {
                _mezzo = mezzo;
                _sostaTrovata = false;
                guida.MezzoInMano(mezzo);
            }
            if (telefono.InLinea) _g.CartelloFatto("componi-numero");
            if (collega.Calmo) _g.CartelloFatto("tocca-spalla");
            if (raccolta.Consegnata) return;
            if (raccolta.Planimetria.InMano) _g.CartelloFatto("stacca-planimetria");
            else guida.DaRifare("stacca-planimetria");
        }

        void LateUpdate()
        {
            Segnale();
            if (polso.gameObject.activeSelf)
            {
                // Sopra il pannello del polso sinistro.
                if (_polsoVero == null)
                {
                    var p = FindFirstObjectByType<PannelloProgressi>(FindObjectsInactive.Include);
                    _polsoVero = p == null ? Giocatore.Attuale.Mani[0] : p.transform.parent;
                }
                polso.SetPositionAndRotation(_polsoVero.TransformPoint(new Vector3(0, 0.27f, 0.14f)), _polsoVero.rotation * Quaternion.Euler(35, 0, 0));
            }
            Mani();
        }

        // --- Le mani che mostrano il gesto ---

        void Mani()
        {
            var mostra = _mostrato != null && _oggetto != null && _g.Pratica == null && _g.Guida.Grado >= GradoAiuto.Gesto && !_g.Guida.Spiega;
            var due = false;
            if (mostra)
            {
                var c = Centro();
                var verso = Vector3.ProjectOnPlane(c - Testa, Vector3.up).normalized;
                if (verso == Vector3.zero) verso = Vector3.forward;
                var dritta = Quaternion.LookRotation(verso);
                var t = Time.time % 2.4f / 2.4f;
                var onda = Mathf.SmoothStep(0, 1, Mathf.PingPong(t * 2, 1));
                switch (_mostrato.Id)
                {
                    case "premi-allarme": case "abbassa-leva": case "chiudi-porta": case "segna-presenti": case "componi-numero": case "dai-informazioni":
                        manoD.SetPositionAndRotation(c - verso * Mathf.Lerp(0.38f, 0.19f, onda), dritta);
                        break;
                    case "tocca-spalla":
                        manoD.SetPositionAndRotation(c + Vector3.up * Mathf.Lerp(0.3f, 0.06f, onda) - verso * 0.12f, dritta);
                        break;
                    case "togli-sicura":
                        due = true;
                        manoS.SetPositionAndRotation(c - verso * 0.12f + dritta * new Vector3(-0.16f, 0, 0), dritta);
                        manoD.SetPositionAndRotation(c - verso * Mathf.Lerp(0.14f, 0.34f, onda), dritta);
                        break;
                    case "spruzza":
                        due = true;
                        var da = _sosta + Vector3.up * 1.15f;
                        var giro = Quaternion.LookRotation(_oggetto.position - da) * Quaternion.Euler(0, Mathf.Lerp(-14, 14, onda), 0);
                        manoD.SetPositionAndRotation(da + giro * new Vector3(0.12f, 0, 0.45f), giro);
                        manoS.SetPositionAndRotation(da + giro * new Vector3(-0.12f, -0.02f, 0.62f), giro);
                        break;
                    case "consegna-planimetria":
                        manoD.SetPositionAndRotation(c - verso * Mathf.Lerp(0.6f, 0.2f, onda), dritta);
                        break;
                    case "accompagna": case "esci": case "guarda-braci": mostra = false; break;
                    default: // si afferra e si porta verso di sé
                        manoD.SetPositionAndRotation(c - verso * Mathf.Lerp(0.16f, 0.45f, onda), dritta);
                        break;
                }
            }
            if (manoD.gameObject.activeSelf != mostra) manoD.gameObject.SetActive(mostra);
            if (manoS.gameObject.activeSelf != (mostra && due)) manoS.gameObject.SetActive(mostra && due);
        }

        // --- Pratica ---

        void InPratica()
        {
            if (!_inPratica)
            {
                _inPratica = true;
                scatola.Rimetti();
                PreparaPratica();
            }
            switch (_mostrato?.Id)
            {
                case "cammina":
                    if (InPiano(cerchio.position, Testa) < RaggioCerchio) _g.CartelloFatto("cammina");
                    break;
                case "afferra":
                    _scatolaPresa |= scatola.InMano;
                    if (_scatolaPresa && !scatola.InMano && InPiano(scatola.Centro, cerchio.position) < RaggioCerchio + 0.15f) _g.CartelloFatto("afferra");
                    break;
                case "telefono":
                    if (telefono.InMano) _telefonoPreso = true;
                    else if (_telefonoPreso) _g.CartelloFatto("telefono");
                    break;
            }
        }

        /// <summary>Cerchio e scatola davanti a dove si parte, nello spazio libero.</summary>
        void PreparaPratica()
        {
            var da = _g.Partenza;
            Vector3 Libero(float metri, float preferito, Vector3 lontanoDa)
            {
                for (var i = 0; i < 24; i++)
                {
                    var gradi = preferito + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 15;
                    var p = da.position + Quaternion.Euler(0, gradi, 0) * da.forward * metri;
                    if (InPiano(p, lontanoDa) < 1.1f) continue;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.6f, 0.4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Linecast(da.position + Vector3.up * 0.6f, p + Vector3.up * 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    return p;
                }
                return da.position + da.forward * metri;
            }
            cerchio.position = Libero(2.4f, 0, da.position) + Vector3.up * 0.02f;
            cerchio.gameObject.SetActive(true);
            scatola.gameObject.SetActive(true);
            scatola.transform.position = Libero(1.5f, 60, cerchio.position);
            if (_mostrato != null) Posa();
        }

        void FinePratica()
        {
            _inPratica = false;
            scatola.gameObject.SetActive(false);
            cerchio.gameObject.SetActive(false);
        }

        // --- «Fallo per me»: il motore ha già finito il passo ---

        void AlSuoPosto(Cartello fatto)
        {
            switch (fatto.Id)
            {
                case "stacca-spina": case "sposta-rifiuti": case "libera-porta": case "libera-estintore":
                    foreach (var p in pericoli.Where(p => p.Chiave == fatto.Evidenzia && p.Presente)) p.SistemaDaSolo();
                    break;
                case "abbassa-leva":
                    _quadri.First(q => q.Sigla == (fatto.Evidenzia == "quadro-generale" ? "QG" : Punto("quadro") ?? "QG")).AbbassaDaSolo();
                    break;
                case "prendi-mezzo":
                    if (fatto.Mezzo == "naspo")
                    {
                        // Il tubo arriva steso lungo la strada, con la lancia ai piedi di chi gioca.
                        var da = NaspoGiusto.transform.position;
                        var quanti = percorsi.Cerca(new Vector3(da.x, 0, da.z), Piedi, _angoli);
                        if (NaspoInMano == null && quanti > 1) NaspoGiusto.Stendi(_angoli, quanti);
                        break;
                    }
                    var e = _estintori.FirstOrDefault(x => x.Agente == fatto.Mezzo && x.name.EndsWith(" " + Punto("estintori")));
                    if (e != null) e.Appoggia(Piedi + Vector3.ProjectOnPlane(Giocatore.Attuale.Testa.forward, Vector3.up).normalized * 0.7f);
                    break;
                case "togli-sicura":
                    if (InMano != null) InMano.SpinaDaSola();
                    else if (fatto.Evidenzia == "spina") foreach (var x in _estintori.Where(x => x.Mosso)) x.SpinaDaSola();
                    if (fatto.Evidenzia == "valvola") (NaspoInMano ?? NaspoGiusto).ApriDaSolo();
                    break;
                case "tocca-spalla": collega.Calma(); break;
                case "chiudi-porta": regia.ChiudiPorta(); break;
                case "accompagna": case "esci": PortaFuori(); break;
                case "segna-presenti": tabellone.SegnaPresenti(); break;
                case "stacca-planimetria": case "consegna-planimetria": raccolta.Prendi(); break;
            }
        }

        async void PortaFuori()
        {
            var sipario = FindFirstObjectByType<Sipario>();
            if (sipario != null) await sipario.Chiudi();
            if (this == null) return;
            regia.TuttiFuori(raccolta.transform.position + new Vector3(0, 0, -2.4f));
            if (sipario != null) await sipario.Apri();
        }
    }
}

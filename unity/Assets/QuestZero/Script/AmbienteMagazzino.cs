using System;
using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace QuestZero.Vr
{
    /// <summary>
    /// Porte, schermi e montacarichi del magazzino di Paola dentro il percorso normale. Il comportamento è quello della
    /// sua prova VR (MagazzinoRev07VR), senza il flusso di prova. Solo ambiente: errori e punti restano nel motore,
    /// che può ascoltare Cambiata e MontacarichiUsato. I dati li compila MagazzinoQuest nell'editor.
    /// </summary>
    public sealed class AmbienteMagazzino : MonoBehaviour
    {
        [Serializable]
        public sealed class Movimento
        {
            public Transform parte;
            public bool posizione, rotazione, scala;
            public Vector3 chiusa, aperta, rotChiusa, rotAperta;
            public Vector3 scalaChiusa = Vector3.one, scalaAperta = Vector3.one;
            [Tooltip("Lamella di una serranda: sparisce quando entra nel cassonetto")]
            public Renderer lamella;
            public float quotaCassonetto;
            [Tooltip("La parte si ferma se qui c'è il partecipante")]
            public BoxCollider ingombro;
        }

        [Serializable]
        public sealed class Oggetto
        {
            public string nome;
            public Collider[] sensori;
            public Movimento[] movimenti;
            public Renderer schermo;
            public Material acceso, spento;
            public bool iniziale;
            public float secondi = 1;
            [NonSerialized] public bool Aperto;
            [NonSerialized] public float Progresso, UltimoUso = -1;
        }

        [Serializable]
        public sealed class Anta
        {
            public Transform parte;
            public Vector3 chiusa, aperta;
        }

        [Serializable]
        public sealed class Piano
        {
            public Collider chiamata, pulsanteInterno;
            public BoxCollider barriera;
            public Anta[] ante;
            public Renderer indicatore;
            public Material numero;
            public float quota;
        }

        [SerializeField] GestoreScenario gestore;
        public Oggetto[] oggetti;

        [Header("Montacarichi")]
        public Transform vano;
        public Transform cabina;
        public Piano[] piani;
        public Anta[] anteCabina;
        public BoxCollider barrieraCabina;
        public Renderer indicatoreCabina;

        const float DistanzaMassima = 2.2f; // come nella prova di Paola

        enum Stato { Chiuso, Apertura, Aperto, Chiusura, Viaggio, Blocco }

        Stato _stato;
        int _piano, _destinazione;
        float _apertura, _viaggio, _partenzaViaggio;
        bool _aBordo;
        XROrigin _origine;
        CameraClearFlags _sfondo;
        readonly List<CurveInteractionCaster> _raggi = new List<CurveInteractionCaster>();

        /// <summary>Nome dell'oggetto e nuovo stato (true = aperto o acceso).</summary>
        public event Action<string, bool> Cambiata;
        /// <summary>Il partecipante ha chiamato il montacarichi o ne ha premuto un pulsante.</summary>
        public event Action MontacarichiUsato;
        /// <summary>Durante l'incendio la cabina non parte: true quando si blocca al buio, false quando riapre.</summary>
        public event Action<bool> MontacarichiFermo;
        /// <summary>Chi può impedire l'uso di una porta, per esempio finché il collega è dall'altra parte.</summary>
        public Func<Oggetto, bool> PuoUsare;

        Vector3 Piedi => Giocatore.Attuale.Testa.position - Vector3.up * _origine.CameraInOriginSpaceHeight;

        public bool CabinaInViaggio => _stato == Stato.Viaggio;
        public bool CabinaPorteInMoto => _stato == Stato.Apertura || _stato == Stato.Chiusura || _stato == Stato.Blocco && _viaggio < 1.1f;

        void Awake()
        {
            _origine = Giocatore.Attuale.GetComponent<XROrigin>();
            foreach (var o in oggetti)
                foreach (var s in o.sensori)
                    Collega(s, () => Usa(o));
            for (var i = 0; i < piani.Length; i++)
            {
                var n = i;
                Collega(piani[i].chiamata, () => Chiama(n));
                Collega(piani[i].pulsanteInterno, () =>
                {
                    if (InCabina()) Chiama(n);
                });
            }
            gestore.Iniziato += Ripristina;
            LightProbes.TetrahedralizeAsync(); // la scena si aggiunge a un'altra: senza, porte e mani restano senza luce
            Ripristina();
        }

        // I sensori delle porte sono trigger, e i raggi delle mani di norma li ignorano. Vale solo mentre si è qui.
        void OnEnable()
        {
            Raggi(QueryTriggerInteraction.Collide);
            var camera = Giocatore.Attuale.Testa.GetComponent<Camera>();
            _sfondo = camera.clearFlags;
            camera.clearFlags = CameraClearFlags.Skybox; // fuori dalle uscite si vede il cielo
        }

        void OnDisable()
        {
            Raggi(QueryTriggerInteraction.Ignore);
            if (Giocatore.Attuale != null) Giocatore.Attuale.Testa.GetComponent<Camera>().clearFlags = _sfondo;
        }

        void Raggi(QueryTriggerInteraction modo)
        {
            if (_raggi.Count == 0 && Giocatore.Attuale != null)
                _raggi.AddRange(Giocatore.Attuale.GetComponentsInChildren<CurveInteractionCaster>(true));
            foreach (var r in _raggi.Where(r => r != null)) r.raycastTriggerInteraction = modo;
        }

        void OnDestroy()
        {
            gestore.Iniziato -= Ripristina;
        }

        void Collega(Collider sensore, Action azione) =>
            sensore.GetComponent<XRSimpleInteractable>().selectEntered.AddListener(e =>
            {
                if (!gestore.InCorso) return;
                var mano = e.interactorObject.transform.position;
                if (Vector3.Distance(mano, sensore.ClosestPoint(mano)) > DistanzaMassima) gestore.SegnalaLontano();
                else azione();
            });

        public Oggetto Trova(string nome) => oggetti.FirstOrDefault(o => o.nome == nome);

        /// <summary>Apre o chiude una porta, accende o spegne uno schermo.</summary>
        public void Usa(Oggetto o)
        {
            if (_stato == Stato.Viaggio || Time.time - o.UltimoUso < 0.28f) return;
            o.UltimoUso = Time.time;
            if (PuoUsare != null && !PuoUsare(o)) return;
            if (o.schermo != null && _spento != null && _spento(o.schermo.bounds.center)) return;
            o.Aperto = !o.Aperto;
            if (o.movimenti.Length == 0) Applica(o, o.Aperto ? 1 : 0);
            Cambiata?.Invoke(o.nome, o.Aperto);
        }

        /// <summary>Schermi e luci accesi con un tasto: senza tensione si spengono e non si riaccendono.</summary>
        public void TogliTensione(Func<Vector3, bool> spento)
        {
            _spento = spento;
            foreach (var o in oggetti)
                if (o.schermo != null && o.Aperto && spento(o.schermo.bounds.center))
                {
                    o.Aperto = false;
                    Applica(o, 0);
                }
        }

        Func<Vector3, bool> _spento;

        Collider[] _architravi;

        /// <summary>
        /// Le porte sono alte 2,10 m: chi è in piedi ci passa. Il corpo prova però a salire di un gradino prima di ogni
        /// passo e con 50 cm batteva contro l'architrave, fermandosi nel vuoto della porta aperta.
        /// </summary>
        void Passaggi()
        {
            var corpo = Giocatore.Attuale.GetComponentInChildren<CharacterController>();
            if (corpo == null) return;
            corpo.stepOffset = 0.3f;
            _architravi ??= gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Collider>(true)).Where(c =>
            {
                if (c.isTrigger || c is MeshCollider) return false;
                var b = c.bounds;
                var sotto = b.min.y > 4 ? b.min.y - 4.08f : b.min.y;
                return sotto > 1.95f && sotto < 2.7f && Mathf.Min(b.size.x, b.size.z) < 0.2f && Mathf.Max(b.size.x, b.size.z) > 0.6f;
            }).ToArray();
            foreach (var c in _architravi)
                if (c != null && c.enabled && c.gameObject.activeInHierarchy) Physics.IgnoreCollision(corpo, c);
        }

        void Ripristina()
        {
            Passaggi();
            _spento = null;
            foreach (var o in oggetti)
            {
                o.Aperto = o.iniziale;
                o.UltimoUso = -1;
                Applica(o, o.iniziale ? 1 : 0);
            }
            _piano = _destinazione = 0;
            _stato = Stato.Chiuso;
            _apertura = _viaggio = 0;
            _aBordo = false;
            cabina.localPosition = Vector3.zero;
            Porte();
            Indicatori();
        }

        void Update()
        {
            foreach (var o in oggetti)
            {
                var n = Mathf.MoveTowards(o.Progresso, o.Aperto ? 1 : 0, Time.deltaTime / Mathf.Max(0.08f, o.secondi));
                if (Mathf.Approximately(n, o.Progresso)) continue;
                var prima = o.Progresso;
                var addosso = Urto(o);
                Applica(o, n);
                // Chi sta appoggiato alla porta la spinge: si ferma solo l'anta che gli viene contro.
                if (Urto(o) <= addosso + 0.0005f) continue;
                Applica(o, prima);
                // La serranda che scende su qualcuno risale; le ante si fermano e basta.
                if (!o.Aperto && o.movimenti.Any(m => m.lamella != null)) o.Aperto = true;
            }
            Montacarichi();
        }

        static void Applica(Oggetto o, float progresso)
        {
            o.Progresso = progresso;
            var k = Mathf.SmoothStep(0, 1, progresso);
            foreach (var m in o.movimenti)
            {
                if (m.posizione) m.parte.localPosition = Vector3.Lerp(m.chiusa, m.aperta, k);
                if (m.rotazione) m.parte.localRotation = Quaternion.Slerp(Quaternion.Euler(m.rotChiusa), Quaternion.Euler(m.rotAperta), k);
                if (m.scala) m.parte.localScale = Vector3.Lerp(m.scalaChiusa, m.scalaAperta, k);
                if (m.lamella != null) m.lamella.enabled = m.parte.localPosition.y < m.quotaCassonetto;
            }
            if (o.schermo != null) o.schermo.sharedMaterial = o.Aperto ? o.acceso : o.spento;
        }

        /// <summary>Di quanti metri il pezzo che si muove entra nello spazio di chi gioca; 0 se non lo tocca.</summary>
        float Urto(Oggetto o)
        {
            var altezza = Mathf.Max(0.8f, _origine.CameraInOriginSpaceHeight);
            var centro = Piedi + Vector3.up * (altezza / 2);
            var urto = 0f;
            foreach (var m in o.movimenti)
            {
                var c = m.ingombro;
                if (c == null) continue;
                var scala = c.transform.lossyScale;
                var meta = Vector3.Scale(c.size, scala) / 2;
                var p = c.transform.InverseTransformPoint(centro) - c.center;
                if (Mathf.Abs(centro.y - c.transform.TransformPoint(c.center).y) >= altezza / 2 + meta.y) continue;
                urto = Mathf.Max(urto, Mathf.Min(meta.x + 0.32f - Mathf.Abs(p.x) * scala.x, meta.z + 0.32f - Mathf.Abs(p.z) * scala.z));
            }
            return urto;
        }

        // --- Montacarichi ---

        bool InCabina()
        {
            var p = vano.InverseTransformPoint(Piedi);
            return p.x > -0.32f && p.x < 0.49f && Mathf.Abs(p.z) < 0.6f && Mathf.Abs(p.y - cabina.localPosition.y) < 0.3f;
        }

        bool SullaSoglia()
        {
            var p = vano.InverseTransformPoint(Piedi);
            return p.x > -1.03f && p.x < -0.3f && Mathf.Abs(p.z) < 0.94f && Mathf.Abs(p.y - cabina.localPosition.y) < 0.45f;
        }

        public void Chiama(int piano)
        {
            if (_stato == Stato.Viaggio || _stato == Stato.Blocco) return;
            if (gestore.InCorso && gestore.Motore.Percorso != QuestZero.Scenario.MotoreScenario.Controllo)
            {
                if (gestore.Motore.Guidata)
                {
                    gestore.SegnalaErrore("montacarichi-usato"); // con la guida il pulsante non risponde (RF-48)
                    return;
                }
                _stato = Stato.Blocco;
                _viaggio = 0;
                MontacarichiFermo?.Invoke(true);
                return;
            }
            MontacarichiUsato?.Invoke();
            _destinazione = SullaSoglia() ? _piano : piano;
            _stato = _destinazione == _piano ? Stato.Apertura : Stato.Chiusura;
        }

        void Montacarichi()
        {
            switch (_stato)
            {
                case Stato.Chiuso: return;
                case Stato.Apertura:
                    _apertura = Mathf.MoveTowards(_apertura, 1, Time.deltaTime / 1.1f);
                    if (_apertura >= 1) _stato = Stato.Aperto;
                    break;
                case Stato.Aperto:
                    if (!_aBordo) return;
                    _aBordo = false;
                    Giocatore.Attuale.PuoMuoversi = true;
                    return;
                case Stato.Chiusura:
                    if (SullaSoglia())
                    {
                        _destinazione = _piano;
                        _stato = Stato.Apertura;
                        break;
                    }
                    _apertura = Mathf.MoveTowards(_apertura, 0, Time.deltaTime / 1.1f);
                    if (_apertura > 0) break;
                    _aBordo = InCabina();
                    if (_aBordo) Giocatore.Attuale.PuoMuoversi = false;
                    _viaggio = 0;
                    _partenzaViaggio = cabina.localPosition.y;
                    _stato = Stato.Viaggio;
                    break;
                case Stato.Blocco: // si chiude, resta al buio con il fumo, poi riapre allo stesso piano
                    _viaggio += Time.deltaTime;
                    if (!SullaSoglia()) _apertura = Mathf.MoveTowards(_apertura, 0, Time.deltaTime / 1.1f);
                    if (_viaggio < 5) break;
                    _stato = Stato.Apertura;
                    MontacarichiFermo?.Invoke(false);
                    break;
                case Stato.Viaggio:
                    _viaggio = Mathf.MoveTowards(_viaggio, 1, Time.deltaTime / 4);
                    var prima = cabina.position;
                    cabina.localPosition = Vector3.up * Mathf.Lerp(_partenzaViaggio, piani[_destinazione].quota, Mathf.SmoothStep(0, 1, _viaggio));
                    if (_aBordo) _origine.MoveCameraToWorldLocation(Giocatore.Attuale.Testa.position + cabina.position - prima);
                    if (_viaggio < 1) break;
                    _piano = _destinazione;
                    _stato = Stato.Apertura;
                    Indicatori();
                    break;
            }
            Porte();
        }

        void Porte()
        {
            for (var i = 0; i < piani.Length; i++)
            {
                var a = i == _piano && _stato != Stato.Viaggio ? _apertura : 0;
                Posa(piani[i].ante, a);
                piani[i].barriera.enabled = a < 0.98f;
            }
            var cab = _stato == Stato.Viaggio ? 0 : _apertura;
            Posa(anteCabina, cab);
            barrieraCabina.enabled = cab < 0.98f;
        }

        static void Posa(Anta[] ante, float k)
        {
            foreach (var a in ante) a.parte.localPosition = Vector3.Lerp(a.chiusa, a.aperta, Mathf.SmoothStep(0, 1, k));
        }

        void Indicatori()
        {
            foreach (var p in piani) p.indicatore.sharedMaterial = piani[_piano].numero;
            indicatoreCabina.sharedMaterial = piani[_piano].numero;
        }
    }
}

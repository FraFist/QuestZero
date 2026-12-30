using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace QuestZero.Vr
{
    /// <summary>
    /// Per giocare dal PC senza visore, con mouse e tastiera: serve a provare e a far vedere lo scenario. Usa gli stessi
    /// oggetti e gli stessi gesti del visore. Parte da solo quando non c'è un visore collegato; sul Quest non esiste.
    /// </summary>
    public sealed class ComandiPc : MonoBehaviour
    {
        const float Occhi = 1.65f, Abbassato = 0.95f, Braccio = 2.8f;

        Giocatore _g;
        CharacterController _corpo;
        XRInteractionManager _regista;
        XRDirectInteractor _mano, _altra;
        XRGrabInteractable _preso;
        Transform _sinistra, _destra, _tocco;
        Button _sotto;
        float _giro, _alza, _alto = Occhi;
        bool _telefono, _preme, _libero, _nascosto, _occupato;
        GUIStyle _stile;

        /// <summary>Si sta giocando da PC, senza visore.</summary>
        public static bool Attivo { get; private set; }

        public const string Aiuto = "<b>Comandi</b>\nMouse: ti guardi intorno     W A S D: cammini     Shift: più svelto     C: ti abbassi\n" +
            "Clic: premi, apri, prendi, lasci, tocchi il collega\n" +
            "T: telefono     R: togli la sicura     Clic tenuto: spruzzi     G: lasci\nNaspo: clic sulla lancia, poi clic sulla valvola\nP: interrompi la partita";

        public bool InMano => _preso != null && _preso.isSelected;

        /// <summary>Prove automatiche: senza mouse, guarda verso un punto.</summary>
        public void Guarda(Vector3 punto)
        {
            var v = Quaternion.LookRotation(punto - _g.Testa.position).eulerAngles;
            _giro = v.y;
            _alza = Mathf.DeltaAngle(0, v.x);
            Testa();
            Mano();
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Parti()
        {
            if (!Application.isBatchMode) DontDestroyOnLoad(new GameObject("Avvio da PC", typeof(AvvioDaPc)));
        }
#endif

        sealed class AvvioDaPc : MonoBehaviour
        {
            IEnumerator Start()
            {
                yield return new WaitForSecondsRealtime(1); // il visore, se c'è, ha il tempo di presentarsi
                while (Giocatore.Attuale == null) yield return null;
                if (!XRSettings.isDeviceActive) Giocatore.Attuale.gameObject.AddComponent<ComandiPc>();
                Destroy(gameObject);
            }
        }

        void Awake()
        {
            Attivo = true;
            QualitySettings.vSyncCount = 1; // sui portatili la ventola ringrazia
            _g = GetComponent<Giocatore>();
            _corpo = GetComponentInChildren<CharacterController>();
            _regista = FindFirstObjectByType<XRInteractionManager>();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null && t.name.StartsWith("XR Interaction Simulator")).ToArray())
                Destroy(t.gameObject); // muoverebbe le stesse mani
            foreach (var d in GetComponentsInChildren<TrackedPoseDriver>(true))
            {
                d.enabled = false;
                if (d.name.Contains("Left")) _sinistra = d.transform;
                else if (d.name.Contains("Right")) _destra = d.transform;
            }
            _mano = Nuova("Mano dal PC");
            _altra = Nuova("Altra mano dal PC");
            _tocco = new GameObject("Tocco dal PC").transform;
            _tocco.SetParent(transform, false);
            Riparti();
            _g.Spostato += Riparti;
            if (AutoProva.Argomento("-autoprova") != null) gameObject.AddComponent<AutoProva>();
            Testa(); // senza visore la testa parte da terra: il pannello d'ingresso torna davanti agli occhi
            var ingresso = FindFirstObjectByType<Ingresso>();
            if (ingresso == null) return;
            ingresso.Ricentra(_g.Testa);
            _ingresso = ingresso;
            foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) // sta fuori dal pannello
                if (t.text.StartsWith("Tasto B o Y")) t.gameObject.SetActive(false);
            ingresso.CodiceCompleto += _ => _conCodice = true;
            ingresso.Riprendi += () => _conCodice = true;
            ingresso.Prova += () => _conCodice = false;
        }

        void Riparti()
        {
            _giro = _g.Testa.eulerAngles.y;
            _alza = 0;
        }

        void OnDestroy()
        {
            Attivo = false;
            _g.Spostato -= Riparti;
            Giocatore.ManiDiProva.Remove(_tocco);
        }

        XRDirectInteractor Nuova(string nome)
        {
            var o = new GameObject(nome);
            o.transform.SetParent(transform, false);
            o.AddComponent<SphereCollider>().isTrigger = true;
            o.GetComponent<SphereCollider>().radius = 0.01f;
            return o.AddComponent<XRDirectInteractor>();
        }

        // --- Ogni fotogramma ---

        void Update()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || m == null) return;
            if (_telefono && !InMano) MettiViaTelefono(); // la telefonata è finita
            if (!ScriviCodice(k)) ScegliFuoco(k);
            if (k.escapeKey.wasPressedThisFrame) _libero = !_libero;
            if (k.hKey.wasPressedThisFrame) _nascosto = !_nascosto;
            var fermo = _libero || _telefono;
            Cursor.lockState = fermo ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = fermo;

            if (!fermo)
            {
                var d = m.delta.ReadValue() * 0.09f;
                _giro += d.x;
                _alza = Mathf.Clamp(_alza - d.y, -80, 80);
            }
            _alto = Mathf.MoveTowards(_alto, k.cKey.isPressed || k.leftCtrlKey.isPressed ? Abbassato : Occhi, Time.deltaTime * 2.5f);
            Testa();

            var passo = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            Cammina(passo, k.leftShiftKey.isPressed);
            Mano();

            var raggio = Raggio(fermo ? m.position.ReadValue() : (Vector2?)null);
            Evidenzia(raggio);
            if (m.leftButton.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
            {
                if (_libero && _sotto == null) _libero = false;
                else if (!k.eKey.wasPressedThisFrame && Spruzzando(raggio)) _sinistroSpruzza = true;
                else Clic(raggio);
            }
            if (!m.leftButton.isPressed || !InMano) _sinistroSpruzza = false;
            if (k.gKey.wasPressedThisFrame && InMano && !_telefono && !_occupato) Lascia();
            if (k.tKey.wasPressedThisFrame) PrendiTelefono();
            if (k.rKey.wasPressedThisFrame) TogliSicura();
            if (k.fKey.wasPressedThisFrame) PremiPolso();
            if (k.pKey.wasPressedThisFrame && _gestore != null) _gestore.Interrompi(); // sempre disponibile (RNF-16)
            Spruzza(m.rightButton.isPressed || _sinistroSpruzza || TieniPremuto);
        }

        bool _sinistroSpruzza;
        XRGrabInteractable _forma;
        float _grande;
        bool _piatto;
        Vector3 _scarto;

        /// <summary>Controllo automatico del programma: la leva tenuta senza mouse.</summary>
        public bool TieniPremuto { get; set; }

        /// <summary>Estintore o naspo in mano: null se non c'è.</summary>
        Erogatore Getto => InMano && !_telefono ? _preso.GetComponentInParent<Erogatore>() : null;

        PresaFissa Sicura => InMano ? _preso.GetComponentsInChildren<PresaFissa>().FirstOrDefault(x => x.name == "Spina" && x.isActiveAndEnabled) : null;

        /// <summary>Con estintore o naspo in mano il clic sinistro spruzza, a meno di avere davanti una cosa da usare lontano dal fuoco.</summary>
        bool Spruzzando(Ray raggio)
        {
            if (Getto == null || _occupato) return false;
            Evidenzia(raggio);
            if (_sotto != null) return false;
            var fuoco = FuocoVr.Attuale;
            if (fuoco != null && fuoco.Visibile && Vector3.Distance(Mira(), fuoco.transform.position) < 1.5f) return true;
            return Cerca(raggio, out _, out var collega) == null && collega == null;
        }

        static readonly string[] Fuochi = { "ciabatta", "cartone", "scaffalatura", "solvente", "quadro elettrico" };

        /// <summary>Prima di iniziare, i tasti da 1 a 5 scelgono che cosa brucia: con il visore lo decide la sessione.</summary>
        void ScegliFuoco(Keyboard k)
        {
            _gestore = _gestore != null ? _gestore : FindFirstObjectByType<GestoreScenario>();
            if (!Scelta) return;
            for (var i = 0; i < Fuochi.Length && i < _gestore.Scenario.Situazioni.Count; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame) _gestore.ScegliSituazione(_gestore.Scenario.Situazioni[i].Id);
        }

        bool ScriviCodice(Keyboard k)
        {
            if (_ingresso == null) return false;
            for (var i = 0; i < 10; i++)
                if ((k[i == 0 ? Key.Digit0 : Key.Digit1 + i - 1].wasPressedThisFrame || k[Key.Numpad0 + i].wasPressedThisFrame) && _ingresso.Tasto(i)) return true;
            return k.backspaceKey.wasPressedThisFrame && _ingresso.Tasto(-1);
        }

        /// <summary>Chiede aiuto o chiude la scheda di una fase: il pulsante sul polso segue lo sguardo e non si può puntare.</summary>
        void PremiPolso()
        {
            if (_gestore != null && _gestore.InPausa)
            {
                _gestore.Guida.Continua();
                return;
            }
            var guida = FindFirstObjectByType<GuidaScena>();
            if (guida != null && guida.Pulsante.isActiveAndEnabled) guida.Pulsante.onClick.Invoke();
        }

        Ingresso _ingresso;
        bool _conCodice; // allora che cosa brucia lo decide il formatore
        GestoreScenario _gestore;
        bool Scelta => !_conCodice && _gestore != null && _gestore.Scenario != null && !_gestore.InCorso;

        void Testa()
        {
            var t = _g.Testa;
            t.rotation = Quaternion.Euler(_alza, _giro, 0);
            t.position = new Vector3(t.position.x, transform.position.y + _alto, t.position.z);
        }

        public void Cammina(Vector2 passo, bool svelto)
        {
            if (_corpo == null || !_g.PuoMuoversi) return;
            var v = Quaternion.Euler(0, _giro, 0) * new Vector3(passo.x, 0, passo.y).normalized * (svelto ? 2.4f : 1.7f);
            if (_corpo.enabled) _corpo.Move((v + Vector3.down * 2) * Time.deltaTime);
        }

        Ray Raggio(Vector2? schermo) => schermo is Vector2 p
            ? _g.Testa.GetComponent<Camera>().ScreenPointToRay(p)
            : new Ray(_g.Testa.position, _g.Testa.forward);

        /// <summary>La mano a riposo; con un getto punta dove si guarda.</summary>
        void Mano()
        {
            var t = _g.Testa;
            Cintura();
            if (_sinistra != null) _sinistra.SetPositionAndRotation(t.TransformPoint(-0.24f, -0.26f, 0.5f), t.rotation);
            if (_destra != null) _destra.SetPositionAndRotation(t.TransformPoint(0.24f, -0.3f, 0.45f), t.rotation);
            if (_occupato) return;
            var o = _mano.transform;
            if (_telefono)
            {
                o.SetPositionAndRotation(t.TransformPoint(0, -0.12f, 0.36f), t.rotation * Quaternion.Euler(-10, 0, 0));
                return;
            }
            if (InMano && _preso.GetComponentInParent<Erogatore>() != null)
            {
                // In basso a destra, abbastanza avanti da vederlo.
                o.position = t.TransformPoint(0.27f, -0.2f, 0.62f);
                o.LookAt(Mira());
            }
            else if (InMano)
            {
                // Il centro dell'oggetto sta in basso a destra; più è grande, più sta lontano. Il mirino resta libero.
                if (_forma != _preso)
                {
                    _forma = _preso;
                    var b = _preso.GetComponent<Collider>() is Collider c ? c.bounds : new Bounds(_preso.transform.position, Vector3.one * 0.1f);
                    _grande = Mathf.Max(b.size.x, b.size.y, b.size.z);
                    var c3 = _preso.GetComponent<BoxCollider>();
                    _piatto = c3 != null && c3.size.z < 0.05f && c3.size.x > 0.15f && c3.size.y > 0.15f;
                    _scarto = Quaternion.Inverse(o.rotation) * (b.center - o.position);
                    if (_scarto.magnitude > 0.6f) _scarto = Vector3.zero;
                }
                // Un foglio si tiene davanti a sé e si legge; una scatola resta dritta.
                var giro = _piatto ? t.rotation * Quaternion.Euler(15, 0, 0) : Quaternion.Euler(0, _giro, 0);
                var posto = _piatto ? t.TransformPoint(0.26f, -0.16f, 0.55f)
                    : t.TransformPoint(0.2f + _grande * 0.12f, -0.17f - _grande * 0.42f, 0.5f + _grande * 0.6f);
                o.SetPositionAndRotation(posto - giro * _scarto, giro);
            }
            else o.SetPositionAndRotation(t.TransformPoint(0.05f, -0.3f, 0.65f), Quaternion.Euler(0, _giro, 0));
        }

        /// <summary>Con mouse e tastiera il telefono si prende con T: appeso alla cintura coprirebbe quello che si ha davanti.</summary>
        void Cintura()
        {
            _tel = _tel != null ? _tel : FindFirstObjectByType<Telefono>();
            if (_tel == null) return;
            var visibile = _telefono || _gestore != null && _gestore.Cartello?.Evidenzia == "telefono";
            foreach (var r in _tel.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = !visibile;
            foreach (var c in _tel.GetComponentsInChildren<Canvas>()) c.enabled = visibile;
        }

        Telefono _tel;

        Vector3 Mira()
        {
            var r = Raggio(null);
            foreach (var h in Physics.RaycastAll(r, 9, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.distance > 0.8f && !Mio(h.collider)) return h.point;
            return r.GetPoint(9);
        }

        bool Mio(Collider c) => c.transform.IsChildOf(transform) || InMano && c.transform.IsChildOf(_preso.transform);

        // --- Gesti ---

        /// <summary>Pulsante, oggetto da usare o da prendere, collega da toccare. Con qualcosa in mano, lo lascia.</summary>
        public void Clic() => Clic(Raggio(null));

        void Clic(Ray raggio)
        {
            Evidenzia(raggio);
            if (_sotto != null)
            {
                _sotto.onClick.Invoke();
                return;
            }
            if (_telefono || _occupato) return;
            var o = Cerca(raggio, out var dove, out var collega);
            if (collega != null) StartCoroutine(Tocca(collega));
            else if (o is XRGrabInteractable presa)
            {
                if (InMano) Lascia();
                Prendi(presa, dove);
            }
            else if (o != null) StartCoroutine(Usa(o, dove));
            else if (InMano) StartCoroutine(Porgi());
        }

        XRBaseInteractable Cerca(Ray r, out Vector3 dove, out Collega collega)
        {
            dove = default;
            collega = null;
            var fermo = dove;
            // Prima quello che sta proprio al centro, poi con un po' di tolleranza per le cose piccole.
            foreach (var largo in new[] { 0, 0.09f })
            {
                var colpi = largo == 0 ? Physics.RaycastAll(r, Braccio, ~0, QueryTriggerInteraction.Collide)
                    : Physics.SphereCastAll(r, largo, Braccio, ~0, QueryTriggerInteraction.Collide);
                XRBaseInteractable primo = null;
                var limite = Braccio;
                foreach (var h in colpi.OrderBy(h => h.distance))
                {
                    if (h.distance > limite) break;
                    if (Mio(h.collider)) continue;
                    var chi = h.collider.GetComponentInParent<Collega>();
                    if (chi != null && chi.Calmo) continue; // ti segue: non deve coprire porte e pulsanti
                    if (primo != null)
                    {
                        // Appena dietro c'è una cosa da prendere, come il cuneo sotto la porta: vince lei.
                        var dietro = h.collider.GetComponentInParent<XRGrabInteractable>();
                        if (dietro == null || !dietro.isActiveAndEnabled || !dietro.colliders.Contains(h.collider)) continue;
                        dove = h.distance > 0 ? h.point : h.collider.ClosestPoint(r.origin);
                        return dietro;
                    }
                    dove = h.distance > 0 ? h.point : h.collider.ClosestPoint(r.origin);
                    collega = chi;
                    if (collega != null) return null;
                    var o = h.collider.GetComponentsInParent<XRBaseInteractable>().FirstOrDefault(x => x.isActiveAndEnabled && x.colliders.Contains(h.collider));
                    if (o is XRGrabInteractable) return o;
                    if (o != null)
                    {
                        primo = o;
                        fermo = dove;
                        limite = Mathf.Min(Braccio, h.distance + 0.45f);
                        continue;
                    }
                    if (!h.collider.isTrigger && largo == 0) break;
                }
                if (primo != null)
                {
                    dove = fermo;
                    return primo;
                }
            }
            dove = default;
            collega = null;
            return null;
        }

        void Prendi(XRGrabInteractable presa, Vector3 dove)
        {
            _mano.transform.position = dove;
            if (!presa.IsSelectableBy((IXRSelectInteractor)_mano)) return;
            _regista.SelectEnter((IXRSelectInteractor)_mano, (IXRSelectInteractable)presa);
            _preso = presa;
        }

        IEnumerator Usa(XRBaseInteractable o, Vector3 dove)
        {
            _altra.transform.position = dove;
            _regista.SelectEnter((IXRSelectInteractor)_altra, (IXRSelectInteractable)o);
            yield return null;
            if (o != null && o.isSelected) _regista.SelectExit((IXRSelectInteractor)_altra, (IXRSelectInteractable)o);
        }

        IEnumerator Tocca(Collega c)
        {
            var fine = Time.time + 1.2f;
            if (!Giocatore.ManiDiProva.Contains(_tocco)) Giocatore.ManiDiProva.Add(_tocco);
            while (Time.time < fine && !c.Calmo)
            {
                _tocco.position = c.Spalla + Vector3.up * 0.05f;
                yield return null;
            }
            Giocatore.ManiDiProva.Remove(_tocco);
        }

        /// <summary>Lascia ciò che ha in mano; vicino al caposquadra glielo porge.</summary>
        IEnumerator Porgi()
        {
            var r = FindFirstObjectByType<PuntoRaccolta>();
            if (r != null && r.Arrivati && Vector3.Distance(r.Mano.position, _g.Testa.position) < 2.6f)
            {
                _occupato = true;
                _mano.transform.position = r.Mano.position;
                yield return new WaitForSeconds(0.15f);
                _occupato = false;
            }
            Lascia();
        }

        /// <summary>Prove automatiche: prende proprio questa cosa, dovunque sia.</summary>
        public void Impugna(XRGrabInteractable presa)
        {
            if (InMano) Lascia();
            Prendi(presa, (presa.attachTransform != null ? presa.attachTransform : presa.transform).position);
        }

        public void Lascia()
        {
            Spruzza(false);
            if (InMano) _regista.SelectExit((IXRSelectInteractor)_mano, (IXRSelectInteractable)_preso);
            _preso = _forma = null;
        }

        public void PrendiTelefono()
        {
            if (_telefono)
            {
                Lascia();
                MettiViaTelefono();
                return;
            }
            var t = FindFirstObjectByType<Telefono>();
            var presa = t == null ? null : t.GetComponentInChildren<PresaVicina>();
            if (presa == null || !presa.isActiveAndEnabled) return;
            if (InMano) Lascia();
            Prendi(presa, presa.attachTransform.position);
            _telefono = InMano;
            if (_telefono) _alza = Mathf.Clamp(_alza, -10, 25);
        }

        void MettiViaTelefono()
        {
            _telefono = false;
            _preso = null;
        }

        /// <summary>Spina dell'estintore in mano.</summary>
        public void TogliSicura()
        {
            if (!InMano) return;
            var spina = Sicura;
            if (spina != null) StartCoroutine(Usa(spina, spina.transform.position));
        }

        public void Spruzza(bool preme)
        {
            if (preme == _preme || preme && (!InMano || _telefono)) return;
            _preme = preme;
            if (_preso == null) return;
            if (preme) _preso.activated.Invoke(new ActivateEventArgs { interactorObject = _mano, interactableObject = _preso });
            else _preso.deactivated.Invoke(new DeactivateEventArgs { interactorObject = _mano, interactableObject = _preso });
        }

        // --- Pulsanti dei pannelli e del telefono ---

        void Evidenzia(Ray r)
        {
            Button trovato = null;
            var vicino = 6f;
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!b.IsInteractable() || _telefono && !b.transform.IsChildOf(_preso.transform)) continue;
                var rt = (RectTransform)b.transform;
                if (!new Plane(rt.forward, rt.position).Raycast(r, out var d) || d > vicino) continue;
                if (!rt.rect.Contains(rt.InverseTransformPoint(r.GetPoint(d)))) continue;
                vicino = d;
                trovato = b;
            }
            if (trovato == _sotto) return;
            var e = new PointerEventData(EventSystem.current);
            if (_sotto != null) ExecuteEvents.Execute(_sotto.gameObject, e, ExecuteEvents.pointerExitHandler);
            _sotto = trovato;
            if (_sotto != null) ExecuteEvents.Execute(_sotto.gameObject, e, ExecuteEvents.pointerEnterHandler);
        }

        const string Elenco = "<b>Comandi da PC</b>\nMouse: guardati intorno\nW A S D: cammina\nShift: cammina svelto\nC: abbassati (tienilo premuto)\n" +
            "Clic o E: premi, apri, prendi, lascia,\n   tocca la spalla del collega\nT: prendi o metti via il telefono\nR: togli la sicura all'estintore\n" +
            "Estintore o naspo in mano:\n   tieni premuto il clic per spruzzare\nG: lascia quello che hai in mano\nNaspo: clic sulla lancia, clic sulla valvola,\n   cammina e spruzza\nF: chiedi aiuto (con la guida)\n" +
            "P: interrompi la partita\nEsc: libera il mouse\nF1: rivedi i comandi    H: nascondi la riga\nAlt+F4: esci";

        GUIStyle _elenco;

        /// <summary>Partita guidata: fase e passi in alto a sinistra, come sul polso con il visore.</summary>
        void Promemoria()
        {
            var testo = _gestore.Guida?.Promemoria;
            if (testo == null) return;
            if (_gestore.Guida.Pulsante is string aiuto) testo += $"\n\nF: {aiuto}";
            _elenco ??= new GUIStyle(_stile) { alignment = TextAnchor.UpperLeft, richText = true };
            var alto = _elenco.CalcHeight(new GUIContent(testo), 320);
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(new Rect(12, 12, 344, alto + 16), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(24, 20, 320, alto), testo, _elenco);
        }

        void OnGUI()
        {
            _stile ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.LowerCenter, normal = { textColor = Color.white } };
            if (!_libero && !_telefono)
            {
                GUI.color = _sotto != null ? Color.green : new Color(1, 1, 1, 0.8f);
                GUI.DrawTexture(new Rect(Screen.width / 2f - 2, Screen.height / 2f - 2, 4, 4), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            if (_nascosto) return;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Max(0.8f, Screen.height / 900f));
            var largo = Screen.width / GUI.matrix.m00;
            var alto = Screen.height / GUI.matrix.m00;
            if (_gestore == null || !_gestore.InCorso || Keyboard.current != null && Keyboard.current.f1Key.isPressed)
            {
                _elenco ??= new GUIStyle(_stile) { alignment = TextAnchor.UpperLeft, richText = true };
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(new Rect(12, 12, 340, 418), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(24, 20, 320, 406), Elenco, _elenco);
            }
            else Promemoria();
            if (Scelta)
            {
                var quale = 0;
                for (var i = 0; i < _gestore.Scenario.Situazioni.Count; i++) if (_gestore.Scenario.Situazioni[i] == _gestore.Situazione) quale = i;
                GUI.Label(new Rect(10, alto - 66, largo - 20, 26), "Che cosa brucia (tasti 1-5): " +
                    string.Join("   ", Fuochi.Select((f, i) => i == quale ? $"[{i + 1} {f.ToUpper()}]" : $"{i + 1} {f}")), _stile);
            }
            var testo = _telefono ? "Mouse: tocca i tasti del telefono    T: metti via il telefono"
                : _libero ? "Clic: torna al gioco    Alt+F4: esci"
                : Getto != null ? (Sicura != null ? "R: togli la sicura    " : "Tieni premuto il clic: spruzza    ") + "G: lascia    C: abbassati    E: usa    F1: tutti i comandi"
                : InMano ? "Clic o G: lascia    WASD: cammina    F1: tutti i comandi"
                : "WASD: cammina    Clic: usa, prendi, tocca    C: abbassati    T: telefono    P: interrompi    F1: tutti i comandi";
            var riga = new Rect(10, alto - 34, largo - 20, 26);
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(new Rect(0, alto - 38, largo, 38), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(riga, testo, _stile);
        }
    }
}

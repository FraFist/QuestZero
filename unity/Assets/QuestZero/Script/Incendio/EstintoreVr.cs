using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace QuestZero.Vr
{
    /// <summary>
    /// Estintore portatile, uguale per polvere, CO2 e schiuma. Una mano lo impugna (tasto laterale), l'altra sfila la
    /// spina e può dirigere la lancia; il grilletto della mano che lo tiene preme la leva. Con una mano sola la lancia
    /// guarda avanti, come la mano.
    /// </summary>
    public sealed class EstintoreVr : ParteIncendio
    {
        [SerializeField] Erogatore erogatore;
        [SerializeField] PresaVicina presa;
        [SerializeField] PresaFissa presaSpina;
        [SerializeField] PresaFissa presaLancia;

        [Header("Parti del modello")]
        [SerializeField] Transform spina;
        [Tooltip("Verso in cui si sfila, in coordinate del modello")]
        [SerializeField] Vector3 asseSpina = Vector3.back;
        [Tooltip("Sigillo che si rompe con la spina; può mancare")]
        [SerializeField] GameObject sigillo;
        [SerializeField] Transform leva;
        [SerializeField] Vector3 levaPremuta = new Vector3(0, 0, -14);
        [SerializeField] Transform lancia;
        [Tooltip("Ago del manometro; la CO2 non ce l'ha")]
        [SerializeField] Transform ago;
        [SerializeField] Vector3 agoScarico = new Vector3(0, 0, 110);
        [Tooltip("Tubo rigido del modello, nascosto quando si disegna quello flessibile")]
        [SerializeField] GameObject tuboFermo;

        [Header("Tubo flessibile")]
        [SerializeField] TuboFlessibile tubo;
        [SerializeField] Transform attaccoTubo;
        [SerializeField] float lunghezzaTubo = 0.55f;

        [SerializeField] AudioClip suonoSpina;

        static readonly Dictionary<string, EstintoreVr> Ultimo = new Dictionary<string, EstintoreVr>();

        AudioSource _suono;
        Rigidbody _corpo;
        Transform _padre;
        Vector3 _posto, _spinaPosto, _lanciaPosto;
        Quaternion _giro, _spinaGiro, _lanciaGiro, _levaGiro, _agoGiro;
        Transform _spinaPadre;
        IXRSelectInteractor _mano, _manoLancia;
        bool _pronto, _spinaTolta, _premuta;
        float _cade, _velocitaCaduta, _pavimento;

        public bool InMano => _mano != null;
        public bool SpinaTolta => _spinaTolta;
        public string Agente => erogatore.Agente;
        public Transform Spina => spina;
        /// <summary>Non è più sul suo supporto.</summary>
        public bool Mosso => _mano != null || !_corpo.isKinematic || _appoggiato;

        bool _appoggiato;

        /// <summary>«Fallo per me»: arriva davanti a chi gioca, in piedi, pronto da prendere.</summary>
        public void Appoggia(Vector3 dove)
        {
            if (_mano != null) return;
            _corpo.isKinematic = true;
            _appoggiato = true;
            transform.SetPositionAndRotation(dove, _padre.rotation * _giro);
        }

        /// <summary>«Fallo per me»: la spina esce da sola.</summary>
        public void SpinaDaSola() => Sfila(_mano);

        void Awake()
        {
            _corpo = GetComponent<Rigidbody>();
            _padre = transform.parent;
            _posto = transform.localPosition;
            _giro = transform.localRotation;
            _spinaPadre = spina.parent;
            _spinaPosto = spina.localPosition;
            _spinaGiro = spina.localRotation;
            _lanciaPosto = lancia.localPosition;
            _lanciaGiro = lancia.localRotation;
            _levaGiro = leva.localRotation;
            if (ago != null) _agoGiro = ago.localRotation;
            _suono = Particelle.Suono(transform, suonoSpina, false);

            presa.selectEntered.AddListener(Preso);
            presa.selectExited.AddListener(Lasciato);
            presa.activated.AddListener(Premi);
            presa.deactivated.AddListener(_ => _premuta = false);
            presaSpina.selectEntered.AddListener(TogliSpina);
            presaLancia.selectEntered.AddListener(a => _manoLancia = a.interactorObject);
            presaLancia.selectExited.AddListener(_ => _manoLancia = null);
            _pronto = true;
            Ripristina();
        }

        protected override void Ripristina()
        {
            if (!_pronto) return;
            if (_mano == null)
            {
                _corpo.isKinematic = true; // appeso alla sua staffa finché non lo si prende
                transform.SetParent(_padre, false);
                transform.localPosition = _posto;
                transform.localRotation = _giro;
            }
            spina.gameObject.SetActive(true);
            spina.SetParent(_spinaPadre, false);
            spina.localPosition = _spinaPosto;
            spina.localRotation = _spinaGiro;
            if (sigillo != null) sigillo.SetActive(true);
            _spinaTolta = _premuta = _appoggiato = false;
            _cade = 0;
            presa.enabled = true;
            presaSpina.enabled = true;
            erogatore.Ripristina();
            Ultimo.Remove(erogatore.Agente);
            LanciaAPosto();
            Disegna();
        }

        protected override void Fine()
        {
            _premuta = false;
            erogatore.Aperto = false;
            presa.enabled = false; // cade di mano: davanti c'è il pannello del risultato
        }

        void Preso(SelectEnterEventArgs a)
        {
            _mano = a.interactorObject;
            Prese.NonSpinge(presa);
            Prese.NonSpinge(presaLancia);
            // Nel motore la carica è una per tipo: un estintore mai usato riparte da pieno.
            if (!Ultimo.TryGetValue(erogatore.Agente, out var prima) || prima != this)
            {
                if (prima != null && !erogatore.Scarico && erogatore.Carica >= 1)
                    Incendio.Logica?.NuovoEstintore(erogatore.Agente);
                Ultimo[erogatore.Agente] = this;
            }
            Incendio.Completa("raggiungere-estintore");
        }

        void Lasciato(SelectExitEventArgs _)
        {
            _mano = null;
            _premuta = false;
            _corpo.isKinematic = false; // cade a terra
        }

        void Premi(ActivateEventArgs a)
        {
            if (_spinaTolta) _premuta = true;
            else Prese.Vibra(_mano, 0.2f, 0.05f); // la spina blocca la leva
        }

        void TogliSpina(SelectEnterEventArgs a) => Sfila(a.interactorObject);

        void Sfila(IXRSelectInteractor mano)
        {
            if (_spinaTolta) return;
            _spinaTolta = true;
            presaSpina.enabled = false;
            if (sigillo != null) sigillo.SetActive(false);
            spina.position += transform.TransformDirection(asseSpina) * 0.05f;
            spina.SetParent(_padre, true);
            _cade = 4;
            _velocitaCaduta = 0;
            _pavimento = Giocatore.Attuale != null ? Giocatore.Attuale.transform.position.y + 0.01f : Physics.Raycast(spina.position + transform.TransformDirection(asseSpina) * 0.15f, Vector3.down,
                out var terra, 3, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? terra.point.y + 0.01f : spina.position.y - 1;
            _suono.PlayOneShot(suonoSpina);
            Prese.Vibra(mano, 0.5f, 0.08f);
            Incendio.Completa("preparare-mezzo");
        }

        void LateUpdate() // dopo che le mani si sono mosse
        {
            CadutaSpina();
            Riferisci();
            erogatore.Aperto = _premuta && _mano != null && _spinaTolta;
            if (erogatore.StaErogando) Prese.Vibra(_mano, 0.15f, 0.05f);
            PuntaLancia();
            Disegna();
        }

        /// <summary>Preso durante il giro: il motore lo sa appena scoppia l'incendio.</summary>
        void Riferisci()
        {
            var m = Incendio.Gestore != null ? Incendio.Gestore.Motore : null;
            if (_mano == null || m == null || !Incendio.Gestore.InCorso || m.Percorso == Scenario.MotoreScenario.Controllo) return;
            if (!m.Completato("raggiungere-estintore")) Incendio.Completa("raggiungere-estintore");
            if (_spinaTolta && !m.Completato("preparare-mezzo")) Incendio.Completa("preparare-mezzo");
        }

        void CadutaSpina()
        {
            if (_cade <= 0) return;
            _cade -= Time.deltaTime;
            _velocitaCaduta += 9.81f * Time.deltaTime;
            var p = spina.position;
            p.y = Mathf.Max(_pavimento, p.y - _velocitaCaduta * Time.deltaTime);
            spina.position = p;
            if (_cade <= 0) spina.gameObject.SetActive(false);
        }

        void PuntaLancia()
        {
            if (_mano == null || !_spinaTolta && _manoLancia == null)
            {
                LanciaAPosto();
                return;
            }
            var ugello = erogatore.Ugello;
            var fronte = presa.attachTransform.forward; // la manopola non guarda come l'etichetta
            if (_manoLancia == null)
            {
                lancia.localPosition = _lanciaPosto;
                Gira(ugello, fronte);
                return;
            }
            // Nell'altra mano: la lancia segue il controller, senza allontanarsi più del tubo.
            var mano = _manoLancia.transform;
            Gira(ugello, mano.forward);
            var arrivo = mano.position - (presaLancia.transform.position - lancia.position);
            var tratto = arrivo - attaccoTubo.position;
            lancia.position = attaccoTubo.position + Vector3.ClampMagnitude(tratto, lunghezzaTubo * 0.95f);
        }

        void Gira(Transform ugello, Vector3 verso) =>
            lancia.rotation = Quaternion.FromToRotation(ugello.forward, verso) * lancia.rotation;

        void LanciaAPosto()
        {
            lancia.localPosition = _lanciaPosto;
            lancia.localRotation = _lanciaGiro;
        }

        void Disegna()
        {
            var premuta = _premuta && _spinaTolta;
            leva.localRotation = premuta ? _levaGiro * Quaternion.Euler(levaPremuta) : _levaGiro;
            if (ago != null) ago.localRotation = _agoGiro * Quaternion.Euler(agoScarico * (1 - erogatore.Carica));
            // Fermo si vede il tubo del modello; in uso quello flessibile.
            var mosso = _mano != null && (_spinaTolta || _manoLancia != null);
            if (tuboFermo != null) tuboFermo.SetActive(!mosso);
            tubo.Visibile = mosso || tuboFermo == null;
            if (!mosso && tuboFermo != null) return;
            tubo.Curva(0, 14, attaccoTubo.position, attaccoTubo.forward, lancia.position, erogatore.Ugello.forward, lunghezzaTubo);
            tubo.Disegna(14);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Azzera() => Ultimo.Clear();
    }
}

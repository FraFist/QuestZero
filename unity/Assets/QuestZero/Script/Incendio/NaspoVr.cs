using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace QuestZero.Vr
{
    /// <summary>
    /// Naspo a muro: si apre la valvola con una mano, si prende la lancia e si cammina; il tubo si srotola a terra
    /// dietro a chi lo porta, fino a 25 metri. Il grilletto apre la lancia. Il fronte del modello è -Z.
    /// </summary>
    public sealed class NaspoVr : ParteIncendio
    {
        const float Passo = 0.5f;
        const int PuntiCurva = 10;

        [SerializeField] Erogatore erogatore;
        [Tooltip("Sulla lancia, che deve essere un oggetto a sé con Rigidbody")]
        [SerializeField] PresaVicina presaLancia;
        [SerializeField] PresaFissa presaValvola;
        [Tooltip("Sportello della cassetta: si apre toccandolo o prendendo la lancia; può mancare")]
        [SerializeField] PresaFissa presaSportello;

        [Header("Parti del modello")]
        [SerializeField] Transform bobina;
        [Tooltip("Asse su cui gira la bobina, in coordinate sue")]
        [SerializeField] Vector3 asseBobina = Vector3.forward;
        [SerializeField] float raggioBobina = 0.22f;
        [SerializeField] Transform valvola;
        [Tooltip("Il modello è con la leva lungo il tubo, cioè aperta: da chiusa sta di traverso")]
        [SerializeField] Vector3 valvolaChiusa = new Vector3(0, 0, -90);
        [SerializeField] Transform sportello;
        [SerializeField] Vector3 sportelloAperto = new Vector3(0, 110, 0);

        [Header("Tubo")]
        [Tooltip("Pezzi di tubo del modello, nascosti quando si prende la lancia")]
        [SerializeField] GameObject[] tuboFermo = new GameObject[0];
        [SerializeField] TuboFlessibile tubo;
        [SerializeField] Transform uscitaTubo;
        [SerializeField] float lunghezzaTubo = 25;
        [Tooltip("Metri da srotolare perché il naspo sia pronto")]
        [SerializeField] float srotolamentoMinimo = 2;
        [SerializeField] AudioClip suonoValvola;

        AudioSource _suono;
        Rigidbody _corpo;
        Transform _padre;
        Vector3 _posto;
        Quaternion _giro, _bobinaGiro, _valvolaGiro, _sportelloGiro;
        IXRSelectInteractor _mano;
        Vector3[] _terra; // dove il tubo è già posato
        int _posati;
        float _pavimento, _apertura, _sportello;
        bool _creato, _aperta, _sportelloSu, _premuta, _preparato;

        public bool ValvolaAperta => _aperta;
        public bool InMano => _mano != null;
        public Transform Valvola => valvola;
        public Transform Lancia => presaLancia.transform;

        /// <summary>«Fallo per me»: la valvola si apre da sola.</summary>
        public void ApriDaSolo() => _aperta = true;

        /// <summary>«Fallo per me»: il tubo steso lungo la strada, la lancia a terra dove finisce, da raccogliere.</summary>
        public void Stendi(Vector3[] strada, int quanti)
        {
            if (_mano != null) return;
            Comincia();
            var fine = strada[quanti - 1];
            var restano = lunghezzaTubo * 0.8f; // un po' di tubo resta per muoversi
            for (var i = 1; i < quanti; i++)
                for (var m = Passo; m < Vector3.Distance(strada[i - 1], strada[i]) && restano > 0 && _posati < _terra.Length - 1; m += Passo, restano -= Passo)
                {
                    fine = Vector3.MoveTowards(strada[i - 1], strada[i], m);
                    fine.y = _pavimento;
                    if ((fine - _terra[1]).sqrMagnitude > Passo * Passo) _terra[_posati++] = fine;
                }
            _corpo.isKinematic = true;
            var verso = fine - _terra[_posati - 2];
            verso.y = 0;
            presaLancia.transform.SetPositionAndRotation(fine + Vector3.up * 0.06f, verso.sqrMagnitude > 0.001f ? Quaternion.LookRotation(verso) : transform.rotation);
        }

        /// <summary>I primi due punti del tubo: l'uscita dalla cassetta e il pavimento sotto.</summary>
        void Comincia()
        {
            _sportelloSu = true;
            if (_posati > 0) return;
            foreach (var t in tuboFermo) t.SetActive(false);
            var giu = uscitaTubo.position - transform.forward * 0.45f; // oltre il bordo della cassetta
            _pavimento = Pavimento(giu, transform.position.y - 1.2f);
            _terra[_posati++] = uscitaTubo.position;
            _terra[_posati++] = new Vector3(giu.x, _pavimento, giu.z);
        }

        /// <summary>Metri di tubo fuori dalla bobina.</summary>
        public float Srotolato { get; private set; }

        void Awake()
        {
            var lancia = presaLancia.transform;
            _corpo = presaLancia.GetComponent<Rigidbody>();
            _padre = lancia.parent;
            _posto = lancia.localPosition;
            _giro = lancia.localRotation;
            _bobinaGiro = bobina.localRotation;
            _valvolaGiro = valvola.localRotation;
            if (sportello != null) _sportelloGiro = sportello.localRotation;
            _terra = new Vector3[tubo.Punti.Length - PuntiCurva];
            _suono = Particelle.Suono(transform, suonoValvola, false);

            presaLancia.selectEntered.AddListener(Presa);
            presaLancia.selectExited.AddListener(Lasciata);
            presaLancia.activated.AddListener(_ => _premuta = true);
            presaLancia.deactivated.AddListener(_ => _premuta = false);
            presaValvola.selectEntered.AddListener(GiraValvola);
            if (presaSportello != null) presaSportello.selectEntered.AddListener(_ => _sportelloSu = !_sportelloSu);
            _creato = true;
            Ripristina();
        }

        protected override void Ripristina()
        {
            if (!_creato) return;
            if (_mano == null)
            {
                _corpo.isKinematic = true;
                var lancia = presaLancia.transform;
                lancia.SetParent(_padre, false);
                lancia.localPosition = _posto;
                lancia.localRotation = _giro;
            }
            _aperta = _sportelloSu = _premuta = _preparato = false;
            _apertura = _sportello = 0;
            _posati = 0;
            Srotolato = 0;
            presaLancia.enabled = true;
            erogatore.Ripristina();
            tubo.Visibile = false;
            foreach (var t in tuboFermo) t.SetActive(true);
            Muovi();
        }

        protected override void Fine()
        {
            _premuta = false;
            erogatore.Aperto = false;
            presaLancia.enabled = false;
        }

        void Presa(SelectEnterEventArgs a)
        {
            _mano = a.interactorObject;
            Prese.NonSpinge(presaLancia);
            Comincia();
            Incendio.Completa("raggiungere-estintore");
        }

        void Lasciata(SelectExitEventArgs _)
        {
            _mano = null;
            _premuta = false;
            _corpo.isKinematic = false;
        }

        void GiraValvola(SelectEnterEventArgs a)
        {
            _aperta = !_aperta;
            _suono.PlayOneShot(suonoValvola);
            Prese.Vibra(a.interactorObject, 0.4f, 0.15f);
        }

        void LateUpdate()
        {
            erogatore.Aperto = _premuta && _aperta && _mano != null;
            if (erogatore.StaErogando) Prese.Vibra(_mano, 0.25f, 0.05f);
            if (_posati > 0) Srotola();
            if (!_preparato && _aperta && Incendio.Gestore != null && Incendio.Gestore.Motore?.Percorso != Scenario.MotoreScenario.Controllo && Srotolato >= srotolamentoMinimo)
            {
                _preparato = true;
                Incendio.Completa("preparare-mezzo");
            }
            Muovi();
        }

        void Muovi()
        {
            var dt = Time.deltaTime;
            _apertura = Mathf.MoveTowards(_apertura, _aperta ? 1 : 0, dt * 1.5f);
            valvola.localRotation = _valvolaGiro * Quaternion.Euler(valvolaChiusa * (1 - _apertura));
            tubo.Gonfio = Mathf.Lerp(0.8f, 1, _apertura);
            bobina.localRotation = _bobinaGiro * Quaternion.AngleAxis(Srotolato / raggioBobina * Mathf.Rad2Deg, asseBobina);
            if (sportello == null) return;
            _sportello = Mathf.MoveTowards(_sportello, _sportelloSu ? 1 : 0, dt * 2);
            sportello.localRotation = _sportelloGiro * Quaternion.Euler(sportelloAperto * _sportello);
        }

        /// <summary>
        /// Il tubo resta dov'è passato chi lo porta, così gira attorno agli scaffali senza attraversarli. Tornando
        /// sui propri passi si riavvolge.
        /// </summary>
        void Srotola()
        {
            var lancia = presaLancia.transform;
            var p = lancia.position;
            if (_mano != null)
            {
                _pavimento = Pavimento(p, _pavimento);
                var qui = new Vector3(p.x, _pavimento, p.z);
                for (var i = 1; i < _posati - 1; i++)
                    if ((_terra[i] - qui).sqrMagnitude < Passo * Passo * 0.8f) { _posati = i + 1; break; }
                if (_posati < _terra.Length && (_terra[_posati - 1] - qui).sqrMagnitude > Passo * Passo)
                    _terra[_posati++] = qui;
            }

            var ultimo = _terra[_posati - 1];
            var libero = Vector3.Distance(ultimo, p) * 1.15f;
            var metri = libero;
            for (var i = 1; i < _posati; i++) metri += Vector3.Distance(_terra[i - 1], _terra[i]);
            if (_mano != null && metri > lunghezzaTubo * 0.9f && Time.time > _prossimaTesa)
            {
                _prossimaTesa = Time.time + 0.5f;
                Tendi();
            }
            Srotolato = Mathf.Min(metri, lunghezzaTubo);

            var punti = tubo.Punti;
            System.Array.Copy(_terra, punti, _posati);
            var arrivo = ultimo - _terra[_posati - 2];
            arrivo.y = 0;
            tubo.Curva(_posati, PuntiCurva, Vector3.MoveTowards(ultimo, p, 0.01f),
                arrivo.sqrMagnitude < 1e-4f ? -transform.forward : arrivo.normalized, p, erogatore.Ugello.forward, libero);
            // La curva non va sotto il pavimento.
            for (var i = _posati; i < _posati + PuntiCurva; i++)
                punti[i].y = Mathf.Max(punti[i].y, Mathf.Min(_pavimento, p.y));
            tubo.Visibile = true;
            tubo.Disegna(_posati + PuntiCurva);

            // Tubo finito: la lancia scappa di mano.
            if (metri > lunghezzaTubo && _mano != null)
            {
                Prese.Vibra(_mano, 0.7f, 0.2f);
                presaLancia.interactionManager.SelectExit(_mano, presaLancia);
            }
        }

        float _prossimaTesa;
        static readonly RaycastHit[] Colpi = new RaycastHit[16];

        /// <summary>
        /// Quasi finito, il tubo si tende: taglia i giri inutili di chi lo porta e resta appoggiato solo agli ostacoli.
        /// La lancia scappa di mano quando il tubo è davvero finito, non per la strada fatta.
        /// </summary>
        void Tendi()
        {
            var prima = new Vector3[_posati];
            System.Array.Copy(_terra, prima, _posati);
            var quanti = 2;
            for (var a = 1; a < prima.Length - 1;)
            {
                var b = prima.Length - 1;
                while (b > a + 1 && !Libero(prima[a], prima[b])) b--;
                var tratti = Mathf.Max(1, Mathf.FloorToInt(Vector3.Distance(prima[a], prima[b]) / Passo));
                for (var i = 1; i <= tratti && quanti < _terra.Length; i++) _terra[quanti++] = Vector3.Lerp(prima[a], prima[b], i / (float)tratti);
                a = b;
            }
            _posati = Mathf.Min(quanti, _terra.Length);
        }

        /// <summary>Tra due punti a terra non c'è niente che tenga il tubo: chi gioca e la lancia non contano.</summary>
        bool Libero(Vector3 da, Vector3 a)
        {
            if (Mathf.Abs(da.y - a.y) > 0.05f) return false;
            var su = Vector3.up * 0.15f;
            var n = Physics.SphereCastNonAlloc(da + su, 0.08f, (a - da).normalized, Colpi, Vector3.Distance(da, a), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n == Colpi.Length) return false;
            for (var i = 0; i < n; i++)
            {
                var c = Colpi[i].collider.transform;
                if (!c.IsChildOf(transform) && !c.IsChildOf(presaLancia.transform) && (Giocatore.Attuale == null || !c.IsChildOf(Giocatore.Attuale.transform))) return false;
            }
            return true;
        }

        /// <summary>I piedi di chi gioca; senza giocatore si cerca il pavimento sotto il punto.</summary>
        static float Pavimento(Vector3 da, float altrimenti) =>
            Giocatore.Attuale != null ? Giocatore.Attuale.transform.position.y + 0.017f
            : Physics.Raycast(da, Vector3.down, out var terra, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? terra.point.y + 0.017f : altrimenti;
    }
}

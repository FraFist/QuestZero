using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Fuori: colleghi già usciti, arrivo dei Vigili del Fuoco e consegna della planimetria. Quando e dove arrivano
    /// dipende dalla telefonata: presto se era completa, tardi e nel posto sbagliato se mancava qualcosa, molto tardi
    /// se nessuno li ha chiamati (RF-2).
    /// </summary>
    public sealed class PuntoRaccolta : ParteIncendio
    {
        const float Velocita = 11, Passo = 1.6f, SenzaAppello = 30, Consegna = 0.3f;

        [SerializeField] Transform mezzo;
        [SerializeField] GameObject squadra, colleghi;
        [SerializeField] Transform inizioCorsa, arrivoGiusto, arrivoSbagliato;
        [Tooltip("Viene incontro a chi gioca e tende la mano")]
        [SerializeField] Transform caposquadra, braccio, mano;
        [SerializeField] PezzoMobile planimetria;

        float _fuoriDa, _attesa;
        bool _partiti, _consegnata;
        Transform _arrivo;
        Vector3 _posto;
        Quaternion _giro;

        public bool Arrivati { get; private set; }
        public Transform Mano => mano;
        public PezzoMobile Planimetria => planimetria;

        void Awake()
        {
            _posto = caposquadra.localPosition;
            _giro = caposquadra.localRotation;
        }

        protected override void Ripristina()
        {
            Arrivati = _partiti = _consegnata = false;
            _fuoriDa = _attesa = 0;
            mezzo.gameObject.SetActive(false);
            squadra.SetActive(false);
            colleghi.SetActive(false);
            caposquadra.localPosition = _posto;
            caposquadra.localRotation = _giro;
            braccio.localRotation = Quaternion.identity;
            planimetria.Rimetti();
        }

        /// <summary>Davanti a chi gioca compare la scheda finale: la squadra non deve coprirla.</summary>
        protected override void Fine() => squadra.SetActive(false);

        void Update()
        {
            var g = Incendio.Gestore;
            if (!g.InCorso) return;
            if (g.Motore.Completato("dare-allarme") || g.Motore.Completato("raggiungere-uscita")) colleghi.SetActive(true);
            if (Arrivati) VieniIncontro();
            else if (g.Motore.Completato("raggiungere-uscita")) Arriva(g);
        }

        void Arriva(GestoreScenario g)
        {
            _fuoriDa += Time.deltaTime;
            if (!_partiti)
            {
                if (!g.Motore.Completato("fare-appello") && _fuoriDa < SenzaAppello) return;
                _partiti = true;
                var male = g.HaCommesso("chiamata-incompleta");
                _attesa = g.HaCommesso("soccorsi-non-chiamati") ? 10 : male ? 5 : 1.5f;
                _arrivo = male ? arrivoSbagliato : arrivoGiusto;
            }
            _attesa -= Time.deltaTime;
            if (_attesa > 0) return;
            if (!mezzo.gameObject.activeSelf)
            {
                mezzo.SetPositionAndRotation(inizioCorsa.position, inizioCorsa.rotation);
                mezzo.gameObject.SetActive(true);
            }
            var manca = Vector3.Distance(mezzo.position, _arrivo.position);
            mezzo.position = Vector3.MoveTowards(mezzo.position, _arrivo.position, Mathf.Clamp(manca, 1, Velocita) * Time.deltaTime);
            if (manca > 0.05f) return;
            squadra.SetActive(true);
            Arrivati = true;
        }

        void VieniIncontro()
        {
            var verso = Vector3.ProjectOnPlane(Giocatore.Attuale.Testa.position - caposquadra.position, Vector3.up);
            var vicino = verso.magnitude < 1.4f;
            if (!_consegnata && verso.magnitude > 0.1f)
            {
                caposquadra.rotation = Quaternion.RotateTowards(caposquadra.rotation, Quaternion.LookRotation(verso), 200 * Time.deltaTime);
                if (!vicino) caposquadra.position += verso.normalized * Mathf.Min(Passo * Time.deltaTime, verso.magnitude - 1.3f);
            }
            var teso = Quaternion.Euler(_consegnata ? -45 : vicino ? -78 : 0, 0, 0);
            braccio.localRotation = Quaternion.RotateTowards(braccio.localRotation, teso, 150 * Time.deltaTime);
            if (_consegnata || planimetria.Spostato < 0.1f || Vector3.Distance(planimetria.GetComponent<Collider>().ClosestPoint(mano.position), mano.position) > Consegna) return;
            _consegnata = true;
            planimetria.Consegna(mano, Quaternion.Euler(20, 0, 0)); // la tiene davanti a sé e la legge
            Incendio.Completa("informare-vigili-del-fuoco");
        }
    }
}

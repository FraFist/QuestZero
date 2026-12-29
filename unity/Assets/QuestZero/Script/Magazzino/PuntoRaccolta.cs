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
        const float Velocita = 11, Passo = 1.6f, SenzaAppello = 30, Consegna = 0.3f, SenzaPlanimetria = 165;

        [SerializeField] Transform mezzo;
        [SerializeField] GameObject squadra, colleghi;
        [SerializeField] Transform inizioCorsa, arrivoGiusto, arrivoSbagliato;
        [Tooltip("Viene incontro a chi gioca e tende la mano")]
        [SerializeField] Figura caposquadra;
        [SerializeField] Transform mano;
        [SerializeField] Figura[] altriVigili, usciti;
        [SerializeField] Transform[] ruote;
        [SerializeField] PezzoMobile planimetria;

        float _fuoriDa, _attesa, _letta;
        bool _partiti, _consegnata;
        Transform _arrivo;
        Vector3 _posto;
        Quaternion _giro;

        public bool Arrivati { get; private set; }
        public Transform Mano => mano;
        public Transform Mezzo => mezzo;
        public bool Consegnata => _consegnata;

        /// <summary>«Fallo per me»: la planimetria arriva al caposquadra.</summary>
        public void Prendi() => Prende();
        public PezzoMobile Planimetria => planimetria;

        void Awake()
        {
            _posto = caposquadra.transform.localPosition;
            _giro = caposquadra.transform.localRotation;
        }

        protected override void Ripristina()
        {
            Arrivati = _partiti = _consegnata = false;
            _fuoriDa = _attesa = _letta = 0;
            mezzo.gameObject.SetActive(false);
            squadra.SetActive(false);
            colleghi.SetActive(false);
            caposquadra.transform.localPosition = _posto;
            caposquadra.transform.localRotation = _giro;
            planimetria.Rimetti();
        }

        /// <summary>Davanti a chi gioca compare la scheda finale: la squadra non deve coprirla.</summary>
        protected override void Fine() => squadra.SetActive(false);

        void Update()
        {
            var g = Incendio.Gestore;
            if (!g.InCorso) return;
            if (g.Motore.Completato("dare-allarme") || g.Motore.Completato("raggiungere-uscita")) colleghi.SetActive(true);
            foreach (var c in usciti)
                if (c.isActiveAndEnabled) c.Fai(g.HaCommesso("appello-sbagliato") && !g.Motore.Guidata ? "SiGuardaIntorno" : "Fermo"); // chi manca?
            if (g.Motore.Completato("raggiungere-uscita")) _fuoriDa += Time.deltaTime;
            if (Arrivati) VieniIncontro();
            else if (g.Motore.Completato("raggiungere-uscita")) Arriva(g);
        }

        void Arriva(GestoreScenario g)
        {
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
            var passo = Mathf.Min(manca, Mathf.Clamp(manca, 1, Velocita) * Time.deltaTime);
            mezzo.position = Vector3.MoveTowards(mezzo.position, _arrivo.position, passo);
            foreach (var r in ruote) r.Rotate(passo / 0.5f * Mathf.Rad2Deg, 0, 0, Space.Self);
            if (manca > 0.05f) return;
            squadra.SetActive(true);
            Arrivati = true;
        }

        void VieniIncontro()
        {
            // Nessuno dà la planimetria: non sanno da che parte entrare, poi il caposquadra se la prende da solo.
            var persi = !_consegnata && !Incendio.Gestore.Motore.Guidata && _fuoriDa > SenzaPlanimetria;
            foreach (var v in altriVigili) v.Fai(persi ? "SiGuardaIntorno" : "Fermo");
            var capo = caposquadra.transform;
            if (_consegnata)
            {
                _letta += Time.deltaTime;
                caposquadra.Fai(_letta < 2.5f ? "GuardaPlanimetria" : _letta < 5 ? "CennoSquadra" : "GuardaPlanimetria");
                return;
            }
            if (persi && _fuoriDa < SenzaPlanimetria + 5)
            {
                caposquadra.Fai("SiGuardaIntorno");
                return;
            }
            var meta = persi ? planimetria.transform.position : Giocatore.Attuale.Testa.position;
            var verso = Vector3.ProjectOnPlane(meta - capo.position, Vector3.up);
            var vicino = verso.magnitude < (persi ? 0.8f : 1.4f);
            if (verso.magnitude > 0.1f)
            {
                capo.rotation = Quaternion.RotateTowards(capo.rotation, Quaternion.LookRotation(verso), 200 * Time.deltaTime);
                if (!vicino) capo.position += verso.normalized * Mathf.Min(Passo * Time.deltaTime, verso.magnitude - (persi ? 0.7f : 1.3f));
            }
            if (vicino) caposquadra.Fai("TendeMano");
            else caposquadra.Fai("Cammina", Passo / Figura.PassoClip);
            if (persi && vicino)
            {
                Prende(); // senza completare il passo: l'errore resta
                return;
            }
            if (planimetria.Spostato < 0.1f || Vector3.Distance(planimetria.GetComponent<Collider>().ClosestPoint(mano.position), mano.position) > Consegna) return;
            Prende();
            Incendio.Completa("informare-vigili-del-fuoco");
        }

        void Prende()
        {
            _consegnata = true;
            planimetria.Consegna(mano, Quaternion.identity);
        }

        /// <summary>La tiene tra le mani, con la pianta verso di sé.</summary>
        void LateUpdate()
        {
            if (!_consegnata || !squadra.activeInHierarchy) return;
            var destra = caposquadra.Osso(HumanBodyBones.RightHand).position;
            var occhi = caposquadra.Osso(HumanBodyBones.Head).position + Vector3.up * 0.1f;
            var p = planimetria.transform;
            p.position = destra + caposquadra.transform.right * -0.17f + caposquadra.transform.forward * 0.05f + Vector3.up * 0.05f;
            p.rotation = Quaternion.LookRotation(p.position - occhi, Vector3.up);
        }
    }
}

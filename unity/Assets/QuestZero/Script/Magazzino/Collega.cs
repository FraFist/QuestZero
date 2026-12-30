using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il collega in difficoltà. Fermo e disorientato finché non gli si tocca una spalla; poi segue chi gioca attorno
    /// agli scaffali e lo aspetta se corre avanti. Se lo si lascia dentro, chiede aiuto dalla porta (RF-2).
    /// </summary>
    public sealed class Collega : ParteIncendio
    {
        const float Vicino = 1.5f, Lontano = 12, Passo = 1.7f, Svelto = 2.5f, Tocco = 0.15f;

        [Tooltip("Padre degli oggetti vuoti con le sigle")]
        [SerializeField] Transform punti;
        [SerializeField] PercorsiFuga percorsi;
        [SerializeField] PersonaColpibile persona;
        [SerializeField] Collider corpo;
        [SerializeField] Figura figura;

        enum Stato { Fermo, Segue, Abbandonato }

        readonly Vector3[] _angoli = new Vector3[64];
        Stato _stato;
        float _colpito, _annuisce, _velocita, _prossimo, _toccato, _perso;
        int _quanti, _verso;

        public bool Calmo => _stato == Stato.Segue;
        public Vector3 Partenza { get; private set; }

        void Awake()
        {
            persona.Colpita += () => _colpito = 2.5f;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.ErroreCommesso += SuErrore;
            // Il corpo ferma il getto ma non chi cammina: in una corsia stretta resterebbe incastrato.
            var chi = Giocatore.Attuale.GetComponentInChildren<CharacterController>();
            if (chi != null) Physics.IgnoreCollision(chi, corpo);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore == null) return;
            Incendio.Gestore.ErroreCommesso -= SuErrore;
        }

        protected override void Ripristina()
        {
            _stato = Stato.Fermo;
            _colpito = _annuisce = _velocita = _prossimo = _toccato = 0;
            _quanti = 0;
            var v = Incendio.Gestore.Motore?.Variante;
            var posto = v != null && v.Punti.TryGetValue("collega", out var sigla) ? punti.Find(sigla) : null;
            if (posto != null) transform.SetPositionAndRotation(posto.position, posto.rotation);
            Partenza = transform.position;
        }

        /// <summary>Una mano su una spalla o su un braccio.</summary>
        bool ManoAddosso()
        {
            foreach (var m in Giocatore.Attuale.Mani) if (Vicina(m)) return true;
            foreach (var m in Giocatore.ManiDiProva) if (Vicina(m)) return true;
            return false;
        }

        /// <summary>«Fallo per me»: si calma e comincia a seguire.</summary>
        public void Calma()
        {
            _stato = Stato.Segue;
            _annuisce = 1.2f; // fa sì con la testa, poi viene dietro
        }

        /// <summary>Portato fuori insieme a chi gioca.</summary>
        public void Fuori(Vector3 dove)
        {
            Calma();
            transform.position = dove;
        }

        public Vector3 Spalla => figura.Osso(HumanBodyBones.LeftUpperArm).position;

        bool Vicina(Transform m) => m.gameObject.activeInHierarchy &&
            (SulBraccio(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, m.position) ||
             SulBraccio(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, m.position));

        bool SulBraccio(HumanBodyBones spalla, HumanBodyBones gomito, Vector3 mano)
        {
            var da = figura.Osso(spalla).position;
            var giu = figura.Osso(gomito).position - da;
            var t = Mathf.Clamp01(Vector3.Dot(mano - da, giu) / giu.sqrMagnitude);
            return Vector3.Distance(mano, da + giu * t) < Tocco + 0.05f; // il braccio è spesso 10 cm
        }

        void SuErrore(ErroreAvvenuto errore)
        {
            if (errore.Codice == "collega-abbandonato") _stato = Stato.Abbandonato;
        }

        /// <summary>Lasciato dentro: arriva fino alla porta da cui è uscito chi gioca e si sbraccia.</summary>
        public void AllaPorta(Vector3 dentro, Vector3 fuori)
        {
            transform.SetPositionAndRotation(dentro, Quaternion.LookRotation(Piano(fuori - dentro)));
        }

        static Vector3 Piano(Vector3 v) => new Vector3(v.x, 0, v.z);

        void Update()
        {
            var dt = Time.deltaTime;
            _colpito -= dt;
            _annuisce -= dt;
            var fermo = true;
            if (_stato == Stato.Segue && _colpito <= 0 && _annuisce <= 0) fermo = !Segui(dt);
            else if (_stato != Stato.Abbandonato && _stato != Stato.Segue)
            {
                var guarda = Piano(Giocatore.Attuale.Testa.position - transform.position);
                if (guarda.magnitude < 4 && guarda.magnitude > 0.2f) Gira(guarda, dt);
                var g = Incendio.Gestore;
                _toccato = g.InCorso && g.Motore.Percorso != MotoreScenario.Controllo && ManoAddosso() ? _toccato + dt : 0;
                if (_toccato >= 0.5f) Calma();
            }
            Posa(fermo);
            // Chi resta troppo indietro si ferma e non è più con chi gioca: al telefono si può dire che è ancora dentro.
            var motore = Incendio.Gestore.Motore;
            motore?.Compagno(Calmo && (motore.Guidata || Piano(Giocatore.Attuale.Testa.position - transform.position).magnitude <= Lontano));
        }

        bool Segui(float dt)
        {
            var chi = Giocatore.Attuale;
            var piedi = new Vector3(chi.Testa.position.x, chi.transform.position.y, chi.Testa.position.z);
            var manca = Piano(piedi - transform.position).magnitude;
            // Con la guida viene sempre, e se resta tagliato fuori ricompare alle spalle: la partita non si blocca mai.
            var guidata = Incendio.Gestore.Motore?.Guidata == true;
            _perso = guidata && (manca > 14 || _quanti < 2 && manca > 4) ? _perso + dt : 0;
            if (_perso > 3 && percorsi.Alle(piedi, -Piano(chi.Testa.forward).normalized * 3, out var dietro))
            {
                transform.position = dietro;
                _perso = 0;
                _quanti = 0;
                return true;
            }
            if (manca < Vicino || manca > Lontano && !guidata) return false;
            if (Time.time >= _prossimo)
            {
                _prossimo = Time.time + 0.4f;
                _quanti = percorsi.Cerca(transform.position, piedi, _angoli);
                _verso = 1;
            }
            if (_verso >= _quanti) return false;
            var passo = (manca > 4 ? guidata ? Svelto * 1.3f : Svelto : Passo) * dt;
            var verso = Piano(_angoli[_verso] - transform.position);
            if (verso.magnitude < 0.15f)
            {
                _verso++;
                return true;
            }
            var nuovo = transform.position + verso.normalized * Mathf.Min(passo, verso.magnitude);
            nuovo.y = Mathf.MoveTowards(transform.position.y, _angoli[_verso].y, dt * 2);
            transform.position = nuovo;
            Gira(verso, dt);
            _velocita = passo / Mathf.Max(dt, 0.0001f);
            return true;
        }

        void Gira(Vector3 verso, float dt) =>
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(verso), 240 * dt);

        void Posa(bool fermo)
        {
            var fuoco = Incendio.Gestore.FuocoAcceso;
            figura.Paura(_stato == Stato.Segue ? 0.25f : fuoco || _stato == Stato.Abbandonato ? 0.6f : 0);
            if (_colpito > 0) figura.Fai("CopreViso");
            else if (_stato == Stato.Abbandonato) figura.Fai("ChiedeAiuto");
            else if (_annuisce > 0) figura.Fai("Annuisce");
            else if (!fermo) figura.Fai("Cammina", _velocita / Figura.PassoClip);
            else if (_stato == Stato.Fermo && fuoco) figura.Fai("Disorientato");
            else figura.Fai("Fermo");
        }
    }
}

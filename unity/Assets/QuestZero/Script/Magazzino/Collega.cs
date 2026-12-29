using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il collega in difficoltà. Fermo finché non gli si parla; calmato segue chi gioca attorno agli scaffali, nel
    /// panico si agita e non si muove. Se lo si lascia dentro, chiede aiuto dalla porta (RF-2).
    /// </summary>
    public sealed class Collega : ParteIncendio
    {
        const float Vicino = 1.5f, Passo = 1.9f, Corsa = 3f, DistanzaDialogo = 2.6f;

        [Tooltip("Padre degli oggetti vuoti con le sigle")]
        [SerializeField] Transform punti;
        [SerializeField] PercorsiFuga percorsi;
        [SerializeField] PannelloScelta dialogo;
        [SerializeField] PersonaColpibile persona;
        [SerializeField] Collider corpo;
        [SerializeField] Transform busto, testa, braccioS, braccioD, gambaS, gambaD;

        enum Stato { Fermo, Panico, Segue, Abbandonato }

        readonly Vector3[] _angoli = new Vector3[64];
        Stato _stato;
        float _colpito, _cammino, _prossimo;
        int _quanti, _verso;

        public bool Calmo => _stato == Stato.Segue;
        public Vector3 Partenza { get; private set; }

        void Awake()
        {
            persona.Colpita += () => _colpito = 2.5f;
            dialogo.Condizione = () => _stato != Stato.Segue && _stato != Stato.Abbandonato &&
                                       Piano(Giocatore.Attuale.Testa.position - transform.position).magnitude < DistanzaDialogo;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.SceltaFatta += SuScelta;
            Incendio.Gestore.ErroreCommesso += SuErrore;
            // Il corpo ferma il getto ma non chi cammina: in una corsia stretta resterebbe incastrato.
            var chi = Giocatore.Attuale.GetComponentInChildren<CharacterController>();
            if (chi != null) Physics.IgnoreCollision(chi, corpo);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore == null) return;
            Incendio.Gestore.SceltaFatta -= SuScelta;
            Incendio.Gestore.ErroreCommesso -= SuErrore;
        }

        protected override void Ripristina()
        {
            _stato = Stato.Fermo;
            _colpito = _cammino = _prossimo = 0;
            _quanti = 0;
            var v = Incendio.Gestore.Motore?.Variante;
            var posto = v != null && v.Punti.TryGetValue("collega", out var sigla) ? punti.Find(sigla) : null;
            if (posto != null) transform.SetPositionAndRotation(posto.position, posto.rotation);
            Partenza = transform.position;
        }

        void SuScelta(string scelta, Opzione opzione)
        {
            if (scelta == "dialogo-collega") _stato = opzione.Corretta ? Stato.Segue : Stato.Panico;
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
            var fermo = true;
            if (_stato == Stato.Segue && _colpito <= 0) fermo = !Segui(dt);
            else if (_stato != Stato.Abbandonato && _stato != Stato.Segue)
            {
                var guarda = Piano(Giocatore.Attuale.Testa.position - transform.position);
                if (guarda.magnitude < 4 && guarda.magnitude > 0.2f) Gira(guarda, dt);
            }
            Posa(fermo, dt);
        }

        bool Segui(float dt)
        {
            var chi = Giocatore.Attuale;
            var piedi = new Vector3(chi.Testa.position.x, chi.transform.position.y, chi.Testa.position.z);
            var manca = Piano(piedi - transform.position).magnitude;
            if (manca < Vicino) return false;
            if (Time.time >= _prossimo)
            {
                _prossimo = Time.time + 0.4f;
                _quanti = percorsi.Cerca(transform.position, piedi, _angoli);
                _verso = 1;
            }
            if (_verso >= _quanti) return false;
            var passo = (manca > 4 ? Corsa : Passo) * dt;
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
            _cammino += passo;
            return true;
        }

        void Gira(Vector3 verso, float dt) =>
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(verso), 240 * dt);

        void Posa(bool fermo, float dt)
        {
            float s = 0, d = 0, gambe = 0, sguardo = 0, piega = 0;
            var t = Time.time;
            if (_colpito > 0) { s = d = -125; piega = -8; }                                   // si copre il viso
            else if (_stato == Stato.Abbandonato) { d = -165 + 18 * Mathf.Sin(t * 5); s = -20; } // chiede aiuto
            else if (_stato == Stato.Panico) { s = d = -140 + 6 * Mathf.Sin(t * 6); sguardo = 45 * Mathf.Sin(t * 2.2f); }
            else if (!fermo) { gambe = 28 * Mathf.Sin(_cammino * 4.2f); s = -gambe; d = gambe; }
            else if (_stato == Stato.Fermo && Incendio.Gestore.FuocoAcceso) { sguardo = 25 * Mathf.Sin(t * 1.1f); s = -60; piega = 6; }
            void Verso(Transform o, Vector3 gradi) => o.localRotation = Quaternion.Slerp(o.localRotation, Quaternion.Euler(gradi), 1 - Mathf.Exp(-10 * dt));
            Verso(braccioS, new Vector3(s, 0, 0));
            Verso(braccioD, new Vector3(d, 0, 0));
            Verso(gambaS, new Vector3(gambe, 0, 0));
            Verso(gambaD, new Vector3(-gambe, 0, 0));
            Verso(testa, new Vector3(0, sguardo, 0));
            Verso(busto, new Vector3(piega, 0, 0));
        }
    }
}

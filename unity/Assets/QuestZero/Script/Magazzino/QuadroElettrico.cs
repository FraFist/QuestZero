using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Quadro con sportello, interruttore generale e spia: il primo tocco apre lo sportello, il secondo abbassa la leva e spegne
    /// la zona di quel quadro. All'incendio toglie tensione solo il quadro generale (QG), che spegne tutti, o quello
    /// indicato dalla variante. Con gli altri la leva scende lo stesso, ma la ciabatta continua a fare scintille.
    /// </summary>
    public sealed class QuadroElettrico : ParteIncendio
    {
        [SerializeField] string sigla;
        [SerializeField] Azionabile sensore;
        [SerializeField] Transform leva, sportello;
        [SerializeField] Renderer spia;
        [SerializeField] Material accesa, spenta;

        Quaternion _su, _chiuso;
        float _angolo;
        bool _giu, _senzaGenerale;

        /// <summary>Un quadro ha tolto tensione alla sua zona; il generale (QG) a tutto il magazzino.</summary>
        public static event System.Action<string> Abbassato;

        [Tooltip("Rotazione della leva quando la tensione è tolta")]
        [SerializeField] Vector3 levaGiu = new Vector3(0, 0, 90);

        public bool Aperto { get; private set; }

        public string Sigla => sigla;
        public bool SpiaAccesa => spia.sharedMaterial == accesa;

        bool Giusto
        {
            get
            {
                var v = Incendio.Gestore.Motore?.Variante;
                return sigla == "QG" || v != null && v.Punti.TryGetValue("quadro", out var q) && q == sigla;
            }
        }

        void Awake()
        {
            _su = leva.localRotation;
            _chiuso = sportello.localRotation;
            sensore.Usato += () =>
            {
                if (!Aperto)
                {
                    Aperto = true;
                    return;
                }
                if (Incendio.Gestore.Motore.Percorso == Scenario.MotoreScenario.Controllo) return; // nel giro si guarda soltanto
                Abbassa();
            };
        }

        void Abbassa()
        {
            if (_giu) return;
            _giu = true;
            Mostra();
            Abbassato?.Invoke(sigla);
            if (Giusto) Incendio.Completa("togliere-tensione");
        }

        /// <summary>«Fallo per me»: si apre e la leva scende.</summary>
        public void AbbassaDaSolo()
        {
            Aperto = true;
            Abbassa();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Abbassato += Spegni;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Abbassato -= Spegni;
        }

        void Update()
        {
            var arrivo = Aperto ? 112f : 0;
            if (Mathf.Approximately(_angolo, arrivo)) return;
            _angolo = Mathf.MoveTowards(_angolo, arrivo, Time.deltaTime * 200);
            sportello.localRotation = _chiuso * Quaternion.Euler(0, _angolo, 0);
        }

        void Spegni(string quale)
        {
            if (quale != "QG") return;
            _senzaGenerale = true;
            Mostra();
        }

        void Mostra()
        {
            leva.localRotation = _giu ? _su * Quaternion.Euler(levaGiu) : _su;
            spia.sharedMaterial = _giu || _senzaGenerale ? spenta : accesa;
        }

        protected override void Ripristina()
        {
            _giu = _senzaGenerale = false;
            Mostra();
            Aperto = false;
            _angolo = 0;
            sportello.localRotation = _chiuso;
        }
    }
}

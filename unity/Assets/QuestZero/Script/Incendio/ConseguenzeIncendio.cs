using QuestZero.Scenario;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace QuestZero.Vr
{
    /// <summary>
    /// Ciò che gli errori fanno succedere a fuoco e fumo (RF-2, RNF-3). L'effetto si sceglie dal codice dell'errore:
    /// punti e testi restano al motore. Uno solo per scena.
    /// </summary>
    public sealed class ConseguenzeIncendio : ParteIncendio
    {
        [SerializeField] ArcoElettrico arco;
        [Tooltip("Fumo della zona dove brucia: si abbassa quando si resta troppo")]
        [SerializeField] FumoAmbiente fumo;
        [Tooltip("Uscite: il nome dell'oggetto è la sigla della pianta (U1, U2…). Quella invasa dal fumo si esclude da sola")]
        [SerializeField] Transform[] uscite = new Transform[0];
        [Tooltip("Metri dal fuoco entro cui la via di fuga conta")]
        [SerializeField] float vicinoAlFuoco = 6;

        const float SecondiSenzaFuga = 2;
        const float SecondiVerifica = 3;

        GestoreScenario _gestore;
        float _senzaFuga, _guardato;
        bool _spento, _verificato;

        protected override void OnEnable()
        {
            base.OnEnable();
            _gestore = Incendio.Gestore;
            PersonaColpibile.UnaColpita += SuPersona;
            if (_gestore == null) return;
            _gestore.ErroreCommesso += SuErrore;
            _gestore.ObiettivoCompletato += SuObiettivo;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            PersonaColpibile.UnaColpita -= SuPersona;
            if (_gestore == null) return;
            _gestore.ErroreCommesso -= SuErrore;
            _gestore.ObiettivoCompletato -= SuObiettivo;
        }

        protected override void Ripristina()
        {
            _senzaFuga = _guardato = 0;
            _spento = _verificato = false;
        }

        void SuErrore(ErroreAvvenuto errore)
        {
            var fuoco = FuocoVr.Attuale;
            if (fuoco == null) return;
            switch (errore.Codice)
            {
                case "estinguente-conduttivo-su-tensione":
                    fuoco.Scarica(2);
                    fuoco.Vampata();
                    if (VeloVista.Attuale != null) VeloVista.Attuale.Scurisci(0.7f, 0.6f);
                    if (Giocatore.Attuale != null)
                        foreach (var mano in Giocatore.Attuale.GetComponentsInChildren<XRBaseInputInteractor>())
                            mano.SendHapticImpulse(1, 0.6f);
                    break;
                case "liquido-proiettato":
                    fuoco.Schizza(4);
                    break;
                case "acqua-su-liquido-infiammabile":
                    fuoco.Vampata(); // la pozza si allarga da sola, finché si spruzza
                    break;
                case "via-di-fuga-non-garantita":
                    ChiudiPassaggio(fuoco);
                    Abbassa(0.4f);
                    break;
                case "fuoco-generalizzato-affrontato":
                    Abbassa(1);
                    break;
                case "valutazione-sbagliata":
                    fuoco.Vampata();
                    Abbassa(0.25f);
                    break;
                case "spegnimento-non-verificato":
                    fuoco.RiparteDaSolo();
                    break;
                case "rientro-prima-cessato-allarme":
                    if (VeloVista.Attuale != null) VeloVista.Attuale.Scurisci(0.75f, 4);
                    break;
            }
        }

        void SuObiettivo(string obiettivo)
        {
            var fuoco = FuocoVr.Attuale;
            if (fuoco == null) return;
            if (obiettivo == "spegnere-incendio") _spento = fuoco.BraciDaControllare = true;
            else if (obiettivo == "verificare-spegnimento") fuoco.BraciDaControllare = false;
        }

        void SuPersona(PersonaColpibile _)
        {
            if (_gestore != null) _gestore.SegnalaErrore("getto-su-persona");
        }

        void Abbassa(float quanto)
        {
            if (fumo != null) fumo.Abbassa(quanto);
        }

        void Update()
        {
            var fuoco = FuocoVr.Attuale;
            if (fuoco == null || _gestore == null) return;
            fuoco.SottoTensione = _gestore.Stato("tensione");
            if (!_gestore.InCorso) return;

            var getto = Erogatore.Attivo;
            if (getto != null && fuoco.SottoTensione && getto.Bersaglio != null && (getto.Agente == "schiuma" || getto.Agente == "naspo"))
            {
                fuoco.Scarica(0.5f);
                if (arco != null) arco.Mostra(fuoco.PuntoElettrico, getto.Ugello.position);
            }
            if (Giocatore.Attuale == null) return;
            ViaDiFuga(fuoco, getto);
            Verifica(fuoco);
        }

        /// <summary>Errore solo se le fiamme stanno tra chi spruzza e tutte le uscite libere, per almeno 2 secondi.</summary>
        void ViaDiFuga(FuocoVr fuoco, Erogatore getto)
        {
            var chi = Giocatore.Attuale.Testa.position;
            var centro = fuoco.transform.position;
            if (getto == null || !fuoco.Visibile || uscite.Length == 0 ||
                Vector3.ProjectOnPlane(chi - centro, Vector3.up).magnitude > vicinoAlFuoco || UscitaLibera(chi, fuoco))
            {
                _senzaFuga = 0;
                return;
            }
            var prima = _senzaFuga;
            _senzaFuga += Time.deltaTime;
            if (prima < SecondiSenzaFuga && _senzaFuga >= SecondiSenzaFuga)
                _gestore.SegnalaErrore("via-di-fuga-non-garantita");
        }

        bool UscitaLibera(Vector3 chi, FuocoVr fuoco)
        {
            string invasa = null;
            _gestore.Motore?.Variante?.Punti.TryGetValue("uscitaInvasa", out invasa);
            foreach (var u in uscite)
                if (u != null && u.name != invasa && !Mira.PassaDalFuoco(chi, u.position, fuoco.transform.position, fuoco.Raggio + 0.6f))
                    return true;
            return false;
        }

        /// <summary>Le fiamme si allungano verso l'uscita più vicina.</summary>
        void ChiudiPassaggio(FuocoVr fuoco)
        {
            Transform vicina = null;
            var centro = fuoco.transform.position;
            foreach (var u in uscite)
                if (u != null && (vicina == null || (u.position - centro).sqrMagnitude < (vicina.position - centro).sqrMagnitude))
                    vicina = u;
            if (vicina == null) return;
            var verso = Vector3.ProjectOnPlane(vicina.position - centro, Vector3.up).normalized;
            for (var i = 0; i < 3; i++) fuoco.AggiungiFocolaio(centro + verso * (fuoco.Raggio + 0.4f + i * 0.6f));
        }

        /// <summary>Restare 3 secondi a guardare il punto spento, da vicino, vale come controllo delle braci.</summary>
        void Verifica(FuocoVr fuoco)
        {
            if (!_spento || _verificato) return;
            var testa = Giocatore.Attuale.Testa;
            var verso = fuoco.transform.position - testa.position;
            if (verso.magnitude > 5 || Vector3.Angle(testa.forward, verso) > 35)
            {
                _guardato = 0;
                return;
            }
            _guardato += Time.deltaTime;
            if (_guardato < SecondiVerifica) return;
            _verificato = true;
            _gestore.Completa("verificare-spegnimento");
        }
    }
}

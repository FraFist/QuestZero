using System.Collections.Generic;
using System.Linq;
using QuestZero.Scenario;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>
    /// Telefono aziendale alla cintura: si prende in mano o si usa da lì, si compone il numero e si risponde
    /// all'operatore, che chiede un dato alla volta. Domande e risposte stanno nella regia. L'operatore si fida: non dice
    /// mai se una risposta non è vera (RF-2), si vede quando arrivano i soccorsi.
    /// </summary>
    public sealed class Telefono : ParteIncendio
    {
        public const string Chiamata = "informazioni-chiamata";
        const float Silenzio = 12, Squillo = 2.8f, Saluto = 4;
        const int Prima = 2; // i due posti in alto dell'elenco servono alla domanda

        [SerializeField] PresaVicina presa;
        [SerializeField] GameObject corpo, tastiera, elenco;
        [SerializeField] TMP_Text schermo;
        [SerializeField] Button[] cifre, frasi;
        [SerializeField] Button cancella, chiama, riaggancia;

        string _numero = "";
        Opzione _chiede;
        IReadOnlyList<Risposta> _risposte;
        string _detto; // l'ultima cosa detta dall'operatore
        bool _inLinea, _risposto, _saluta;
        float _ultima;
        Vector2 _schermoChiuso;

        /// <summary>Da quando si chiama il numero giusto a quando si riaggancia.</summary>
        public bool InLinea => _inLinea;
        /// <summary>Il dato chiesto adesso; null se l'operatore non sta aspettando una risposta.</summary>
        public Opzione Chiede => _inLinea ? _chiede : null;
        public IReadOnlyList<Risposta> Risposte => _risposte;
        /// <summary>Suona occupato, finché si tocca un altro tasto.</summary>
        public bool Occupato { get; private set; }
        public event System.Action<string> Suona;
        public bool InMano => presa.isSelected;
        public Transform Corpo => corpo.transform;

        void Awake()
        {
            foreach (var c in cifre)
            {
                var cifra = c.GetComponentInChildren<TMP_Text>(true).text;
                c.onClick.AddListener(() =>
                {
                    Suona?.Invoke("telefono-tasto");
                    Componi(_numero + cifra);
                });
            }
            cancella.onClick.AddListener(() => Componi(""));
            chiama.onClick.AddListener(Chiama);
            riaggancia.onClick.AddListener(Riaggancia);
            for (var i = 0; i < frasi.Length; i++)
            {
                var n = i;
                frasi[i].onClick.AddListener(() => Di(n - Prima));
            }
            _schermoChiuso = schermo.rectTransform.sizeDelta;
        }

        protected override void Ripristina()
        {
            _inLinea = _risposto = _saluta = false;
            _chiede = null;
            Componi("");
            Mostra();
        }

        void Componi(string numero)
        {
            Occupato = false;
            _numero = numero.Length > 10 ? _numero : numero;
            schermo.text = _numero;
        }

        void Chiama()
        {
            if (!Incendio.Gestore.InCorso || Incendio.Gestore.Motore.Percorso == MotoreScenario.Controllo)
            {
                Componi("");
                Occupato = true;
                schermo.text = "Occupato"; // nel giro non c'è ancora nulla da segnalare
                return;
            }
            if (_numero != "115" && _numero != "112")
            {
                Componi("");
                schermo.text = "Numero inesistente";
                Suona?.Invoke("telefono-inesistente");
                return;
            }
            _inLinea = true;
            _risposto = _saluta = false;
            _chiede = null;
            _ultima = Time.time;
            Mostra();
            schermo.text = _numero + "\n<size=60%>Sta chiamando…</size>";
            Suona?.Invoke("telefono-libero");
        }

        /// <summary>L'operatore dice qualcosa e, se gli manca un dato, lo chiede.</summary>
        void Parla(string prima = null)
        {
            _ultima = Time.time;
            var motore = Incendio.Gestore.Motore;
            _chiede = motore.Domanda(Chiamata);
            _saluta = _chiede == null;
            _risposte = _saluta ? new Risposta[0] : motore.Risposte(_chiede);
            _detto = prima ?? (_saluta ? motore.TrovaCommiato(Chiamata) : _chiede.Domanda);
            schermo.text = _detto;
            Mostra();
        }

        /// <summary>Si risponde con la frase n: vaga, l'operatore insiste; altrimenti passa alla domanda dopo.</summary>
        public void Di(int n)
        {
            if (_chiede == null || n < 0 || n >= _risposte.Count) return;
            var detta = _risposte[n];
            var preso = Incendio.Gestore.Rispondi(Chiamata, _chiede.Id, detta);
            if (!_inLinea) return;
            Parla(preso ? null : detta.Insiste ?? "Mi ripeta, per favore. " + _chiede.Domanda);
        }

        /// <summary>Chiude la telefonata, se è aperta: con il tasto rosso, o uscendo dall'edificio.</summary>
        public void Riaggancia()
        {
            var parlava = _inLinea && _risposto;
            _inLinea = _risposto = _saluta = false;
            _chiede = null;
            Suona?.Invoke("telefono-chiudi");
            if (parlava) Incendio.Gestore.Conferma(Chiamata); // prima che rispondano non è una telefonata
            Componi("");
            Mostra();
        }

        void Mostra()
        {
            tastiera.SetActive(!_inLinea);
            elenco.SetActive(_inLinea);
            // In linea la domanda prende anche il posto delle prime due frasi, che restano spente.
            var due = (RectTransform)frasi[Prima].transform;
            var su = (RectTransform)frasi[0].transform;
            schermo.rectTransform.sizeDelta = _inLinea ? _schermoChiuso + new Vector2(0, su.anchoredPosition.y - due.anchoredPosition.y) : _schermoChiuso;
            for (var i = 0; i < frasi.Length; i++)
            {
                var n = i - Prima;
                var serve = _chiede != null && n >= 0 && n < _risposte.Count;
                frasi[i].gameObject.SetActive(serve);
                if (serve) frasi[i].GetComponentInChildren<TMP_Text>(true).text = _risposte[n].Testo;
            }
        }

        void Update()
        {
            if (!_inLinea) return;
            if (!Incendio.Gestore.Motore.Disponibile(Chiamata))
            {
                Ripristina(); // l'ha chiusa il motore: chi gioca è uscito
                return;
            }
            var tace = Time.time - _ultima;
            if (!_risposto)
            {
                if (tace < Squillo) return;
                _risposto = true;
                Parla();
            }
            else if (_saluta)
            {
                if (tace > Saluto) Riaggancia(); // ha tutti i dati, chiude l'operatore
            }
            else if (!_risposte.SequenceEqual(Incendio.Gestore.Motore.Risposte(_chiede)))
            {
                // Mentre si legge è cambiato qualcosa, per esempio il collega adesso è qui: si vedono le frasi di adesso.
                _risposte = Incendio.Gestore.Motore.Risposte(_chiede);
                Mostra();
            }
            else if (tace > Silenzio) Parla(_detto.StartsWith("Mi sente? ") ? _detto : "Mi sente? " + _detto);
        }

        void LateUpdate()
        {
            var g = Incendio.Gestore;
            var serve = g != null && g.InCorso && !g.Motore.Completato("chiamare-soccorsi");
            corpo.SetActive(serve);
            presa.enabled = serve;
            if (!serve || presa.isSelected) return;
            // Alla cintura, a sinistra e un po' avanti: segue il corpo, non lo sguardo in su e in giù.
            var testa = Giocatore.Attuale.Testa;
            var avanti = Vector3.ProjectOnPlane(testa.forward, Vector3.up);
            if (avanti.sqrMagnitude < 0.01f) return;
            var giro = Quaternion.LookRotation(avanti);
            presa.transform.SetPositionAndRotation(testa.position + giro * new Vector3(-0.2f, -0.5f, 0.32f), giro * Quaternion.Euler(50, 0, 0));
        }
    }
}

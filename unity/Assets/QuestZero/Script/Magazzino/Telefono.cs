using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>
    /// Telefono aziendale alla cintura: si prende in mano o si usa da lì, si compone il numero e si toccano le frasi
    /// da dire. Non dice mai se una frase va bene o che cosa manca (RF-2).
    /// </summary>
    public sealed class Telefono : ParteIncendio
    {
        public const string Chiamata = "informazioni-chiamata";
        const float Silenzio = 6;

        [SerializeField] PresaVicina presa;
        [SerializeField] GameObject corpo, tastiera, elenco;
        [SerializeField] TMP_Text schermo;
        [SerializeField] Button[] cifre, frasi;
        [SerializeField] Button cancella, chiama, riaggancia;

        string _numero = "";
        string[] _voci;
        bool _inLinea;
        float _ultima;

        public bool InLinea => _inLinea;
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
                frasi[i].onClick.AddListener(() => Di(n));
            }
        }

        protected override void Ripristina()
        {
            _inLinea = false;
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
            if (!Incendio.Gestore.InCorso || Incendio.Gestore.Motore.Percorso == Scenario.MotoreScenario.Controllo)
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
            var opzioni = Incendio.Gestore.Motore.Opzioni(Chiamata).ToArray();
            _voci = opzioni.Select(o => o.Id).ToArray();
            for (var i = 0; i < frasi.Length; i++)
            {
                frasi[i].gameObject.SetActive(i < _voci.Length);
                if (i >= _voci.Length) continue;
                frasi[i].interactable = !Incendio.Gestore.Motore.Presa(Chiamata, _voci[i]);
                frasi[i].GetComponentInChildren<TMP_Text>(true).text = opzioni[i].Etichetta;
            }
            _inLinea = true;
            _ultima = Time.time;
            schermo.text = _numero + ", pronto?";
            Mostra();
        }

        void Di(int n)
        {
            Incendio.Gestore.Scegli(Chiamata, _voci[n]);
            frasi[n].interactable = false; // detta
            _ultima = Time.time;
            schermo.text = "Va bene.";
        }

        /// <summary>Chiude la telefonata, se è aperta: con il tasto rosso, o uscendo dall'edificio.</summary>
        public void Riaggancia()
        {
            var parlava = _inLinea;
            _inLinea = false;
            Suona?.Invoke("telefono-chiudi");
            if (parlava) Incendio.Gestore.Conferma(Chiamata);
            Componi("");
            Mostra();
        }

        void Mostra()
        {
            tastiera.SetActive(!_inLinea);
            elenco.SetActive(_inLinea);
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
            if (frasi.Take(_voci.Length).All(f => !f.interactable))
            {
                if (tace > 1.5f) Riaggancia(); // detto tutto, chiude l'operatore
            }
            else if (tace > Silenzio) schermo.text = "Mi dica altro.";
        }

        void LateUpdate()
        {
            var g = Incendio.Gestore;
            var serve = g != null && (g.InCorso ? !g.Motore.Completato("chiamare-soccorsi") : g.Pratica?.Cartello?.Evidenzia == "telefono"); // nella pratica si prova a prenderlo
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

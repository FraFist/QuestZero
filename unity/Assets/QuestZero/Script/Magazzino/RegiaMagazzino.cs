using System.Collections.Generic;
using System.Linq;
using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Mette la scena come dice la variante e riferisce al motore ciò che dipende dal luogo: porta tagliafuoco chiusa
    /// quando si esce, con tutti al riparo, collega portato in salvo, uscita, rientro, montacarichi. Le posizioni restano qui (RNF-13).
    /// </summary>
    public sealed class RegiaMagazzino : ParteIncendio
    {
        [System.Serializable]
        public struct Porta
        {
            public string sigla;
            [Tooltip("Posto della porta nell'elenco di AmbienteMagazzino")]
            public int indice;
            [Tooltip("Locale chiuso dalla porta: centro e misure in metri")]
            public Bounds locale;
            [Tooltip("Centro del passaggio, a terra")]
            public Vector3 soglia;
        }

        [SerializeField] AmbienteMagazzino ambiente;
        [SerializeField] Collega collega;
        [SerializeField] PannelloScelta valutazione;
        [SerializeField] Porta[] porte;
        [SerializeField] PericoloGiro[] pericoli;
        [Tooltip("Uscite, con la sigla come nome: la freccia blu guarda fuori")]
        [SerializeField] Transform[] uscite;
        [SerializeField] Bounds edificio = new Bounds(new Vector3(17.4f, 4, -17.4f), new Vector3(34.8f, 12, 34.8f));
        [SerializeField] ConseguenzeIncendio conseguenze;
        [SerializeField] FumoAmbiente fumoMagazzino, fumoImballaggi, fumoRicarica, fumoUscita;
        [SerializeField] GameObject fumoCabina;

        GestoreScenario _g;
        Vector3 _fuoco;
        bool _fuori, _uscito, _salvo;
        float _aspetta;
        Transform _uscita;

        public Transform UltimaUscita => _uscita;

        void Awake()
        {
            valutazione.Condizione = VedeIlFuoco;
            ambiente.PuoUsare = PuoUsare;
            foreach (var p in pericoli.Where(p => p.Chiave == "portaBloccata"))
                p.Risolto += () =>
                {
                    var o = ambiente.oggetti[porte.First(x => x.sigla == p.Sigla).indice];
                    if (o.Aperto) ambiente.Usa(o); // tolto il cuneo, si chiude da sola
                };
            ambiente.MontacarichiFermo += acceso =>
            {
                fumoCabina.SetActive(acceso);
                if (acceso) _g.SegnalaErrore("montacarichi-usato");
            };
        }

        protected override void OnEnable()
        {
            _g = Incendio.Gestore;
            base.OnEnable();
        }

        string Punto(string chiave) =>
            _g.Motore?.Variante != null && _g.Motore.Variante.Punti.TryGetValue(chiave, out var p) ? p : null;

        protected override void Ripristina()
        {
            _fuori = _uscito = _salvo = false;
            _aspetta = 0;
            _uscita = null;
            fumoCabina.SetActive(false);
            var scelta = conseguenze.GetComponent<SceltaFuoco>();
            _fuoco = scelta.Posto(Punto("innesco"));

            // Il fumo nasce dove brucia e passa agli altri locali finché le porte sono aperte.
            var zone = new[] { fumoMagazzino, fumoImballaggi, fumoRicarica };
            var qui = Dentro("PT1", _fuoco) ? fumoImballaggi : Dentro("PT2", _fuoco) ? fumoRicarica : fumoMagazzino;
            foreach (var z in zone) z.ArrivaDa(z == qui ? null : qui == fumoMagazzino || z == fumoMagazzino ? qui : fumoMagazzino);
            conseguenze.Fumo = qui;

            var invasa = uscite.FirstOrDefault(u => u.name == Punto("uscitaInvasa"));
            fumoUscita.gameObject.SetActive(invasa != null);
            if (invasa != null) fumoUscita.transform.SetPositionAndRotation(invasa.position - invasa.forward * 1.2f, invasa.rotation);
        }

        bool Dentro(string porta, Vector3 punto)
        {
            var l = porte.First(p => p.sigla == porta).locale;
            punto.y = l.center.y;
            return l.Contains(punto);
        }

        bool VedeIlFuoco()
        {
            var f = FuocoVr.Attuale;
            if (f == null || !f.Visibile) return false;
            var testa = Giocatore.Attuale.Testa;
            var verso = f.transform.position + Vector3.up * 0.9f - testa.position;
            if (verso.magnitude > 11 || Vector3.Angle(Vector3.ProjectOnPlane(testa.forward, Vector3.up), Vector3.ProjectOnPlane(verso, Vector3.up)) > 50) return false;
            return !Physics.Raycast(testa.position, verso, out var urto, verso.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   || urto.distance > verso.magnitude - 1.6f;
        }

        // --- Porte tagliafuoco ---

        bool PuoUsare(AmbienteMagazzino.Oggetto o)
        {
            var i = System.Array.IndexOf(ambiente.oggetti, o);
            var porta = porte.FirstOrDefault(p => p.indice == i).sigla;
            if (porta == null || !o.Aperto) return true;
            var cuneo = pericoli.FirstOrDefault(p => p.Chiave == "portaBloccata" && p.Sigla == porta && p.Presente);
            if (cuneo != null)
            {
                cuneo.Segnala(); // durante il giro toglie il cuneo e chiude; dopo, il cuneo tiene la porta aperta
                if (cuneo.Presente) _g.Avvisa("Un cuneo tiene aperta la porta: non si chiude.");
                return false;
            }
            if (_g.Motore.Percorso == MotoreScenario.Controllo || porta != Punto("porta")) return true;
            var fuoco = Dentro(porta, _fuoco);
            if (Dentro(porta, Giocatore.Attuale.Testa.position) == fuoco)
            {
                _g.Avvisa("Sei dalla parte del fuoco: prima passa la porta, poi chiudila alle tue spalle.");
                return false;
            }
            if (!_g.Motore.Completato("assistere-collega") && Dentro(porta, collega.transform.position) == fuoco)
            {
                _g.Avvisa("Il collega è ancora dall'altra parte: non chiuderlo dentro.");
                return false;
            }
            return true;
        }

        void Update()
        {
            if (!_g.InCorso || _g.Motore.Percorso == MotoreScenario.Controllo) return;
            var porta = Punto("porta");
            var testa = Giocatore.Attuale.Testa.position;
            if (porta != null)
            {
                var p = porte.First(x => x.sigla == porta);
                var fuoco = Dentro(porta, _fuoco);
                if (!_salvo && collega.Calmo && Dentro(porta, collega.Partenza) == fuoco &&
                    Dentro(porta, collega.transform.position) != fuoco && Dentro(porta, testa) != fuoco) Salvo();
            }
            Fumo();
            PorteDelCollega(testa);
            Uscite(testa);
        }

        /// <summary>Il fumo passa finché le porte dei due locali sono aperte.</summary>
        void Fumo()
        {
            var imballaggi = Aperta("PT1");
            var ricarica = Aperta("PT2");
            fumoImballaggi.PassaggioAperto = imballaggi;
            fumoRicarica.PassaggioAperto = ricarica;
            fumoMagazzino.PassaggioAperto = Dentro("PT1", _fuoco) ? imballaggi : ricarica;
        }

        bool Aperta(string porta) => ambiente.oggetti[porte.First(p => p.sigla == porta).indice].Progresso > 0.05f;

        /// <summary>Se sulla sua strada c'è una porta chiusa, il collega la apre invece di attraversarla.</summary>
        void PorteDelCollega(Vector3 testa)
        {
            if (!collega.Calmo) return;
            foreach (var p in porte)
            {
                var o = ambiente.oggetti[p.indice];
                if (o.Aperto || Dentro(p.sigla, testa) == Dentro(p.sigla, collega.transform.position)) continue;
                var soglia = new Vector3(p.soglia.x, 0, p.soglia.z);
                if (Vector3.Distance(new Vector3(collega.transform.position.x, 0, collega.transform.position.z), soglia) < 1.6f) ambiente.Usa(o);
            }
        }

        /// <summary>Vale com'è la porta quando si esce: chiusa, e nessuno rimasto dalla parte del fuoco.</summary>
        void ControllaPorta()
        {
            var porta = Punto("porta");
            if (porta == null || Aperta(porta)) return;
            if (!_salvo && Dentro(porta, collega.transform.position) == Dentro(porta, _fuoco)) return;
            _g.Completa("chiudere-porte");
        }

        void Salvo()
        {
            _salvo = true;
            _g.Completa("assistere-collega");
        }

        // --- Uscite ---

        void Uscite(Vector3 testa)
        {
            // Un margine diverso per uscire e per rientrare: sulla soglia non si conta due volte.
            var muri = edificio;
            muri.Expand(new Vector3(_fuori ? 0 : 1.2f, 0, _fuori ? 0 : 1.2f));
            var dentro = muri.Contains(testa);
            if (_fuori && dentro)
            {
                _fuori = false;
                if (_uscito) _g.SegnalaErrore("rientro-prima-cessato-allarme");
            }
            else if (!_fuori && !dentro)
            {
                _fuori = true;
                _aspetta = 0;
                _uscita = uscite.OrderBy(u => (u.position - testa).sqrMagnitude).First();
            }
            if (!_fuori || _uscito) return;
            if (!_salvo && collega.Calmo)
            {
                // Ti segue: gli si lascia il tempo di passare la porta.
                var vicino = Vector3.Distance(collega.transform.position, _uscita.position) < 3 || !edificio.Contains(collega.transform.position);
                _aspetta += Time.deltaTime;
                if (vicino) Salvo();
                else if (_aspetta < 8 && Vector3.Distance(collega.transform.position, testa) < 18) return;
            }
            _uscito = true;
            ControllaPorta();
            _g.Completa("raggiungere-uscita");
            if (_g.HaCommesso("collega-abbandonato"))
                collega.AllaPorta(_uscita.position - _uscita.forward * 1.3f, _uscita.position);
        }
    }
}

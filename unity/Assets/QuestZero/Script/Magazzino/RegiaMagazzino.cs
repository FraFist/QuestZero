using System.Collections.Generic;
using System.Linq;
using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Mette la scena come dice la variante e riferisce al motore ciò che dipende dal luogo: porta tagliafuoco chiusa
    /// con tutti al riparo, collega portato in salvo, uscita, rientro, montacarichi. Le posizioni restano qui (RNF-13).
    /// </summary>
    public sealed class RegiaMagazzino : ParteIncendio
    {
        [System.Serializable]
        public struct Porta
        {
            public string sigla;
            [Tooltip("Posto di ogni anta nell'elenco di AmbienteMagazzino; il cuneo blocca solo la prima")]
            public int[] ante;
            [Tooltip("Locale chiuso dalla porta: centro e misure in metri")]
            public Bounds locale;
            [Tooltip("Centro del passaggio, a terra")]
            public Vector3 soglia;
            [Tooltip("Pulsanti a muro, uno per lato")]
            public Azionabile[] pulsanti;
            [Tooltip("Spia dell'elettromagnete di ogni anta: accesa quando la tiene")]
            public Renderer[] spie;
        }

        [SerializeField] AmbienteMagazzino ambiente;
        [SerializeField] Collega collega;
        [SerializeField] Porta[] porte;
        [SerializeField] Material spiaSpenta;
        [SerializeField] PericoloGiro[] pericoli;
        [Tooltip("Uscite, con la sigla come nome: la freccia blu guarda fuori")]
        [SerializeField] Transform[] uscite;
        [SerializeField] Bounds edificio = new Bounds(new Vector3(17.4f, 4, -17.4f), new Vector3(34.8f, 12, 34.8f));
        [SerializeField] ConseguenzeIncendio conseguenze;
        [SerializeField] FumoAmbiente fumoMagazzino, fumoImballaggi, fumoRicarica, fumoUscita;
        [SerializeField] GameObject fumoCabina;

        GestoreScenario _g;
        Vector3 _fuoco;
        const float ChiusuraAutomatica = 6;

        bool _avvisato, _fuori, _uscito, _salvo, _cominciato, _tardi, _giaFuori;
        float _aspetta;
        Transform _uscita;

        public Transform UltimaUscita => _uscita;

        void Awake()
        {
            ambiente.PuoUsare = PuoUsare;
            // Si sbaglia ad andare verso la porta, non a passare lì vicino con il naspo.
            fumoUscita.GetComponentInChildren<ZonaPericolo>(true).Stringi = 1.2f;
            foreach (var p in porte)
                foreach (var b in p.pulsanti) b.Usato += () => Muovi(p, !Aperta(p.sigla));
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
            _fuori = _uscito = _salvo = _cominciato = _tardi = _giaFuori = false;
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

        /// <summary>
        /// Dalla stessa parte della porta tagliafuoco dove è scoppiato l'incendio: si esce passando la porta e chiudendola
        /// alle spalle, non da un'uscita accanto al fuoco con la porta spalancata sul magazzino.
        /// </summary>
        public bool DallaParteDelFuoco(Vector3 punto) => Punto("porta") is string porta && Dentro(porta, punto) && Dentro(porta, _fuoco);

        bool Dentro(string porta, Vector3 punto)
        {
            var l = porte.First(p => p.sigla == porta).locale;
            punto.y = l.center.y;
            return l.Contains(punto);
        }

        // --- Porte tagliafuoco ---

        bool PuoUsare(AmbienteMagazzino.Oggetto o)
        {
            if (!o.Aperto && Guidata && VersoFuori(o) && Trattenuta()) return false;
            var i = System.Array.IndexOf(ambiente.oggetti, o);
            var porta = porte.FirstOrDefault(p => p.ante[0] == i).sigla;
            if (porta == null || !o.Aperto) return true;
            // Il cuneo la blocca anche se la si spinge; senza, si chiude e si riapre quando si vuole.
            return !pericoli.Any(p => p.Chiave == "portaBloccata" && p.Sigla == porta && p.Presente);
        }

        // --- Con la guida (RF-48) ---

        bool Guidata => _g.InCorso && _g.Motore.Guidata;

        bool VersoFuori(AmbienteMagazzino.Oggetto o) => o.movimenti.Length > 0 && o.movimenti.Any(m => m.parte != null && uscite.Any(u =>
            Mathf.Abs(u.position.y - m.parte.position.y) < 2.5f && new Vector2(u.position.x - m.parte.position.x, u.position.z - m.parte.position.z).magnitude < 1.7f));

        /// <summary>Se manca un passo la porta d'uscita avvisa una volta, poi si apre lo stesso; dopo essere usciti resta chiusa.</summary>
        bool Trattenuta()
        {
            var codice = _uscito ? "rientro-prima-cessato-allarme" : Impedimento();
            if (codice != null) _g.SegnalaErrore(codice);
            return codice != null;
        }

        string Impedimento()
        {
            var fatti = new List<string>();
            var testa = Giocatore.Attuale.Testa.position;
            if (collega.Calmo) fatti.Add("assistere-collega");
            if (Punto("porta") is string porta && !Aperta(porta)) fatti.Add("chiudere-porte");
            return _g.Motore.Impedimento("raggiungere-uscita", fatti.ToArray());
        }

        /// <summary>Prima dell'incendio si poteva uscire: le porte rimaste aperte si richiudono, e così dopo essere usciti.</summary>
        void RichiudiUscite(Vector3 testa)
        {
            // Oltre i quattro metri: con un clic si apre da quasi tre, e non deve richiudersi in faccia.
            foreach (var o in ambiente.oggetti)
                if (o.Aperto && VersoFuori(o) && Vector3.Distance(o.movimenti[0].parte.position, testa) > 4 &&
                    Vector3.Distance(o.movimenti[0].parte.position, collega.transform.position) > 2) ambiente.Usa(o);
        }

        /// <summary>Il pulsante della porta dal lato di chi guarda.</summary>
        public Azionabile PulsantePorta(string sigla, Vector3 da) => sigla == null ? null
            : porte.First(p => p.sigla == sigla).pulsanti.OrderBy(b => Vector3.Distance(b.transform.position, da)).First();

        /// <summary>«Fallo per me».</summary>
        public void ChiudiPorta()
        {
            if (Punto("porta") is string porta) Muovi(porte.First(p => p.sigla == porta), false);
        }

        /// <summary>«Fallo per me»: chi gioca e il collega sono già fuori, al punto di raccolta.</summary>
        public void TuttiFuori(Vector3 dove)
        {
            _fuori = _uscito = _salvo = true;
            _uscita = uscite.OrderBy(u => (u.position - dove).sqrMagnitude).First();
            ChiudiPorta();
            var arrivo = new GameObject("Arrivo").transform;
            arrivo.SetPositionAndRotation(dove, Quaternion.identity);
            Giocatore.Attuale.Sposta(arrivo);
            Destroy(arrivo.gameObject);
            collega.Fuori(dove + new Vector3(1.6f, 0, 0.3f));
        }

        Material _spiaAccesa;

        void Magneti()
        {
            foreach (var p in porte)
                for (var i = 0; i < p.spie.Length; i++)
                {
                    if (_spiaAccesa == null) _spiaAccesa = p.spie[i].sharedMaterial;
                    p.spie[i].sharedMaterial = ambiente.oggetti[p.ante[i]].Progresso > 0.99f ? _spiaAccesa : spiaSpenta;
                }
        }

        void Update()
        {
            Magneti();
            if (!_g.InCorso || _g.Motore.Percorso == MotoreScenario.Controllo) return;
            var testa = Giocatore.Attuale.Testa.position;
            if (!_cominciato)
            {
                _cominciato = true;
                _fuori = _giaFuori = !edificio.Contains(testa); // chi è già fuori non è ancora "uscito": prima deve rientrare
            }
            var porta = Punto("porta");
            if (porta != null)
            {
                var fuoco = Dentro(porta, _fuoco);
                var tuttiFuori = Dentro(porta, testa) != fuoco && Dentro(porta, collega.transform.position) != fuoco;
                if (!_salvo && collega.Calmo && Dentro(porta, collega.Partenza) == fuoco && tuttiFuori) Salvo();
                if (tuttiFuori && !_uscito) ControllaPorta();
                if (Guidata) _g.Guida.Pronto("chiudere-porte", tuttiFuori && collega.Calmo && !_uscito);
                ChiudiDaSola(porta);
            }
            Fumo();
            PorteDelCollega(testa);
            if (Guidata) RichiudiUscite(testa);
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

        /// <summary>È chiusa solo quando lo sono tutte le ante.</summary>
        bool Aperta(string porta) => porte.First(p => p.sigla == porta).ante.Any(i => ambiente.oggetti[i].Progresso > 0.05f);

        void Muovi(Porta p, bool apri)
        {
            foreach (var i in p.ante)
                if (ambiente.oggetti[i].Aperto != apri) ambiente.Usa(ambiente.oggetti[i]);
        }

        /// <summary>Se sulla sua strada c'è una porta chiusa, il collega la apre invece di attraversarla.</summary>
        void PorteDelCollega(Vector3 testa)
        {
            if (!collega.Calmo) return;
            foreach (var p in porte)
            {
                if (p.ante.All(i => ambiente.oggetti[i].Aperto) || Dentro(p.sigla, testa) == Dentro(p.sigla, collega.transform.position)) continue;
                var soglia = new Vector3(p.soglia.x, 0, p.soglia.z);
                if (Vector3.Distance(new Vector3(collega.transform.position.x, 0, collega.transform.position.z), soglia) < 1.6f) Muovi(p, true);
            }
        }

        /// <summary>All'uscita basta che sia chiusa: chi ha lasciato dentro il collega ha già il suo errore.</summary>
        void ControllaPorta()
        {
            var porta = Punto("porta");
            if (porta != null && !Aperta(porta)) _g.Completa("chiudere-porte");
        }

        /// <summary>Chi esce senza averla chiusa la vede chiudersi dopo, quando il fumo è già passato: l'errore resta.</summary>
        void ChiudiDaSola(string porta)
        {
            if (!_uscito || _tardi) return;
            _aspetta += Time.deltaTime;
            if (_aspetta < ChiusuraAutomatica) return;
            _tardi = true;
            Muovi(porte.First(p => p.sigla == porta), false);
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
                _fuori = _giaFuori = false;
                if (_uscito) _g.SegnalaErrore("rientro-prima-cessato-allarme");
            }
            else if (!_fuori && !dentro)
            {
                _fuori = true;
                _avvisato = false;
                _aspetta = 0;
                _uscita = uscite.OrderBy(u => (u.position - testa).sqrMagnitude).First();
            }
            // Rientrato: fumo denso davanti agli occhi, si può solo tornare fuori.
            if (!_fuori && _uscito && !Guidata && VeloVista.Attuale != null) VeloVista.Attuale.Tieni(0.75f);
            if (!_fuori || _giaFuori || _uscito) return;
            if (!_salvo && collega.Calmo)
            {
                // Ti segue: gli si lascia il tempo di passare la porta.
                var vicino = Vector3.Distance(collega.transform.position, _uscita.position) < 3 || !edificio.Contains(collega.transform.position);
                _aspetta += Time.deltaTime;
                if (vicino) Salvo();
                else if (_aspetta < 8 && Vector3.Distance(collega.transform.position, testa) < 18) return;
                else if (Guidata)
                {
                    collega.Fuori(_uscita.position);
                    Salvo();
                }
            }
            ControllaPorta();
            if (Guidata && Impedimento() is string manca)
            {
                if (!_avvisato) _g.SegnalaErrore(manca);
                _avvisato = true; // si può tornare dentro a finire; chi resta fuori dopo l'avviso è uscito
                return;
            }
            _uscito = true;
            _aspetta = 0;
            _g.Completa("raggiungere-uscita");
            if (_g.HaCommesso("collega-abbandonato"))
                collega.AllaPorta(_uscita.position - _uscita.forward * 1.3f, _uscita.position);
        }
    }
}

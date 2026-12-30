using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace QuestZero.Scenario
{
    /// <summary>Cosa cambia nella partita dopo un'opzione, un obiettivo, un errore o una regola.</summary>
    public sealed class Effetti
    {
        public IReadOnlyList<string> Imposta;
        public IReadOnlyList<string> Togli;
        /// <summary>Percorso a cui si passa; null se non cambia.</summary>
        public string Percorso;
    }

    public sealed class Obiettivo
    {
        public string Id;
        public string Etichetta;
        public string Istruzione;
        public int Punti;
        /// <summary>"controllo", "incendio" o "evacuazione".</summary>
        public string Fase;
        /// <summary>Obiettivi che devono venire prima, se fanno parte del percorso attivo.</summary>
        public IReadOnlyList<string> Dopo;
        /// <summary>Codice di errore se questo obiettivo viene saltato.</summary>
        public string SeSaltato;
        /// <summary>Saltarlo rompe la sequenza di sicurezza (RF-13), non è solo un errore.</summary>
        public bool Sequenza;
        /// <summary>Testo da mostrare quando si completa; null se nessuno.</summary>
        public string Conseguenza;
        public Effetti Effetti;
        internal Casi<Obiettivo> Casi;
    }

    public sealed class Opzione
    {
        public string Id;
        public string Etichetta;
        public bool Corretta;
        public int Punti;
        /// <summary>Cosa succede dopo la scelta (RF-2).</summary>
        public string Conseguenza;
        /// <summary>Codice di errore del catalogo; solo se la scelta è sbagliata.</summary>
        public string Errore;
        /// <summary>Obiettivo che la scelta completa; null se nessuno.</summary>
        public string Completa;
        public Effetti Effetti;
        /// <summary>Che cosa chiede l'operatore per avere questo dato; null se non è una domanda.</summary>
        public string Domanda;
        internal IReadOnlyList<Risposta> Risposte;
        /// <summary>Per la scheda finale, se il dato detto non è vero.</summary>
        internal string ConseguenzaSbagliata;
        internal Condizione Se;
        internal Casi<Opzione> Casi;
    }

    /// <summary>Una frase che si può rispondere a una domanda. È vera o no secondo ciò che succede in quel momento.</summary>
    public sealed class Risposta
    {
        public string Testo;
        /// <summary>Risposta vaga: non è uno sbaglio, ma l'operatore chiede ancora, con queste parole.</summary>
        public string Insiste;
        /// <summary>Mai vera in questo scenario.</summary>
        internal bool Falsa;
        internal Condizione Se;
        /// <summary>Oltre a Se deve valere almeno uno di questi stati; vuoto = basta Se.</summary>
        internal IReadOnlyList<string> UnoDi;
        /// <summary>Con uno di questi stati non si propone: sarebbe vera solo a metà.</summary>
        internal IReadOnlyList<string> Escludi;

        internal bool Vera(ICollection<string> stati) => Insiste == null && !Falsa && Se.Vale(stati) && (UnoDi.Count == 0 || Uno(UnoDi, stati));
        internal bool SiPropone(ICollection<string> stati) => !Uno(Escludi, stati);

        /// <summary>Almeno uno vale; "!stato" vale quando lo stato è spento.</summary>
        static bool Uno(IEnumerable<string> tra, ICollection<string> stati) =>
            tra.Any(t => t.StartsWith("!") ? !stati.Contains(t.Substring(1)) : stati.Contains(t));
    }

    public sealed class Scelta
    {
        public string Id;
        public string Etichetta;
        /// <summary>Si prendono più opzioni e poi si conferma, come nella chiamata ai soccorsi.</summary>
        public bool Multipla;
        /// <summary>Si chiude al primo colpo, anche se la risposta è sbagliata.</summary>
        public bool Definitiva;
        /// <summary>Solo per le scelte multiple: obiettivo completato dalla conferma.</summary>
        public string Completa;
        /// <summary>Solo per le scelte multiple: errore se alla conferma manca un'opzione giusta.</summary>
        public string SeIncompleta;
        public string ConseguenzaIncompleta;
        /// <summary>Dopo una risposta giusta se ne può dare un'altra diversa, come cambiare estintore. I punti contano una volta.</summary>
        public bool Riapribile;
        /// <summary>Lo stesso codice di errore conta una volta sola in tutta la scelta.</summary>
        public bool ErroreUnaVolta;
        /// <summary>Che cosa dice l'operatore quando ha tutti i dati, uguale anche se qualcuno è sbagliato; null se non è una telefonata.</summary>
        public string Commiato;
        public IReadOnlyList<Opzione> Opzioni;
        internal Condizione Se;
    }

    /// <summary>Un errore del catalogo, con quello che succede quando capita fuori da una scelta.</summary>
    public sealed class Errore
    {
        public string Codice;
        public string Etichetta;
        public bool Critico;
        public string Conseguenza;
        public bool Ripetibile;
        public Effetti Effetti;
    }

    public sealed class Zona
    {
        public string Id;
        public string Etichetta;
        public string Conseguenza;
        public bool Critica;
    }

    /// <summary>Quanto rende un estinguente, in una certa condizione.</summary>
    public sealed class Agente
    {
        public string Id;
        /// <summary>Intensità tolta al secondo. Negativo: alimenta il fuoco.</summary>
        public double AlSecondo;
        /// <summary>Secondi di getto disponibili; 0 = senza limite (naspo).</summary>
        public double CaricaS;
        /// <summary>Sotto questa intensità non riesce ad andare: con la CO2 le braci restano accese.</summary>
        public double Minimo;
        /// <summary>Metri fra ugello e fuoco. Oltre il massimo il getto non arriva; 0 = senza limite.</summary>
        public double DistanzaMinima, DistanzaMassima;
        /// <summary>Scelta e opzione da registrare quando comincia a uscire: prenderlo in mano non è ancora un errore.</summary>
        public string Scelta, Opzione;
        internal Casi<Agente> Casi;
    }

    public sealed class DefinizioneFuoco
    {
        public double Iniziale;
        public double CrescitaAlSecondo;
        public double SogliaEsteso;
        /// <summary>Obiettivo completato quando il fuoco si spegne.</summary>
        public string Completa;
        /// <summary>Scelta da registrare in base alla mira; null se la mira non è una scelta.</summary>
        public string SceltaGetto;
        public double GettoDopoS;
        public IReadOnlyDictionary<string, Agente> Agenti;
        internal Condizione Se;
    }

    public sealed class Regola
    {
        public double DopoS;
        public string Errore;
        public string Completa;
        /// <summary>Testo da mostrare al partecipante; null se nessuno.</summary>
        public string Messaggio;
        public Effetti Effetti;
        internal Condizione Se;
    }

    public sealed class Variante
    {
        public string Id;
        public IReadOnlyList<string> Stati;
        /// <summary>Nome dell'elemento → punto della pianta. Il motore non lo interpreta: serve alla scena.</summary>
        public IReadOnlyDictionary<string, string> Punti;
        /// <summary>Passi che qui non servono, per esempio perché non c'è una porta tagliafuoco vicina.</summary>
        public IReadOnlyList<string> Senza;

        /// <summary>Dove brucia. Null se la variante non lo dice.</summary>
        public string Innesco => Punti.TryGetValue("innesco", out var punto) ? punto : null;
    }

    /// <summary>Quale emergenza succede (RF-37): percorsi, scelte, fuoco, regole e varianti.</summary>
    public sealed class Situazione
    {
        public string Id;
        public string Etichetta;
        public string Apprendimento;
        /// <summary>Cosa si vede quando comincia l'emergenza.</summary>
        public string Avvio;
        /// <summary>Punti necessari per i livelli 1, 2, 3… (RF-7).</summary>
        public IReadOnlyList<int> SoglieLivelli;
        public string PercorsoIniziale;
        public IReadOnlyDictionary<string, IReadOnlyList<Obiettivo>> Percorsi;
        public IReadOnlyList<Scelta> Scelte;
        public DefinizioneFuoco Fuoco;
        public IReadOnlyList<Regola> Regole;
        public IReadOnlyList<Variante> Varianti;

        /// <summary>
        /// Estrae la variante di un tentativo. Se può, il fuoco parte da un punto diverso dalla volta prima;
        /// altrimenti cambia almeno la variante.
        /// </summary>
        public Variante Estrai(Random caso, string precedente = null)
        {
            var ultima = Varianti.FirstOrDefault(v => v.Id == precedente);
            var possibili = Varianti;
            if (ultima != null)
            {
                possibili = Varianti.Where(v => v != ultima && (ultima.Innesco == null || v.Innesco != ultima.Innesco)).ToList();
                if (possibili.Count == 0) possibili = Varianti.Where(v => v != ultima).ToList();
                if (possibili.Count == 0) possibili = Varianti;
            }
            return possibili.Count == 0 ? null : possibili[caso.Next(possibili.Count)];
        }
    }

    /// <summary>Testo del corso da leggere nel magazzino.</summary>
    public sealed class Scheda
    {
        public string Id, Titolo, Dove, Testo;
    }

    /// <summary>Elenco di stati che devono valere tutti; "!" davanti nega.</summary>
    internal sealed class Condizione
    {
        public readonly IReadOnlyList<string> Termini;
        public Condizione(IReadOnlyList<string> termini) => Termini = termini;

        public bool Vale(ICollection<string> stati)
        {
            foreach (var t in Termini)
                if (t[0] == '!' ? stati.Contains(t.Substring(1)) : !stati.Contains(t)) return false;
            return true;
        }
    }

    /// <summary>Versioni alternative di una voce della regia: vince la prima la cui condizione vale.</summary>
    internal sealed class Casi<T>
    {
        public readonly List<(Condizione se, T voce)> Elenco = new List<(Condizione, T)>();

        public T Scegli(T predefinita, ICollection<string> stati)
        {
            foreach (var (se, voce) in Elenco)
                if (se.Vale(stati)) return voce;
            return predefinita;
        }
    }

    /// <summary>
    /// Uno scenario letto da due file JSON (RNF-14):
    /// - il catalogo del contratto (docs/eventi-xapi.md), uguale a quello pubblicato nel database:
    ///   ID, etichette e criteri di superamento (RNF-15);
    /// - la regia, che serve solo al visore: situazioni, percorsi, punti, conseguenze, fuoco.
    /// Un file incoerente viene rifiutato subito, non a metà scenario.
    /// </summary>
    public sealed class DefinizioneScenario
    {
        static readonly string[] Fasi = { "controllo", "incendio", "evacuazione" };
        static readonly string[] StatiAutomatici =
        {
            MotoreScenario.FuocoAcceso, MotoreScenario.FuocoEsteso, MotoreScenario.FuocoGeneralizzato,
            MotoreScenario.FuocoSpento, MotoreScenario.FuocoMedio, MotoreScenario.EstintoreScarico,
            MotoreScenario.FuocoBraci, MotoreScenario.GettoAttivo, MotoreScenario.GettoCorto, MotoreScenario.GettoVicino,
        };

        public string Id { get; private set; }
        public string Versione { get; private set; }
        public string Nome { get; private set; }
        public IReadOnlyList<Obiettivo> Obiettivi { get; private set; }
        public IReadOnlyList<Scelta> Scelte { get; private set; }
        public IReadOnlyList<Errore> Errori { get; private set; }
        public IReadOnlyList<Zona> Zone { get; private set; }
        public IReadOnlyList<Situazione> Situazioni { get; private set; }
        /// <summary>Obiettivo di apprendimento da dichiarare al partecipante (RF-1); ogni situazione ha anche il suo.</summary>
        public string Apprendimento { get; private set; }
        /// <summary>Cosa dire all'inizio del giro di controllo; null se non c'è.</summary>
        public string AvvioControllo { get; private set; }
        public IReadOnlyList<Scheda> Schede { get; private set; }
        /// <summary>Punto della pianta → mezzi antincendio presenti.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Postazioni { get; private set; }
        /// <summary>Errore per un passo della sequenza saltato che non ne ha uno suo.</summary>
        internal string ErroreSequenza { get; private set; }
        public int ErroriMassimi { get; private set; }
        public int ErroriCriticiMassimi { get; private set; }
        public int TempoMassimoMs { get; private set; }
        public bool SequenzaObbligatoria { get; private set; }

        // Raccolti durante la lettura e controllati alla fine.
        readonly List<string> _termini = new List<string>();
        readonly HashSet<string> _statiImpostati = new HashSet<string>();
        readonly HashSet<string> _percorsiCitati = new HashSet<string>();
        readonly HashSet<string> _obiettiviCitati = new HashSet<string>();
        readonly HashSet<string> _erroriFuoriScelta = new HashSet<string>();
        readonly HashSet<string> _erroriNelleOpzioni = new HashSet<string>();

        DefinizioneScenario() { }

        /// <summary>La situazione ricevuta con l'abbinamento; null (nessuna scelta) vale la prima.</summary>
        /// <returns>Null se questo visore non la conosce: serve un nuovo codice.</returns>
        public Situazione TrovaSituazione(string id) =>
            id == null ? Situazioni[0] : Situazioni.FirstOrDefault(s => s.Id == id);

        public Errore TrovaErrore(string codice) => Errori.First(e => e.Codice == codice);

        public static DefinizioneScenario Leggi(string catalogoJson, string regiaJson)
        {
            var c = JObject.Parse(catalogoJson);
            var r = JObject.Parse(regiaJson);
            SoloCampi(r, "scenarioId", "livelli", "obiettivi", "scelte", "errori", "zone", "situazioni", "statiScena",
                "apprendimento", "avvioControllo", "erroreSequenza", "postazioni", "schede");
            var criteri = Campo(c, "passCriteria");
            var s = new DefinizioneScenario
            {
                Id = Testo(c, "scenarioId"),
                Versione = Testo(c, "scenarioVersion"),
                Nome = Testo(c, "name"),
                Apprendimento = Testo(r, "apprendimento"),
                AvvioControllo = (string)r["avvioControllo"],
                ErroreSequenza = Testo(r, "erroreSequenza"),
                Schede = (r["schede"] ?? new JArray()).Select(x => new Scheda
                {
                    Id = Testo(x, "id"), Titolo = Testo(x, "titolo"), Dove = Testo(x, "dove"), Testo = Testo(x, "testo"),
                }).ToList(),
                Postazioni = ((JObject)(r["postazioni"] ?? new JObject())).Properties()
                    .ToDictionary(p => p.Name, p => Elenco(p.Value)),
                ErroriMassimi = (int)Campo(criteri, "maxErrors"),
                ErroriCriticiMassimi = (int?)criteri["maxCriticalErrors"] ?? 0,
                TempoMassimoMs = (int)Campo(criteri, "maxCompletionTimeMs"),
                SequenzaObbligatoria = (bool)Campo(criteri, "sequenceRequired"),
            };
            Verifica(Testo(r, "scenarioId") == s.Id, "catalogo e regia sono di scenari diversi");
            foreach (var stato in Elenco(r["statiScena"])) s._statiImpostati.Add(stato);

            s.LeggiErrori(c, r);
            s.LeggiObiettivi(c, r);
            s.LeggiScelte(c, r);
            s.Zone = Voci(c, "zones", r, "zone", "id").Select(v =>
            {
                SoloCampi(v.regia, "conseguenza");
                return new Zona
                {
                    Id = v.id, Etichetta = Testo(v.catalogo, "label"), Conseguenza = Testo(v.regia, "conseguenza"),
                    Critica = (bool?)v.catalogo["critical"] ?? false,
                };
            }).ToList();
            s.Situazioni = Voci(c, "situations", r, "situazioni", "id")
                .Select(v => s.LeggiSituazione(v, Campo(r, "livelli"))).ToList();
            Verifica(s.Situazioni.Count > 0, "nessuna situazione");
            s.VerificaRiferimenti();
            return s;
        }

        void LeggiErrori(JObject c, JObject r)
        {
            var regia = Campo(r, "errori");
            Errori = Campo(c, "errors").Select(e =>
            {
                var codice = Testo(e, "code");
                var voce = regia[codice];
                if (voce != null) SoloCampi(voce, "conseguenza", "ripetibile", "imposta", "togli", "percorso");
                return new Errore
                {
                    Codice = codice, Etichetta = Testo(e, "label"), Critico = (bool?)e["critical"] ?? false,
                    Conseguenza = voce == null ? null : Testo(voce, "conseguenza"),
                    Ripetibile = (bool?)voce?["ripetibile"] ?? false,
                    Effetti = LeggiEffetti(voce),
                };
            }).ToList();
            StessiId(regia, Errori.Select(e => e.Codice), "errori", tuttiPresenti: false);
            Verifica(Errori.Select(e => e.Codice).Distinct().Count() == Errori.Count, "errori ripetuti nel catalogo");
        }

        void LeggiObiettivi(JObject c, JObject r)
        {
            Obiettivi = Voci(c, "objectives", r, "obiettivi", "id").Select(v =>
                ConCasi(v.regia, voce =>
                {
                    SoloCampi(voce, "fase", "punti", "istruzione", "dopo", "seSaltato", "sequenza", "conseguenza",
                        "imposta", "togli", "percorso");
                    var o = new Obiettivo
                    {
                        Id = v.id, Etichetta = Testo(v.catalogo, "label"), Istruzione = Testo(voce, "istruzione"),
                        Punti = (int)Campo(voce, "punti"), Fase = Testo(voce, "fase"), Dopo = Elenco(voce["dopo"]),
                        SeSaltato = (string)voce["seSaltato"], Sequenza = (bool?)voce["sequenza"] ?? false,
                        Conseguenza = (string)voce["conseguenza"], Effetti = LeggiEffetti(voce),
                    };
                    Verifica(Fasi.Contains(o.Fase), $"{o.Id}: fase sconosciuta \"{o.Fase}\"");
                    _obiettiviCitati.UnionWith(o.Dopo);
                    if (o.Sequenza && o.SeSaltato == null) o.SeSaltato = ErroreSequenza;
                    if (o.SeSaltato != null) _erroriFuoriScelta.Add(o.SeSaltato);
                    return o;
                }, (o, casi) => o.Casi = casi)).ToList();
        }

        void LeggiScelte(JObject c, JObject r)
        {
            Scelte = Voci(c, "choices", r, "scelte", "id").Select(v =>
            {
                SoloCampi(v.regia, "se", "multipla", "definitiva", "completa", "seIncompleta",
                    "conseguenzaIncompleta", "riapribile", "erroreUnaVolta", "commiato", "opzioni");
                var s = new Scelta
                {
                    Id = v.id, Etichetta = Testo(v.catalogo, "label"), Se = LeggiCondizione(v.regia["se"]),
                    Multipla = (bool?)v.regia["multipla"] ?? false, Definitiva = (bool?)v.regia["definitiva"] ?? false,
                    Completa = (string)v.regia["completa"], SeIncompleta = (string)v.regia["seIncompleta"],
                    ConseguenzaIncompleta = (string)v.regia["conseguenzaIncompleta"],
                    Riapribile = (bool?)v.regia["riapribile"] ?? false,
                    ErroreUnaVolta = (bool?)v.regia["erroreUnaVolta"] ?? false,
                    Commiato = (string)v.regia["commiato"],
                };
                Verifica(s.Multipla || (s.Completa == null && s.SeIncompleta == null),
                    s.Id + ": completa e seIncompleta valgono solo per le scelte multiple");
                if (s.Completa != null) _obiettiviCitati.Add(s.Completa);
                Verifica(s.SeIncompleta == null || s.ConseguenzaIncompleta != null, s.Id + ": manca conseguenzaIncompleta");
                Verifica(s.SeIncompleta == null || Errori.Any(e => e.Codice == s.SeIncompleta),
                    s.Id + ": errore non nel catalogo: " + s.SeIncompleta);
                if (s.SeIncompleta != null) _erroriNelleOpzioni.Add(s.SeIncompleta);
                var id = Campo(v.catalogo, "options").Select(o => o is JObject ? Testo(o, "id") : (string)o).ToList();
                var regia = Campo(v.regia, "opzioni");
                StessiId(regia, id, "opzioni di " + s.Id);
                s.Opzioni = id.Select(o => LeggiOpzione(s.Id, o, regia[o])).ToList();
                Verifica(s.Opzioni.All(o => (o.Domanda != null) == (s.Commiato != null)) && (s.Commiato == null || s.Multipla && s.SeIncompleta != null),
                    s.Id + ": in una telefonata ogni dato ha la sua domanda, e servono commiato e seIncompleta");
                return s;
            }).ToList();
        }

        Opzione LeggiOpzione(string scelta, string id, JToken regia) =>
            ConCasi(regia, voce =>
            {
                SoloCampi(voce, "etichetta", "corretta", "punti", "conseguenza", "errore", "completa",
                    "imposta", "togli", "percorso", "se", "domanda", "risposte", "conseguenzaSbagliata");
                var o = new Opzione
                {
                    Id = id, Etichetta = Testo(voce, "etichetta"), Corretta = (bool)Campo(voce, "corretta"),
                    Punti = (int?)voce["punti"] ?? 0, Conseguenza = Testo(voce, "conseguenza"),
                    Errore = (string)voce["errore"], Completa = (string)voce["completa"],
                    Effetti = LeggiEffetti(voce), Se = LeggiCondizione(voce["se"]),
                    Domanda = (string)voce["domanda"], ConseguenzaSbagliata = (string)voce["conseguenzaSbagliata"],
                    Risposte = (voce["risposte"] ?? new JArray()).Select(LeggiRisposta).ToList(),
                };
                Verifica(o.Domanda == null ? o.Risposte.Count == 0
                        : o.Corretta && o.Risposte.Any(x => x.Insiste == null) && (o.ConseguenzaSbagliata != null || o.Risposte.Count(x => x.Insiste == null) == 1),
                    $"{scelta}/{id}: una domanda vuole le sue risposte, e la conseguenza di quelle sbagliate");
                Verifica(o.Corretta ? o.Errore == null : Errori.Any(e => e.Codice == o.Errore),
                    $"{scelta}/{id}: serve un codice di errore del catalogo solo se la scelta è sbagliata");
                Verifica(o.Corretta || o.Punti == 0, $"{scelta}/{id}: una scelta sbagliata non dà punti");
                if (o.Errore != null) _erroriNelleOpzioni.Add(o.Errore);
                if (o.Completa != null) _obiettiviCitati.Add(o.Completa);
                return o;
            }, (o, casi) => o.Casi = casi);

        Risposta LeggiRisposta(JToken r)
        {
            SoloCampi(r, "testo", "falsa", "se", "unoDi", "escludi", "insiste");
            return new Risposta
            {
                Testo = Testo(r, "testo"), Insiste = (string)r["insiste"], Falsa = (bool?)r["falsa"] ?? false, Se = LeggiCondizione(r["se"]),
                UnoDi = LeggiCondizione(r["unoDi"]).Termini, Escludi = LeggiCondizione(r["escludi"]).Termini,
            };
        }

        Situazione LeggiSituazione((string id, JToken catalogo, JToken regia) v, JToken livelli)
        {
            SoloCampi(v.regia, "apprendimento", "avvio", "livelli", "percorsi", "scelte", "fuoco", "regole", "varianti");
            var percorsi = new Dictionary<string, IReadOnlyList<Obiettivo>>();
            string primo = null;
            foreach (var p in ((JObject)Campo(v.regia, "percorsi")).Properties())
            {
                primo = primo ?? p.Name;
                var id = Elenco(p.Value);
                Verifica(id.Count > 0 && id.Distinct().Count() == id.Count, $"{v.id}/{p.Name}: percorso vuoto o con doppioni");
                percorsi[p.Name] = id.Select(o => Obiettivi.FirstOrDefault(x => x.Id == o)
                    ?? throw new ArgumentException($"Scenario: {v.id}/{p.Name}: obiettivo sconosciuto {o}")).ToList();
            }
            Verifica(primo != null, v.id + ": nessun percorso");
            var s = new Situazione
            {
                Id = v.id, Etichetta = Testo(v.catalogo, "label"), Apprendimento = Testo(v.regia, "apprendimento"),
                Avvio = (string)v.regia["avvio"],
                SoglieLivelli = (v.regia["livelli"] ?? livelli).Select(l => (int)l).ToList(),
                Percorsi = percorsi, PercorsoIniziale = primo,
                Scelte = v.regia["scelte"] == null ? Scelte : Elenco(v.regia["scelte"]).Select(x =>
                    Scelte.FirstOrDefault(y => y.Id == x)
                    ?? throw new ArgumentException($"Scenario: {v.id}: scelta sconosciuta {x}")).ToList(),
                Fuoco = v.regia["fuoco"] == null ? null : LeggiFuoco(v.id, v.regia["fuoco"]),
                Regole = (v.regia["regole"] ?? new JArray()).Select(LeggiRegola).ToList(),
                Varianti = (v.regia["varianti"] ?? new JArray()).Select(LeggiVariante).ToList(),
            };
            Verifica(s.Varianti.Select(x => x.Id).Distinct().Count() == s.Varianti.Count, v.id + ": varianti ripetute");
            foreach (var (variante, passo) in s.Varianti.SelectMany(x => x.Senza.Select(o => (x.Id, o))))
            {
                Verifica(percorsi.Values.Any(p => p.Any(o => o.Id == passo)),
                    $"{v.id}/{variante}: \"senza\" cita un passo che non è nei percorsi: {passo}");
                Verifica(percorsi.Values.All(p => p[p.Count - 1].Id != passo),
                    $"{v.id}/{variante}: \"senza\" non può togliere l'ultimo passo: {passo}");
            }
            Verifica(s.Fuoco?.SceltaGetto == null || s.Scelte.Any(x => x.Id == s.Fuoco.SceltaGetto),
                v.id + ": la scelta del getto non è fra le scelte della situazione");
            foreach (var a in s.Fuoco?.Agenti.Values ?? Enumerable.Empty<Agente>())
                Verifica(a.Scelta == null ||
                         s.Scelte.Any(x => x.Id == a.Scelta && x.Opzioni.Any(o => o.Id == a.Opzione)),
                    $"{v.id}/{a.Id}: scelta o opzione dell'erogazione sconosciuta");
            // Il catalogo può ripetere passi e scelte della situazione: devono essere gli stessi.
            if (v.catalogo["objectives"] != null)
                Verifica(Elenco(v.catalogo["objectives"]).SequenceEqual(percorsi[primo].Select(o => o.Id)),
                    v.id + ": gli obiettivi del catalogo non sono quelli del primo percorso");
            if (v.catalogo["choices"] != null)
                Verifica(Elenco(v.catalogo["choices"]).SequenceEqual(s.Scelte.Select(x => x.Id)),
                    v.id + ": le scelte del catalogo non sono quelle della regia");
            return s;
        }

        DefinizioneFuoco LeggiFuoco(string situazione, JToken f)
        {
            SoloCampi(f, "se", "iniziale", "crescitaAlSecondo", "sogliaEsteso", "completa", "agenti", "getto");
            if (f["getto"] != null) SoloCampi(f["getto"], "scelta", "dopoS");
            var fuoco = new DefinizioneFuoco
            {
                Se = LeggiCondizione(f["se"]), Iniziale = (double)Campo(f, "iniziale"),
                CrescitaAlSecondo = (double)Campo(f, "crescitaAlSecondo"),
                SogliaEsteso = (double)Campo(f, "sogliaEsteso"), Completa = (string)f["completa"],
                SceltaGetto = f["getto"] == null ? null : Testo(f["getto"], "scelta"),
                GettoDopoS = (double?)f["getto"]?["dopoS"] ?? 0,
                Agenti = ((JObject)(f["agenti"] ?? new JObject())).Properties().ToDictionary(p => p.Name, p =>
                    ConCasi(p.Value, voce =>
                    {
                        SoloCampi(voce, "alSecondo", "caricaS", "minimo", "portata", "eroga");
                        var portata = voce["portata"]?.Select(x => (double)x).ToArray() ?? new double[2];
                        Verifica(portata.Length == 2, p.Name + ": portata = [minimo, massimo]");
                        var eroga = voce["eroga"];
                        if (eroga != null) SoloCampi(eroga, "scelta", "opzione");
                        return new Agente
                        {
                            Id = p.Name, AlSecondo = (double)Campo(voce, "alSecondo"),
                            CaricaS = (double?)voce["caricaS"] ?? 0, Minimo = (double?)voce["minimo"] ?? 0,
                            DistanzaMinima = portata[0],
                            DistanzaMassima = portata[1],
                            Scelta = eroga == null ? null : Testo(eroga, "scelta"),
                            Opzione = eroga == null ? null : Testo(eroga, "opzione"),
                        };
                    }, (a, casi) => a.Casi = casi)),
            };
            Verifica(fuoco.Iniziale > 0 && fuoco.Iniziale <= 1 && fuoco.CrescitaAlSecondo >= 0,
                situazione + ": intensità iniziale fra 0 e 1 e crescita non negativa");
            if (fuoco.Completa != null) _obiettiviCitati.Add(fuoco.Completa);
            return fuoco;
        }

        Regola LeggiRegola(JToken r)
        {
            SoloCampi(r, "se", "dopoS", "errore", "completa", "messaggio", "imposta", "togli", "percorso");
            Campo(r, "se");
            var regola = new Regola
            {
                Se = LeggiCondizione(r["se"]), DopoS = (double?)r["dopoS"] ?? 0, Errore = (string)r["errore"],
                Completa = (string)r["completa"], Messaggio = (string)r["messaggio"], Effetti = LeggiEffetti(r),
            };
            if (regola.Errore != null) _erroriFuoriScelta.Add(regola.Errore);
            if (regola.Completa != null) _obiettiviCitati.Add(regola.Completa);
            return regola;
        }

        Variante LeggiVariante(JToken v)
        {
            SoloCampi(v, "id", "stati", "punti", "senza");
            var stati = Elenco(v["stati"]);
            _statiImpostati.UnionWith(stati);
            return new Variante
            {
                Id = Testo(v, "id"), Stati = stati, Senza = Elenco(v["senza"]),
                Punti = ((JObject)(v["punti"] ?? new JObject())).Properties()
                    .ToDictionary(p => p.Name, p => (string)p.Value),
            };
        }

        Effetti LeggiEffetti(JToken voce)
        {
            var e = new Effetti
            {
                Imposta = Elenco(voce?["imposta"]), Togli = Elenco(voce?["togli"]), Percorso = (string)voce?["percorso"],
            };
            _statiImpostati.UnionWith(e.Imposta);
            if (e.Percorso != null) _percorsiCitati.Add(e.Percorso);
            foreach (var stato in e.Imposta.Concat(e.Togli))
                Verifica(!Automatico(stato), stato + " lo gestisce il motore, la regia non può cambiarlo");
            return e;
        }

        Condizione LeggiCondizione(JToken se)
        {
            var c = new Condizione(Elenco(se));
            _termini.AddRange(c.Termini.Select(t => t.TrimStart('!')));
            return c;
        }

        /// <summary>Legge una voce e le sue alternative ("casi"), ognuna completa dei campi non cambiati.</summary>
        T ConCasi<T>(JToken voce, Func<JToken, T> leggi, Action<T, Casi<T>> collega)
        {
            var semplice = (JObject)voce.DeepClone();
            semplice.Remove("casi");
            var casi = new Casi<T>();
            foreach (var caso in voce["casi"] ?? new JArray())
            {
                Campo(caso, "se");
                var unita = (JObject)semplice.DeepClone();
                foreach (var p in ((JObject)caso).Properties().Where(p => p.Name != "se")) unita[p.Name] = p.Value;
                casi.Elenco.Add((LeggiCondizione(caso["se"]), leggi(unita)));
            }
            var predefinita = leggi(semplice);
            collega(predefinita, casi);
            return predefinita;
        }

        internal static bool Automatico(string stato) => stato.Contains(":") || StatiAutomatici.Contains(stato);

        void VerificaRiferimenti()
        {
            foreach (var o in _obiettiviCitati)
                Verifica(Obiettivi.Any(x => x.Id == o), "obiettivo sconosciuto: " + o);
            foreach (var p in _percorsiCitati)
                Verifica(Situazioni.Any(s => s.Percorsi.ContainsKey(p)), "percorso sconosciuto: " + p);
            foreach (var e in _erroriFuoriScelta)
                Verifica(Errori.Any(x => x.Codice == e), "errore non nel catalogo: " + e);
            // Un errore che può capitare fuori da una scelta deve dire cosa succede (RF-2).
            foreach (var e in Errori)
                Verifica(e.Conseguenza != null ||
                         e.Codice == ErroreSequenza && !_erroriFuoriScelta.Contains(e.Codice) ||
                         _erroriNelleOpzioni.Contains(e.Codice) && !_erroriFuoriScelta.Contains(e.Codice),
                    "manca la conseguenza dell'errore " + e.Codice);
            foreach (var t in _termini) Verifica(Conosciuto(t), "stato mai impostato: " + t);
        }

        internal bool Conosciuto(string stato)
        {
            var i = stato.IndexOf(':');
            if (i < 0) return StatiAutomatici.Contains(stato) || _statiImpostati.Contains(stato);
            var nome = stato.Substring(i + 1);
            switch (stato.Substring(0, i))
            {
                case "fatto": return Obiettivi.Any(o => o.Id == nome);
                case "situazione": return Situazioni.Any(s => s.Id == nome);
                case "percorso": return Situazioni.Any(s => s.Percorsi.ContainsKey(nome));
                case "innesco": return true; // non ogni catalogo brucia dappertutto: i nomi li controlla docs/scenari/valida_scenari.py
                case "variante": return Situazioni.Any(s => s.Varianti.Any(v => v.Id == nome));
                default: return false;
            }
        }

        static IEnumerable<(string id, JToken catalogo, JToken regia)> Voci(JToken c, string nomeCatalogo,
            JToken r, string nomeRegia, string campoId)
        {
            var voci = Campo(c, nomeCatalogo).ToList();
            var regia = Campo(r, nomeRegia);
            StessiId(regia, voci.Select(v => Testo(v, campoId)), nomeRegia);
            return voci.Select(v => (Testo(v, campoId), v, regia[Testo(v, campoId)]));
        }

        /// <summary>Catalogo e regia devono parlare delle stesse cose, senza ID in più o doppi.</summary>
        static void StessiId(JToken regia, IEnumerable<string> catalogo, string dove, bool tuttiPresenti = true)
        {
            var attesi = catalogo.ToList();
            Verifica(attesi.Distinct().Count() == attesi.Count, dove + ": ID ripetuto nel catalogo");
            var presenti = ((JObject)regia).Properties().Select(p => p.Name).ToList();
            foreach (var id in presenti) Verifica(attesi.Contains(id), $"{dove}: \"{id}\" non è nel catalogo");
            if (!tuttiPresenti) return;
            foreach (var id in attesi) Verifica(presenti.Contains(id), $"{dove}: \"{id}\" manca nella regia");
        }

        /// <summary>Un campo scritto male verrebbe ignorato in silenzio: meglio rifiutarlo.</summary>
        internal static void SoloCampi(JToken o, params string[] ammessi)
        {
            foreach (var p in ((JObject)o).Properties())
                Verifica(ammessi.Contains(p.Name), $"campo sconosciuto \"{p.Name}\" in {o.Path}");
        }

        internal static IReadOnlyList<string> Elenco(JToken o) =>
            o == null || o.Type == JTokenType.Null ? Array.Empty<string>() : o.Select(x => (string)x).ToArray();

        internal static JToken Campo(JToken o, string nome) =>
            o[nome] ?? throw new ArgumentException($"Scenario: manca \"{nome}\" in {o.Path}");

        internal static string Testo(JToken o, string nome)
        {
            var testo = (string)Campo(o, nome);
            Verifica(!string.IsNullOrWhiteSpace(testo), $"\"{nome}\" vuoto in {o.Path}");
            return testo;
        }

        static void Verifica(bool condizione, string messaggio)
        {
            if (!condizione) throw new ArgumentException("Scenario: " + messaggio);
        }
    }
}

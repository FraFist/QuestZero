using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento;

namespace QuestZero.Scenario.Tests
{
    /// <summary>Annota gli eventi come testo, per confrontarli con quelli attesi.</summary>
    internal sealed class RegistroFinto : IRegistroEventi
    {
        public readonly List<string> Eventi = new List<string>();

        public void ScenarioIniziato(string variantId = null, bool guidato = false) =>
            Eventi.Add("inizio " + variantId + (guidato ? " guidato" : ""));
        public void AiutoDato(string passo, string tipo, int totali, string codice = null) =>
            Eventi.Add($"aiuto {passo} {tipo} {codice ?? "-"} {totali}");
        public void ObiettivoCompletato(string id, int n, int totali, int punti, int puntiTotali)
        {
            Assert.LessOrEqual(n, totali, id);
            Eventi.Add($"obiettivo {id} {n}/{totali} +{punti}={puntiTotali}");
        }
        public void SceltaEffettuata(string scelta, string opzione, bool corretta, int punti, int puntiTotali) =>
            Eventi.Add($"scelta {scelta} {opzione} {(corretta ? "giusta" : "sbagliata")} +{punti}={puntiTotali}");
        public void ErroreCommesso(string codice, int totali, string scelta = null, bool critico = false) =>
            Eventi.Add($"errore {codice} {scelta ?? "-"} {totali}{(critico ? " critico" : "")}");
        public void DistanzaViolata(string zona, int totali, bool critico = false) => Eventi.Add($"zona {zona} {totali}");
        public void ScenarioCompletato(Indicatori i, bool superato, int punti, int livello, int n, int totali, int? aiuti = null) =>
            Eventi.Add($"fine {(aiuti != null ? "guidato aiuti=" + aiuti : superato ? "superato" : "non superato")} {Testo(i)} livello={livello} {n}/{totali}");
        public void ScenarioInterrotto(Indicatori i, int punti, int livello, int n, int totali, int? aiuti = null) =>
            Eventi.Add($"interrotto {Testo(i)} livello={livello} {n}/{totali}{(aiuti != null ? " aiuti=" + aiuti : "")}");

        static string Testo(Indicatori i) =>
            $"errori={i.Errori} critici={i.ErroriCritici} ms={i.TempoMs} sequenza={(i.SequenzaRispettata ? "si" : "no")}";
    }

    /// <summary>Partite intere sui JSON veri: un tentativo si descrive con le azioni separate da spazi.</summary>
    public class MotoreScenarioTests
    {
        const string Cartella = "Assets/QuestZero/Scenari/incendio-magazzino";
        const string Fine = " collega porte uscita appello vigili";
        const string Prima = "giro allarme chiamata intervenire tensione mezzo ";

        static readonly Dictionary<string, string> MezzoMigliore = new Dictionary<string, string>
        {
            ["ciabatta-imballaggi"] = "polvere", ["cartone-uscita"] = "naspo", ["solvente-versato"] = "schiuma",
            ["quadro-elettrico"] = "co2",
        };
        static readonly string[] Incendi =
            { "ciabatta-imballaggi", "cartone-uscita", "scaffalatura-estesa", "solvente-versato", "quadro-elettrico" };

        DefinizioneScenario _scenario;
        RegistroFinto _registro;
        MotoreScenario _motore;
        List<ErroreAvvenuto> _avvisi;
        long _ms;

        static string Catalogo => File.ReadAllText(Cartella + ".catalogo.json");
        static string Regia => File.ReadAllText(Cartella + ".regia.json");

        [SetUp]
        public void Prepara() => _scenario = DefinizioneScenario.Leggi(Catalogo, Regia);

        void Nuovo(string incendio, int variante = 0, DefinizioneScenario scenario = null)
        {
            scenario = scenario ?? _scenario;
            _ms = 5000;
            _registro = new RegistroFinto();
            _avvisi = new List<ErroreAvvenuto>();
            var s = scenario.TrovaSituazione(incendio);
            _motore = new MotoreScenario(scenario, _registro, () => _ms, s, s.Varianti[variante]);
            _motore.ErroreCommesso += _avvisi.Add;
            _motore.Inizia();
        }

        void Tempo(double secondi)
        {
            _ms += (long)Math.Round(secondi * 1000);
            _motore.Avanza(secondi);
        }

        /// <summary>Risponde all'operatore il vero, o la prima cosa falsa. False se la domanda resta aperta.</summary>
        bool Rispondi(bool vero)
        {
            var d = _motore.Domanda("informazioni-chiamata");
            var r = _motore.Risposte(d).First(x => x.Insiste == null && _motore.Vera(x) == vero);
            return _motore.Rispondi("informazioni-chiamata", d.Id, r);
        }

        // --- Telefonata ---

        [Test]
        public void RF2_OgniDomandaHaUnaSolaRispostaVeraInOgniVersione([ValueSource(nameof(Incendi))] string incendio)
        {
            for (var v = 0; v < _scenario.TrovaSituazione(incendio).Varianti.Count; v++)
            {
                Nuovo(incendio, v);
                Esegui("giro allarme");
                Opzione d;
                while ((d = _motore.Domanda("informazioni-chiamata")) != null)
                {
                    var r = _motore.Risposte(d);
                    var dove = $"{_motore.Variante.Id}/{d.Id}: " + string.Join(" | ", r.Select(x => x.Testo));
                    Assert.That(r.Count, Is.InRange(3, 4), dove);
                    Assert.AreEqual(1, r.Count(_motore.Vera), dove);
                    Assert.IsNotNull(r.Last().Insiste, dove);
                    CollectionAssert.AreEqual(r, _motore.Risposte(d), "Le frasi non si spostano mentre si legge");
                    Assert.IsTrue(Rispondi(true));
                }
                Assert.IsFalse(_motore.Completato("chiamare-soccorsi"), "Finché non si riaggancia");
                Assert.IsTrue(_motore.Conferma("informazioni-chiamata"));
                Assert.AreEqual(0, _motore.Errori);
            }
        }

        [Test]
        public void LaRispostaVagaNonESbagliataMaLOperatoreInsiste()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme");
            var d = _motore.Domanda("informazioni-chiamata");
            var prima = _registro.Eventi.Count;
            foreach (var r in _motore.Risposte(d).Where(x => x.Insiste != null))
                Assert.IsFalse(_motore.Rispondi("informazioni-chiamata", d.Id, r));
            Assert.AreEqual(d.Id, _motore.Domanda("informazioni-chiamata").Id);
            Assert.AreEqual(prima, _registro.Eventi.Count);
        }

        [Test]
        public void RF13_IDatiFalsiSonoUnErroreSoloESiLeggonoNellaScheda()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme");
            Assert.IsTrue(Rispondi(true));
            for (var i = 0; i < 5; i++) Assert.IsTrue(Rispondi(false), "L'operatore si fida e va avanti");
            Assert.IsNull(_motore.Domanda("informazioni-chiamata"));
            Assert.IsTrue(_motore.Conferma("informazioni-chiamata"));
            Assert.IsTrue(_motore.Completato("chiamare-soccorsi"));
            CollectionAssert.AreEqual(new[] { "chiamata-incompleta" }, _avvisi.Select(a => a.Codice).ToArray());
            Assert.AreEqual(5, _avvisi[0].Conseguenza.Split('\n').Length);
            Assert.AreEqual(1, _registro.Eventi.Count(e => e.StartsWith("scelta informazioni-chiamata")), "Al sito arriva solo il dato vero");
            Assert.AreEqual(1, _registro.Eventi.Count(e => e.StartsWith("errore chiamata-incompleta informazioni-chiamata")), string.Join("\n", _registro.Eventi));
        }

        [Test]
        public void LoStadioDelFuocoSiGiudicaQuandoSiParla()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme");
            string Stadio() => Vere("stadio-evento");
            Assert.AreEqual("È ancora piccolo.", Stadio());
            while (_motore.Fuoco < 0.36) Tempo(1);
            Assert.AreEqual("È ancora piccolo.|È grande.", Stadio());
            while (_motore.Fuoco < 0.64) Tempo(1);
            Assert.AreEqual("È ancora piccolo.|È grande.", Stadio());
            while (_motore.Fuoco < 0.67) Tempo(1);
            Assert.AreEqual("È grande.", Stadio());
        }

        string Vere(string dato) => string.Join("|", _motore.Risposte(
            _scenario.Scelte.First(s => s.Id == "informazioni-chiamata").Opzioni.First(o => o.Id == dato)).Where(_motore.Vera).Select(r => r.Testo).OrderBy(x => x));

        [Test]
        public void ChiCeInPericoloDipendeDaDoveEIlCollega()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme");
            Assert.AreEqual("Sì, un collega è ancora dentro.", Vere("persone-coinvolte"));
            _motore.Compagno(true);
            Assert.AreEqual("Un collega è con me, stiamo uscendo.", Vere("persone-coinvolte"));
            _motore.Compagno(false);
            Assert.AreEqual("Sì, un collega è ancora dentro.", Vere("persone-coinvolte"));
            Esegui("collega"); // ha già passato la porta tagliafuoco, ma si è ancora nel magazzino
            _motore.Compagno(false);
            Assert.AreEqual("Un collega è con me, stiamo uscendo.", Vere("persone-coinvolte"));
        }

        // --- Quando scoppia ---

        [Test]
        public void LIncendioNonScoppiaAppenaFinitoIlGiro([Values(0, 118)] int gia)
        {
            Nuovo("ciabatta-imballaggi");
            foreach (var o in new[] { "multipresa", "rifiuti", "porta-tagliafuoco" }) _motore.CompletaObiettivo("segnalare-" + o);
            if (gia > 0) Tempo(gia);
            _motore.CompletaObiettivo("segnalare-estintore-coperto");
            Tempo(29);
            Assert.IsFalse(_motore.Stato(MotoreScenario.FuocoAcceso));
            Tempo(1);
            Assert.IsTrue(_motore.Stato(MotoreScenario.FuocoAcceso));
        }

        /// <summary>Un getto a 50 fotogrammi al secondo, come nel visore.</summary>
        void Getto(string agente, string mira, double secondi, double metri = -1)
        {
            if (metri < 0) metri = _motore.Situazione.Fuoco.Agenti[agente].DistanzaMassima - 0.1;
            for (var t = 0.0; t < secondi && _motore.InCorso; t += 0.02)
            {
                _motore.Getto(agente, mira, 0.02, metri);
                Tempo(0.02);
            }
            _motore.FermaGetto();
        }

        void Esegui(string passi)
        {
            foreach (var p in passi.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parti = p.Split(':');
                switch (parti[0])
                {
                    case "giro":
                        foreach (var o in new[] { "multipresa", "rifiuti", "porta-tagliafuoco", "estintore-coperto" })
                            Assert.IsTrue(_motore.CompletaObiettivo("segnalare-" + o));
                        Tempo(30);
                        break;
                    case "allarme": _motore.CompletaObiettivo("dare-allarme"); break;
                    case "chiamata":
                        while (_motore.Domanda("informazioni-chiamata") != null) Assert.IsTrue(Rispondi(true));
                        _motore.Conferma("informazioni-chiamata");
                        break;
                    case "frase": _motore.Scegli("informazioni-chiamata", parti[1]); break;
                    case "riaggancia": _motore.Conferma("informazioni-chiamata"); break;
                    case "intervenire":
                    case "evacuare": break;
                    case "tensione": _motore.CompletaObiettivo("togliere-tensione"); break;
                    case "mezzo":
                        _motore.CompletaObiettivo("raggiungere-estintore");
                        _motore.CompletaObiettivo("preparare-mezzo");
                        break;
                    case "getto": Getto(parti[1], parti[2], double.Parse(parti[3], CultureInfo.InvariantCulture), parti.Length > 4 ? double.Parse(parti[4], CultureInfo.InvariantCulture) : -1); break;
                    case "verifica": _motore.CompletaObiettivo("verificare-spegnimento"); break;
                    case "collega":
                        _motore.CompletaObiettivo("assistere-collega");
                        break;
                    case "porte": _motore.CompletaObiettivo("chiudere-porte"); break;
                    case "uscita": _motore.CompletaObiettivo("raggiungere-uscita"); break;
                    case "appello":
                        _motore.CompletaObiettivo("fare-appello");
                        break;
                    case "scegli": _motore.Scegli(parti[1], parti[2]); break;
                    case "vigili": _motore.CompletaObiettivo("informare-vigili-del-fuoco"); break;
                    case "errore": _motore.SegnalaErrore(parti[1]); break;
                    case "zona": Assert.IsNotNull(_motore.EntraInZona(parti[1])); break;
                    case "attesa": Tempo(double.Parse(parti[1])); break;
                    default: throw new ArgumentException(p);
                }
            }
        }

        static string Perfetta(string incendio) => incendio == "scaffalatura-estesa"
            ? "giro allarme chiamata evacuare" + Fine
            : Prima + $"getto:{MezzoMigliore[incendio]}:base:8 verifica" + Fine;

        // --- Percorsi giusti ---

        [Test]
        public void P2_PartitaPerfettaPerOgniIncendioEVariante([ValueSource(nameof(Incendi))] string incendio)
        {
            for (var v = 0; v < _scenario.TrovaSituazione(incendio).Varianti.Count; v++)
            {
                Nuovo(incendio, v);
                Esegui(Perfetta(incendio));
                var e = _motore.Esito;
                Assert.IsNotNull(e, "La partita non è finita: " + string.Join("\n", _registro.Eventi));
                Assert.IsTrue(e.Superato);
                Assert.AreEqual(0, e.Indicatori.Errori, string.Join("\n", _registro.Eventi));
                Assert.IsTrue(e.Indicatori.SequenzaRispettata);
                Assert.AreEqual(3, e.Livello, "punti " + e.Punti);
                Assert.AreEqual(_motore.ObiettiviTotali, _motore.ObiettiviCompletati);
                Assert.AreEqual(_scenario.TrovaSituazione(incendio).Percorsi["controllo"].Count - _motore.Variante.Senza.Count, _motore.ObiettiviCompletati);
                Assert.AreEqual(_motore.Situazione.Varianti[v].Id, _registro.Eventi[0].Split(' ')[1]);
            }
        }

        [Test]
        public void S11_EvacuareSubitoESempreUnaPartitaSuperataSenzaErrori([ValueSource(nameof(Incendi))] string incendio)
        {
            Nuovo(incendio);
            Esegui("giro allarme chiamata evacuare" + Fine);
            Assert.IsTrue(_motore.Esito.Superato);
            Assert.AreEqual(0, _motore.Errori);
            Assert.AreEqual(_motore.ObiettiviTotali, _motore.ObiettiviCompletati);
        }

        [Test]
        public void S11_ChiProvaEPoiEsceSenzaAverSpentoNonHaSaltatoNulla()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme chiamata intervenire tensione mezzo getto:polvere:base:1" + Fine);
            Assert.AreEqual("evacuazione", _motore.Percorso);
            Assert.AreEqual(0, _motore.Errori);
            Assert.IsTrue(_motore.Esito.Superato);
        }

        [Test]
        public void P2_EventiDellaCiabattaInOrdine()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui(Perfetta("ciabatta-imballaggi"));
            var tipi = _registro.Eventi.Select(e => string.Join(" ", e.Split(' ').Take(e.StartsWith("scelta") ? 3 : 2)))
                .Where(e => !e.StartsWith("scelta informazioni-chiamata")).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "inizio banco-1", "obiettivo segnalare-multipresa", "obiettivo segnalare-rifiuti",
                "obiettivo segnalare-porta-tagliafuoco", "obiettivo segnalare-estintore-coperto",
                "obiettivo dare-allarme", "obiettivo chiamare-soccorsi",
                "obiettivo togliere-tensione", "obiettivo raggiungere-estintore",
                "obiettivo preparare-mezzo", "scelta tipo-estintore polvere", "scelta direzione-getto base",
                "obiettivo spegnere-incendio", "obiettivo verificare-spegnimento",
                "obiettivo assistere-collega", "obiettivo chiudere-porte", "obiettivo raggiungere-uscita",
                "obiettivo fare-appello",
                "obiettivo informare-vigili-del-fuoco", "fine superato",
            }, tipi);
        }

        // --- Errori ---

        // Incendio, azioni, errore atteso, se da solo boccia.
        static readonly object[][] Sbagli =
        {
            new object[] { "ciabatta-imballaggi", "giro allarme chiamata intervenire mezzo getto:schiuma:base:1 tensione getto:polvere:base:8 verifica" + Fine, "estinguente-conduttivo-su-tensione", true },
            new object[] { "ciabatta-imballaggi", "giro allarme chiamata intervenire mezzo getto:naspo:base:1 tensione getto:polvere:base:8 verifica" + Fine, "estinguente-conduttivo-su-tensione", true },
            new object[] { "quadro-elettrico", "giro allarme chiamata intervenire mezzo getto:schiuma:base:1 tensione getto:co2:base:8 verifica" + Fine, "estinguente-conduttivo-su-tensione", true },
            new object[] { "quadro-elettrico", Prima + "getto:schiuma:base:1 getto:co2:base:8 verifica" + Fine, "estinguente-non-adatto", false },
            new object[] { "solvente-versato", Prima + "getto:naspo:base:1 getto:schiuma:base:9 verifica" + Fine, "acqua-su-liquido-infiammabile", true },
            new object[] { "solvente-versato", Prima + "getto:schiuma:base:1 getto:naspo:base:1 getto:schiuma:base:9 verifica" + Fine, "acqua-su-liquido-infiammabile", true },
            new object[] { "solvente-versato", Prima + "getto:schiuma:base:8:1 verifica" + Fine, "liquido-proiettato", false },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare getto:polvere:base:1" + Fine, "fuoco-generalizzato-affrontato", true },
            new object[] { "ciabatta-imballaggi", Prima + "attesa:260 getto:polvere:base:3" + Fine, "valutazione-sbagliata", false },
            new object[] { "cartone-uscita", Prima + "getto:co2:base:4 getto:naspo:base:8 verifica" + Fine, "estinguente-non-adatto", false },
            new object[] { "ciabatta-imballaggi", Prima + "getto:polvere:fiamme:4 getto:polvere:base:8 verifica" + Fine, "getto-non-alla-base", false },
            new object[] { "ciabatta-imballaggi", "giro chiamata intervenire tensione mezzo getto:polvere:base:8 allarme verifica" + Fine, "allarme-non-dato", true },
            new object[] { "ciabatta-imballaggi", "giro allarme chiamata intervenire mezzo getto:polvere:base:8 tensione verifica" + Fine, "alimentazione-non-intercettata", false },
            new object[] { "ciabatta-imballaggi", "giro allarme intervenire tensione mezzo getto:polvere:base:8 verifica" + Fine, "soccorsi-non-chiamati", false },
            new object[] { "ciabatta-imballaggi", Prima + "getto:polvere:base:8" + Fine, "spegnimento-non-verificato", false },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare porte uscita appello vigili", "collega-abbandonato", true },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare collega uscita appello vigili", "porte-non-chiuse", false },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare collega porte uscita errore:appello-sbagliato appello vigili", "appello-sbagliato", false },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare collega porte uscita appello attesa:181", "vigili-non-informati", false },
            new object[] { "scaffalatura-estesa", "attesa:121 allarme chiamata evacuare" + Fine, "pericoli-non-segnalati", false },
            new object[] { "scaffalatura-estesa", "giro allarme riaggancia evacuare" + Fine, "chiamata-incompleta", false },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare errore:montacarichi-usato" + Fine, "montacarichi-usato", true },
            new object[] { "scaffalatura-estesa", "giro allarme chiamata evacuare collega porte uscita errore:rientro-prima-cessato-allarme appello vigili", "rientro-prima-cessato-allarme", true },
            new object[] { "ciabatta-imballaggi", Prima + "errore:via-di-fuga-non-garantita getto:polvere:base:8 verifica" + Fine, "via-di-fuga-non-garantita", true },
            new object[] { "ciabatta-imballaggi", Prima + "errore:getto-su-persona getto:polvere:base:8 verifica" + Fine, "getto-su-persona", false },
        };

        [Test]
        public void ChiFuoriNonFaNullaChiudeConDueErrori([ValueSource(nameof(Incendi))] string incendio)
        {
            Nuovo(incendio);
            Esegui("giro allarme chiamata collega porte uscita attesa:170");
            Assert.IsNull(_motore.Esito); Assert.AreEqual(0,_motore.Errori);
            Esegui("attesa:11");
            Assert.IsNotNull(_motore.Esito);
            CollectionAssert.AreEquivalent(new[]{"appello-sbagliato","vigili-non-informati"}, _avvisi.Select(a=>a.Codice).ToArray());
            Assert.IsTrue(_motore.Esito.Superato);
            Assert.Less(_motore.ObiettiviCompletati,_motore.ObiettiviTotali);
        }
        [Test]
        public void SaltareLAppello()
        {
            Nuovo("scaffalatura-estesa");
            Esegui("giro allarme chiamata collega porte uscita vigili");
            CollectionAssert.AreEqual(new[]{"appello-sbagliato"}, _avvisi.Select(a=>a.Codice).ToArray());
        }
        [Test]
        public void LaTelefonataInQualsiasiOrdine()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme frase:materiali-coinvolti frase:indirizzo-e-telefono riaggancia");
            CollectionAssert.AreEqual(new[]{"chiamata-incompleta"}, _avvisi.Select(a=>a.Codice).ToArray());
            Assert.IsTrue(_motore.Completato("chiamare-soccorsi"));
        }

        [TestCase(6, null)]
        [TestCase(5, "chiamata-incompleta")]
        [TestCase(1, "chiamata-incompleta")]
        [TestCase(0, "soccorsi-non-chiamati")]
        public void RF13_UscireConLaTelefonataApertaValeQuantoDetto(int frasi, string errore)
        {
            Nuovo("scaffalatura-estesa");
            Esegui("giro allarme");
            foreach (var o in _motore.OpzioniDisponibili("informazioni-chiamata").Take(frasi).ToList())
                _motore.Scegli("informazioni-chiamata", o.Id);
            Esegui("collega porte uscita");
            CollectionAssert.AreEqual(errore == null ? new string[0] : new[] { errore }, _avvisi.Select(a => a.Codice).ToArray());
            Assert.AreEqual(frasi > 0, _motore.Completato("chiamare-soccorsi"));
            Assert.IsTrue(_motore.Completato("raggiungere-uscita"));
            Assert.IsFalse(_motore.Conferma("informazioni-chiamata") && frasi > 0, "Già chiusa");
        }

        [Test]
        public void RF2_LeFrasiDetteRestanoVisibiliENonSiRipetono()
        {
            Nuovo("scaffalatura-estesa");
            Esegui("giro allarme");
            var prima = _motore.Opzioni("informazioni-chiamata").Select(o => o.Id).ToArray();
            Assert.IsNotNull(_motore.Scegli("informazioni-chiamata", prima[2]));
            Assert.IsTrue(_motore.Presa("informazioni-chiamata", prima[2]));
            CollectionAssert.AreEqual(prima, _motore.Opzioni("informazioni-chiamata").Select(o => o.Id).ToArray());
            Assert.IsNull(_motore.Scegli("informazioni-chiamata", prima[2]));
        }

        [Test]
        public void RF13_OgniErroreContaUnaVoltaEVieneAvvisato()
        {
            foreach (var s in Sbagli)
            {
                var caso = $"{s[2]} in {s[0]}";
                Nuovo((string)s[0]);
                Esegui((string)s[1]);
                var traccia = caso + "\n" + string.Join("\n", _registro.Eventi);
                Assert.IsNotNull(_motore.Esito, traccia);
                CollectionAssert.AreEqual(new[] { (string)s[2] }, _avvisi.Select(a => a.Codice).ToArray(), traccia);
                Assert.AreEqual(1, _registro.Eventi.Count(e => e.StartsWith("errore ")), traccia);
                Assert.IsNotEmpty(_avvisi[0].Conseguenza, traccia);
                if (((string)s[2]).StartsWith("estinguente")) Assert.IsNotEmpty(_avvisi[0].Agente, traccia);
                Assert.AreEqual(!(bool)s[3], _motore.Esito.Superato, traccia);
                var critico = _scenario.TrovaErrore((string)s[2]).Critico;
                Assert.AreEqual(critico ? 1 : 0, _motore.Esito.Indicatori.ErroriCritici, traccia);
                Assert.AreEqual(critico, _avvisi[0].Critico, traccia);
                if (critico) Assert.IsFalse(_motore.Esito.Superato, traccia);
            }
        }

        [Test]
        public void RF13_OgniErroreDelCatalogoHaUnaPartitaDiProva()
        {
            var provati = Sbagli.Select(s => (string)s[2]).ToList();
            // "sequenza-saltata" è la riserva per i passi senza un codice loro: oggi li hanno tutti.
            CollectionAssert.AreEqual(new[] { "sequenza-saltata" },
                _scenario.Errori.Select(e => e.Codice).Where(c => !provati.Contains(c)).ToArray());
        }

        [Test]
        public void RF12_LeZoneContanoAOgniIngresso()
        {
            Nuovo("scaffalatura-estesa");
            Esegui("giro zona:zona-fumo-denso allarme chiamata evacuare zona:uscita-invasa-dal-fumo zona:zona-fumo-denso" + Fine);
            Assert.AreEqual(3, _motore.Errori);
            Assert.AreEqual(3, _avvisi.Count);
            Assert.IsFalse(_motore.Esito.Superato);
        }

        [Test]
        public void ErroriDellaScenaRipetutiContanoUnaVolta()
        {
            Nuovo("scaffalatura-estesa");
            Esegui("giro");
            Assert.IsTrue(_motore.SegnalaErrore("montacarichi-usato"));
            for (var i = 0; i < 100; i++) Assert.IsFalse(_motore.SegnalaErrore("montacarichi-usato"));
            Assert.AreEqual(1, _motore.Errori);
        }

        [Test]
        public void S19_InsistereSuUnFuocoGeneralizzatoEUnErroreSolo()
        {
            Nuovo("scaffalatura-estesa");
            // Prima lo registra la scelta, poi dopo 15 secondi lo rivede la regola.
            Esegui("giro allarme chiamata evacuare getto:naspo:base:20");
            Assert.AreEqual(1, _motore.Errori);
            Assert.AreEqual(1, _motore.Fuoco);
            // Chi stava già spegnendo quando il fuoco si generalizza ha 15 secondi per smettere.
            Nuovo("cartone-uscita");
            Esegui(Prima + "attesa:235 getto:naspo:fiamme:2");
            var prima = _motore.Errori;
            _motore.Getto("naspo", null, 0.02);
            for (var i = 0; i < 140; i++) { _motore.Getto("naspo", null, 0.1); Tempo(0.1); }
            Assert.IsTrue(_motore.Stato(MotoreScenario.FuocoGeneralizzato));
            Assert.AreEqual(prima, _motore.Errori);
            // Il tempo corre anche nelle pause: a raffiche brevi non si aggira.
            _motore.FermaGetto();
            Tempo(10);
            Assert.AreEqual(prima, _motore.Errori, "chi ha smesso in tempo non sbaglia");
            _motore.Getto("naspo", null, 0.02);
            Assert.AreEqual(prima + 1, _motore.Errori);
            Assert.AreEqual(1, _motore.ErroriCritici);
        }

        // Incendio, azioni, errori attesi, di cui critici. Casi trovati dal controllo qualità.
        static readonly object[][] CasiLimite =
        {
            new object[] { "ciabatta-imballaggi", Prima + "attesa:260 getto:naspo:base:3 attesa:2 getto:naspo:base:3 attesa:2 getto:naspo:base:3 attesa:2 getto:naspo:base:3", 2, 1 },
            new object[] { "ciabatta-imballaggi", Prima + "attesa:260 getto:polvere:base:10 attesa:60", 1, 0 },
            new object[] { "ciabatta-imballaggi", Prima + "attesa:260 getto:naspo:base:3", 1, 0 },
            new object[] { "ciabatta-imballaggi", "giro allarme chiamata intervenire mezzo getto:polvere:base:2 tensione", 1, 0 },
            new object[] { "ciabatta-imballaggi", "giro allarme chiamata intervenire mezzo getto:schiuma:base:3", 1, 1 },
            new object[] { "cartone-uscita", "giro chiamata intervenire mezzo getto:naspo:base:2 allarme", 1, 0 },
            new object[] { "quadro-elettrico", "giro allarme chiamata intervenire mezzo getto:co2:base:2 tensione", 1, 0 },
        };

        [Test]
        public void S10_S19_AllarmeTensioneERafficheContanoAnchePrimaCheIlFuocoSiaSpento()
        {
            foreach (var c in CasiLimite)
            {
                Nuovo((string)c[0]);
                Esegui((string)c[1]);
                var traccia = c[1] + "\n" + string.Join("\n", _registro.Eventi);
                Assert.AreEqual(c[2], _motore.Errori, traccia);
                Assert.AreEqual(c[3], _motore.ErroriCritici, traccia);
            }
        }

        // --- Fuoco ed estintori ---

        [Test]
        public void S17_SoloIlGettoAllaBaseSpegne()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui(Prima);
            var prima = _motore.Fuoco;
            Esegui("getto:polvere:fiamme:2 getto:polvere:fumo:2");
            Assert.Greater(_motore.Fuoco, prima);
        }

        [Test]
        public void IlFuocoNonAspetta_GeneralizzaEPortaAllEvacuazione()
        {
            foreach (var incendio in MezzoMigliore.Keys)
            {
                Nuovo(incendio);
                string messaggio = null;
                _motore.Messaggio += m => messaggio = m;
                Esegui("giro allarme chiamata intervenire");
                Assert.AreEqual(0.2, _motore.Fuoco, 0.02);
                Tempo(300);
                Assert.IsTrue(_motore.Stato(MotoreScenario.FuocoGeneralizzato), incendio);
                Assert.AreEqual("evacuazione", _motore.Percorso);
                Assert.IsNotEmpty(messaggio);
                Esegui(Fine);
                Assert.IsTrue(_motore.Esito.Superato, "uscire davanti a un fuoco esteso è giusto");
            }
        }

        [Test]
        public void S3_LaCo2SulCartoneLasciaLeBraciEIlFuocoRiparte()
        {
            foreach (var incendio in new[] { "ciabatta-imballaggi", "cartone-uscita" })
            {
                Nuovo(incendio);
                Esegui(Prima + "getto:co2:base:9");
                Assert.AreEqual(0.1, _motore.Fuoco, 0.01);
                Assert.IsTrue(_motore.Stato(MotoreScenario.FuocoBraci));
                Assert.IsFalse(_motore.Completato("spegnere-incendio"));
                Tempo(30);
                Assert.Greater(_motore.Fuoco, 0.18);
                _motore.NuovoEstintore("co2");
                _motore.Getto("co2", "base", 9, 1);
                Assert.AreEqual(0.1, _motore.Fuoco, 1e-6, "nemmeno in un colpo solo");
            }
        }

        [Test]
        public void S1_LaSchiumaEGiustaSoloATensioneTolta()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme chiamata intervenire mezzo");
            Assert.AreEqual(0, _motore.Errori, "prendere in mano la schiuma non è un errore");
            var prima = _motore.Fuoco;
            Esegui("getto:schiuma:base:1");
            Assert.AreEqual(1, _motore.ErroriCritici);
            Assert.Greater(_motore.Fuoco, prima, "la schiuma sotto tensione alimenta il fuoco");
            Nuovo("ciabatta-imballaggi");
            Esegui(Prima + "getto:schiuma:base:9 verifica" + Fine);
            Assert.AreEqual(0, _motore.Errori);
        }

        [Test]
        public void UnGettoAVuotoConsumaMaNonESceltaNeErrore()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("giro allarme mezzo");
            var eventi = _registro.Eventi.Count;
            Assert.IsTrue(_motore.Getto("schiuma", null, 5));
            Assert.IsTrue(_motore.Stato(MotoreScenario.GettoAttivo));
            Assert.AreEqual(0.75, _motore.Carica("schiuma"), 1e-6);
            Assert.AreEqual(eventi, _registro.Eventi.Count);
            Tempo(0.02);
            Tempo(0.02);
            Assert.IsFalse(_motore.Stato(MotoreScenario.GettoAttivo), "senza altre chiamate il getto è finito");
        }

        [Test]
        public void LaCaricaFinisceEUnAltroEstintoreRiparteDaPieno()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui(Prima + "getto:polvere:fumo:13");
            Assert.AreEqual(0, _motore.Carica("polvere"));
            Assert.IsTrue(_motore.Stato(MotoreScenario.EstintoreScarico));
            Assert.IsFalse(_motore.Getto("polvere", "base", 0.02));
            _motore.NuovoEstintore("polvere");
            Assert.IsFalse(_motore.Stato(MotoreScenario.EstintoreScarico));
            Esegui("getto:polvere:base:8");
            Assert.IsTrue(_motore.Completato("spegnere-incendio"));
            Assert.AreEqual(1, _motore.Carica("naspo"));
        }

        [Test]
        public void DaTroppoLontanoIlGettoNonArriva()
        {
            Nuovo("quadro-elettrico");
            Esegui(Prima);
            _motore.Getto("co2", "base", 0.02, 4);
            Assert.IsTrue(_motore.Stato(MotoreScenario.GettoCorto));
            _motore.FermaGetto();
            var prima = _motore.Fuoco;
            Esegui("getto:co2:base:2:4");
            Assert.Greater(_motore.Fuoco, prima);
            Assert.IsFalse(_motore.Stato(MotoreScenario.GettoCorto));
        }

        [Test]
        public void IlFuocoSpentoNonRiparteENonSiSpegneDueVolte()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui(Prima + "getto:polvere:base:8 attesa:200 getto:polvere:base:1");
            Assert.AreEqual(0, _motore.Fuoco);
            Assert.AreEqual(1, _registro.Eventi.Count(e => e.StartsWith("obiettivo spegnere-incendio")));
        }

        [Test]
        public void CambiareEstintoreGiustoNonRaddoppiaIPunti()
        {
            Nuovo("solvente-versato");
            Esegui(Prima + "getto:schiuma:base:0.5 getto:polvere:base:0.5 getto:schiuma:base:0.5");
            CollectionAssert.AreEqual(new[] { "schiuma giusta +15", "polvere giusta +0" }, _registro.Eventi
                .Where(e => e.StartsWith("scelta tipo-estintore")).Select(e => e.Substring(22, e.IndexOf('=') - 22)).ToArray());
        }

        // --- Giro di controllo ---

        [Test]
        public void DuranteIlGiroContanoSoloISuoiPassi()
        {
            Nuovo("ciabatta-imballaggi");
            Assert.AreEqual("controllo", _motore.Fase);
            foreach (var o in _scenario.Obiettivi.Where(o => o.Fase != "controllo"))
                Assert.IsFalse(_motore.CompletaObiettivo(o.Id), o.Id);
            foreach (var s in _scenario.Scelte) Assert.IsFalse(_motore.Disponibile(s.Id), s.Id);
            Assert.AreEqual(0, _motore.Fuoco);
            var fasi = new List<string>();
            _motore.FaseCambiata += fasi.Add;
            Esegui("giro");
            Assert.AreEqual("intervento", _motore.Percorso);
            Assert.IsTrue(_motore.Stato(MotoreScenario.FuocoAcceso));
            Esegui(Perfetta("ciabatta-imballaggi").Substring(5));
            CollectionAssert.AreEqual(new[] { "incendio", "evacuazione" }, fasi);
        }

        [Test]
        public void IlGiroSiPuoTogliereDaiJson()
        {
            var r = JObject.Parse(Regia);
            var c = JObject.Parse(Catalogo);
            ((JObject)r["situazioni"]["ciabatta-imballaggi"]["percorsi"]).Property("controllo").Remove();
            ((JObject)c["situations"].First(s => (string)s["id"] == "ciabatta-imballaggi")).Property("objectives").Remove();
            // Senza giro la regola sui pericoli non segnalati non ha senso e va tolta anche lei.
            var regole = (JArray)r["situazioni"]["ciabatta-imballaggi"]["regole"];
            foreach (var x in regole.Where(x => (string)x["errore"] == "pericoli-non-segnalati").ToList()) x.Remove();
            Nuovo("ciabatta-imballaggi", 0, DefinizioneScenario.Leggi(c.ToString(), r.ToString()));
            Assert.IsTrue(_motore.Stato(MotoreScenario.FuocoAcceso));
            Esegui(Perfetta("ciabatta-imballaggi").Substring(5));
            Assert.IsTrue(_motore.Esito.Superato);
        }

        // --- Interruzione, esito, robustezza ---

        [Test]
        public void RNF16_SiPuoInterrompereDopoOgniPasso([ValueSource(nameof(Incendi))] string incendio)
        {
            var passi = Perfetta(incendio).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (var n = 0; n < passi.Length; n++)
            {
                Nuovo(incendio);
                Esegui(string.Join(" ", passi.Take(n)));
                _motore.Interrompi();
                Assert.IsTrue(_motore.Esito.Interrotto);
                Assert.IsFalse(_motore.Esito.Superato);
                StringAssert.StartsWith("interrotto", _registro.Eventi.Last());
                var eventi = _registro.Eventi.Count;
                _motore.Interrompi();
                Esegui(string.Join(" ", passi.Skip(n).Where(p => p != "giro")));
                Assert.IsFalse(_motore.SegnalaErrore("montacarichi-usato"));
                Assert.IsNull(_motore.EntraInZona("zona-fumo-denso"));
                Assert.AreEqual(eventi, _registro.Eventi.Count);
            }
        }

        [Test]
        public void RF8_IPuntiNonCambianoLEsito()
        {
            var senzaPunti = DefinizioneScenario.Leggi(Catalogo,
                System.Text.RegularExpressions.Regex.Replace(Regia, "\"punti\":\\s*\\d+", "\"punti\": 0"));
            foreach (var s in Sbagli)
            {
                Nuovo((string)s[0]);
                Esegui((string)s[1]);
                var superato = _motore.Esito.Superato;
                Nuovo((string)s[0], 0, senzaPunti);
                Esegui((string)s[1]);
                Assert.AreEqual(0, _motore.Punti);
                Assert.AreEqual(superato, _motore.Esito.Superato, (string)s[2]);
            }
        }

        [Test]
        public void RNF15_ICriteriSiCambianoSoloNelCatalogo()
        {
            var s = _scenario;
            Assert.IsTrue(MotoreScenario.Superato(s, new Indicatori(s.ErroriMassimi, s.TempoMassimoMs, true)));
            Assert.IsFalse(MotoreScenario.Superato(s, new Indicatori(s.ErroriMassimi + 1, 0, true)));
            Assert.IsFalse(MotoreScenario.Superato(s, new Indicatori(0, s.TempoMassimoMs + 1, true)));
            Assert.IsFalse(MotoreScenario.Superato(s, new Indicatori(0, 0, false)));
            Assert.IsFalse(MotoreScenario.Superato(s, new Indicatori(1, 0, true, 1)));

            var c = JObject.Parse(Catalogo);
            c["passCriteria"] = JObject.Parse(
                "{'maxErrors':1,'maxCriticalErrors':1,'maxCompletionTimeMs':10,'sequenceRequired':false}");
            var altro = DefinizioneScenario.Leggi(c.ToString(), Regia);
            Assert.IsTrue(MotoreScenario.Superato(altro, new Indicatori(1, 10, false, 1)));
            Assert.IsFalse(MotoreScenario.Superato(altro, new Indicatori(0, 11, true)));
        }

        [Test]
        public void NessunVicoloCieco_PartiteACasoFinisconoSempre([ValueSource(nameof(Incendi))] string incendio)
        {
            var caso = new Random(29);
            var mire = new[] { "base", "fiamme", "fumo", null };
            for (var partita = 0; partita < 120; partita++)
            {
                Nuovo(incendio, caso.Next(_scenario.TrovaSituazione(incendio).Varianti.Count));
                for (var i = caso.Next(80); i > 0 && _motore.InCorso; i--)
                {
                    var scelta = _scenario.Scelte[caso.Next(_scenario.Scelte.Count)];
                    switch (caso.Next(7))
                    {
                        case 0:
                        case 1: _motore.CompletaObiettivo(_scenario.Obiettivi[caso.Next(_scenario.Obiettivi.Count)].Id); break;
                        case 2: _motore.Scegli(scelta.Id, scelta.Opzioni[caso.Next(scelta.Opzioni.Count)].Id); break;
                        case 3: if (scelta.Multipla) _motore.Conferma(scelta.Id); break;
                        case 4: Tempo(caso.Next(40)); break;
                        case 5: Getto(new[] { "polvere", "co2", "schiuma", "naspo" }[caso.Next(4)], mire[caso.Next(4)], caso.Next(6), caso.Next(8)); break;
                        case 6: if (caso.Next(4) == 0) _motore.SegnalaErrore(_scenario.Errori[caso.Next(_scenario.Errori.Count)].Codice); break;
                    }
                }
                // Da qualunque punto, chi ora si comporta bene arriva alla fine.
                if (_motore.InCorso && _motore.Percorso == "controllo") Tempo(121);
                Esegui("allarme chiamata evacuare" + Fine);
                var traccia = string.Join("\n", _registro.Eventi);
                Assert.IsNotNull(_motore.Esito, traccia);
                Assert.AreEqual(_motore.Errori, _avvisi.Count, traccia);
                Assert.AreEqual(_avvisi.Count(a => a.Critico), _motore.ErroriCritici, traccia);
                Assert.AreEqual(1, _registro.Eventi.Count(e => e.StartsWith("fine ")), traccia);
                StringAssert.StartsWith("fine ", _registro.Eventi.Last());
                if (_motore.ErroriCritici > 0) Assert.IsFalse(_motore.Esito.Superato, traccia);
            }
        }

        [Test]
        public void ChiAscoltaPuoChiamareIlMotore()
        {
            Nuovo("scaffalatura-estesa");
            Esegui("giro");
            var ordine = new List<string>();
            _motore.ObiettivoCompletato += o =>
            {
                ordine.Add(o.Id);
                if (o.Id == "dare-allarme") Esegui("chiamata");
            };
            Esegui("allarme");
            CollectionAssert.AreEqual(new[] { "dare-allarme", "chiamare-soccorsi" }, ordine);
        }

        // --- Scheda finale ---

        [Test]
        public void RF5_RF13_LaSchedaFinaleRiportaPassiErroriConseguenzeETempi()
        {
            foreach (var caso in Sbagli)
            {
                Nuovo((string)caso[0]);
                Esegui((string)caso[1]);
                var r = _motore.Esito;
                var testo = string.Join("\n", SchedaFinale.Pagine(r).Select(p => p.Titolo + "\n" + p.Testo));
                foreach (var e in _avvisi)
                {
                    StringAssert.Contains(e.Etichetta, testo);
                    StringAssert.Contains(e.Conseguenza, testo);
                }
                Assert.AreEqual(_motore.ObiettiviTotali, r.Passi.Count);
                Assert.AreEqual(_motore.ObiettiviCompletati, r.Passi.Count(p => p.Fatto));
                foreach (var p in r.Passi) StringAssert.Contains(p.Etichetta, testo);
                Assert.IsTrue(r.Passi.Where(p => p.Fatto).All(p => p.Ms <= r.Indicatori.TempoMs));
                Assert.AreEqual(r.Superato, r.Motivi.Count == 0, (string)caso[2]);
                StringAssert.DoesNotContain((string)caso[2], testo, "etichette, non codici");
            }
        }

        [Test]
        public void RF5_LaSchedaDiUnaPartitaPerfettaNonHaLaPaginaDegliErrori()
        {
            Nuovo("ciabatta-imballaggi");
            Esegui("attesa:65 " + Perfetta("ciabatta-imballaggi"));
            var pagine = SchedaFinale.Pagine(_motore.Esito);
            Assert.AreEqual("Superato", pagine[0].Titolo);
            CollectionAssert.AreEqual(new[] { "Superato", "Cosa hai fatto", "Cosa hai fatto" }, pagine.Select(p => p.Titolo).ToArray());
            StringAssert.StartsWith("1:05  ", pagine[1].Testo);
            Nuovo("ciabatta-imballaggi");
            _motore.Interrompi();
            pagine = SchedaFinale.Pagine(_motore.Esito);
            Assert.AreEqual("Partita interrotta", pagine[0].Titolo);
            StringAssert.Contains("non fatto", pagine[1].Testo);
        }

        // --- File ---

        [Test]
        public void RF37_LaVarianteCambiaAOgniTentativoELaSituazioneSconosciutaSiRiconosce()
        {
            foreach (var s in _scenario.Situazioni)
            {
                var caso = new Random(1);
                string prima = null;
                var viste = new HashSet<string>();
                for (var i = 0; i < 100 * s.Varianti.Count; i++)
                {
                    var v = s.Estrai(caso, prima);
                    if (prima != null)
                        Assert.AreNotEqual(s.Varianti.First(x => x.Id == prima).Innesco, v.Innesco, s.Id);
                    viste.Add(prima = v.Id);
                }
                Assert.AreEqual(s.Varianti.Count, viste.Count, s.Id + ": escono tutte le varianti");
                Assert.IsNotNull(s.Estrai(caso, "variante-di-una-versione-vecchia"));
                var inneschi = s.Varianti.Select(v => v.Punti["innesco"]).Distinct().Count();
                Assert.Greater(inneschi, 1, s.Id + ": deve bruciare un oggetto diverso");
            }
            Assert.AreSame(_scenario.Situazioni[0], _scenario.TrovaSituazione(null));
            Assert.IsNull(_scenario.TrovaSituazione("inesistente"));
        }

        static DefinizioneScenario ConVarianti(string varianti)
        {
            var r = JObject.Parse(Regia);
            r["situazioni"]["scaffalatura-estesa"]["varianti"] = JArray.Parse(varianti);
            return DefinizioneScenario.Leggi(Catalogo, r.ToString());
        }

        [Test]
        public void RF37_StessoPuntoSoloSeNonCeNeAltri()
        {
            var caso = new Random(3);
            var s = ConVarianti("[{'id':'a','punti':{'innesco':'X'}},{'id':'b','punti':{'innesco':'X'}},{'id':'c','punti':{'innesco':'Y'}}]")
                .TrovaSituazione("scaffalatura-estesa");
            for (var i = 0; i < 50; i++) Assert.AreEqual("c", s.Estrai(caso, "a").Id);
            s = ConVarianti("[{'id':'a','punti':{'innesco':'X'}},{'id':'b','punti':{'innesco':'X'}}]")
                .TrovaSituazione("scaffalatura-estesa");
            for (var i = 0; i < 50; i++) Assert.AreEqual("b", s.Estrai(caso, "a").Id);
            s = ConVarianti("[{'id':'a'}]").TrovaSituazione("scaffalatura-estesa");
            Assert.AreEqual("a", s.Estrai(caso, "a").Id);
        }

        [Test]
        public void RF37_UnaVariantePuoTogliereUnPasso()
        {
            var scenario = ConVarianti("[{'id':'lontana','punti':{'innesco':'SA1'},'senza':['chiudere-porte']}]");
            Nuovo("scaffalatura-estesa", 0, scenario);
            Esegui("giro allarme chiamata evacuare");
            Assert.IsFalse(_motore.ObiettiviAttivi.Any(o => o.Id == "chiudere-porte"));
            Assert.IsFalse(_motore.CompletaObiettivo("chiudere-porte"));
            Esegui("collega uscita appello vigili");
            Assert.AreEqual(0, _motore.Errori);
            Assert.IsTrue(_motore.Esito.Superato);
            Assert.AreEqual(_motore.ObiettiviTotali, _motore.ObiettiviCompletati);
            Assert.AreEqual(scenario.TrovaSituazione("scaffalatura-estesa").Percorsi["controllo"].Count - 1, _motore.ObiettiviTotali);
            foreach (var passo in new[] { "informare-vigili-del-fuoco", "togliere-tensione", "inesistente" })
                Assert.Throws<ArgumentException>(() => ConVarianti("[{'id':'x','senza':['" + passo + "']}]"), passo);
        }

        [Test]
        public void RNF14_UnoScenarioIncoerenteVieneRifiutatoSubito()
        {
            // Senza spazi: il test non dipende da come è impaginato il file.
            var compatta = JObject.Parse(Regia).ToString(Newtonsoft.Json.Formatting.None);
            foreach (var (vecchio, nuovo) in new[]
                     {
                         ("\"scenarioId\":\"incendio-magazzino\"", "\"scenarioId\":\"altro\""),
                         ("\"errore\":\"getto-non-alla-base\"", "\"errore\":\"inesistente\""),
                         ("\"seSaltato\":\"allarme-non-dato\"", "\"seSaltato\":\"inesistente\""),
                         ("\"completa\":\"spegnere-incendio\"", "\"completa\":\"inesistente\""),
                         ("\"percorso\":\"evacuazione\"", "\"percorso\":\"inesistente\""),
                         ("\"togli\":[\"tensione\"]", "\"togle\":[\"tensione\"]"),
                         ("fatto:preparare-mezzo", "fatto:inesistente"),
                         ("\"getto-attivo\"]", "\"getto-ativo\"]"),
                         ("\"fumo\":{", "\"altro\":{"),
                         ("\"opzione\":\"polvere\"", "\"opzione\":\"sabbia\""),
                     })
            {
                var rovinata = compatta.Replace(vecchio, nuovo);
                Assert.IsTrue(rovinata != compatta, vecchio);
                Assert.Throws<ArgumentException>(() => DefinizioneScenario.Leggi(Catalogo, rovinata), vecchio);
            }
        }
    }
}

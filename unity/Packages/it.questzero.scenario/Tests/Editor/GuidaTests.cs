using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace QuestZero.Scenario.Tests
{
    /// <summary>
    /// Modalità guidata (docs/scenari/guida.md) sui JSON veri: fasi, aiuti che crescono, fuoco che aspetta,
    /// gesti fermati. RF-2, RF-10, RNF-16.
    /// </summary>
    public class GuidaTests
    {
        static readonly string Cartella = Path.Combine("Assets", "QuestZero", "Scenari", "incendio-magazzino.");
        static string Leggi(string nome) => File.ReadAllText(Cartella + nome + ".json");

        static readonly DefinizioneScenario Scenario = DefinizioneScenario.Leggi(Leggi("catalogo"), Leggi("regia"));
        static readonly DefinizioneGuida Testi = DefinizioneGuida.Leggi(Leggi("guida"), Scenario);
        static readonly string[] Pericoli =
            { "segnalare-multipresa", "segnalare-rifiuti", "segnalare-porta-tagliafuoco", "segnalare-estintore-coperto" };

        static IEnumerable<string> Incendi => Scenario.Situazioni.Select(s => s.Id);
        static IEnumerable<object[]> OgniVariante =>
            Scenario.Situazioni.SelectMany(s => s.Varianti.Select(v => new object[] { s.Id, v.Id }));

        RegistroFinto _registro;
        MotoreScenario _m;
        Guida _g;
        long _ms;
        List<string> _scena; // errori che la scena deve far vedere

        void Nuovo(string incendio, string variante = null)
        {
            _ms = 0;
            _scena = new List<string>();
            var s = Scenario.TrovaSituazione(incendio);
            _registro = new RegistroFinto();
            _m = new MotoreScenario(Scenario, _registro, () => _ms, s,
                variante == null ? s.Varianti[0] : s.Varianti.First(v => v.Id == variante), Testi);
            _g = new Guida(Testi, _m);
            _m.ErroreCommesso += e => _scena.Add(e.Codice);
            _m.Inizia();
            _g.Aggiorna();
            _lette.Clear();
            Tempo(0.01);
        }

        /// <summary>Il cartello mostrato, o quello del prossimo passo se si gioca senza aiuti.</summary>
        Cartello Ora => _g.Cartello ?? (_m.InCorso ? _g.Prossimo : null);

        bool _leggi = true; // le schede si chiudono da sole

        /// <summary>Come GestoreScenario: con una scheda aperta il tempo del motore non passa.</summary>
        void Tempo(double secondi, bool procede = false)
        {
            _ms += (long)(secondi * 1000);
            while (_leggi && _g.Scheda != null) Chiudi();
            if (_g.Scheda == null) _m.Avanza(secondi);
            _g.Avanza(secondi, procede);
            while (_leggi && _g.Scheda != null) Chiudi();
        }

        void Chiudi()
        {
            _lette.Add(_g.Scheda);
            _g.Continua();
        }

        readonly List<SchedaFase> _lette = new List<SchedaFase>();

        void Giro()
        {
            foreach (var p in Pericoli) Assert.IsTrue(_m.CompletaObiettivo(p));
            Scoppia();
        }

        /// <summary>L'intervallo dopo il giro, poi chi gioca vede il fuoco.</summary>
        void Scoppia()
        {
            Tempo(29.9);
            Tempo(0.1);
            Assert.IsTrue(_g.Cerca);
            _g.Scoperto();
        }

        void Fino(string cartello)
        {
            for (var i = 0; i < 60 && Ora?.Id != cartello; i++) Segui();
            Assert.AreEqual(cartello, Ora?.Id);
        }

        bool Getto(string agente, string mira, double secondi)
        {
            var uscito = false;
            for (var t = 0.0; t < secondi && _m.InCorso; t += 0.02)
            {
                uscito |= _m.Getto(agente, mira, 0.02, _m.Situazione.Fuoco.Agenti[agente].DistanzaMassima - 0.1);
                Tempo(0.02, true);
            }
            _m.FermaGetto();
            return uscito;
        }

        /// <summary>Fa quello che dice il cartello, come la scena.</summary>
        void Segui()
        {
            var c = Ora;
            if (c == null)
            {
                Tempo(1);
                return;
            }
            switch (c.Id)
            {
                case "componi-numero":
                case "stacca-planimetria":
                case "tocca-spalla": _g.Fatto(c.Id); break;
                case "cerca-incendio": _g.Scoperto(); break;
                case "dai-informazioni":
                    var d = _m.Domanda("informazioni-chiamata");
                    Assert.IsTrue(_m.Rispondi("informazioni-chiamata", d.Id, _m.Risposte(d).First(_m.Vera)));
                    if (_m.Domanda("informazioni-chiamata") == null) _m.Conferma("informazioni-chiamata");
                    break;
                case "prendi-mezzo":
                    _mezzo = c.Mezzo;
                    _g.MezzoInMano(c.Mezzo);
                    _m.CompletaObiettivo("raggiungere-estintore");
                    break;
                case "spruzza": Assert.IsTrue(Getto(_mezzo, "base", 1)); break;
                case "accompagna":
                    // La porta tagliafuoco si chiude per strada; il collega è accanto quando si apre l'uscita.
                    if (_m.DaFare.Any(o => o.Id == "chiudere-porte") && _portaAperta)
                    {
                        _g.Pronto("chiudere-porte", true);
                        Assert.AreEqual("chiudi-porta", Ora.Id);
                        break;
                    }
                    Assert.IsNull(_m.Impedimento("raggiungere-uscita", "assistere-collega", "chiudere-porte"));
                    _m.CompletaObiettivo("assistere-collega");
                    _m.CompletaObiettivo("chiudere-porte");
                    Assert.IsTrue(_m.CompletaObiettivo("raggiungere-uscita"));
                    break;
                case "chiudi-porta":
                    _portaAperta = false;
                    _g.Fatto(c.Id);
                    break;
                default: Assert.IsTrue(_m.CompletaObiettivo(_g.Passo), _g.Passo); break;
            }
        }

        string _mezzo;
        bool _portaAperta;

        [SetUp]
        public void Prepara() => _portaAperta = _leggi = true;

        /// <summary>Contratto 0.12, in ogni prova: mai errori, zone o scelte sbagliate; punti a 0; aiuti contati da 1.</summary>
        [TearDown]
        public void RF50_GliEventiRispettanoIlContratto()
        {
            if (_registro == null) return;
            var e = _registro.Eventi;
            StringAssert.EndsWith(" guidato", e[0]);
            Assert.IsFalse(e.Any(x => x.StartsWith("errore ") || x.StartsWith("zona ") || x.Contains(" sbagliata ")), string.Join("\n", e));
            Assert.IsTrue(e.Where(x => x.StartsWith("obiettivo ") || x.StartsWith("scelta ")).All(x => x.EndsWith("+0=0")));
            var aiuti = e.Where(x => x.StartsWith("aiuto ")).ToList();
            Assert.AreEqual(_g.Aiuti.Count, aiuti.Count);
            for (var i = 0; i < aiuti.Count; i++)
            {
                var parti = aiuti[i].Split(' ');
                Assert.IsTrue(Scenario.Obiettivi.Any(o => o.Id == parti[1]), aiuti[i]);
                Assert.AreEqual(parti[2] == "explained" || parti[2] == "stopped", parti[3] != "-", aiuti[i]);
                Assert.AreEqual((i + 1).ToString(), parti[4]);
            }
            if (_m.Esito != null) StringAssert.Contains("aiuti=" + aiuti.Count, e.Last());
            if (_m.Esito != null) StringAssert.Contains("errori=0 critici=0", e.Last());
            _registro = null;
        }

        // --- Il file ---

        [Test]
        public void IlFileIncoerenteVieneRifiutato()
        {
            void Rifiuta(Action<JObject> guasto)
            {
                var g = JObject.Parse(Leggi("guida"));
                guasto(g);
                Assert.Throws<ArgumentException>(() => DefinizioneGuida.Leggi(g.ToString(), Scenario));
            }
            Rifiuta(g => g["scenarioId"] = "altro");
            Rifiuta(g => g["voce"] = true);
            Rifiuta(g => g["tempi"]["strada"] = 10);
            Rifiuta(g => ((JArray)g["fasi"]).RemoveAt(1));
            Rifiuta(g => g["fasi"][0]["obiettivo"] = "");
            Rifiuta(g => ((JObject)g["luoghi"]).Remove("QZ1"));
            Rifiuta(g => ((JObject)g["passi"]).Remove("dare-allarme"));
            Rifiuta(g => ((JObject)g["passi"]["dare-allarme"][0]).Remove("promemoria"));
            Rifiuta(g => ((JObject)g["spiegati"]).Remove("zona-fumo-denso"));
            Rifiuta(g => ((JObject)g["fermati"]).Remove("uscita-anticipata"));
            Rifiuta(g => ((JArray)g["nonPossibili"]).Add("montacarichi-usato"));
            Rifiuta(g => g["passi"]["dare-allarme"][0]["testo"] = "");
            Rifiuta(g => g["passi"]["togliere-tensione"][0]["casi"][0]["se"] = new JArray("situazione:inventata"));
        }

        // --- Tutta la partita ---

        [TestCaseSource(nameof(OgniVariante))]
        public void SiArrivaInFondoSeguendoSoloICartelli(string incendio, string variante)
        {
            Nuovo(incendio, variante);
            for (var i = 0; i < 200 && _m.InCorso; i++) Segui();
            Assert.IsNotNull(_m.Esito, "Fermo sul cartello " + Ora?.Id);
            Assert.IsTrue(_m.Esito.Guidata);
            Assert.IsTrue(_m.Esito.Passi.All(p => p.Fatto));
            Assert.AreEqual((0, 0, 0), (_m.Errori, _m.Punti, _m.Livello));
            Assert.IsEmpty(_g.Aiuti);
            Assert.IsEmpty(_scena);
            Assert.IsNull(Ora);
        }

        [TestCaseSource(nameof(OgniVariante))]
        public void SiArrivaInFondoSoloConIlPulsanteDiAiuto(string incendio, string variante)
        {
            Nuovo(incendio, variante);
            for (var i = 0; i < 100 && _m.InCorso; i++)
            {
                Tempo(2);
                _g.ChiediAiuto();
            }
            Assert.IsNotNull(_m.Esito, "Fermo sul cartello " + Ora?.Id);
            Assert.IsTrue(_m.Esito.Passi.All(p => p.Fatto));
            Assert.IsEmpty(_scena);
            // RF-50: ogni passo finito dalla guida resta segnato, anche quelli completati insieme all'uscita.
            foreach (var p in _m.Esito.Passi)
                Assert.IsTrue(_g.Aiuti.Any(a => a.Passo == p.Id && a.Tipo == TipoAiuto.FattoPerMe), p.Id);
        }

        [TestCaseSource(nameof(OgniVariante))]
        public void NonSiRestaMaiBloccati(string incendio, string variante)
        {
            // Appena scoppia l'incendio si va dritti alla porta: un avviso, poi si esce lo stesso.
            Nuovo(incendio, variante);
            Giro();
            var sistemati = new List<string>();
            _g.FattoPerMe += c => sistemati.Add(c.Id);
            Assert.AreEqual("collega-abbandonato", _m.Impedimento("raggiungere-uscita"));
            Assert.IsFalse(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.AreEqual("collega-abbandonato", _g.Cartello.Id);
            Tempo(3);
            Assert.IsNull(_m.Impedimento("raggiungere-uscita"));
            Assert.IsTrue(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.IsTrue(_m.Completato("assistere-collega") && _m.Completato("dare-allarme"));
            CollectionAssert.Contains(sistemati, "accompagna", "La scena porta fuori il collega");
            Assert.IsFalse(_m.Completato("spegnere-incendio"), "Chi esce non ha spento");
            Tempo(10);
            Tempo(2);
            Assert.AreEqual("segna-presenti", Ora.Id);
            while (_m.InCorso) Segui();
            Assert.IsTrue(_m.Esito.Passi.All(p => p.Fatto));
            Assert.IsEmpty(_scena);
        }

        [Test]
        public void SiPuoInterrompereSempre()
        {
            Nuovo("ciabatta-imballaggi");
            _m.Interrompi();
            Assert.IsTrue(_m.Esito.Interrotto);
            Assert.IsNull(Ora);
            Assert.AreEqual("Partita interrotta", SchedaFinale.PagineGuida(_m.Esito, _g.Aiuti)[0].Titolo);
        }

        // --- Cartelli ---

        [Test]
        public void IPericoliSiSistemanoInQualsiasiOrdineEPoiNienteCartelloFinoAllIncendio()
        {
            Nuovo("ciabatta-imballaggi");
            Assert.AreEqual("stacca-spina", Ora.Id);
            _m.CompletaObiettivo("segnalare-rifiuti");
            Assert.AreEqual("stacca-spina", Ora.Id);
            _m.CompletaObiettivo("segnalare-multipresa");
            Assert.AreEqual("libera-porta", Ora.Id);
            _m.CompletaObiettivo("segnalare-porta-tagliafuoco");
            _m.CompletaObiettivo("segnalare-estintore-coperto");
            Assert.IsNull(Ora, "«C'è un incendio» prima dell'incendio");
            Scoppia();
            Assert.IsTrue(_m.Stato(MotoreScenario.FuocoAcceso));
            Assert.AreEqual("premi-allarme", Ora.Id);
        }

        [TestCase("ciabatta-imballaggi", "polvere", "quadro")]
        [TestCase("quadro-elettrico", "co2", "quadro-generale")]
        [TestCase("cartone-uscita", "naspo", null)]
        [TestCase("solvente-versato", "schiuma", null)]
        public void IlCartelloCambiaConLIncendio(string incendio, string mezzo, string quadro)
        {
            Nuovo(incendio);
            if (quadro != null)
            {
                Fino("abbassa-leva");
                Assert.AreEqual(quadro, Ora.Evidenzia);
            }
            Fino("prendi-mezzo");
            Assert.AreEqual(mezzo, Ora.Mezzo);
            Segui();
            Assert.AreEqual(mezzo == "naspo" ? "valvola" : "spina", Ora.Evidenzia);
        }

        [TestCase("cartone-uscita", "polvere", "spina")]
        [TestCase("ciabatta-imballaggi", "naspo", "valvola")]
        public void SicuraOValvolaSecondoIlMezzoInMano(string incendio, string mezzo, string evidenzia)
        {
            Nuovo(incendio);
            Fino("prendi-mezzo");
            _g.MezzoInMano(mezzo);
            _m.CompletaObiettivo("raggiungere-estintore");
            Assert.AreEqual("togli-sicura", Ora.Id);
            Assert.AreEqual(evidenzia, Ora.Evidenzia);
        }

        [Test]
        public void DalCollegaAllUscita()
        {
            Nuovo("scaffalatura-estesa", "corsia-est");
            Fino("tocca-spalla");
            _g.Fatto("tocca-spalla");
            Assert.AreEqual("accompagna", Ora.Id);
            _g.Pronto("chiudere-porte", true);
            Assert.AreEqual("chiudi-porta", Ora.Id);
            Assert.AreEqual("chiudere-porte", _g.Passo);
            _g.Fatto("chiudi-porta");
            Assert.AreEqual("accompagna", Ora.Id);
            _g.DaRifare("chiudi-porta");
            Assert.AreEqual("chiudi-porta", Ora.Id, "Porta riaperta");
            _g.Fatto("chiudi-porta");
            _m.CompletaObiettivo("assistere-collega");
            Assert.AreEqual("esci", Ora.Id, "Collega già in salvo, si è ancora dentro");
        }

        [Test]
        public void LaPlanimetriaCadutaSiRiprendeELAppelloNonSiSalta()
        {
            Nuovo("cartone-uscita");
            Fino("segna-presenti");
            Assert.IsTrue(_m.CompletaObiettivo("informare-vigili-del-fuoco"));
            Assert.IsTrue(_m.InCorso, "Manca l'appello");
            Assert.AreEqual("segna-presenti", Ora.Id);
            _m.CompletaObiettivo("fare-appello");
            Assert.IsNotNull(_m.Esito);

            Nuovo("cartone-uscita");
            Fino("stacca-planimetria");
            _g.Fatto("stacca-planimetria");
            Assert.AreEqual("consegna-planimetria", Ora.Id);
            _g.DaRifare("stacca-planimetria");
            Assert.AreEqual("stacca-planimetria", Ora.Id);
        }

        // --- Aiuti che crescono ---

        [Test]
        public void SiGiocaDaSoliELAiutoArrivaSeSiTarda()
        {
            Nuovo("ciabatta-imballaggi");
            Tempo(24);
            Assert.AreEqual(GradoAiuto.Nessuno, _g.Grado);
            Assert.IsNull(_g.Cartello, "Nessun cartello finché non serve");
            StringAssert.Contains("Fase 1 di 5", _g.Promemoria);
            Tempo(100, procede: true);
            Assert.AreEqual(GradoAiuto.Nessuno, _g.Grado, "Sta facendo la cosa giusta");
            Tempo(1);
            Assert.AreEqual(GradoAiuto.Suggerimento, _g.Grado);
            Assert.AreEqual("stacca-spina", _g.Cartello.Id);
            Assert.AreEqual("sotto il banco operativo, davanti agli imballaggi", _g.Dove);
            Tempo(25);
            Assert.AreEqual(GradoAiuto.Strada, _g.Grado);
            Tempo(3600);
            CollectionAssert.AreEqual(new[] { TipoAiuto.TestoSemplice, TipoAiuto.GestoMostrato }, _g.Aiuti.Select(a => a.Tipo), "Niente si fa da solo");
            _m.CompletaObiettivo("segnalare-multipresa");
            Assert.AreEqual(GradoAiuto.Nessuno, _g.Grado, "Riparte a ogni passo");
            Tempo(24);
            _m.CompletaObiettivo("segnalare-porta-tagliafuoco");
            Tempo(24);
            Assert.IsNull(_g.Cartello, "Va avanti in un altro ordine: il conto riparte");
            Assert.AreEqual(2, _g.Aiuti.Count);
        }

        [Test]
        public void LAiutoSiPuoChiedereSubito()
        {
            Nuovo("quadro-elettrico");
            Fino("abbassa-leva");
            Tempo(2);
            Assert.AreEqual("Aiuto", _g.Pulsante);
            _g.ChiediAiuto();
            Assert.AreEqual("abbassa-leva", _g.Cartello.Id);
            Assert.AreEqual("nel locale servizi, vicino all'uscita U1", _g.Dove);
            Assert.AreEqual("Mostrami dove", _g.Pulsante);
            Assert.IsFalse(_g.FalloPerMe(), "Prima si vede la strada");
            Tempo(24);
            Assert.AreEqual(GradoAiuto.Suggerimento, _g.Grado);
            _g.ChiediAiuto();
            Assert.AreEqual(GradoAiuto.Strada, _g.Grado);
            Assert.AreEqual("Fallo per me", _g.Pulsante);
            _g.ChiediAiuto();
            Assert.IsTrue(_m.Completato("togliere-tensione"));
        }

        // --- Fasi ---

        [TestCase("ciabatta-imballaggi", "giro,allarme,spegnere,uscita,raccolta")]
        [TestCase("scaffalatura-estesa", "giro,allarme,uscita,raccolta")]
        public void OgniFaseSiSpiegaPrimaESiCommentaDopo(string incendio, string fasi)
        {
            Nuovo(incendio);
            while (_m.InCorso)
            {
                Segui();
                Tempo(2);
            }
            var f = fasi.Split(',').Select(id => Testi.Fasi.First(x => x.Id == id)).ToList();
            var attesi = new List<string>();
            for (var i = 0; i < f.Count; i++)
            {
                attesi.Add($"Fase {i + 1} di {f.Count}: {f[i].Titolo}");
                if (i < f.Count - 1) attesi.Add("Com'è andata: " + f[i].Titolo); // l'ultima è commentata nella scheda finale
            }
            CollectionAssert.AreEqual(attesi, _lette.Select(x => x.Titolo));
            Assert.IsTrue(_lette.All(x => x.Testo.Length < 620), "Si legge su una scheda sola");
        }

        [Test]
        public void IlCommentoLungoVaSuPiuPagine()
        {
            Nuovo("ciabatta-imballaggi");
            Fino("abbassa-leva");
            Tempo(2);
            _m.CompletaObiettivo("togliere-tensione");
            Tempo(25);
            Assert.AreEqual("prendi-mezzo", _g.Cartello.Id);
            Segui();
            Tempo(25);
            _g.ChiediAiuto();
            Segui();
            _g.ChiediAiuto();
            _g.ChiediAiuto();
            _g.ChiediAiuto();
            Assert.IsTrue(_m.Completato("spegnere-incendio"));
            foreach (var e in new[] { "montacarichi-usato", "getto-su-persona" })
            {
                _m.SegnalaErrore(e);
                Tempo(8);
            }
            Fino("guarda-braci");
            Segui();
            Tempo(2);
            var pagine = _lette.Where(x => x.Titolo == "Com'è andata: Spegnere o uscire").ToList();
            Assert.AreEqual(2, pagine.Count, string.Join("\n---\n", pagine.Select(p => p.Testo)));
            Assert.IsTrue(_lette.Where(x => x.Titolo.StartsWith("Com'è")).All(x => SchedaFinale.Righe(x.Testo) <= SchedaFinale.RighePerPagina));
            var testo = string.Join("\n", pagine.Select(p => p.Testo));
            foreach (var p in Testi.Fasi.First(f => f.Id == "spegnere").Passi) StringAssert.Contains(_m.Etichetta(p), testo);
            foreach (var x in new[] { "Senza aiuti", "Con un suggerimento", "Fatto dalla guida", "Il montacarichi no.", "Non spruzzare verso le persone." }) StringAssert.Contains(x, testo);
            StringAssert.EndsWith("un'uscita alle spalle.", testo);
        }

        [TestCase("ciabatta-imballaggi", "Togli la corrente dal quadro\nPrendi l'estintore a polvere\nTogli la sicura all'estintore")]
        [TestCase("quadro-elettrico", "Togli la corrente dal quadro generale\nPrendi l'estintore a CO2\nTogli la sicura all'estintore")]
        [TestCase("solvente-versato", "Prendi l'estintore a schiuma\nTogli la sicura all'estintore")]
        [TestCase("cartone-uscita", "Prendi il naspo\nApri la valvola del naspo")]
        public void IlPromemoriaNominaIlMezzo(string incendio, string righe)
        {
            Nuovo(incendio);
            Fino(incendio is "ciabatta-imballaggi" or "quadro-elettrico" ? "abbassa-leva" : "prendi-mezzo");
            Tempo(2);
            StringAssert.Contains("Spegnere o uscire</b>\n" + righe + "\nSpruzza alla base del fuoco\nControlla che non riparta", _g.Promemoria);
            Segui();
            Tempo(0.1);
            StringAssert.Contains(": fatto</color>\n", _g.Promemoria);
        }

        [Test]
        public void ConUnaSchedaApertaIlGiocoAspetta()
        {
            _leggi = false;
            Nuovo("ciabatta-imballaggi");
            Assert.AreEqual("Fase 1 di 5: Giro di controllo", _g.Scheda.Titolo);
            Assert.IsNull(_g.Pulsante);
            Assert.IsNull(_g.Promemoria);
            Tempo(3600);
            Assert.IsNull(_g.Cartello);
            Assert.IsEmpty(_g.Aiuti);
            _g.Continua();
            Assert.IsNull(_g.Scheda);
            foreach (var p in Pericoli) _m.CompletaObiettivo(p);
            Assert.IsNull(_g.Scheda, "Un attimo per vedere che cosa si è fatto");
            Tempo(1.5);
            Assert.AreEqual("Com'è andata: Giro di controllo", _g.Scheda.Titolo);
            StringAssert.Contains("Senza aiuti", _g.Scheda.Testo);
            Tempo(3600);
            Assert.IsFalse(_m.Stato(MotoreScenario.FuocoAcceso), "L'incendio non scoppia mentre si legge");
            _g.Continua();
            var prima = _g.Promemoria;
            StringAssert.Contains("giro", prima);
            Assert.IsNull(_g.Pulsante);
            Tempo(28.4);
            Tempo(0.1);
            Assert.IsTrue(_m.Stato(MotoreScenario.FuocoAcceso));
            Assert.AreEqual(prima, _g.Promemoria, "Niente svela che è scoppiato");
            Assert.IsNull(_g.Cartello);
            Tempo(20);
            Assert.IsNull(_g.Scheda, "Non l'ha ancora visto");
            _g.Scoperto();
            Tempo(1.5);
            Assert.AreEqual("Fase 2 di 5: Allarme e soccorsi", _g.Scheda.Titolo);
            StringAssert.Contains("ciabatta", _g.Scheda.Testo);
            _m.Interrompi();
            Assert.IsNull(_g.Scheda, "Si interrompe sempre (RNF-16)");
        }

        [Test]
        public void ChiNonTrovaLIncendioVieneAiutatoPocoAllaVolta()
        {
            Nuovo("scaffalatura-estesa");
            foreach (var p in Pericoli) _m.CompletaObiettivo(p);
            _g.Scoperto();
            Tempo(29.9);
            Tempo(0.1);
            Assert.IsTrue(_g.Cerca, "Prima dello scoppio non c'è niente da scoprire");
            Tempo(24.8);
            Assert.IsNull(_g.Cartello);
            Tempo(0.2);
            Assert.AreEqual("cerca-incendio", _g.Cartello.Id);
            Assert.IsNull(_g.Dove, "La zona non si dice subito");
            Tempo(25);
            Assert.AreEqual(GradoAiuto.Strada, _g.Grado);
            StringAssert.Contains("scaffali", _g.Dove);
            var aiuti = _g.Aiuti.Count;
            Assert.AreEqual("Fallo per me", _g.Pulsante);
            _g.ChiediAiuto();
            Assert.IsFalse(_g.Cerca);
            Assert.AreEqual(aiuti, _g.Aiuti.Count);
            Assert.IsFalse(_m.Completato("dare-allarme"));
            Tempo(1.5);
            StringAssert.Contains("Allarme", _lette.Last().Titolo);
            Assert.AreEqual(GradoAiuto.Nessuno, _g.Grado);
            Assert.AreEqual("premi-allarme", Ora.Id);
        }

        [Test]
        public void ChiDaLAllarmeSenzaGuidaHaGiaScopertoLIncendio()
        {
            Nuovo("ciabatta-imballaggi");
            foreach (var p in Pericoli) _m.CompletaObiettivo(p);
            Tempo(30);
            _m.CompletaObiettivo("dare-allarme");
            Assert.IsFalse(_g.Cerca);
            Assert.AreEqual("componi-numero", Ora.Id);
        }

        [Test]
        public void ConLaGuidaUnDatoFalsoSiSpiegaELOperatoreRichiede()
        {
            Nuovo("ciabatta-imballaggi");
            Fino("dai-informazioni");
            Segui();
            var d = _m.Domanda("informazioni-chiamata");
            Assert.IsFalse(_m.Rispondi("informazioni-chiamata", d.Id, _m.Risposte(d).First(r => r.Insiste == null && !_m.Vera(r))));
            Assert.AreEqual("chiamata-incompleta", _g.Cartello.Id);
            Assert.AreEqual(d.Id, _m.Domanda("informazioni-chiamata").Id);
            Assert.IsEmpty(_scena);
            Assert.AreEqual(0, _m.Errori);
        }

        [Test]
        public void IlCommentoDiceAiutiESbagli()
        {
            Nuovo("ciabatta-imballaggi");
            Giro();
            Tempo(2);
            Tempo(25);
            _m.CompletaObiettivo("dare-allarme");
            _m.SegnalaErrore("montacarichi-usato");
            Tempo(8);
            Fino("dai-informazioni");
            while (!_m.Completato("chiamare-soccorsi")) Segui();
            Tempo(2);
            var testo = string.Join("\n", _lette.Where(x => x.Titolo == "Com'è andata: Allarme e soccorsi").Select(x => x.Testo));
            StringAssert.Contains("<b>Senza aiuti</b>\nChiamare i soccorsi", testo);
            StringAssert.Contains("<b>Con un suggerimento</b>\nDare l'allarme", testo);
            StringAssert.Contains("Il montacarichi no.", testo);
        }

        [Test]
        public void ChiLasciaIlFuocoEdEsceColCollegaPassaOltre()
        {
            Nuovo("ciabatta-imballaggi");
            Fino("abbassa-leva");
            Tempo(2);
            _g.Fatto("tocca-spalla");
            Assert.AreEqual("uscita-anticipata", _m.Impedimento("raggiungere-uscita", "assistere-collega", "chiudere-porte"));
            _m.SegnalaErrore("uscita-anticipata");
            Tempo(3);
            _m.CompletaObiettivo("assistere-collega");
            _m.CompletaObiettivo("chiudere-porte");
            Assert.IsNull(_m.Impedimento("raggiungere-uscita"));
            Assert.IsTrue(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.IsFalse(_g.Aiuti.Any(a => a.Tipo == TipoAiuto.FattoPerMe), "Non mancava altro");
            Tempo(8);
            Tempo(2);
            StringAssert.Contains("hai scelto di uscire", _lette.Single(x => x.Titolo == "Com'è andata: Spegnere o uscire").Testo);
            Assert.IsTrue(_lette.Last().Titolo.EndsWith("Punto di raccolta"));
        }

        [Test]
        public void LAvvisoDiUscitaTornaSeIntantoSiFaAltro()
        {
            Nuovo("cartone-uscita");
            Giro();
            _m.CompletaObiettivo("raggiungere-uscita");
            Tempo(31);
            Assert.AreEqual("collega-abbandonato", _m.Impedimento("raggiungere-uscita"));
        }

        void Aiutami()
        {
            Tempo(2);
            while (_g.Grado < GradoAiuto.Strada) _g.ChiediAiuto();
        }

        [Test]
        public void FalloPerMeColCollegaLoFaSoloSeguire()
        {
            Nuovo("cartone-uscita");
            Fino("tocca-spalla");
            Aiutami();
            var fatto = "";
            _g.FattoPerMe += c => fatto = c.Id;
            Assert.IsTrue(_g.FalloPerMe());
            Assert.AreEqual("tocca-spalla", fatto);
            Assert.IsFalse(_m.Completato("assistere-collega"));
            Assert.AreEqual("accompagna", Ora.Id);
            Aiutami();
            Assert.IsTrue(_g.FalloPerMe());
            Assert.IsTrue(_m.Completato("assistere-collega") && _m.Completato("raggiungere-uscita"));
        }

        [Test]
        public void FalloPerMeDiceLeFrasiCheMancano()
        {
            Nuovo("cartone-uscita");
            Fino("dai-informazioni");
            Segui();
            Aiutami();
            Assert.IsTrue(_g.FalloPerMe());
            Assert.IsTrue(_m.Completato("chiamare-soccorsi"));
            Assert.IsFalse(_m.OpzioniDisponibili("informazioni-chiamata").Any());
        }

        // --- Il fuoco aspetta ---

        [TestCaseSource(nameof(Incendi))]
        public void NessunLimiteDiTempo(string incendio)
        {
            Nuovo(incendio);
            Tempo(3600);
            Assert.IsFalse(_m.Stato(MotoreScenario.FuocoAcceso), "Il giro non scade");
            Giro();
            var iniziale = _m.Fuoco;
            Tempo(3600);
            Assert.AreEqual(iniziale, _m.Fuoco, 1e-9);
            Fino("segna-presenti");
            Tempo(3600);
            Assert.IsTrue(_m.InCorso, "Fuori non si chiude da sola");
            Assert.IsEmpty(_scena);
            while (_m.InCorso) Segui();
            Assert.IsTrue(_m.Esito.Passi.All(p => p.Fatto));
        }

        [Test]
        public void ColpitoAMetaRiprendeMaNonSuperaLInizio()
        {
            Nuovo("cartone-uscita");
            Giro();
            Getto("co2", "base", 9);
            Assert.Less(_m.Fuoco, 0.11);
            Tempo(3600);
            Assert.AreEqual(_m.Situazione.Fuoco.Iniziale, _m.Fuoco, 1e-9);
        }

        [Test]
        public void LEstintoreScaricoSiRiempie()
        {
            Nuovo("cartone-uscita");
            Giro();
            Assert.IsTrue(Getto("polvere", null, 13));
            Assert.Greater(_m.Carica("polvere"), 0.8);
            Assert.IsFalse(_m.Stato(MotoreScenario.EstintoreScarico));
            Getto("polvere", "base", 4);
            Assert.IsTrue(_m.Completato("spegnere-incendio"));
        }

        [TestCase("ciabatta-imballaggi", "polvere", "schiuma")]
        [TestCase("quadro-elettrico", "co2", "naspo")]
        [TestCase("solvente-versato", "schiuma", "naspo")]
        [TestCase("cartone-uscita", "naspo", "co2")]
        public void RF48_SiRiprendeSoloIlMezzoGiusto(string incendio, string giusto, string sbagliato)
        {
            Nuovo(incendio);
            Giro();
            Assert.AreEqual(giusto, _g.MezzoConsigliato.Mezzo);
            Assert.IsTrue(_m.MezzoGiusto(giusto));
            Assert.IsFalse(_m.MezzoGiusto(sbagliato));
        }

        // --- Fermati e spiegati ---

        [TestCase("ciabatta-imballaggi", "schiuma", "estinguente-conduttivo-su-tensione")]
        [TestCase("quadro-elettrico", "naspo", "estinguente-conduttivo-su-tensione")]
        [TestCase("solvente-versato", "naspo", "acqua-su-liquido-infiammabile")]
        [TestCase("scaffalatura-estesa", "polvere", "fuoco-generalizzato-affrontato")]
        public void IlGettoPericolosoNonParte(string incendio, string agente, string codice)
        {
            Nuovo(incendio);
            Giro();
            var prima = _m.Fuoco;
            Assert.AreEqual(codice, _m.GettoFermato(agente), "La scena lo sa prima di premere");
            Assert.IsFalse(Getto(agente, "base", 3));
            Assert.IsFalse(_m.Stato(MotoreScenario.GettoAttivo));
            Assert.AreEqual(prima, _m.Fuoco, 1e-9);
            Assert.AreEqual(1, _g.Aiuti.Count, "Una pressione, un aiuto");
            Assert.AreEqual($"aiuto dare-allarme stopped {codice} 1", _registro.Eventi.Last());
            Assert.AreEqual((TipoAiuto.Fermato, codice), (_g.Aiuti[0].Tipo, _g.Aiuti[0].Sbaglio.Id));
            Assert.AreEqual(codice, Ora.Id);
            Assert.IsEmpty(_scena, "Non è successo: niente effetti");
            Tempo(8);
            Assert.AreEqual("premi-allarme", Ora.Id, "Torna il cartello del passo");
        }

        [Test]
        public void ToltaLaCorrenteLaSchiumaEsce()
        {
            Nuovo("ciabatta-imballaggi");
            Giro();
            Getto("schiuma", "base", 1);
            _m.CompletaObiettivo("dare-allarme");
            _m.CompletaObiettivo("togliere-tensione");
            Assert.IsNull(_m.GettoFermato("schiuma"));
            Getto("schiuma", "base", 5);
            Assert.IsTrue(_m.Completato("spegnere-incendio"));
        }

        [Test]
        public void ConIlFuocoFraSeELUscitaIlGettoSiFermaFinoAlRilascio()
        {
            Nuovo("cartone-uscita");
            Giro();
            _m.CompletaObiettivo("dare-allarme");
            Assert.IsTrue(_m.Getto("naspo", "base", 0.02, 4));
            _m.SegnalaErrore("via-di-fuga-non-garantita");
            Assert.IsFalse(_m.Getto("naspo", "base", 0.02, 4));
            Tempo(0.02);
            Assert.IsFalse(_m.Getto("naspo", "base", 0.02, 4), "Leva ancora premuta");
            _m.FermaGetto();
            Assert.IsTrue(_m.Getto("naspo", "base", 0.02, 4));
            Assert.AreEqual(1, _g.Aiuti.Count);
        }

        [Test]
        public void ColCollegaAccantoLaPortaSiApre()
        {
            Nuovo("cartone-uscita");
            Fino("tocca-spalla");
            Assert.IsFalse(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.AreEqual("collega-abbandonato", _g.Cartello.Id);
            Assert.AreEqual("intervento", _m.Percorso);
            Assert.IsNull(_m.Impedimento("raggiungere-uscita", "assistere-collega"));
            _m.CompletaObiettivo("assistere-collega");
            Assert.IsTrue(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.AreEqual("intervento", _m.Percorso, "Il fuoco è spento: non è un'evacuazione");
        }

        [TestCase("montacarichi-usato")]
        [TestCase("rientro-prima-cessato-allarme")]
        [TestCase("uscita-anticipata")]
        public void LaScenaSegnalaUnGestoFermato(string codice)
        {
            Nuovo("cartone-uscita");
            Giro();
            _m.SegnalaErrore(codice);
            _m.SegnalaErrore(codice);
            Assert.AreEqual(codice, Ora.Id);
            Assert.AreEqual(1, _g.Aiuti.Count, "Ripetuto mentre si legge");
            Tempo(8);
            _m.SegnalaErrore(codice);
            Assert.AreEqual(2, _g.Aiuti.Count);
            Assert.IsEmpty(_scena);
        }

        [Test]
        public void GliSbagliSpiegatiSuccedonoMaNonContano()
        {
            Nuovo("ciabatta-imballaggi");
            Giro();
            _m.CompletaObiettivo("raggiungere-estintore");
            _m.CompletaObiettivo("preparare-mezzo");
            Getto("co2", "fiamme", 4);
            CollectionAssert.AreEquivalent(new[] { "estinguente-non-adatto", "allarme-non-dato", "alimentazione-non-intercettata", "getto-non-alla-base" }, _scena);
            _m.EntraInZona("zona-fumo-denso");
            Assert.AreEqual("zona-fumo-denso", Ora.Id);
            _m.SegnalaErrore("getto-su-persona");
            Assert.AreEqual("getto-su-persona", Ora.Id);
            Assert.IsTrue(_g.Aiuti.All(a => a.Tipo == TipoAiuto.Spiegato));
            Assert.AreEqual(6, _g.Aiuti.Count);
            Assert.AreEqual((0, 0, true), (_m.Errori, _m.ErroriCritici, _m.SequenzaRispettata));
        }

        [Test]
        public void LoSbaglioSiRispiegaSeRicapita()
        {
            Nuovo("solvente-versato");
            Giro();
            for (var i = 0; i < 2; i++)
            {
                Getto("polvere", null, 2);
                Tempo(9);
            }
            CollectionAssert.AreEqual(new[] { "allarme-non-dato", "allarme-non-dato" }, _scena);
        }

        [Test]
        public void RiagganciarePrimaNonChiudeLaTelefonata()
        {
            Nuovo("cartone-uscita");
            Fino("dai-informazioni");
            Segui();
            Assert.IsFalse(_m.Conferma("informazioni-chiamata"));
            Assert.AreEqual("chiamata-incompleta", Ora.Id);
            Assert.IsEmpty(_scena, "I Vigili del Fuoco non devono arrivare tardi");
            Tempo(8);
            while (Ora.Id == "dai-informazioni") Segui();
            Assert.IsTrue(_m.Completato("chiamare-soccorsi"));
        }

        // --- Scheda finale ---

        [Test]
        public void RF8_LaSchedaDiceGliAiutiENessunEsito()
        {
            Nuovo("cartone-uscita");
            Tempo(25);
            Giro();
            _m.SegnalaErrore("montacarichi-usato");
            while (_m.InCorso) Segui();
            var pagine = SchedaFinale.PagineGuida(_m.Esito, _g.Aiuti);
            var testo = string.Join("\n", pagine.Select(p => p.Titolo + "\n" + p.Testo));
            Assert.AreEqual("Hai completato la guida", pagine[0].Titolo);
            StringAssert.Contains("Aiuti ricevuti: 2", testo);
            StringAssert.Contains("Con un suggerimento", testo);
            StringAssert.Contains("Il montacarichi no.", testo);
            foreach (var parola in new[] { "uperato", "Punti", "Livello", "Errori" }) StringAssert.DoesNotContain(parola, testo);
        }

        [Test]
        public void SenzaGuidaIlMotoreNonFermaNulla()
        {
            var s = Scenario.TrovaSituazione("ciabatta-imballaggi");
            var m = new MotoreScenario(Scenario, new RegistroFinto(), () => 0, s, s.Varianti[0]);
            m.Inizia();
            m.Avanza(121);
            Assert.IsFalse(m.Guidata);
            Assert.IsNull(m.GettoFermato("schiuma"));
            Assert.IsNull(m.Impedimento("raggiungere-uscita"));
            Assert.IsTrue(m.Getto("schiuma", "base", 0.02, 4));
            Assert.AreEqual(1, m.ErroriCritici);
            Assert.Throws<ArgumentException>(() => new Guida(Testi, m));
        }
    }
}

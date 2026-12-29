using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace QuestZero.Scenario.Tests
{
    /// <summary>
    /// Modalità guidata (docs/scenari/guida.md) sui JSON veri: cartelli, aiuti che crescono, fuoco che aspetta,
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
        }

        void Tempo(double secondi, bool procede = false)
        {
            _ms += (long)(secondi * 1000);
            _m.Avanza(secondi);
            _g.Avanza(secondi, procede);
        }

        void Giro()
        {
            foreach (var p in Pericoli) Assert.IsTrue(_m.CompletaObiettivo(p));
            Tempo(5);
        }

        void Fino(string cartello)
        {
            for (var i = 0; i < 60 && _g.Cartello?.Id != cartello; i++) Segui();
            Assert.AreEqual(cartello, _g.Cartello?.Id);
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
            var c = _g.Cartello;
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
                case "dai-informazioni":
                    _m.Scegli("informazioni-chiamata", _m.OpzioniDisponibili("informazioni-chiamata").First().Id);
                    if (!_m.OpzioniDisponibili("informazioni-chiamata").Any()) _m.Conferma("informazioni-chiamata");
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
                        Assert.AreEqual("chiudi-porta", _g.Cartello.Id);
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
        public void Prepara() => _portaAperta = true;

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
            Rifiuta(g => g["tempi"]["gesto"] = 10);
            Rifiuta(g => ((JObject)g["passi"]).Remove("dare-allarme"));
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
            Assert.IsNotNull(_m.Esito, "Fermo sul cartello " + _g.Cartello?.Id);
            Assert.IsTrue(_m.Esito.Guidata);
            Assert.IsTrue(_m.Esito.Passi.All(p => p.Fatto));
            Assert.AreEqual((0, 0, 0), (_m.Errori, _m.Punti, _m.Livello));
            Assert.IsEmpty(_g.Aiuti);
            Assert.IsEmpty(_scena);
            Assert.IsNull(_g.Cartello);
        }

        [TestCaseSource(nameof(OgniVariante))]
        public void SiArrivaInFondoSoloConFalloPerMe(string incendio, string variante)
        {
            Nuovo(incendio, variante);
            for (var i = 0; i < 40 && _m.InCorso; i++)
            {
                Tempo(90);
                if (_g.Cartello != null) Assert.IsTrue(_g.FalloPerMe());
            }
            Assert.IsNotNull(_m.Esito, "Fermo sul cartello " + _g.Cartello?.Id);
            Assert.IsTrue(_m.Esito.Passi.All(p => p.Fatto));
            Assert.IsEmpty(_scena);
            // RF-50: ogni passo finito dalla guida resta segnato, anche quelli completati insieme all'uscita.
            foreach (var p in _m.Esito.Passi)
                Assert.IsTrue(_g.Aiuti.Any(a => a.Passo == p.Id && a.Tipo == TipoAiuto.FattoPerMe), p.Id);
        }

        [Test]
        public void SiPuoInterrompereSempre()
        {
            Nuovo("ciabatta-imballaggi");
            _m.Interrompi();
            Assert.IsTrue(_m.Esito.Interrotto);
            Assert.IsNull(_g.Cartello);
            Assert.AreEqual("Partita interrotta", SchedaFinale.PagineGuida(_m.Esito, _g.Aiuti)[0].Titolo);
        }

        // --- Cartelli ---

        [Test]
        public void IPericoliSiSistemanoInQualsiasiOrdineEPoiNienteCartelloFinoAllIncendio()
        {
            Nuovo("ciabatta-imballaggi");
            Assert.AreEqual("stacca-spina", _g.Cartello.Id);
            _m.CompletaObiettivo("segnalare-rifiuti");
            Assert.AreEqual("stacca-spina", _g.Cartello.Id);
            _m.CompletaObiettivo("segnalare-multipresa");
            Assert.AreEqual("libera-porta", _g.Cartello.Id);
            _m.CompletaObiettivo("segnalare-porta-tagliafuoco");
            _m.CompletaObiettivo("segnalare-estintore-coperto");
            Assert.IsNull(_g.Cartello, "«C'è un incendio» prima dell'incendio");
            Tempo(5);
            Assert.IsTrue(_m.Stato(MotoreScenario.FuocoAcceso));
            Assert.AreEqual("premi-allarme", _g.Cartello.Id);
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
                Assert.AreEqual(quadro, _g.Cartello.Evidenzia);
            }
            Fino("prendi-mezzo");
            Assert.AreEqual(mezzo, _g.Cartello.Mezzo);
            Segui();
            Assert.AreEqual(mezzo == "naspo" ? "valvola" : "spina", _g.Cartello.Evidenzia);
        }

        [TestCase("cartone-uscita", "polvere", "spina")]
        [TestCase("ciabatta-imballaggi", "naspo", "valvola")]
        public void SicuraOValvolaSecondoIlMezzoInMano(string incendio, string mezzo, string evidenzia)
        {
            Nuovo(incendio);
            Fino("prendi-mezzo");
            _g.MezzoInMano(mezzo);
            _m.CompletaObiettivo("raggiungere-estintore");
            Assert.AreEqual("togli-sicura", _g.Cartello.Id);
            Assert.AreEqual(evidenzia, _g.Cartello.Evidenzia);
        }

        [Test]
        public void DalCollegaAllUscita()
        {
            Nuovo("scaffalatura-estesa", "corsia-est");
            Fino("tocca-spalla");
            _g.Fatto("tocca-spalla");
            Assert.AreEqual("accompagna", _g.Cartello.Id);
            _g.Pronto("chiudere-porte", true);
            Assert.AreEqual("chiudi-porta", _g.Cartello.Id);
            Assert.AreEqual("chiudere-porte", _g.Passo);
            _g.Fatto("chiudi-porta");
            Assert.AreEqual("accompagna", _g.Cartello.Id);
            _g.DaRifare("chiudi-porta");
            Assert.AreEqual("chiudi-porta", _g.Cartello.Id, "Porta riaperta");
            _g.Fatto("chiudi-porta");
            _m.CompletaObiettivo("assistere-collega");
            Assert.AreEqual("esci", _g.Cartello.Id, "Collega già in salvo, si è ancora dentro");
        }

        [Test]
        public void LaPlanimetriaCadutaSiRiprendeELAppelloNonSiSalta()
        {
            Nuovo("cartone-uscita");
            Fino("segna-presenti");
            Assert.IsTrue(_m.CompletaObiettivo("informare-vigili-del-fuoco"));
            Assert.IsTrue(_m.InCorso, "Manca l'appello");
            Assert.AreEqual("segna-presenti", _g.Cartello.Id);
            _m.CompletaObiettivo("fare-appello");
            Assert.IsNotNull(_m.Esito);

            Nuovo("cartone-uscita");
            Fino("stacca-planimetria");
            _g.Fatto("stacca-planimetria");
            Assert.AreEqual("consegna-planimetria", _g.Cartello.Id);
            _g.DaRifare("stacca-planimetria");
            Assert.AreEqual("stacca-planimetria", _g.Cartello.Id);
        }

        // --- Aiuti che crescono ---

        [Test]
        public void GliAiutiCresconoSoloSeSiStaFermi()
        {
            Nuovo("ciabatta-imballaggi");
            Tempo(19);
            Assert.AreEqual(GradoAiuto.Cartello, _g.Grado);
            Tempo(100, procede: true);
            Assert.AreEqual(GradoAiuto.Cartello, _g.Grado, "Sta facendo la cosa giusta");
            Tempo(1);
            Assert.AreEqual(GradoAiuto.TestoSemplice, _g.Grado);
            Tempo(20);
            Assert.AreEqual(GradoAiuto.Gesto, _g.Grado);
            Assert.IsFalse(_g.FalloPerMe(), "Il pulsante non c'è ancora");
            Tempo(50);
            Assert.AreEqual(GradoAiuto.FalloPerMe, _g.Grado);
            CollectionAssert.AreEqual(new[] { TipoAiuto.TestoSemplice, TipoAiuto.GestoMostrato }, _g.Aiuti.Select(a => a.Tipo));
            _m.CompletaObiettivo("segnalare-multipresa");
            Assert.AreEqual(GradoAiuto.Cartello, _g.Grado, "Riparte a ogni cartello");
            Tempo(19);
            Assert.AreEqual(2, _g.Aiuti.Count);
        }

        [Test]
        public void FalloPerMeColCollegaLoFaSoloSeguire()
        {
            Nuovo("cartone-uscita");
            Fino("tocca-spalla");
            Tempo(90);
            var fatto = "";
            _g.FattoPerMe += c => fatto = c.Id;
            Assert.IsTrue(_g.FalloPerMe());
            Assert.AreEqual("tocca-spalla", fatto);
            Assert.IsFalse(_m.Completato("assistere-collega"));
            Assert.AreEqual("accompagna", _g.Cartello.Id);
            Tempo(90);
            Assert.IsTrue(_g.FalloPerMe());
            Assert.IsTrue(_m.Completato("assistere-collega") && _m.Completato("raggiungere-uscita"));
        }

        [Test]
        public void FalloPerMeDiceLeFrasiCheMancano()
        {
            Nuovo("cartone-uscita");
            Fino("dai-informazioni");
            Segui();
            Tempo(90);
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
            Assert.AreEqual(codice, _g.Cartello.Id);
            Assert.IsEmpty(_scena, "Non è successo: niente effetti");
            Tempo(8);
            Assert.AreEqual("premi-allarme", _g.Cartello.Id, "Torna il cartello del passo");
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
        public void NonSiEsceLasciandoIndietroQualcosa()
        {
            Nuovo("cartone-uscita");
            Giro();
            Assert.IsFalse(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.AreEqual("uscita-anticipata", _g.Cartello.Id);
            Assert.AreEqual("intervento", _m.Percorso, "Non diventa un'evacuazione");
            Tempo(8);
            Fino("tocca-spalla");
            Assert.IsFalse(_m.CompletaObiettivo("raggiungere-uscita"));
            Assert.AreEqual("collega-abbandonato", _g.Cartello.Id);
            Assert.IsNull(_m.Impedimento("raggiungere-uscita", "assistere-collega"), "Col collega accanto la porta si apre");
            _m.CompletaObiettivo("assistere-collega");
            Assert.IsTrue(_m.CompletaObiettivo("raggiungere-uscita"));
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
            Assert.AreEqual(codice, _g.Cartello.Id);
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
            Assert.AreEqual("zona-fumo-denso", _g.Cartello.Id);
            _m.SegnalaErrore("getto-su-persona");
            Assert.AreEqual("getto-su-persona", _g.Cartello.Id);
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
            Assert.AreEqual("chiamata-incompleta", _g.Cartello.Id);
            Assert.IsEmpty(_scena, "I Vigili del Fuoco non devono arrivare tardi");
            Tempo(8);
            while (_g.Cartello.Id == "dai-informazioni") Segui();
            Assert.IsTrue(_m.Completato("chiamare-soccorsi"));
        }

        // --- Scheda finale e pratica ---

        [Test]
        public void RF8_LaSchedaDiceGliAiutiENessunEsito()
        {
            Nuovo("cartone-uscita");
            Tempo(20);
            Giro();
            _m.SegnalaErrore("montacarichi-usato");
            while (_m.InCorso) Segui();
            var pagine = SchedaFinale.PagineGuida(_m.Esito, _g.Aiuti);
            var testo = string.Join("\n", pagine.Select(p => p.Titolo + "\n" + p.Testo));
            Assert.AreEqual("Hai completato la guida", pagine[0].Titolo);
            StringAssert.Contains("Aiuti ricevuti: 2", testo);
            StringAssert.Contains("(spiegazione più semplice)", testo);
            StringAssert.Contains("Il montacarichi no.", testo);
            foreach (var parola in new[] { "uperato", "Punti", "Livello", "Errori" }) StringAssert.DoesNotContain(parola, testo);
        }

        [Test]
        public void LaPraticaVaInOrdineESiPuoSaltare()
        {
            var p = new Pratica(Testi);
            Assert.IsFalse(p.Fatto("telefono"));
            Assert.AreEqual("cammina", p.Cartello.Id);
            Assert.IsTrue(p.Fatto("cammina") && p.Fatto("afferra") && p.Fatto("telefono"));
            Assert.IsTrue(p.Finita);
            p = new Pratica(Testi);
            p.Salta();
            Assert.IsTrue(p.Finita);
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

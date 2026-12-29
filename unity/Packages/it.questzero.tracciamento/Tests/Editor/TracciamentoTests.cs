using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace QuestZero.Tracciamento.Tests
{
    public class TracciamentoTests
    {
        string _cartella;
        BackendFinto _backend;
        List<string> _log;
        DateTime _ora;
        ArchivioSessioni _archivio;
        InvioEventi _invio;

        [SetUp]
        public void Prepara()
        {
            _cartella = Path.Combine(Path.GetTempPath(), "questzero-test-" + Guid.NewGuid());
            _backend = new BackendFinto();
            _log = new List<string>();
            _ora = new DateTime(2026, 12, 10, 10, 15, 32, 481, DateTimeKind.Utc);
            Riavvia();
        }

        [TearDown]
        public void Pulisci() => Directory.Delete(_cartella, true);

        /// <summary>Come chiudere e riaprire l'app: resta solo ciò che è sul disco.</summary>
        void Riavvia()
        {
            _archivio = new ArchivioSessioni(_cartella, () => _ora, _log.Add);
            _invio = new InvioEventi(_backend, BackendFinto.Url, _archivio, _log.Add);
        }

        // Il backend finto risponde subito: i Task sono già conclusi e non c'è attesa vera.
        EsitoAbbinamento Abbina(string codice) =>
            new Abbinamento(_backend, BackendFinto.Url, "0.3.0", _archivio).AbbinaAsync(codice).GetAwaiter().GetResult();

        bool Invia() => _invio.InviaTuttoAsync().GetAwaiter().GetResult();

        RegistratoreEventi Registratore() =>
            new RegistratoreEventi(_archivio.Corrente, "1.0.0", "0.3.0", () => _ora);

        string AbbinaNuova(string codice = "482913")
        {
            var id = _backend.NuovaSessione(codice);
            Assert.AreEqual(EsitoAbbinamento.Abbinato, Abbina(codice));
            return id;
        }

        int[] SeqSalvati(string sessione) =>
            _backend.Salvati.Where(e => (string)e["sessionId"] == sessione).Select(e => (int)e["seq"]).ToArray();

        // --- Abbinamento ---------------------------------------------------------------------

        [Test]
        public void RF11_AbbinamentoSalvaLaSessioneEResisteAlRiavvio()
        {
            _backend.PrivacyRichiesta = true;
            var id = AbbinaNuova();
            Riavvia();
            Assert.AreEqual(id, _archivio.Corrente.SessionId);
            Assert.AreEqual("incendio-magazzino", _archivio.Corrente.ScenarioId);
            Assert.AreEqual("2026-12-01", _archivio.Corrente.VersioneInformativa);
            Assert.IsTrue(_archivio.Corrente.PrivacyRichiesta);
            Assert.IsTrue(_backend.Token.ContainsKey(_archivio.Corrente.Token));
        }

        [Test]
        public void RNF11_CodiceMalformatoNonParteVersoIlBackend()
        {
            foreach (var codice in new[] { null, "", "12345", "1234567", "12a456", " 12345", "١٢٣٤٥٦" })
                Assert.AreEqual(EsitoAbbinamento.FormatoErrato, Abbina(codice));
            Assert.AreEqual(0, _backend.Richieste.Count);
        }

        [Test]
        public void RNF11_ErroriDiAbbinamento()
        {
            Assert.AreEqual(EsitoAbbinamento.CodiceNonValido, Abbina("000000"));
            foreach (var (status, corpo, atteso) in new[]
                     {
                         (400, "", EsitoAbbinamento.FormatoErrato),
                         (429, "", EsitoAbbinamento.TroppiTentativi),
                         (500, "", EsitoAbbinamento.ProblemaTemporaneo),
                         (0, "", EsitoAbbinamento.ProblemaTemporaneo),
                         (200, "<html>Accedi al Wi-Fi</html>", EsitoAbbinamento.ProblemaTemporaneo),
                         (200, "{}", EsitoAbbinamento.ProblemaTemporaneo),
                         (200, "{\"sessionId\":\"..\",\"sessionToken\":\"t\",\"scenarioId\":\"s\"}",
                             EsitoAbbinamento.ProblemaTemporaneo),
                     })
            {
                _backend.PrimaDiSalvare = () => new HttpRisposta(status, corpo);
                Assert.AreEqual(atteso, Abbina("482913"));
            }
            Assert.IsNull(_archivio.Corrente);
        }

        [Test]
        public void RNF12_HttpSoloNellaReteLocale()
        {
            Assert.AreEqual("https://a.test/v1", IndirizzoBackend.Valida(" https://a.test/v1/ "));
            Assert.AreEqual("http://192.168.1.20:44321/v1", IndirizzoBackend.Valida("http://192.168.1.20:44321/v1"));
            foreach (var indirizzo in new[] { "http://a.test/v1", "http://172.32.0.1/v1", "ftp://a.test", "", null })
                Assert.Throws<ArgumentException>(() => IndirizzoBackend.Valida(indirizzo));
        }

        // --- Eventi --------------------------------------------------------------------------

        [Test]
        public void RF12_TuttiGliEventiRispettanoIlContratto()
        {
            _backend.PrivacyRichiesta = true;
            var id = AbbinaNuova();
            var r = Registratore();
            r.InformativaAccettata();
            r.ScenarioIniziato();
            r.ObiettivoCompletato("dare-allarme", 1, 2, 10, 10);
            r.SceltaEffettuata("tipo-estintore", "acqua", false, 0, 10);
            r.ErroreCommesso("estintore-acqua-su-quadro-elettrico", 1, "tipo-estintore");
            r.ErroreCommesso("sequenza-saltata", 2, null, true);
            r.DistanzaViolata("zona-fumo-denso", 3);
            r.ScenarioCompletato(new Indicatori(3, 412300, false, 1), false, 10, 1, 1, 2);
            Assert.IsTrue(Invia());

            var eventi = _backend.Salvati;
            Assert.AreEqual(
                "privacy.accepted,scenario.started,objective.completed,choice.made,error.committed," +
                "error.committed,safety_distance.violated,scenario.ended",
                string.Join(",", eventi.Select(e => (string)e["type"])));
            CollectionAssert.AreEqual(Enumerable.Range(1, 8).ToArray(), SeqSalvati(id));
            Assert.AreEqual(8, eventi.Select(e => (string)e["eventId"]).Distinct().Count());

            Assert.AreEqual(JTokenType.Null, eventi[0]["attemptId"].Type);
            Assert.AreEqual(1, eventi.Skip(1).Select(e => (string)e["attemptId"]).Distinct().Count());
            foreach (var e in eventi)
            {
                Assert.AreEqual(1, (int)e["schemaVersion"]);
                Assert.AreEqual("incendio-magazzino", (string)e["scenarioId"]);
                Assert.AreEqual("1.0.0", (string)e["scenarioVersion"]);
            }
            StringAssert.Contains("\"timestamp\":\"2026-12-10T10:15:32.481Z\"", _backend.Richieste.Last());

            AssertPayload(eventi[0], "{'privacyNoticeVersion':'2026-12-01'}");
            AssertPayload(eventi[1], "{'attemptNumber':1,'clientVersion':'0.3.0','situationId':'quadro-elettrico'}");
            AssertPayload(eventi[2], "{'objectiveId':'dare-allarme','objectivesCompleted':1,'objectivesTotal':2," +
                                     "'pointsAwarded':10,'pointsTotal':10}");
            AssertPayload(eventi[3], "{'choiceId':'tipo-estintore','optionId':'acqua','correct':false," +
                                     "'pointsAwarded':0,'pointsTotal':10}");
            AssertPayload(eventi[4], "{'errorCode':'estintore-acqua-su-quadro-elettrico'," +
                                     "'relatedChoiceId':'tipo-estintore','errorsTotal':1}");
            AssertPayload(eventi[5], "{'errorCode':'sequenza-saltata','critical':true,'errorsTotal':2}");
            AssertPayload(eventi[6], "{'zoneId':'zona-fumo-denso','errorsTotal':3}");
            AssertPayload(eventi[7], "{'reason':'completed','indicators':{'errors':3,'completionTimeMs':412300," +
                                     "'sequenceRespected':false,'criticalErrors':1},'outcome':'failed','pointsTotal':10,'level':1," +
                                     "'objectivesCompleted':1,'objectivesTotal':2}");
        }

        static void AssertPayload(JObject evento, string atteso) =>
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(atteso), evento["payload"]), evento.ToString());

        [Test]
        public void RNF16_InterruzioneSenzaReteFinisceInCodaSenzaEsito()
        {
            AbbinaNuova();
            _backend.PrimaDiSalvare = () => new HttpRisposta(0, "");
            var r = Registratore();
            r.ScenarioIniziato();
            r.ScenarioInterrotto(new Indicatori(0, 5000, true), 0, 0, 0, 2);
            Assert.IsFalse(r.TentativoInCorso);
            Assert.AreEqual(2, _archivio.Corrente.InCoda);

            _backend.PrimaDiSalvare = () => null;
            Assert.IsTrue(Invia());
            var payload = _backend.Salvati.Last()["payload"];
            Assert.AreEqual("aborted_by_participant", (string)payload["reason"]);
            Assert.AreEqual(JTokenType.Null, payload["outcome"].Type);
        }

        [Test]
        public void RNF18_SenzaAccettazioneNonSiParteEPoiNonSiChiedePiu()
        {
            _backend.PrivacyRichiesta = true;
            var id = AbbinaNuova();
            Assert.Throws<InvalidOperationException>(() => Registratore().ScenarioIniziato());
            Registratore().InformativaAccettata();
            Registratore().InformativaAccettata();
            Assert.AreEqual(1, _archivio.Corrente.InCoda);

            // Nuovo codice per la stessa sessione mentre l'accettazione è ancora in coda.
            Riavvia();
            _backend.Codici["111111"] = id;
            Assert.AreEqual(EsitoAbbinamento.Abbinato, Abbina("111111"));
            Assert.IsFalse(_archivio.Corrente.PrivacyRichiesta);
        }

        [Test]
        public void RF3_OgniRipetizioneEUnNuovoTentativoAncheDopoUnRiavvio()
        {
            AbbinaNuova();
            for (var i = 0; i < 3; i++)
            {
                var r = Registratore();
                r.ScenarioIniziato();
                Assert.Throws<InvalidOperationException>(() => r.ScenarioIniziato());
                r.ScenarioInterrotto(new Indicatori(0, 1, true), 0, 0, 0, 2);
                Assert.Throws<InvalidOperationException>(() => r.DistanzaViolata("zona", 1));
                Riavvia();
            }
            Invia();
            var inizi = _backend.Salvati.Where(e => (string)e["type"] == "scenario.started").ToList();
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, inizi.Select(e => (int)e["payload"]["attemptNumber"]).ToArray());
            Assert.AreEqual(3, inizi.Select(e => (string)e["attemptId"]).Distinct().Count());
        }

        // --- Situazione e numerazione dall'abbinamento (contratto 0.9) --------------------------

        [Test]
        public void RF37_LaSituazioneArrivaConLAbbinamentoEResisteAlRiavvio()
        {
            AbbinaNuova();
            Riavvia();
            Assert.AreEqual("quadro-elettrico", _archivio.Corrente.SituationId);
        }

        [Test]
        public void RF37_LInizioDelTentativoPortaSituazioneEVariante()
        {
            AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato("quadro-2");
            r.ScenarioInterrotto(new Indicatori(0, 1, true), 0, 0, 0, 2);
            Invia();
            var payload = _backend.Salvati.Single(e => (string)e["type"] == "scenario.started")["payload"];
            Assert.AreEqual("quadro-elettrico", (string)payload["situationId"]);
            Assert.AreEqual("quadro-2", (string)payload["variantId"]);
        }

        [Test]
        public void RF37_SenzaSituazioneNeVarianteICampiMancano()
        {
            _backend.Situazione = null;
            AbbinaNuova();
            Registratore().ScenarioIniziato();
            Invia();
            var payload = (JObject)_backend.Salvati.Single()["payload"];
            Assert.IsNull(payload["situationId"]);
            Assert.IsNull(payload["variantId"]);
        }

        // --- Partita guidata (contratto 0.12) ----------------------------------------------------

        [TestCase(true)]
        [TestCase(false)]
        [TestCase(null)]
        public void RF49_LaGuidaArrivaConLAbbinamentoEResisteAlRiavvio(bool? guidata)
        {
            _backend.Guidata = guidata;
            AbbinaNuova();
            Assert.AreEqual(guidata, _archivio.Corrente.Guidata);
            Riavvia();
            Assert.AreEqual(guidata, _archivio.Corrente.Guidata);
        }

        [Test]
        public void RF50_IlTentativoGuidatoPortaGliAiutiENessunEsito()
        {
            AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato("quadro-2", true);
            r.AiutoDato("togliere-tensione", "stopped", 1, "estinguente-conduttivo-su-tensione");
            r.AiutoDato("togliere-tensione", "simpler-text", 2);
            r.ScenarioCompletato(new Indicatori(0, 412300, true), false, 0, 0, 2, 2, 2);
            r.ScenarioIniziato("quadro-1");
            r.ScenarioInterrotto(new Indicatori(0, 1, true), 0, 0, 0, 2);
            Assert.IsTrue(Invia());
            var e = _backend.Salvati;
            AssertPayload(e[0], "{'attemptNumber':1,'clientVersion':'0.3.0','situationId':'quadro-elettrico','variantId':'quadro-2','guided':true}");
            AssertPayload(e[1], "{'objectiveId':'togliere-tensione','kind':'stopped','errorCode':'estinguente-conduttivo-su-tensione','helpsTotal':1}");
            AssertPayload(e[2], "{'objectiveId':'togliere-tensione','kind':'simpler-text','helpsTotal':2}");
            AssertPayload(e[3], "{'reason':'completed','indicators':{'errors':0,'completionTimeMs':412300,'sequenceRespected':true," +
                                "'criticalErrors':0},'outcome':null,'pointsTotal':0,'level':0,'objectivesCompleted':2,'objectivesTotal':2,'helps':2}");
            Assert.IsNull(e[4]["payload"]["guided"], "Il tentativo dopo è da soli");
            Assert.IsNull(e[5]["payload"]["helps"]);
        }

        [Test]
        public void RNF9_SuUnAltroVisoreNumerazioneETentativiRipartonoDalBackend()
        {
            var id = AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato();
            r.ScenarioInterrotto(new Indicatori(0, 1, true), 0, 0, 0, 2);
            Invia();

            // Un altro visore: disco vuoto, nuovo codice per la stessa sessione.
            Directory.Delete(_cartella, true);
            Riavvia();
            _backend.Codici["111111"] = id;
            Assert.AreEqual(EsitoAbbinamento.Abbinato, Abbina("111111"));
            Registratore().ScenarioIniziato();
            Invia();

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, SeqSalvati(id));
            var tentativi = _backend.Salvati.Where(e => (string)e["type"] == "scenario.started")
                .Select(e => (int)e["payload"]["attemptNumber"]).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2 }, tentativi);
            Assert.AreEqual(0, _log.Count, string.Join("\n", _log));
        }

        [Test]
        public void RNF9_GliEventiAncoraInCodaContanoPiuDelBackend()
        {
            var id = AbbinaNuova();
            Registratore().ScenarioIniziato();   // seq 1, rimasto in coda: il backend non lo conosce
            _backend.Codici["222222"] = id;
            Assert.AreEqual(EsitoAbbinamento.Abbinato, Abbina("222222"));
            Registratore().ScenarioIniziato();   // nuovo registratore: niente tentativo in corso
            Invia();
            CollectionAssert.AreEqual(new[] { 1, 2 }, SeqSalvati(id));
        }

        // --- Coda e invio --------------------------------------------------------------------

        [Test]
        public void RNF9_NessunEventoPersoODoppioIn10ProveConReteInstabile()
        {
            for (var prova = 0; prova < 10; prova++)
            {
                var caso = new Random(prova);
                HttpRisposta? Guasto()
                {
                    switch (caso.Next(5))
                    {
                        case 0: return new HttpRisposta(0, "");
                        case 1: return new HttpRisposta(503, "");
                        case 2: return new HttpRisposta(200, "<html>Accedi al Wi-Fi</html>");
                        default: return null;
                    }
                }
                _backend.PrimaDiSalvare = () => null;
                var id = AbbinaNuova();
                _backend.PrimaDiSalvare = Guasto;
                _backend.DopoAverSalvato = Guasto;

                var r = Registratore();
                r.ScenarioIniziato();
                for (var i = 1; i <= 60; i++)
                {
                    r.DistanzaViolata("zona-fumo-denso", i);
                    if (caso.Next(4) == 0) Invia();
                }
                r.ScenarioInterrotto(new Indicatori(60, 1, true), 0, 0, 0, 2);
                Riavvia();
                for (var i = 0; i < 200 && _archivio.Corrente.InCoda > 0; i++) Invia();

                CollectionAssert.AreEqual(Enumerable.Range(1, 62).ToArray(), SeqSalvati(id), "prova " + prova);
            }
            Assert.AreEqual(0, _log.Count, string.Join("\n", _log));
        }

        [Test]
        public void RNF9_LaNumerazioneContinuaDopoUnRiavvioACodaVuota()
        {
            var id = AbbinaNuova();
            Registratore().ScenarioIniziato();
            Invia();
            Assert.AreEqual(0, _archivio.Corrente.InCoda);
            Riavvia();
            Registratore().ScenarioIniziato();
            Invia();
            CollectionAssert.AreEqual(new[] { 1, 2 }, SeqSalvati(id));
        }

        [Test]
        public void RNF9_PacchettiDi100InOrdineEDivisiCon413()
        {
            var id = AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato();
            for (var i = 1; i < 250; i++) r.DistanzaViolata("zona", i);
            _backend.Richieste.Clear();
            Invia();
            CollectionAssert.AreEqual(new[] { 100, 100, 50 },
                _backend.Richieste.Select(x => JArray.Parse(x).Count).ToArray());
            CollectionAssert.AreEqual(Enumerable.Range(1, 250).ToArray(), SeqSalvati(id));

            for (var i = 250; i < 300; i++) r.DistanzaViolata("zona", i);
            _backend.PrimaDiSalvare = () =>
                JArray.Parse(_backend.Richieste.Last()).Count > 20 ? new HttpRisposta(413, "") : (HttpRisposta?)null;
            Assert.IsTrue(Invia());
            CollectionAssert.AreEqual(Enumerable.Range(1, 300).ToArray(), SeqSalvati(id));
        }

        [Test]
        public void RF12_UnEventoRifiutatoEsceDallaCodaEFinisceNelLog()
        {
            AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato();
            r.DistanzaViolata("sbagliata", 1);
            r.DistanzaViolata("giusta", 2);
            _backend.Rifiuta = e => (string)e["payload"]["zoneId"] == "sbagliata" ? "motivo di prova" : null;
            Assert.IsTrue(Invia());
            Assert.AreEqual(0, _archivio.Corrente.InCoda);
            Assert.AreEqual(2, _backend.Salvati.Count);
            StringAssert.Contains("motivo di prova", _log.Single());
        }

        [Test]
        public void RNF9_Con401LaCodaRestaERiparteConIlNuovoToken()
        {
            var id = AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato();
            var vecchioToken = _archivio.Corrente.Token;
            _backend.Token.Clear();
            Invia();
            Assert.IsTrue(_invio.ServeNuovoCodice);
            Assert.AreEqual(1, _archivio.Corrente.InCoda);
            StringAssert.DoesNotContain(vecchioToken, string.Join("\n", _log));

            var richieste = _backend.Richieste.Count;
            Invia();
            Assert.AreEqual(richieste, _backend.Richieste.Count, "non insiste con un token rifiutato");

            // Lo scenario continua durante il nuovo abbinamento, con lo stesso registratore.
            r.DistanzaViolata("zona", 1);
            _backend.Codici["111111"] = id;
            Abbina("111111");
            r.DistanzaViolata("zona", 2);
            Assert.IsFalse(_invio.ServeNuovoCodice);
            Assert.IsTrue(Invia());
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, SeqSalvati(id));
        }

        [Test]
        public void RNF9_LaCodaDiUnaSessioneVecchiaParteConIlProprioToken()
        {
            var prima = AbbinaNuova("111111");
            Registratore().ScenarioIniziato();
            _ora = _ora.AddHours(1);
            var seconda = AbbinaNuova("222222");
            Registratore().ScenarioIniziato();
            Riavvia();
            Assert.AreEqual(seconda, _archivio.Corrente.SessionId);
            Assert.IsTrue(Invia());
            CollectionAssert.AreEqual(new[] { 1 }, SeqSalvati(prima));
            CollectionAssert.AreEqual(new[] { 1 }, SeqSalvati(seconda));
        }

        [Test]
        public void RNF9_LeSessioniVecchieSiCancellanoSoloACodaVuota()
        {
            AbbinaNuova("111111"); // coda vuota
            _ora = _ora.AddMinutes(1);
            var conCoda = AbbinaNuova("222222");
            Registratore().ScenarioIniziato();
            _ora = _ora.AddDays(8);
            var corrente = AbbinaNuova("333333");
            Riavvia();
            CollectionAssert.AreEqual(new[] { corrente, conCoda }, _archivio.Tutte.Select(s => s.SessionId).ToArray());
            Assert.AreEqual(2, Directory.GetDirectories(_cartella).Length);
        }

        [Test]
        public void RNF9_ConErroreDiProgrammaGliEventiRestanoSuDisco()
        {
            foreach (var status in new[] { 400, 403 })
            {
                _backend.PrimaDiSalvare = () => null;
                AbbinaNuova();
                Registratore().ScenarioIniziato();
                _backend.PrimaDiSalvare = () => new HttpRisposta(status, "{}");
                Invia();
                var richieste = _backend.Richieste.Count;
                Invia();
                Assert.AreEqual(richieste, _backend.Richieste.Count);
                Assert.AreEqual(1, _archivio.Corrente.InCoda);
            }
        }

        [Test]
        public void RNF9_UnFileRovinatoNonBloccaGliAltri()
        {
            var id = AbbinaNuova();
            var r = Registratore();
            r.ScenarioIniziato();
            r.DistanzaViolata("zona", 1);
            r.DistanzaViolata("zona", 2);
            var file = Directory.GetFiles(_cartella, "evento-00000002.json", SearchOption.AllDirectories).Single();
            File.WriteAllText(file, "{\"eventId\":");
            Riavvia();
            Assert.IsTrue(Invia());
            CollectionAssert.AreEqual(new[] { 1, 3 }, SeqSalvati(id));
            Assert.IsTrue(File.Exists(file));
            Assert.AreEqual(1, _log.Count);
        }

        [Test]
        public void RNF9_AttesaCrescenteFinoA60SecondiEPoiRiparte()
        {
            CollectionAssert.AreEqual(new[] { 2, 4, 8, 16, 32, 60, 60 },
                Enumerable.Range(1, 7).Select(n => (int)InvioEventi.Attesa(n).TotalSeconds).ToArray());

            AbbinaNuova();
            Registratore().ScenarioIniziato();
            var attese = new List<double>();
            var chiusura = new CancellationTokenSource();
            _backend.PrimaDiSalvare = () => attese.Count < 3 ? new HttpRisposta(0, "") : (HttpRisposta?)null;
            var invio = new InvioEventi(_backend, BackendFinto.Url, _archivio, _log.Add, (attesa, _) =>
            {
                attese.Add(attesa.TotalSeconds);
                if (attese.Count == 4) chiusura.Cancel();
                return Task.CompletedTask;
            });
            invio.EseguiAsync(chiusura.Token).GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { 2, 4, 8, 0.25 }, attese);
            Assert.AreEqual(0, _archivio.Corrente.InCoda);
        }
    }
}

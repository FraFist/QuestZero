using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento;

namespace QuestZero.Scenario.Tests
{
    /// <summary>Annota gli eventi come testo, per confrontarli con quelli attesi.</summary>
    internal sealed class RegistroFinto : IRegistroEventi
    {
        public readonly List<string> Eventi = new List<string>();

        public void ScenarioIniziato(string variantId = null) => Eventi.Add("inizio");
        public void ObiettivoCompletato(string id, int n, int totali, int punti, int puntiTotali) =>
            Eventi.Add($"obiettivo {id} {n}/{totali} +{punti}={puntiTotali}");
        public void SceltaEffettuata(string scelta, string opzione, bool corretta, int punti, int puntiTotali) =>
            Eventi.Add($"scelta {scelta} {opzione} {(corretta ? "giusta" : "sbagliata")} +{punti}={puntiTotali}");
        public void ErroreCommesso(string codice, int totali, string scelta = null) =>
            Eventi.Add($"errore {codice} {scelta ?? "-"} {totali}");
        public void DistanzaViolata(string zona, int totali) => Eventi.Add($"zona {zona} {totali}");
        public void ScenarioCompletato(Indicatori i, bool superato, int punti, int livello, int n, int totali) =>
            Eventi.Add($"fine {(superato ? "superato" : "non superato")} {Testo(i)} punti={punti} livello={livello} {n}/{totali}");
        public void ScenarioInterrotto(Indicatori i, int punti, int livello, int n, int totali) =>
            Eventi.Add($"interrotto {Testo(i)} punti={punti} livello={livello} {n}/{totali}");

        static string Testo(Indicatori i) => $"errori={i.Errori} ms={i.TempoMs} sequenza={(i.SequenzaRispettata ? "si" : "no")}";
    }

    public class MotoreScenarioTests
    {
        const string Cartella = "Assets/QuestZero/Scenari/incendio-magazzino";
        DefinizioneScenario _scenario;
        RegistroFinto _registro;
        MotoreScenario _motore;
        long _ms;

        static string Catalogo => File.ReadAllText(Cartella + ".catalogo.json");
        static string Regia => File.ReadAllText(Cartella + ".regia.json");

        [SetUp]
        public void Prepara()
        {
            _scenario = DefinizioneScenario.Leggi(Catalogo, Regia);
            Nuovo();
        }

        void Nuovo()
        {
            _ms = 5000;
            _registro = new RegistroFinto();
            _motore = new MotoreScenario(_scenario, _registro, () => _ms);
        }

        /// <summary>Passi separati da spazi: a=allarme, u=uscita, z=zona, t:opzione, g:opzione (getto), +secondi.</summary>
        void Esegui(string passi)
        {
            _motore.Inizia();
            foreach (var p in passi.Split(' '))
            {
                if (p == "a") _motore.CompletaObiettivo("dare-allarme");
                else if (p == "u") _motore.CompletaObiettivo("raggiungere-uscita");
                else if (p == "z") _motore.EntraInZona("zona-fumo-denso");
                else if (p[0] == 't') _motore.Scegli("tipo-estintore", p.Substring(2));
                else if (p[0] == 'g') _motore.Scegli("direzione-getto", p.Substring(2));
                else if (p[0] == '+') _ms += 1000 * int.Parse(p.Substring(1));
                else throw new ArgumentException(p);
            }
        }

        [Test]
        public void P2_EventiDiUnTentativoPerfetto()
        {
            Esegui("a t:co2 g:base +90 u");
            CollectionAssert.AreEqual(new[]
            {
                "inizio",
                "obiettivo dare-allarme 1/4 +15=15",
                "scelta tipo-estintore co2 giusta +15=30",
                "obiettivo raggiungere-estintore 2/4 +10=40",
                "scelta direzione-getto base giusta +15=55",
                "obiettivo spegnere-incendio 3/4 +15=70",
                "obiettivo raggiungere-uscita 4/4 +15=85",
                "fine superato errori=0 ms=90000 sequenza=si punti=85 livello=3 4/4",
            }, _registro.Eventi);
        }

        [Test]
        public void RF12_UnaSceltaSbagliataMandaAncheLErroreESiPuoRiprovare()
        {
            Esegui("a t:acqua");
            CollectionAssert.AreEqual(new[]
            {
                "scelta tipo-estintore acqua sbagliata +0=15",
                "errore estintore-acqua-su-quadro-elettrico tipo-estintore 1",
            }, _registro.Eventi.Skip(2).ToArray());
            Assert.IsTrue(_motore.Disponibile("tipo-estintore"));
            Assert.IsFalse(_motore.Completato("raggiungere-estintore"));
            Assert.IsTrue(_motore.Scegli("tipo-estintore", "co2").Corretta);
            Assert.IsFalse(_motore.Disponibile("tipo-estintore"));
        }

        // Valori calcolati a mano: errori, secondi, sequenza, esito, punti, livello.
        static readonly object[][] Sessioni =
        {
            new object[] { "a t:co2 g:base +90 u", 0, 90, true, true, 85, 3 },
            new object[] { "a t:polvere g:base +90 u", 0, 90, true, true, 80, 3 },
            new object[] { "a t:acqua t:co2 g:base +120 u", 1, 120, true, true, 85, 3 },
            new object[] { "a z t:co2 g:fumo g:base +200 u", 2, 200, true, true, 85, 3 },
            new object[] { "a z z t:co2 g:fumo g:base +200 u", 3, 200, true, false, 85, 3 },
            new object[] { "a t:co2 g:base +600 u", 0, 600, true, true, 85, 3 },
            new object[] { "a t:co2 g:base +601 u", 0, 601, true, false, 85, 3 },
            new object[] { "t:co2 a g:base +60 u", 1, 60, false, false, 75, 3 },
            new object[] { "a +10 u", 1, 10, false, false, 15, 1 },
            new object[] { "+5 u", 1, 5, false, false, 0, 1 },
        };

        [Test]
        public void RNF1_EsitiUgualiAlCalcoloManualeSu10Sessioni()
        {
            foreach (var s in Sessioni)
            {
                Nuovo();
                Esegui((string)s[0]);
                var e = _motore.Esito;
                Assert.AreEqual(s[1], e.Indicatori.Errori, (string)s[0]);
                Assert.AreEqual((int)s[2] * 1000, e.Indicatori.TempoMs, (string)s[0]);
                Assert.AreEqual(s[3], e.Indicatori.SequenzaRispettata, (string)s[0]);
                Assert.AreEqual(s[4], e.Superato, (string)s[0]);
                Assert.AreEqual(s[5], e.Punti, (string)s[0]);
                Assert.AreEqual(s[6], e.Livello, (string)s[0]);
                Assert.IsFalse(e.Interrotto);
            }
        }

        [Test]
        public void RF13_UnObiettivoSaltatoContaUnaVoltaSola()
        {
            Esegui("t:co2 g:base");
            CollectionAssert.AreEqual(new[]
            {
                "scelta tipo-estintore co2 giusta +15=15",
                "errore sequenza-saltata - 1",
                "obiettivo raggiungere-estintore 1/4 +0=15",
                "scelta direzione-getto base giusta +15=30",
                "obiettivo spegnere-incendio 2/4 +15=45",
            }, _registro.Eventi.Skip(1).ToArray());
            Assert.AreEqual("dare-allarme", _motore.Prossimo.Id);
        }

        [Test]
        public void RF8_IPuntiNonCambianoLEsito()
        {
            var i = new Indicatori(0, 1000, true);
            Assert.IsTrue(MotoreScenario.Superato(_scenario, i));
            // Stessi passi, regia senza punti: stesso esito.
            var senzaPunti = DefinizioneScenario.Leggi(Catalogo,
                System.Text.RegularExpressions.Regex.Replace(Regia, "\"punti\": \\d+", "\"punti\": 0"));
            _motore = new MotoreScenario(senzaPunti, _registro, () => _ms);
            Esegui("a t:co2 g:base +90 u");
            Assert.IsTrue(_motore.Esito.Superato);
            Assert.AreEqual(0, _motore.Esito.Punti);
        }

        [Test]
        public void RNF15_ICriteriSiCambianoSoloNelCatalogo()
        {
            var severo = DefinizioneScenario.Leggi(Catalogo.Replace("\"maxErrors\": 2", "\"maxErrors\": 0"), Regia);
            Assert.IsFalse(MotoreScenario.Superato(severo, new Indicatori(1, 1000, true)));
            Assert.IsTrue(MotoreScenario.Superato(_scenario, new Indicatori(1, 1000, true)));
            var libero = DefinizioneScenario.Leggi(
                Catalogo.Replace("\"sequenceRequired\": true", "\"sequenceRequired\": false"), Regia);
            Assert.IsTrue(MotoreScenario.Superato(libero, new Indicatori(1, 1000, false)));
        }

        [Test]
        public void RNF16_DopoLInterruzioneNonSuccedePiuNulla()
        {
            Esegui("a +3");
            _motore.Interrompi();
            Assert.AreEqual("interrotto errori=0 ms=3000 sequenza=si punti=15 livello=1 1/4", _registro.Eventi.Last());
            Assert.IsTrue(_motore.Esito.Interrotto);
            var eventi = _registro.Eventi.Count;
            _motore.Interrompi();
            Assert.IsFalse(_motore.CompletaObiettivo("raggiungere-uscita"));
            Assert.IsNull(_motore.Scegli("tipo-estintore", "co2"));
            Assert.IsNull(_motore.EntraInZona("zona-fumo-denso"));
            Assert.AreEqual(eventi, _registro.Eventi.Count);
        }

        [Test]
        public void RF2_IlGettoServeSoloDopoAverPresoLEstintore()
        {
            Esegui("a");
            Assert.IsFalse(_motore.Disponibile("direzione-getto"));
            Assert.IsNull(_motore.Scegli("direzione-getto", "fumo"));
            Assert.AreEqual(0, _motore.Errori);
            Assert.IsFalse(_motore.CompletaObiettivo("dare-allarme"));
            foreach (var o in _scenario.Scelte.SelectMany(s => s.Opzioni)) Assert.IsTrue(o.Conseguenza.Length > 0);
        }

        [Test]
        public void RNF14_UnoScenarioIncoerenteVieneRifiutatoSubito()
        {
            foreach (var (vecchio, nuovo) in new[]
                     {
                         ("\"scenarioId\": \"incendio-magazzino\"", "\"scenarioId\": \"altro\""),
                         ("\"erroreSequenza\": \"sequenza-saltata\"", "\"erroreSequenza\": \"inesistente\""),
                         ("\"errore\": \"getto-non-alla-base\"", "\"errore\": \"inesistente\""),
                         ("\"completa\": \"spegnere-incendio\"", "\"completa\": \"inesistente\""),
                         ("\"richiede\": \"raggiungere-estintore\"", "\"richiede\": \"inesistente\""),
                         ("\"fumo\": {", "\"altro\": {"),
                     })
            {
                var rovinata = Regia.Replace(vecchio, nuovo);
                Assert.IsTrue(rovinata != Regia, vecchio);
                Assert.Throws<ArgumentException>(() => DefinizioneScenario.Leggi(Catalogo, rovinata));
            }
        }
    }
}

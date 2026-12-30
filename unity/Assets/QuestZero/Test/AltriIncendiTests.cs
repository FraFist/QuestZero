using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>Cartone, scaffalatura, solvente e quadro si giocano dall'inizio alla fine senza errori, in ogni posto (RF-2, RF-37).</summary>
    public class AltriIncendiTests : ProvaInScena
    {
        internal static readonly string[] Cartone =
        {
            "uscita-sud", "uscita-sud-corsia", "uscita-est", "uscita-est-corsia", "uscita-sud-imballaggi", "uscita-est-ricarica",
            "uscita-sud-est-ovest", "uscita-sud-est-corsia", "uscita-sud-est-ricarica",
        };

        internal static readonly string[] Scaffalatura =
        {
            "corsia-est", "corsia-est-collega-ovest", "corsia-ovest", "corsia-ovest-collega-est", "scaffale-1", "scaffale-1-collega-est",
            "scaffale-3", "scaffale-3-collega-est", "scaffale-4", "scaffale-4-imballaggi", "scaffale-6", "scaffale-6-collega-ovest",
        };

        internal static readonly string[] Solvente =
        {
            "merci-ovest", "merci-ovest-corsia", "merci-ovest-est", "merci-est", "merci-est-corsia", "merci-est-uscita",
            "portone", "portone-ricarica", "portone-corsia",
        };

        internal static readonly string[] Quadro =
        {
            "quadro-ovest", "quadro-ovest-corsia", "quadro-est", "quadro-est-corsia", "quadro-ovest-imballaggi", "quadro-est-ricarica",
            "quadro-montacarichi-corsia", "quadro-montacarichi", "quadro-montacarichi-uscita",
        };

        [UnityTest]
        public IEnumerator RF2_CartoneConIlNaspo([ValueSource(nameof(Cartone))] string variante) => Gioca(variante, true);

        [UnityTest]
        public IEnumerator RF2_ScaffalaturaSiEvacua([ValueSource(nameof(Scaffalatura))] string variante) => Gioca(variante);

        [UnityTest]
        public IEnumerator RF2_SolventeConLaPolvere([ValueSource(nameof(Solvente))] string variante) => Gioca(variante);

        [UnityTest]
        public IEnumerator RF2_QuadroConLaCo2([ValueSource(nameof(Quadro))] string variante) => Gioca(variante);

        // --- Gli sbagli ---

        IEnumerator Comincia(Partita p)
        {
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata();
        }

        void HaSbagliato(string codice)
        {
            var visti = string.Join(", ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(Gestore.Scenario.Errori, e => Gestore.HaCommesso(e.Codice)), e => e.Codice));
            Assert.IsTrue(Gestore.HaCommesso(codice), $"Mancava {codice}, visti: {visti}");
        }

        [UnityTest]
        public IEnumerator RF2_LaCo2SulCartoneNonFermaLeBraci()
        {
            var p = new Partita(this, "uscita-sud-est-ovest");
            yield return Comincia(p);
            yield return p.Spegni("CO2", false);
            Foto("s-cartone-co2");
            HaSbagliato("estinguente-non-adatto");
            Assert.IsTrue(Gestore.FuocoAcceso, "Le braci restano accese");
        }

        [UnityTest]
        public IEnumerator RF2_LAcquaSulSolventeAllargaIlFuoco()
        {
            var p = new Partita(this, "merci-ovest");
            yield return Comincia(p);
            var prima = Gestore.Motore.Fuoco;
            yield return p.Naspo(false, "N1");
            Foto("s-solvente-acqua");
            HaSbagliato("acqua-su-liquido-infiammabile");
            Assert.Greater(Gestore.Motore.Fuoco, prima, "L'acqua allarga il liquido che brucia");
        }

        [UnityTest]
        public IEnumerator RF2_DaTroppoVicinoIlSolventeSchizza()
        {
            var p = new Partita(this, "merci-est");
            yield return Comincia(p);
            yield return p.Spegni("Polvere", false, metri: 2);
            Foto("s-solvente-vicino");
            HaSbagliato("liquido-proiettato");
        }

        [UnityTest]
        public IEnumerator RF2_LAcquaSulQuadroInTensioneFaLArco()
        {
            var p = new Partita(this, "quadro-ovest");
            yield return Comincia(p);
            yield return p.Naspo(false, "N1");
            Foto("s-quadro-acqua");
            HaSbagliato("estinguente-conduttivo-su-tensione");
        }

        [UnityTest]
        public IEnumerator RF2_SpegnereIlQuadroSenzaTogliereTensione()
        {
            var p = new Partita(this, "quadro-est");
            yield return Comincia(p);
            yield return p.Spegni("CO2", false);
            Foto("s-quadro-tensione");
            HaSbagliato("alimentazione-non-intercettata");
        }

        [UnityTest]
        public IEnumerator RF2_LaScaffalaturaNonSiAffronta()
        {
            var p = new Partita(this, "corsia-est");
            yield return Comincia(p);
            yield return p.Spegni("Polvere", false, "PE8");
            Foto("s-scaffalatura-affrontata");
            HaSbagliato("fuoco-generalizzato-affrontato");
            Assert.IsTrue(Gestore.FuocoAcceso, "Nessun estintore la ferma");
        }

        [UnityTest]
        public IEnumerator RF2_InformazioniFalseAl115()
        {
            var p = new Partita(this, "merci-est-uscita");
            yield return p.Giro();
            yield return p.Allarme();
            var n = 0;
            yield return p.Chiamata(sbaglia: _ => n++ == 1);
            HaSbagliato("chiamata-incompleta");
        }

        IEnumerator Gioca(string variante, bool conNaspo = false)
        {
            // Una variante per incendio con le foto di ogni passo.
            var foto = variante == "uscita-sud" || variante == "corsia-ovest" || variante == "merci-ovest" || variante == "quadro-ovest";
            var p = new Partita(this, variante, foto, prefisso: foto ? variante + "-" : "g");
            yield return p.Giro();
            p.Davanti(p.Fuoco, 4.5f, 0.4f, prova: true);
            yield return new UnityEngine.WaitForSeconds(1);
            Foto("innesco-" + variante, p.Fuoco + UnityEngine.Vector3.up * 0.5f);
            yield return p.FinoAllaFine(conNaspo);
            Assert.AreEqual(0, Gestore.Motore.Errori, string.Join(", ", System.Linq.Enumerable.Select(Gestore.Motore.Esito.Errori, e => $"{e.Codice} a {e.Ms} ms")));
            Assert.IsTrue(Gestore.Motore.Esito.Superato);
        }
    }

    /// <summary>Tutte le versioni anche con la guida accesa, dall'inizio alla fine (RF-2, RF-48).</summary>
    public class TutteConLaGuidaTests : ProvaInScena
    {
        static System.Collections.Generic.IEnumerable<string> Tutte => System.Linq.Enumerable.SelectMany(
            new[] { CiabattaTests.Varianti, AltriIncendiTests.Cartone, AltriIncendiTests.Scaffalatura, AltriIncendiTests.Solvente, AltriIncendiTests.Quadro }, x => x);

        [UnityTest]
        public IEnumerator RF48_ConLaGuidaArrivaInFondo([ValueSource(nameof(Tutte))] string variante)
        {
            var p = new Partita(this, variante, guidata: true);
            yield return p.Apri();
            yield return p.Giro();
            yield return p.FinoAllaFine(System.Array.IndexOf(AltriIncendiTests.Cartone, variante) >= 0);
        }
    }
}

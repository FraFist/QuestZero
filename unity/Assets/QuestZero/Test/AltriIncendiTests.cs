using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>Cartone, scaffalatura, solvente e quadro si giocano dall'inizio alla fine senza errori, in ogni posto (RF-2, RF-37).</summary>
    public class AltriIncendiTests : ProvaInScena
    {
        static readonly string[] Cartone =
        {
            "uscita-sud", "uscita-sud-corsia", "uscita-est", "uscita-est-corsia", "uscita-sud-imballaggi", "uscita-est-ricarica",
            "uscita-sud-est-ovest", "uscita-sud-est-corsia", "uscita-sud-est-ricarica",
        };

        static readonly string[] Scaffalatura =
        {
            "corsia-est", "corsia-est-collega-ovest", "corsia-ovest", "corsia-ovest-collega-est", "scaffale-1", "scaffale-1-collega-est",
            "scaffale-3", "scaffale-3-collega-est", "scaffale-4", "scaffale-4-imballaggi", "scaffale-6", "scaffale-6-collega-ovest",
        };

        static readonly string[] Solvente =
        {
            "merci-ovest", "merci-ovest-corsia", "merci-ovest-est", "merci-est", "merci-est-corsia", "merci-est-uscita",
            "portone", "portone-ricarica", "portone-corsia",
        };

        static readonly string[] Quadro =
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
}

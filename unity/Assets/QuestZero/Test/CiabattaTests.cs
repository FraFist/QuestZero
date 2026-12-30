using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>Ogni posto in cui può bruciare la ciabatta si gioca dall'inizio alla fine senza errori (RF-2, RF-37).</summary>
    public class CiabattaTests : ProvaInScena
    {
        internal static readonly string[] Varianti =
        {
            "banco-1", "banco-1-ricarica", "banco-2", "banco-2-corsia", "banco-3", "banco-3-ricarica", "banco-operativo-corsia",
            "banco-operativo-ricarica", "etichette-corsia", "etichette-imballaggi", "ricevimento-uscita", "ricevimento-corsia",
        };

        [UnityTest]
        public IEnumerator RF2_RF37_SiGiocaDallInizioAllaFine([ValueSource(nameof(Varianti))] string variante)
        {
            var p = new Partita(this, variante);
            yield return p.Giro();
            p.Davanti(p.Fuoco, 4.5f);
            yield return null;
            Foto("innesco-" + variante);
            yield return p.FinoAllaFine();
            Assert.AreEqual(0, Gestore.Motore.Errori);
            Assert.IsTrue(Gestore.Motore.Esito.Superato);
        }
    }
}

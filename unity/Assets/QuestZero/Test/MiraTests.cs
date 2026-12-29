using NUnit.Framework;
using UnityEngine;

namespace QuestZero.Vr.Tests
{
    /// <summary>Che cosa colpisce il getto e quando le fiamme chiudono la via di fuga (RF-2, RF-4). Solo calcoli.</summary>
    public class MiraTests
    {
        static readonly Vector3 Fuoco = new Vector3(0, 0, 5);
        const float Raggio = 0.5f, Altezza = 1.5f;

        static string Colpisce(Vector3 mano, Vector3 punto, out float distanza) =>
            Mira.Valuta(mano, Normale(punto - mano), Fuoco, Raggio, Altezza, out distanza);

        // Vector3.normalized va anche fuori da Unity, ma così il calcolo è in chiaro.
        static Vector3 Normale(Vector3 v) => v / Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z);

        [TestCase(0, 0.1f, "base")]
        [TestCase(0, 0.9f, "fiamme")]
        [TestCase(0, 2.5f, "fumo")]
        [TestCase(0, 8, null)]
        [TestCase(3, 0.1f, null)]
        [TestCase(0.6f, 0.1f, "base")]
        public void IlBersaglioDipendeDaDoveSiPunta(float x, float y, string atteso)
        {
            // Il punto è sul bordo della base rivolto a chi spruzza.
            Assert.AreEqual(atteso, Colpisce(new Vector3(0, 1.1f, 2), new Vector3(x, y, 4.5f), out _));
        }

        [Test]
        public void ChiGuardaDallAltraParteNonColpisceIlFuoco() =>
            Assert.IsNull(Mira.Valuta(new Vector3(0, 1, 2), new Vector3(0, 0, -1), Fuoco, Raggio, Altezza, out _));

        [Test]
        public void IlGettoCheCadeATerraPrimaDelFuocoNonConta() =>
            Assert.IsNull(Colpisce(new Vector3(0, 1.1f, 0), new Vector3(0, 0, 2), out _));

        [Test]
        public void LaDistanzaSiMisuraInOrizzontaleFinoAlBordo()
        {
            Colpisce(new Vector3(0, 1.8f, 2), new Vector3(0, 0, 5), out var distanza);
            Assert.AreEqual(2.5f, distanza, 0.001f);
            Colpisce(new Vector3(0, 1, 4.8f), new Vector3(0, 0, 5), out distanza);
            Assert.AreEqual(0, distanza, "sopra il fuoco");
        }

        [TestCase(2, 8, true)] // il fuoco (5) sta in mezzo
        [TestCase(2, -4, false)] // uscita alle spalle
        [TestCase(2, 4, false)] // uscita prima del fuoco
        [TestCase(8, 12, false)] // fuoco già superato
        public void LaViaDiFugaSiChiudeSoloSeIlFuocoEInMezzo(float chi, float uscita, bool chiusa) =>
            Assert.AreEqual(chiusa, Mira.PassaDalFuoco(new Vector3(0, 1.7f, chi), new Vector3(0, 0, uscita), Fuoco, 1));

        [Test]
        public void ContaIlPercorsoAPiediENonLaLineaDritta()
        {
            // Uscita a sinistra in linea d'aria, ma un muro obbliga a passare dal fuoco.
            var attraverso = new[] { new Vector3(0, 0, 2), new Vector3(0, 0, 8), new Vector3(-6, 0, 8) };
            Assert.IsTrue(Mira.PercorsoNelFuoco(attraverso, 3, Fuoco, 1));
            var attorno = new[] { new Vector3(0, 0, 2), new Vector3(-4, 0, 2), new Vector3(-6, 0, 8) };
            Assert.IsFalse(Mira.PercorsoNelFuoco(attorno, 3, Fuoco, 1));
            Assert.IsTrue(Mira.PercorsoNelFuoco(new[] { new Vector3(0, 0, 2), Fuoco, new Vector3(-6, 0, 5) }, 3, Fuoco, 1),
                "angolo dentro le fiamme");
        }

        [TestCase(3, 4, false)] // se ne va di lato
        [TestCase(0, 12, true)] // deve scavalcare le fiamme
        public void DaVicinoContaSoloSeSiVaIncontroAlleFiamme(float x, float z, bool chiusa) =>
            Assert.AreEqual(chiusa, Mira.PercorsoNelFuoco(new[] { new Vector3(0, 0, 4), new Vector3(x, 0, z) }, 2, Fuoco, 1.5f));

        [Test]
        public void ChiSiAbbassaVedeMeglio()
        {
            var quota = Mira.QuotaFumo(5, 1.2f, 1);
            Assert.AreEqual(1.2f, quota, 0.001f);
            Assert.AreEqual(1, Mira.FumoAgliOcchi(1.7f, quota));
            Assert.AreEqual(0, Mira.FumoAgliOcchi(0.9f, quota));
            Assert.AreEqual(0, Mira.FumoAgliOcchi(1.7f, Mira.QuotaFumo(5, 1.2f, 0.3f)), "fumo ancora alto");
        }

        /// <summary>Quanto si vede un oggetto attraverso la nebbia di Unity (Exponential Squared), da 0 a 1.</summary>
        static float SiVede(float densita, float metri) => Mathf.Exp(-densita * metri * densita * metri);

        [Test]
        public void NellaPolvereSiVedeADueTreMetri()
        {
            var q = Mira.Polvere(0, true, 1);
            Assert.AreEqual(1, q, "piena entro un secondo");
            var dentro = Mira.PolvereAgliOcchi(2, q);
            Assert.Greater(SiVede(dentro, 2.5f), 0.5f);
            Assert.Less(SiVede(dentro, 6), 0.05f);
            Assert.Greater(SiVede(Mira.PolvereAgliOcchi(3, q), 3), 0.4f, "le fiamme si devono riconoscere");
            Assert.AreEqual(0, Mira.PolvereAgliOcchi(5.5f, q), "fuori dalla nuvola");
        }

        [Test]
        public void LaPolvereSiDiradaInSeiSecondiAncheDopoPiuRaffiche()
        {
            float q = 0;
            for (var raffica = 0; raffica < 5; raffica++)
            {
                q = Mira.Polvere(q, true, 2);
                q = Mira.Polvere(q, false, 0.5f);
            }
            q = Mira.Polvere(q, true, 2);
            Assert.AreEqual(1, q, "più raffiche non la fanno più fitta");
            Assert.Greater(Mira.Polvere(q, false, 3), 0.4f);
            Assert.AreEqual(0, Mira.Polvere(q, false, 6.01f));
        }

        [TestCase(0.45f, 0.45f)] // dentro il fumo fitto non peggiora
        [TestCase(0, 0.3f)]
        [TestCase(0.3f, 0.35f)] // con un po' di fumo si somma, fino a un limite
        public void LaPolvereNonAccecaChiEGiaNelFumo(float fumo, float insieme) =>
            Assert.AreEqual(insieme, Mira.SommaNebbia(fumo, Mira.DensitaPolvere), 0.001f);
    }
}

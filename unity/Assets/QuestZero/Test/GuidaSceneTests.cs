using System.Collections;
using System.Linq;
using NUnit.Framework;
using QuestZero.Scenario;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>La partita guidata nella scena vera (RF-48, RF-50, P-25).</summary>
    public class GuidaSceneTests : ProvaInScena
    {
        static GuidaScena Guida => Object.FindFirstObjectByType<GuidaScena>();

        [UnityTest, Timeout(900000)]
        public IEnumerator RF48_DopoLaGuidaSiGiocaDaSoli()
        {
            var prima = new Partita(this, "etichette-imballaggi", guidata: true);
            yield return prima.Apri();
            yield return prima.Giro();
            yield return prima.FinoAllaFine();
            var sola = new Partita(this, "banco-2");
            Premi("<b>Prova da solo</b>");
            yield return new WaitForSeconds(2);
            Assert.IsFalse(Gestore.Motore.Guidata);
            yield return sola.Giro();
            yield return sola.FinoAllaFine();
        }

        [UnityTest]
        public IEnumerator RF48_OgniFaseSiSpiegaPoiSiGiocaDaSoli([Values("banco-1", "etichette-corsia")] string variante)
        {
            var schede = new System.Collections.Generic.List<string>();
            var cartelli = new System.Collections.Generic.List<string>();
            var p = new Partita(this, variante, guidata: true);
            yield return p.Apri(leggi: false);
            yield return Attendi(() => Gestore.InPausa);
            StringAssert.Contains(Gestore.Guida.Scheda.Titolo, Testi());
            Assert.IsFalse(Giocatore.Attuale.PuoMuoversi, "Mentre si legge il gioco è fermo");
            Foto("guida-01-fase");
            Premi("Inizia");
            yield return null;
            Assert.IsFalse(Gestore.InPausa);
            Assert.IsTrue(Giocatore.Attuale.PuoMuoversi);
            Assert.AreEqual(0, Guida.ContorniAccesi + Guida.FrecceVisibili, "Nessun aiuto finché non serve");
            Assert.IsFalse(Guida.Cartello.gameObject.activeSelf);
            Gestore.GuidaCambiata += () =>
            {
                if (Gestore.Guida.Scheda is SchedaFase f && !schede.Contains(f.Titolo)) schede.Add(f.Titolo);
                if (Gestore.Cartello != null) cartelli.Add(Gestore.Cartello.Id);
            };
            p.LeggiLeSchede();
            yield return p.Giro();
            yield return p.FinoAllaFine();
            foreach (var f in Gestore.TestiGuida.Fasi) Assert.IsTrue(schede.Any(x => x.EndsWith(f.Titolo)), f.Titolo + " in " + string.Join(", ", schede));
            CollectionAssert.IsEmpty(cartelli.Where(v => Gestore.TestiGuida.Fermati.ContainsKey(v) || Gestore.TestiGuida.Spiegati.ContainsKey(v)), "Nessuno sbaglio");
            Assert.AreEqual(0, Guida.ContorniAccesi, "A fine partita la guida è spenta");
            StringAssert.Contains("Prova da solo", Testi());
            StringAssert.DoesNotContain("Superato", Testi());
        }

        [UnityTest]
        public IEnumerator RF48_ChiChiedeAiutoArrivaInFondo()
        {
            var p = new Partita(this, "banco-1", guidata: true);
            yield return p.Apri();
            var limite = Time.realtimeSinceStartup + 240;
            var n = 0;
            var mani = false;
            var frecce = false;
            while (Gestore.InCorso && Time.realtimeSinceStartup < limite)
            {
                var g = Gestore.Guida;
                if (g.Pulsante == null)
                {
                    yield return null;
                    continue;
                }
                Assert.IsTrue(Guida.Pulsante.isActiveAndEnabled);
                if (g.Pulsante == "Fallo per me")
                {
                    yield return new WaitForSeconds(0.7f);
                    frecce |= Guida.FrecceVisibili > 0;
                    var t = Guida.Oggetto;
                    if (t != null) p.Davanti(new Vector3(t.position.x, 0, t.position.z), 2, 1.2f, prova: true);
                    yield return new WaitForSeconds(1.2f);
                    mani |= GameObject.Find("Mano destra della guida") != null || GameObject.Find("Mano sinistra della guida") != null;
                    Foto($"aiuto-{++n:00}-{g.Cartello?.Id}");
                }
                Guida.Pulsante.onClick.Invoke();
                yield return new WaitForSeconds(0.3f);
            }
            Assert.IsFalse(Gestore.InCorso, "Fermo su " + Gestore.Guida.Passo);
            Assert.IsTrue(frecce, "Le frecce portano fin lì");
            Assert.IsTrue(mani, "Le mani mostrano il gesto");
            Assert.IsFalse(Gestore.Motore.Esito.Superato);
        }

        /// <summary>Chi lascia il naspo davanti al solvente viene portato alla schiuma, non di nuovo all'acqua.</summary>
        [UnityTest]
        public IEnumerator RF48_IlMezzoSbagliatoNonSiRiprende()
        {
            var p = new Partita(this, "merci-ovest", guidata: true);
            yield return p.Apri();
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata();
            yield return p.Naspo(false, "N1");
            yield return Attendi(() => !Gestore.Guida.Spiega && Gestore.Cartello?.Evidenzia == "base-fuoco", 90);
            yield return new WaitForSeconds(1);
            var n = GameObject.Find("Naspo N1").GetComponent<NaspoVr>();
            Assert.IsFalse(n.InMano);
            Assert.AreNotEqual(n.Lancia, Guida.Oggetto, "Non fa riprendere l'acqua");
            Assert.AreEqual("schiuma", Guida.Oggetto.GetComponentInParent<EstintoreVr>()?.Agente, Guida.Oggetto.name);
            Assert.Greater(Guida.ContorniAccesi, 0);
            StringAssert.Contains("schiuma", Testi());
            Foto("mezzo-sbagliato-a-terra");
        }

        [UnityTest]
        public IEnumerator RF48_IGestiPericolosiVengonoFermati()
        {
            var p = new Partita(this, "banco-1", guidata: true);
            yield return p.Apri();
            yield return p.Giro();
            var ambiente = Object.FindFirstObjectByType<AmbienteMagazzino>();
            ambiente.Chiama(1);
            yield return null;
            Assert.AreEqual("montacarichi-usato", Gestore.Cartello.Id);
            Foto("fermato-montacarichi");
            var porta = ambiente.oggetti.First(o => o.movimenti.Any(m => m.parte != null && Vector3.Distance(m.parte.position, GameObject.Find("U1").transform.position) < 2));
            yield return new WaitForSeconds(0.5f); // si è appena richiusa da sola
            var era = porta.Aperto; // chi l'ha lasciata aperta prima dell'incendio la chiude, poi non si riapre
            if (era)
            {
                ambiente.Usa(porta);
                yield return new WaitForSeconds(0.5f);
            }
            ambiente.Usa(porta);
            yield return null;
            yield return null;
            Assert.IsFalse(porta.Aperto, "Alla prima prova la porta avvisa e resta chiusa");
            Assert.AreNotEqual("montacarichi-usato", Gestore.Cartello.Id, $"{porta.nome} era {era}, parti {string.Join(", ", porta.movimenti.Select(m => m.parte.name + m.parte.position))}, " +
                $"motore {Gestore.Motore.Impedimento("raggiungere-uscita")}, testa {Giocatore.Attuale.Testa.position}, aiuti {string.Join(", ", Gestore.Guida.Aiuti.Select(a => a.Tipo + " " + a.Sbaglio?.Id))}");
            yield return new WaitForSeconds(3.5f);
            Assert.IsNull(Gestore.Motore.Impedimento("raggiungere-uscita"), "Riprovando si esce: non si resta mai bloccati");
            Assert.AreEqual(0, Gestore.Motore.Errori);
        }
    }
}

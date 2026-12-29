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

        IEnumerator Pratica()
        {
            Assert.AreEqual("cammina", Gestore.Cartello.Id);
            yield return new WaitForSeconds(0.3f);
            Foto("guida-01-pratica");
            var cerchio = GameObject.Find("Cerchio della guida").transform;
            Vai(cerchio.position.x, cerchio.position.z, cerchio.position - Gestore.Partenza.position);
            yield return Attendi(() => Gestore.Cartello.Id == "afferra");
            var scatola = GameObject.Find("Scatola della pratica").GetComponent<PezzoMobile>();
            Vai(Gestore.Partenza.position.x, Gestore.Partenza.position.z, scatola.transform.position - Gestore.Partenza.position);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(Guida.ContorniAccesi, 0, "La scatola è evidenziata");
            Foto("guida-02-scatola", scatola.Centro);
            yield return Partita.Sposta(scatola, cerchio.position + Vector3.up * 0.3f);
            yield return Attendi(() => Gestore.Cartello.Id == "telefono");
            Assert.IsFalse(Gestore.InCorso, "Il tentativo non è ancora cominciato");
            Premi("Salta");
            yield return Attendi(() => Gestore.InCorso);
            Assert.IsNull(GameObject.Find("Scatola della pratica"));
        }

        [UnityTest]
        public IEnumerator RF48_SiGiocaSeguendoICartelli([Values("banco-1", "etichette-corsia")] string variante)
        {
            var visti = new System.Collections.Generic.List<string>();
            var p = new Partita(this, variante, guidata: true);
            GestoreScenario.ConPratica = variante == "banco-1"; // spenta nel gioco, resta pronta
            yield return p.Apri();
            GestoreScenario.ConPratica = false;
            Gestore.GuidaCambiata += () =>
            {
                var id = Gestore.Cartello?.Id;
                if (id != null && (visti.Count == 0 || visti[visti.Count - 1] != id)) visti.Add(id);
            };
            if (variante == "banco-1") yield return Pratica();
            yield return p.Giro();
            Assert.AreEqual("premi-allarme", Gestore.Cartello.Id);
            yield return new WaitForSeconds(0.7f);
            Assert.Greater(Guida.ContorniAccesi, 0);
            Foto("guida-03-allarme");
            yield return p.FinoAllaFine();
            foreach (var id in new[] { "premi-allarme", "componi-numero", "dai-informazioni", "abbassa-leva", "prendi-mezzo", "togli-sicura", "spruzza", "guarda-braci", "tocca-spalla", "accompagna", "segna-presenti", "stacca-planimetria" })
                CollectionAssert.Contains(visti, id, "Visti: " + string.Join(", ", visti));
            CollectionAssert.IsEmpty(visti.Where(v => Gestore.TestiGuida.Fermati.ContainsKey(v) || Gestore.TestiGuida.Spiegati.ContainsKey(v)), "Nessuno sbaglio");
            Assert.AreEqual(0, Guida.ContorniAccesi, "A fine partita la guida è spenta");
            StringAssert.Contains("Prova da solo", Testi());
            StringAssert.DoesNotContain("Superato", Testi());
        }

        [UnityTest]
        public IEnumerator RF48_ChiSiBloccaArrivaInFondoConFalloPerMe()
        {
            var p = new Partita(this, "banco-1", guidata: true);
            yield return p.Apri();
            yield return Attendi(() => Gestore.InCorso);
            var limite = Time.realtimeSinceStartup + 240;
            var n = 0;
            var ultimo = "";
            var mani = false;
            while (Gestore.InCorso && Time.realtimeSinceStartup < limite)
            {
                Time.timeScale = 15;
                var g = Gestore.Guida;
                if (g.Cartello != null && g.Cartello.Id != ultimo && g.Grado == GradoAiuto.Gesto && !g.Spiega)
                {
                    Time.timeScale = 1;
                    ultimo = g.Cartello.Id;
                    var t = Guida.Oggetto;
                    if (t != null) p.Davanti(new Vector3(t.position.x, 0, t.position.z), 2, 1.2f, prova: true);
                    yield return new WaitForSeconds(1.7f);
                    mani |= GameObject.Find("Mano destra della guida") != null || GameObject.Find("Mano sinistra della guida") != null;
                    Foto($"aiuto-{++n:00}-{ultimo}");
                }
                if (g.Grado == GradoAiuto.FalloPerMe && Guida.Pulsante.isActiveAndEnabled)
                {
                    Time.timeScale = 1;
                    Premi("Fallo per me");
                    yield return new WaitForSeconds(1.2f);
                }
                yield return null;
            }
            Time.timeScale = 1;
            Assert.IsFalse(Gestore.InCorso, "Fermo su " + Gestore.Cartello?.Id);
            Assert.IsTrue(mani, "Le mani mostrano il gesto");
            Assert.IsFalse(Gestore.Motore.Esito.Superato);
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
            Assert.IsFalse(porta.Aperto, "La porta d'uscita resta chiusa");
            Assert.AreNotEqual("montacarichi-usato", Gestore.Cartello.Id, $"{porta.nome} era {era}, parti {string.Join(", ", porta.movimenti.Select(m => m.parte.name + m.parte.position))}, " +
                $"motore {Gestore.Motore.Impedimento("raggiungere-uscita")}, testa {Giocatore.Attuale.Testa.position}, aiuti {string.Join(", ", Gestore.Guida.Aiuti.Select(a => a.Tipo + " " + a.Sbaglio?.Id))}");
            Assert.AreEqual(0, Gestore.Motore.Errori);
        }
    }
}

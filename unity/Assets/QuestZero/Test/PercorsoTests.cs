using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Il percorso intero, senza visore; "Conferma" senza cifre salta il server. I pulsanti si premono da codice:
    /// leggibilità e comfort vanno provati sul Quest.
    /// </summary>
    public class PercorsoTests : ProvaInScena
    {
        const string Ingresso = "Pannello d'ingresso";

        [UnityTest]
        public IEnumerator RF1_RF2_RF3_RF10_PercorsoCompletoERipetizione()
        {
            yield return new WaitForSeconds(0.7f);
            Foto("1-home");
            var p = new Partita(this, "banco-1", foto: true);
            yield return p.Giro();
            Assert.IsNull(GameObject.Find(Ingresso));
            yield return p.FinoAllaFine();

            Premi("Ripeti");
            yield return AttendiInizio();
            Assert.AreEqual(0, Gestore.Motore.Punti);
            Assert.IsNull(GameObject.Find(Ingresso), "La ripetizione non ripassa dal codice");
        }

        [UnityTest]
        public IEnumerator RF11_IlNuovoCodiceRiportaAlTastierino()
        {
            yield return Comincia();
            Gestore.Interrompi();
            Premi("Nuovo codice");
            yield return Attendi(() => Testi().Contains("Inserisci il codice"));
            Assert.IsNotNull(GameObject.Find(Ingresso));
            Assert.IsNull(GameObject.Find("Pulsante allarme AL1"));
            Assert.AreEqual("Attesa", SceneManager.GetActiveScene().name);
            Premi("Indietro");
            yield return Comincia(); // si può ripartire
            Assert.AreEqual("incendio-magazzino", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator RNF14_UnoScenarioCheNonCeSulVisoreNonSiApre()
        {
            Server.Scenario = "scenario-sconosciuto";
            Premi("Entra in una sessione");
            Digita(ServerFinto.Codice);
            yield return Attendi(() => Testi().Contains("non è su questo visore"));
            Assert.IsNotNull(GameObject.Find(Ingresso));
        }

        [UnityTest]
        public IEnumerator RF13_LUscitaPienaDiFumoContaUnaVoltaPerIngresso()
        {
            yield return new Partita(this, "banco-2-corsia").Giro(); // U5 invasa
            yield return Attendi(() => Object.FindObjectsByType<FumoAmbiente>(FindObjectsSortMode.None).Any(f => f.name == "Fumo_Uscita" && f.Quantita > 0.4f), 20);
            Foto("uscita-invasa-da-lontano");
            for (var volta = 1; volta <= 2; volta++)
            {
                Vai(10.8f, -1.2f, Vector3.forward);
                for (var i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(volta, Gestore.Motore.Errori);
                StringAssert.DoesNotContain("piena di fumo", Testi(), "Durante la partita nessun messaggio");
                Vai(10.8f, -7, Vector3.forward);
                for (var i = 0; i < 5; i++) yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RF13_DaLontanoUnOggettoNonSiUsa()
        {
            yield return new Partita(this, "banco-1").Giro();
            Vai(8.7f, -15, Vector3.forward);
            Usa(Allarme("AL1"), 4);
            Assert.IsFalse(Gestore.Motore.Completato("dare-allarme"));
            Assert.AreEqual(0, Gestore.Motore.Errori);
            StringAssert.DoesNotContain("Avvicinati", Testi(), "Niente messaggi durante la partita");
        }

        static string Cifre() => string.Concat(Enumerable.Range(1, 6)
            .Select(i => GameObject.Find("Casella " + i).GetComponentInChildren<TMP_Text>().text));

        [UnityTest]
        public IEnumerator P3_RF11_RF12_RNF9_RNF18_DalCodiceAgliEventiSulServer()
        {
            Premi("Entra in una sessione");
            Digita("12345");
            Assert.AreEqual("12345", Cifre());
            GameObject.Find("Cancella").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual("1234", Cifre());
            Foto("2-codice");
            Assert.AreEqual(0, Server.Abbinamenti, "Un codice incompleto non va inviato");
            Digita("56");
            StringAssert.Contains("Connessione in corso", Testi());
            Assert.IsFalse(GameObject.Find("Tasto 1").GetComponent<Button>().IsInteractable());
            yield return null;
            Foto("3-attesa");
            yield return Attendi(() => Testi().Contains("Codice non valido"));
            Assert.AreEqual("", Cifre());
            var riga = GameObject.Find("Caselle").transform;
            var mosse = new HashSet<float>();
            for (var fine = Time.time + 0.8f; Time.time < fine;)
            {
                mosse.Add(riga.localPosition.x);
                yield return null;
            }
            Assert.Greater(mosse.Max() - mosse.Min(), 5, "Le caselle si scuotono");
            Assert.AreEqual(0, riga.localPosition.x, 0.01f, "e tornano al loro posto");
            Foto("4-errore");
            Assert.AreEqual(1, Server.Abbinamenti);
            Digita(ServerFinto.Codice);
            yield return Attendi(() => Testi().Contains("Informativa sulla privacy"));
            Foto("5-informativa");
            Premi("Accetto");
            Foto("6-trovata");
            var p = new Partita(this, "banco-1", conCodice: true);
            Server.Guasto = true; // rete assente durante lo scenario
            yield return p.Giro();
            yield return p.FinoAllaFine();
            yield return Attendi(() => Server.Respinte > 0);
            Server.Guasto = false;

            yield return Attendi(() => Server.Eventi.Any(e => (string)e["type"] == "scenario.ended"), 90);
            CollectionAssert.AreEqual(Enumerable.Range(1, Server.Eventi.Count), Server.Eventi.Select(e => (int)e["seq"]));
            var tipi = Server.Eventi.Select(e => (string)e["type"]).ToArray();
            CollectionAssert.AreEqual(new[] { "privacy.accepted", "scenario.started" }, tipi.Take(2));
            Assert.AreEqual("scenario.ended", tipi.Last());
            Assert.AreEqual(Partita.Passi + 4, tipi.Count(x => x == "objective.completed"), "4 pericoli e tutti i passi");
            Assert.AreEqual(0, tipi.Count(x => x == "error.committed"));

            // Dopo un riavvio la sessione è ancora lì e non serve un nuovo codice.
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            yield return AvviaApp();
            Premi("Riprendi la sessione salvata");
            yield return Attendi(() => Testi().Contains("Informativa") || Testi().Contains("Sessione trovata"));
        }

        /// <summary>Senza rete il codice viene rifiutato con un avviso, si può riprovare, e si gioca lo stesso senza codice.</summary>
        [UnityTest]
        public IEnumerator RF11_SenzaReteNonRestaBloccato()
        {
            Server.Dispose();
            Premi("Entra in una sessione");
            for (var i = 0; i < 2; i++)
            {
                Digita("123456");
                yield return Attendi(() => Testi().Contains("Connessione assente"), 30);
                Assert.IsTrue(GameObject.Find("Tasto 1").GetComponent<Button>().IsInteractable(), "Si deve poter riprovare");
            }
            Premi("Indietro");
            yield return null;
            yield return Comincia();
            Assert.IsTrue(Gestore.InCorso);
        }
    }
}

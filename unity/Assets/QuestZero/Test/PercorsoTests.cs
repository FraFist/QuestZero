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
            yield return Comincia();
            Assert.IsNull(GameObject.Find(Ingresso));
            Foto("inizio");
            Usa("Pulsante allarme");
            Usa("Estintore acqua");
            StringAssert.Contains("conduce la corrente", Testi());
            Premi("Ho capito");
            Usa("Estintore co2");
            Premi("Ho capito");
            Assert.IsTrue(EstintoreInMano());
            yield return null;
            Premi("Alla base delle fiamme");
            StringAssert.Contains("Scelta giusta", Testi());
            Usa("Porta");
            yield return null;
            StringAssert.Contains("Superato", Testi());
            StringAssert.Contains("Errori: 1", Testi());
            StringAssert.Contains("Punti: 85", Testi());

            Premi("Ripeti");
            yield return AttendiInizio();
            Assert.AreEqual(0, Gestore.Motore.Punti);
            Assert.IsFalse(EstintoreInMano());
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
            Assert.IsNull(GameObject.Find("Pulsante allarme"));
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
        public IEnumerator RF13_LaZonaDiFumoContaUnaVoltaPerIngresso()
        {
            yield return Comincia();
            for (var volta = 1; volta <= 2; volta++)
            {
                Vai(1.8f, -28, Vector3.left); // davanti al quadro di zona QZ1
                for (var i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(volta, Gestore.Motore.Errori);
                StringAssert.Contains("fumo denso", Testi());
                Vai(5, -28, Vector3.left);
                for (var i = 0; i < 5; i++) yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RF13_DaLontanoUnOggettoNonSiUsa()
        {
            yield return Comincia();
            Usa("Porta", 4);
            Assert.IsTrue(Gestore.InCorso);
            Assert.AreEqual(0, Gestore.Motore.Errori);
            StringAssert.Contains("Avvicinati", Testi());
        }

        [UnityTest]
        public IEnumerator RF2_LaConseguenzaSiVedeAncheDavantiAlMuro()
        {
            yield return Comincia();
            Vai(1.4f, -11.1f, Vector3.left); // muro a 1,2 m
            yield return new WaitForFixedUpdate();
            Usa("Estintore acqua");
            yield return null;
            var pannello = GameObject.Find("Pannello principale").transform.position;
            Assert.Greater(pannello.x, 0.6f, "Il pannello è finito dentro gli estintori o il muro");
            Assert.Less(pannello.x, 1.2f);
        }

        // Senza controller acceso la mano è spenta: si guarda l'oggetto, non se si vede.
        static bool EstintoreInMano() =>
            Giocatore.Attuale.ManoDestra.Find("Estintore in mano")?.gameObject.activeSelf == true;

        static void Digita(string codice)
        {
            foreach (var cifra in codice) Premi(cifra.ToString());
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
            yield return Inizia();

            Server.Guasto = true; // rete assente durante lo scenario
            Usa("Pulsante allarme");
            Usa("Estintore acqua");
            Usa("Estintore co2");
            yield return null;
            Premi("Alla base delle fiamme");
            Usa("Porta");
            StringAssert.Contains("Superato", Testi());
            yield return Attendi(() => Server.Respinte > 0);
            Server.Guasto = false;

            yield return Attendi(() => Server.Eventi.Any(e => (string)e["type"] == "scenario.ended"), 60);
            CollectionAssert.AreEqual(Enumerable.Range(1, 11), Server.Eventi.Select(e => (int)e["seq"]));
            CollectionAssert.AreEqual(new[]
            {
                "privacy.accepted", "scenario.started", "objective.completed", "choice.made", "error.committed",
                "choice.made", "objective.completed", "choice.made", "objective.completed", "objective.completed",
                "scenario.ended",
            }, Server.Eventi.Select(e => (string)e["type"]));

            // Dopo un riavvio la sessione è ancora lì e non serve un nuovo codice.
            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            yield return AvviaApp();
            Premi("Riprendi la sessione salvata");
            yield return Attendi(() => Testi().Contains("Informativa") || Testi().Contains("Sessione trovata"));
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using QuestZero.Tracciamento.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Il percorso intero, senza visore; "Conferma" senza cifre salta il server. I pulsanti si premono da codice:
    /// leggibilità e comfort vanno provati sul Quest.
    /// </summary>
    public class PercorsoTests : ProvaInScena
    {
        [UnityTest]
        public IEnumerator RF1_RF2_RF3_RF10_PercorsoCompletoERipetizione()
        {
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(1.6f, GameObject.Find("Schermo").transform.position.y, 0.3f, "Schermo ad altezza occhi");
            Foto("stanza");
            Vai(0, -2.3f, Vector3.forward);
            Foto("stanza2");
            Vai(0, 0.3f, Vector3.forward);
            yield return Comincia();
            Assert.IsNull(GameObject.Find("Stanza d'attesa"));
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
            Assert.IsNull(GameObject.Find("Stanza d'attesa"), "La ripetizione non ripassa dalla stanza");
        }

        [UnityTest]
        public IEnumerator RF11_IlNuovoCodiceRiportaNellaStanza()
        {
            yield return Comincia();
            Gestore.Interrompi();
            Premi("Nuovo codice");
            yield return Attendi(() => Testi().Contains("Inserisci il codice"));
            Assert.IsNotNull(GameObject.Find("Stanza d'attesa"));
            Assert.IsNull(GameObject.Find("Pulsante allarme"));
            Assert.AreEqual("Attesa", SceneManager.GetActiveScene().name);
            yield return Comincia(); // si può ripartire
            Assert.AreEqual("incendio-magazzino", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator RNF14_UnoScenarioCheNonCeSulVisoreSiFermaNellaStanza()
        {
            Server.Scenario = "scenario-sconosciuto";
            Digita(ServerFinto.Codice);
            yield return Attendi(() => Testi().Contains("non è su questo visore"));
            Assert.IsNotNull(GameObject.Find("Stanza d'attesa"));
        }

        [UnityTest]
        public IEnumerator RF13_LaZonaDiFumoContaUnaVoltaPerIngresso()
        {
            yield return Comincia();
            for (var volta = 1; volta <= 2; volta++)
            {
                Vai(0, 6, Vector3.forward);
                for (var i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(volta, Gestore.Motore.Errori);
                StringAssert.Contains("fumo denso", Testi());
                Vai(0, 0, Vector3.forward);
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
            Vai(-4.7f, 0.5f, Vector3.left); // muro a 1,2 m
            yield return new WaitForFixedUpdate();
            Usa("Estintore acqua");
            yield return null;
            var pannello = GameObject.Find("Pannello principale").transform.position;
            Assert.Greater(pannello.x, -5.5f, "Il pannello è finito dentro gli estintori o il muro");
            Assert.Less(pannello.x, -4.9f);
        }

        // Senza controller acceso la mano è spenta: si guarda l'oggetto, non se si vede.
        static bool EstintoreInMano() =>
            Giocatore.Attuale.ManoDestra.Find("Estintore in mano")?.gameObject.activeSelf == true;

        static void Digita(string codice)
        {
            foreach (var cifra in codice) Premi(cifra.ToString());
            Premi("Conferma");
        }

        [UnityTest]
        public IEnumerator P3_RF11_RF12_RNF9_RNF18_DalCodiceAgliEventiSulServer()
        {
            Digita("123");
            yield return Attendi(() => Testi().Contains("Inserisci 6 cifre"));
            Digita("000000");
            yield return Attendi(() => Testi().Contains("Codice non valido"));
            Assert.AreEqual(1, Server.Abbinamenti, "Un codice incompleto non va inviato");
            Digita(ServerFinto.Codice);
            yield return Attendi(() => Testi().Contains("Informativa sulla privacy"));
            yield return new WaitForSeconds(0.6f);
            Foto("informativa");
            Premi("Accetto");
            yield return ProvaEInizia();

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
            StringAssert.Contains("Bentornato", Testi());
            Premi("Continua");
            yield return Attendi(() => Testi().Contains("Prova i comandi"));
        }
    }
}

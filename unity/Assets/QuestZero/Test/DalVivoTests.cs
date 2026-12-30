using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using QuestZero.Tracciamento.Unity;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Partita vera contro il sito online, con un codice creato da un formatore su una classe di prova (RF-11, RF-34, RF-50).
    /// Parte solo con la variabile d'ambiente QZ_CODICE: nei giri normali viene saltata e non tocca la rete.
    /// </summary>
    public class DalVivoTests : ProvaInScena
    {
        [UnityTest, Timeout(1500000)]
        public IEnumerator RF11_UnaPartitaArrivaAlSito()
        {
            var codice = Environment.GetEnvironmentVariable("QZ_CODICE");
            if (string.IsNullOrEmpty(codice)) Assert.Ignore("Serve un codice vero in QZ_CODICE");

            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            ClientQuestZero.IndirizzoDiProva = null; // quello vero, dalla configurazione
            Directory.CreateDirectory(ClientQuestZero.CartellaDiProva);
            yield return AvviaApp();

            Premi("Entra in una sessione");
            Digita(codice);
            yield return Attendi(() => Testi().Contains("Informativa sulla privacy") || Testi().Contains("Sessione trovata"), 40);
            if (Testi().Contains("Informativa sulla privacy")) Premi("Accetto");
            yield return Attendi(() => Testi().Contains("Sessione trovata"));
            Debug.Log("DALVIVO abbinato: " + Testi().Replace("\n", " | "));
            Foto("dalvivo-trovata");
            Gestore = Object.FindFirstObjectByType<GestoreScenario>();
            Premi("Inizia");
            yield return Attendi(() => Gestore.InCorso, 20);
            yield return Attendi(() => !GameObject.Find("Sipario").GetComponent<MeshRenderer>().enabled);

            // L'incendio e il posto li ha scelti il sito.
            var guidata = Gestore.Motore.Guidata;
            var variante = Gestore.Motore.Variante.Id;
            Debug.Log($"DALVIVO gioco {Gestore.Situazione.Id}, {variante}, con la guida {guidata}");
            var p = new Partita(this, variante, guidata: guidata);
            if (guidata) p.LeggiLeSchede();
            yield return p.Giro();
            yield return p.FinoAllaFine(variante.StartsWith("uscita-"));
            Foto("dalvivo-fine");

            // Il sito ha ricevuto tutto quando la coda sul visore è vuota.
            yield return Attendi(() => ClientQuestZero.Istanza.Sessione == null || ClientQuestZero.Istanza.Sessione.InCoda == 0, 90);
            Assert.IsFalse(ClientQuestZero.Istanza.ServeNuovoCodice);
            Debug.Log($"DALVIVO finita e inviata: errori {Gestore.Motore.Errori}, esito {Testi().Replace("\n", " | ")}");
        }
    }
}

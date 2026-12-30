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
    /// Partite vere contro il sito online, con un codice creato da un formatore su una classe di prova (RF-11, RF-34, RF-50).
    /// Parte solo con la variabile d'ambiente QZ_DALVIVO, il file da cui leggere le 6 cifre: il codice dura 10 minuti e si
    /// scrive quando il gioco è già pronto a riceverlo. Nei giri normali viene saltata e non tocca la rete.
    /// </summary>
    public class DalVivoTests : ProvaInScena
    {
        [UnityTest, Timeout(7200000)]
        public IEnumerator RF11_UnaPartitaArrivaAlSito()
        {
            var file = Environment.GetEnvironmentVariable("QZ_DALVIVO");
            if (string.IsNullOrEmpty(file)) Assert.Ignore("Serve QZ_DALVIVO, il file in cui arriva un codice vero");

            Object.Destroy(ClientQuestZero.Istanza.gameObject);
            yield return null;
            ClientQuestZero.IndirizzoDiProva = null; // quello vero, dalla configurazione
            Directory.CreateDirectory(ClientQuestZero.CartellaDiProva);
            yield return AvviaApp();
            Premi("Entra in una sessione");

            // Un codice scaduto o sbagliato non ferma la prova: si aspetta il prossimo.
            for (var dentro = false; !dentro;)
            {
                Foto("dalvivo-codice");
                Debug.Log("DALVIVO pronto: aspetto il codice in " + file);
                yield return Attendi(() => File.Exists(file) && File.ReadAllText(file).Trim().Length == 6, 3600);
                var codice = File.ReadAllText(file).Trim();
                File.Delete(file);
                Digita(codice);
                yield return Attendi(() => Testi().Contains("Informativa sulla privacy") || Trovata() || Testi().Contains("Codice non valido") || Testi().Contains("Riprova tra"), 60);
                dentro = Testi().Contains("Informativa sulla privacy") || Trovata();
                if (!dentro) Debug.Log("DALVIVO codice rifiutato: " + Testi().Replace("\n", " | "));
            }
            if (Testi().Contains("Informativa sulla privacy")) Premi("Accetto");
            yield return Attendi(Trovata, 30);
            Debug.Log("DALVIVO abbinato: " + Testi().Replace("\n", " | "));
            Foto("dalvivo-trovata");
            Gestore = Object.FindFirstObjectByType<GestoreScenario>();
            Premi("Inizia");
            yield return Gioca("prima");
            if (Gestore.Motore.Guidata)
            {
                // Dopo la guida, la stessa sessione da soli.
                GestoreScenario.VarianteDiProva = null;
                Premi("<b>Prova da solo</b>");
                yield return new WaitForSeconds(2);
                yield return Gioca("da-solo");
            }
            Debug.Log("DALVIVO resto aperto finché non confermano dal sito");
            for (var fine = Time.realtimeSinceStartup + 900; Time.realtimeSinceStartup < fine && !File.Exists(file + ".fine");) yield return null;
            File.Delete(file + ".fine");
        }

        static bool Trovata()
        {
            var g = Object.FindFirstObjectByType<GestoreScenario>();
            return g != null && g.Scenario != null && Testi().Contains(g.Scenario.Nome);
        }

        IEnumerator Gioca(string nome)
        {
            yield return Attendi(() => Gestore.InCorso, 20);
            yield return Attendi(() => !GameObject.Find("Sipario").GetComponent<MeshRenderer>().enabled);

            // L'incendio e il posto li ha scelti il sito.
            var guidata = Gestore.Motore.Guidata;
            var variante = Gestore.Motore.Variante.Id;
            Debug.Log($"DALVIVO {nome}: gioco {Gestore.Situazione.Id}, {variante}, con la guida {guidata}");
            var p = new Partita(this, variante, guidata: guidata);
            if (guidata) p.LeggiLeSchede();
            yield return p.Giro();
            yield return p.FinoAllaFine(variante.StartsWith("uscita-"));
            Foto("dalvivo-fine-" + nome);

            // Il sito ha ricevuto tutto quando la coda sul visore è vuota.
            yield return Attendi(() => ClientQuestZero.Istanza.Sessione == null || ClientQuestZero.Istanza.Sessione.InCoda == 0, 90);
            Assert.IsFalse(ClientQuestZero.Istanza.ServeNuovoCodice);
            Debug.Log($"DALVIVO {nome}: finita e inviata, errori {Gestore.Motore.Errori}, {Testi().Replace("\n", " | ")}");
        }
    }
}

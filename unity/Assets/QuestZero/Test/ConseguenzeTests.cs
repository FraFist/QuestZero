using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>Gli errori si vedono: ogni prova sbaglia apposta, controlla la conseguenza e la fotografa (RF-2, RF-13).</summary>
    public class ConseguenzeTests : ProvaInScena
    {
        AmbienteMagazzino Magazzino => Object.FindFirstObjectByType<AmbienteMagazzino>();

        [UnityTest]
        public IEnumerator RF2_IlMontacarichiSiBloccaAlBuioConIlFumo()
        {
            yield return new Partita(this, "banco-1").Giro();
            var v = Magazzino.vano.position;
            Vai(v.x - 2.2f, v.z, Vector3.right);
            Magazzino.Chiama(0);
            Magazzino.Chiama(1);
            yield return new WaitForSeconds(3);
            Foto("c-montacarichi-fermo");
            Assert.IsTrue(Gestore.HaCommesso("montacarichi-usato"));
            Assert.AreEqual(1, Gestore.Motore.Errori);
            Assert.AreEqual(0, Magazzino.cabina.localPosition.y, 0.01f, "non deve partire");
            Assert.IsNotNull(GameObject.Find("Fumo in cabina"));
            yield return new WaitForSeconds(4);
            Foto("c-montacarichi-riaperto");
            Assert.IsNull(GameObject.Find("Fumo in cabina"));
            Assert.IsFalse(Magazzino.piani[0].barriera.enabled, "si deve poter uscire");
        }

        [UnityTest]
        public IEnumerator RF2_LaSchiumaSullaCiabattaInTensioneFaLArco()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata();
            yield return p.Spegni("Schiuma", false);
            Foto("c-schiuma-su-tensione");
            Assert.IsTrue(Gestore.HaCommesso("estinguente-conduttivo-su-tensione"));
        }

        [UnityTest]
        public IEnumerator RF2_ToltaLaTensioneSiPassaAlleLuciDiSicurezza()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            var prima = LightmapSettings.lightmaps.Select(m => m.lightmapColor).ToArray();
            yield return p.Tensione();
            var luci = Object.FindFirstObjectByType<LuciSicurezza>();
            Assert.IsTrue(luci.Spento("QZ1"));
            Assert.IsFalse(luci.Spento("QZ2"), "Il resto del magazzino resta acceso");
            Vai(17.4f, -13.9f, Vector3.left);
            yield return null;
            Foto("c-zona-ovest-spenta");
            Vai(17.4f, -13.9f, Vector3.right);
            yield return null;
            Foto("c-zona-est-accesa");
            Gestore.Interrompi();
            Premi("Ripeti");
            yield return AttendiInizio();
            Assert.IsFalse(luci.Spento("QZ1"));
            CollectionAssert.AreEqual(prima, LightmapSettings.lightmaps.Select(m => m.lightmapColor).ToArray(), "Alla ripetizione torna la luce");
        }

        [UnityTest]
        public IEnumerator RF2_IlQuadroSbagliatoNonTogliaTensione()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Tensione("QZ2");
            Assert.IsTrue(Gestore.Stato("tensione"));
            Foto("c-quadro-sbagliato");
            var quadri = Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None);
            Assert.IsTrue(quadri.All(q => q.SpiaAccesa == (q.Sigla != "QZ2")), "Si spegne solo la sua zona");
            Assert.IsFalse(Gestore.Motore.Completato("togliere-tensione"));
            p.Davanti(p.Fuoco, 2.6f);
            yield return new WaitForSeconds(0.5f);
            Foto("c-quadro-sbagliato-scintille");
            var luci = Object.FindFirstObjectByType<LuciSicurezza>();
            Assert.IsTrue(luci.Spento("QZ2"));
            Assert.IsFalse(luci.Spento("QZ1"));
            var mappe = LightmapSettings.lightmaps.Select(m => m.lightmapColor).ToArray();
            yield return p.Tensione("QG");
            Assert.IsFalse(Gestore.Stato("tensione"));
            Assert.IsTrue(luci.Spento("QZ1"));
            CollectionAssert.AreNotEqual(mappe, LightmapSettings.lightmaps.Select(m => m.lightmapColor).ToArray(), "Restano solo le luci di sicurezza");
            Assert.IsFalse(Magazzino.oggetti.Any(o => o.schermo != null && o.Aperto), "Schermi e luci dell'ufficio si spengono");
            p.Davanti(p.Fuoco, 2.6f);
            yield return new WaitForSeconds(0.5f);
            Foto("c-senza-tensione-banco");
            Vai(3.9f, -13.9f, Vector3.right);
            yield return null;
            Foto("c-senza-tensione-magazzino");
            Vai(11, -24, Vector3.forward);
            yield return null;
            Foto("c-senza-tensione-corsia");
            Assert.IsFalse(quadri.Any(q => q.SpiaAccesa), "Il generale spegne tutto");
        }

        [UnityTest]
        public IEnumerator RF2_IlCollegaNonSiMuoveFincheNonGliSiToccaLaSpalla()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            var prima = p.Collega.transform.position;
            Vai(10.8f, -11, Vector3.forward);
            yield return new WaitForSeconds(2);
            Assert.Less(Vector3.Distance(prima, p.Collega.transform.position), 0.1f);
            p.Davanti(prima, 1.8f, 1.3f);
            yield return new WaitForSeconds(0.5f);
            Foto("c-collega-fermo");
            yield return p.Tocca();
            Vai(prima.x, prima.z < -17 ? prima.z + 12 : prima.z - 12, Vector3.forward);
            var dove = p.Collega.transform.position;
            yield return new WaitForSeconds(1);
            Assert.Less(Vector3.Distance(dove, p.Collega.transform.position), 0.1f, "Oltre 8 metri aspetta");
        }

        [UnityTest]
        public IEnumerator RF2_SeIlCollegaRestaIndietroAlTelefonoRisultaDentro()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Tocca();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Gestore.Stato("collega-con-me"), "Accanto a chi gioca è con lui");
            Vai(31.35f, -21, Vector3.back);
            yield return new WaitForSeconds(1);
            Assert.Greater(Vector3.Distance(p.Collega.transform.position, Giocatore.Attuale.transform.position), 12);
            Assert.IsFalse(Gestore.Stato("collega-con-me"), "A più di 12 metri è rimasto indietro");
            var telefono = Object.FindFirstObjectByType<Telefono>();
            var visto = false;
            yield return p.Chiamata(sbaglia: _ =>
            {
                visto |= p.Vera(telefono) == "Sì, un collega è ancora dentro.";
                return false;
            });
            Assert.IsTrue(visto, "Fra le risposte c'è che è ancora dentro, ed è quella vera");
            Assert.AreEqual(0, Gestore.Motore.Errori);
            Vai(p.Collega.transform.position.x + 1.2f, p.Collega.transform.position.z, Vector3.left);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Gestore.Stato("collega-con-me"), "Tornando da lui si riparte insieme");
        }

        [UnityTest]
        public IEnumerator RF2_ChiEsceParlandoAlTelefonoHaChiamatoMaNonHaDettoTutto()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata(2);
            Vai(0.6f, -13.9f, Vector3.left);
            yield return null;
            Vai(-1.6f, -13.9f, Vector3.left);
            yield return Attendi(() => Gestore.Motore.Completato("raggiungere-uscita"));
            Assert.IsTrue(Gestore.HaCommesso("chiamata-incompleta"));
            Assert.IsFalse(Gestore.HaCommesso("soccorsi-non-chiamati"));
            // Il collega è rimasto dentro: segnarlo presente è un errore solo dopo due secondi.
            yield return p.Appello(true);
            Assert.IsFalse(Gestore.HaCommesso("appello-sbagliato"));
            yield return new WaitForSeconds(2.3f);
            Assert.IsTrue(Gestore.HaCommesso("appello-sbagliato"));
            yield return null;
            var incerti = Object.FindObjectsByType<Figura>(FindObjectsSortMode.None).Count(x => x.Stato == "SiGuardaIntorno");
            Assert.Greater(incerti, 0, "I colleghi fuori cercano chi manca");
            Foto("c-appello-sbagliato");
        }

        [UnityTest]
        public IEnumerator RF2_FuocoTroppoEstesoVoceEFrecceVerdi()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Allarme();
            var voce = false;
            Gestore.Messaggio += _ => voce = true;
            Vai(12, -14, Vector3.right);
            Time.timeScale = 8;
            yield return Attendi(() => voce, 90);
            Time.timeScale = 1;
            yield return null;
            Assert.Greater(Object.FindFirstObjectByType<FrecceEsodo>().Visibili, 3);
            Foto("c-frecce-verdi", GameObject.Find("Frecce verdi").transform.GetChild(2).position);
            yield return p.Spegni("Polvere", false);
            Assert.IsTrue(Gestore.FuocoAcceso);
            Foto("c-getto-sul-fuoco-esteso");
        }

        [UnityTest]
        public IEnumerator RF2_LaPortaChiusaValeSoloConTuttiAlRiparo()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            var ante = Partita.Ante(Magazzino);
            Vai(11.2f, -11, Vector3.forward);
            foreach (var a in ante) Magazzino.Usa(a);
            yield return null;
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(ante.All(a => !a.Aperto), "Si chiude quando si vuole");
            Assert.IsFalse(Gestore.Motore.Completato("chiudere-porte"), "Il collega è ancora dalla parte del fuoco");
            foreach (var a in ante) Magazzino.Usa(a);
            yield return p.Tocca();
            Vai(11.2f, -11.4f, Vector3.forward);
            yield return Attendi(() => Gestore.Motore.Completato("assistere-collega"), 30);
            yield return Attendi(() => Vector3.Distance(p.Collega.transform.position, Giocatore.Attuale.transform.position) < 2, 20);
            foreach (var a in ante) Magazzino.Usa(a);
            yield return Attendi(() => Gestore.Motore.Completato("chiudere-porte"));
            Assert.AreEqual(0, Gestore.HaCommesso("collega-abbandonato") ? 1 : 0);
        }

        [UnityTest]
        public IEnumerator RF2_LaPortaChiusaNelGiroNonBastaDaSola()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            var ante = Partita.Ante(Magazzino);
            foreach (var a in ante) a.Aperto = false; // come se l'avesse chiusa durante il giro
            Vai(11.2f, -11, Vector3.forward);
            yield return new WaitForSeconds(3);
            Assert.IsFalse(Gestore.Motore.Completato("chiudere-porte"), "Il collega è ancora dentro");
            foreach (var a in ante) Magazzino.Usa(a);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(ante.All(a => a.Aperto), "Per entrare si deve poter riaprire");
            // Uscire con la porta aperta è un errore, anche se prima era chiusa.
            Vai(0.6f, -13.9f, Vector3.left);
            yield return null;
            Vai(-1.6f, -13.9f, Vector3.left);
            yield return Attendi(() => Gestore.Motore.Completato("raggiungere-uscita"));
            Assert.IsTrue(Gestore.HaCommesso("porte-non-chiuse"));
            yield return new WaitForSeconds(8);
            Assert.IsTrue(ante.All(a => !a.Aperto), "Si chiude da sola, tardi");
            Assert.IsFalse(Gestore.Motore.Completato("chiudere-porte"));
        }

        [UnityTest]
        public IEnumerator RF2_OgniPostazioneDiEstintoriSiRaggiungeEHaIlSuo()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            var percorsi = Object.FindFirstObjectByType<PercorsiFuga>();
            foreach (var posto in Gestore.Scenario.Postazioni.Where(x => x.Key.StartsWith("PE")))
            {
                Assert.LessOrEqual(posto.Value.Count, 2, posto.Key);
                foreach (var a in posto.Value)
                    Assert.IsNotNull(GameObject.Find($"Estintore_{(a == "co2" ? "CO2" : a == "polvere" ? "Polvere" : "Schiuma")} {posto.Key}"), posto.Key + " " + a);
                var e = GameObject.Find("Estintore_Polvere " + posto.Key).transform;
                var davanti = e.position - e.forward * 1.1f;
                if (davanti.y < 2) Assert.Greater(percorsi.Cerca(new Vector3(10.8f, 0, -11.5f), new Vector3(davanti.x, 0, davanti.z), new Vector3[64]), 1, posto.Key + " non si raggiunge");
                Vai(e.position.x - e.forward.x * 2.2f, e.position.z - e.forward.z * 2.2f, e.forward);
                if (davanti.y < 2) Foto("estintori-" + posto.Key);
            }
            var fuori = new Vector3(10.8f, 0, -12.4f);
            Vai(fuori.x, fuori.z, Vector3.forward);
            Foto("porta-aperta");
        }

        [UnityTest]
        public IEnumerator RF2_LaSerrandaScendeColPulsanteERisaleSeCeQualcuno()
        {
            yield return new Partita(this, "banco-1").Giro();
            var serranda = Magazzino.oggetti.First(o => o.nome.Contains("serranda"));
            var pulsante = GameObject.Find("Pulsante porta PT2").GetComponentInChildren<Azionabile>();
            Vai(21.1f, -8, Vector3.forward);
            Foto("c-pulsante-serranda");
            Usa(pulsante);
            yield return new WaitForSeconds(1);
            Assert.Greater(serranda.Progresso, 0.3f, "Scende in circa 3 secondi");
            yield return new WaitForSeconds(2.5f);
            Assert.Less(serranda.Progresso, 0.01f);
            Foto("c-serranda-chiusa");
            Usa(pulsante);
            yield return new WaitForSeconds(3.5f);
            Usa(pulsante);
            Vai(23.75f, -7.06f, Vector3.forward);
            yield return new WaitForSeconds(4);
            Assert.IsTrue(serranda.Aperto, "Non deve scendere su chi passa");
        }

        [UnityTest]
        public IEnumerator RF2_ChiLasciaDentroIlCollegaLoVedeAllaPorta()
        {
            yield return new Partita(this, "banco-1").Giro();
            Vai(0.6f, -13.9f, Vector3.left);
            yield return null;
            Vai(-1.6f, -13.9f, Vector3.left);
            yield return Attendi(() => Gestore.Motore.Completato("raggiungere-uscita"));
            Assert.IsTrue(Gestore.HaCommesso("collega-abbandonato"));
            Vai(-2.4f, -13.9f, Vector3.right);
            yield return new WaitForSeconds(1);
            Foto("c-collega-lasciato-dentro");
            Vai(1.5f, -13.9f, Vector3.right);
            yield return null;
            yield return null;
            Assert.IsTrue(Gestore.HaCommesso("rientro-prima-cessato-allarme"));
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(VeloVista.Attuale.Quanto, 0.6f, "Chi rientra non vede quasi più nulla");
            Foto("c-rientro");
            Vai(-2.4f, -13.9f, Vector3.left);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(VeloVista.Attuale.Quanto, 0.3f, "Tornando fuori si torna a vedere");
        }

        [UnityTest]
        public IEnumerator RF2_SenzaPlanimetriaIVigiliSiGuardanoIntornoEPerdonoTempo()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata();
            Vai(0.6f, -13.9f, Vector3.left);
            yield return null;
            Vai(-1.6f, -13.9f, Vector3.left);
            yield return Attendi(() => Gestore.Motore.Completato("raggiungere-uscita"));
            yield return p.Appello();
            var raccolta = Object.FindFirstObjectByType<PuntoRaccolta>();
            Time.timeScale = 4;
            yield return Attendi(() => raccolta.Arrivati, 60);
            yield return Attendi(() => Object.FindObjectsByType<Figura>(FindObjectsSortMode.None).Any(x => x.GetComponentInParent<PuntoRaccolta>() != null && x.Stato == "SiGuardaIntorno"), 60);
            Time.timeScale = 1;
            Foto("c-vigili-senza-planimetria");
            Assert.IsFalse(Gestore.Motore.Completato("informare-vigili-del-fuoco"));
            Time.timeScale = 4;
            yield return Attendi(() => Gestore.HaCommesso("vigili-non-informati") || !Gestore.InCorso, 90);
            Time.timeScale = 1;
            Assert.IsTrue(Gestore.Motore.Esito.Errori.Any(e => e.Codice == "vigili-non-informati"));
        }
    }
}

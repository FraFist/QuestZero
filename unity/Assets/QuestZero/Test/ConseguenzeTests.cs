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
        public IEnumerator RF2_IlQuadroSbagliatoNonTogliaTensione()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            yield return p.Tensione("QZ2");
            Assert.IsTrue(Gestore.Stato("tensione"));
            Foto("c-quadro-sbagliato");
            Assert.IsTrue(Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None).All(q => q.SpiaAccesa));
            yield return p.Tensione("QG");
            Assert.IsFalse(Gestore.Stato("tensione"));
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
            var porta = Magazzino.oggetti.Where(o => o.nome.Contains("porta")).OrderBy(o => Vector3.Distance(o.sensori[0].bounds.center, new Vector3(10, 1, -9.86f))).First();
            Vai(11.2f, -11, Vector3.forward);
            Magazzino.Usa(porta);
            yield return null;
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(porta.Aperto, "Si chiude quando si vuole");
            Assert.IsFalse(Gestore.Motore.Completato("chiudere-porte"), "Il collega è ancora dalla parte del fuoco");
            Magazzino.Usa(porta);
            yield return p.Tocca();
            Vai(11.2f, -11.4f, Vector3.forward);
            yield return Attendi(() => Gestore.Motore.Completato("assistere-collega"), 30);
            yield return Attendi(() => Vector3.Distance(p.Collega.transform.position, Giocatore.Attuale.transform.position) < 2, 20);
            Magazzino.Usa(porta);
            yield return Attendi(() => Gestore.Motore.Completato("chiudere-porte"));
            Assert.AreEqual(0, Gestore.HaCommesso("collega-abbandonato") ? 1 : 0);
        }

        [UnityTest]
        public IEnumerator RF2_LaPortaChiusaNelGiroNonBastaDaSola()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Giro();
            var porta = Magazzino.oggetti.Where(o => o.nome.Contains("porta")).OrderBy(o => Vector3.Distance(o.sensori[0].bounds.center, new Vector3(10, 1, -9.86f))).First();
            porta.Aperto = false; // come se l'avesse chiusa durante il giro
            Vai(11.2f, -11, Vector3.forward);
            yield return new WaitForSeconds(3);
            Assert.IsFalse(Gestore.Motore.Completato("chiudere-porte"), "Il collega è ancora dentro");
            Magazzino.Usa(porta);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(porta.Aperto, "Per entrare si deve poter riaprire");
            // Uscire con la porta aperta è un errore, anche se prima era chiusa.
            Vai(0.6f, -13.9f, Vector3.left);
            yield return null;
            Vai(-1.6f, -13.9f, Vector3.left);
            yield return Attendi(() => Gestore.Motore.Completato("raggiungere-uscita"));
            Assert.IsTrue(Gestore.HaCommesso("porte-non-chiuse"));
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
            yield return null;
            Foto("c-rientro");
        }
    }
}

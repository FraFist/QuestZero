using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>A piedi, con le collisioni vere: nessuno spostamento di colpo dalla partenza al punto di raccolta (RNF-7).</summary>
    public class PassoTests : ProvaInScena
    {
        static readonly Vector3[] Angoli = new Vector3[64];
        PercorsiFuga _percorsi;

        IEnumerator Mappa()
        {
            // La mappa si rifà con gli ostacoli del giro al loro posto.
            _percorsi = Object.FindFirstObjectByType<PercorsiFuga>();
            Physics.SyncTransforms();
            _percorsi.enabled = false;
            _percorsi.enabled = true;
            yield return new WaitForSeconds(1.5f);
        }

        [UnityTest]
        public IEnumerator INonSegnalatiNonChiudonoNessunPassaggio()
        {
            GestoreScenario.VarianteDiProva = "banco-1";
            yield return Comincia();
            foreach (var p in Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None))
                foreach (Transform t in p.transform) t.gameObject.SetActive(true);
            yield return Mappa();
            var piedi = Giocatore.Attuale.transform.position;
            foreach (var u in GameObject.Find("Uscite dello scenario").GetComponentsInChildren<Transform>().Where(t => t.name.Length == 2))
                Assert.Greater(_percorsi.Cerca(piedi, u.position, Angoli), 1, "Non si arriva a " + u.name);
        }

        [UnityTest]
        public IEnumerator DallaPartenzaAllaRaccoltaCamminando()
        {
            var p = new Partita(this, "banco-1");
            yield return Comincia();
            yield return Mappa();
            Time.timeScale = 4;
            yield return Attendi(() => Gestore.FuocoAcceso, 60); // nessun pericolo segnalato: restano tutti dov'erano
            var allarme = GameObject.Find("Pulsante allarme AL1").transform.position;
            yield return Cammina(new Vector3(allarme.x, 0, allarme.z - 0.9f));
            Usa(Allarme("AL1"));
            Assert.IsTrue(Gestore.Motore.Completato("dare-allarme"));
            var quadro = GameObject.Find("Quadro QZ1").transform.position;
            yield return Cammina(new Vector3(quadro.x + 0.9f, 0, quadro.z));
            for (var i = 0; i < 2; i++)
            {
                Usa(GameObject.Find("Quadro QZ1").GetComponentInChildren<Azionabile>());
                yield return new WaitForSeconds(1);
            }
            Assert.IsFalse(Gestore.Stato("tensione"));
            var collega = p.Collega.transform.position;
            yield return Cammina(collega + (new Vector3(10.8f, 0, -8) - collega).normalized * 1.4f);
            Giocatore.Attuale.transform.Rotate(0, Vector3.SignedAngle(Vector3.ProjectOnPlane(Giocatore.Attuale.Testa.forward, Vector3.up), Vector3.ProjectOnPlane(collega - Giocatore.Attuale.Testa.position, Vector3.up), Vector3.up), 0);
            var mano = new GameObject("Mano").transform;
            Giocatore.ManiDiProva.Add(mano);
            while (!p.Collega.Calmo)
            {
                mano.position = p.Collega.Spalla;
                yield return null;
            }
            Giocatore.ManiDiProva.Remove(mano);
            yield return Cammina(new Vector3(10.8f, 0, -11.2f));
            yield return Attendi(() => p.Collega.transform.position.z < -9.4f, 30);
            yield return Cammina(new Vector3(0.6f, 0, -13.9f));
            yield return Cammina(new Vector3(-1.6f, 0, -13.9f));
            yield return Attendi(() => Gestore.Motore.Completato("raggiungere-uscita"), 20);
            Assert.IsFalse(Gestore.HaCommesso("collega-abbandonato"));
            yield return Cammina(new Vector3(-7, 0, 5));
            yield return Attendi(() => Vector3.Distance(p.Collega.transform.position, Giocatore.Attuale.transform.position) < 3, 40);
            Foto("a-piedi-raccolta");
        }

        /// <summary>Muove il corpo come la levetta: muri, banchi e scatole lo fermano davvero.</summary>
        IEnumerator Cammina(Vector3 arrivo)
        {
            var corpo = Giocatore.Attuale.GetComponentInChildren<CharacterController>();
            Vector3 Piedi() => new Vector3(Giocatore.Attuale.Testa.position.x, 0, Giocatore.Attuale.Testa.position.z);
            var quanti = _percorsi.Cerca(Piedi(), arrivo, Angoli);
            Assert.Greater(quanti, 1, $"Nessun percorso da {Piedi()} a {arrivo}");
            var strada = Angoli.Take(quanti).ToArray();
            for (var i = 1; i < quanti; i++)
            {
                var limite = Time.time + 6 + Vector3.Distance(Piedi(), strada[i]);
                var meta = new Vector3(strada[i].x, 0, strada[i].z);
                while (Vector3.Distance(Piedi(), meta) > 0.2f)
                {
                    Assert.Less(Time.time, limite, $"Bloccato in {Piedi()} andando a {meta}");
                    var passo = Mathf.Min(2 * Time.deltaTime, Vector3.Distance(Piedi(), meta));
                    corpo.Move((meta - Piedi()).normalized * passo + Vector3.down * 0.02f);
                    yield return null;
                }
            }
        }
    }
}

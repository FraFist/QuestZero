using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using QuestZero.Scenario;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    public abstract partial class ProvaInScena
    {
        /// <summary>
        /// Gioca una variante della ciabatta senza errori, usando gli oggetti della scena come farebbe chi ha il visore:
        /// si sposta, tocca, impugna, spruzza. Non chiama mai il motore direttamente.
        /// </summary>
        private protected sealed class Partita
        {
            public const int Passi = 13;

            readonly ProvaInScena _p;
            readonly bool _foto, _conCodice;
            readonly string _variante;
            int _n;

            public Partita(ProvaInScena p, string variante, bool foto = false, bool conCodice = false)
            {
                (_p, _variante, _foto, _conCodice) = (p, variante, foto, conCodice);
                GestoreScenario.VarianteDiProva = variante;
            }

            GestoreScenario G => _p.Gestore;
            MotoreScenario M => _p.Gestore.Motore;
            string Punto(string chiave) => M.Variante.Punti.TryGetValue(chiave, out var x) ? x : null;
            static Vector3 Testa => Giocatore.Attuale.Testa.position;
            public Vector3 Fuoco => GameObject.Find("Punti").transform.Find(Punto("innesco")).position;
            public Collega Collega => Object.FindFirstObjectByType<Collega>();

            void Scatta(string nome)
            {
                if (_foto) Foto($"g{++_n:00}-{nome}");
            }

            /// <summary>Un posto libero da cui il bersaglio si vede, alla distanza chiesta, guardandolo.</summary>
            public void Davanti(Vector3 bersaglio, float distanza, float quotaMira = 0.4f)
            {
                Physics.SyncTransforms();
                var mira = new Vector3(bersaglio.x, bersaglio.y + quotaMira, bersaglio.z);
                for (var i = 0; i < 48; i++)
                {
                    // Prima verso sud, poi allargandosi: è il lato da cui si arriva quasi sempre.
                    var gradi = 180 + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 7.5f;
                    var lontano = distanza;
                    var da = mira + Quaternion.Euler(0, gradi, 0) * Vector3.forward * lontano;
                    var piedi = new Vector3(da.x, bersaglio.y > 3 ? 4.08f : 0, da.z);
                    if (piedi.x < 0.5f || piedi.x > 34.3f || piedi.z > -0.5f || piedi.z < -34.3f) continue;
                    if (Physics.CheckCapsule(piedi + Vector3.up * 0.5f, piedi + Vector3.up * 1.6f, 0.28f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var occhi = piedi + Vector3.up * 1.6f;
                    if (Physics.Raycast(occhi, mira - occhi, out var urto, (mira - occhi).magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                        urto.distance < (mira - occhi).magnitude - 1.1f) continue;
                    Vai(piedi.x, piedi.z, Vector3.ProjectOnPlane(mira - piedi, Vector3.up));
                    return;
                }
                Assert.Fail($"{_variante}: nessun posto libero a {distanza} m da {bersaglio}");
            }

            public void Scegli(string scelta, string opzione) => Premi(M.Situazione == null ? "" :
                G.Scenario.Scelte.First(s => s.Id == scelta).Opzioni.First(o => o.Id == opzione).Etichetta);

            public static bool Aperta(string scelta) =>
                Object.FindObjectsByType<PannelloScelta>(FindObjectsSortMode.None).Any(s => s.Scelta == scelta && s.Visibile);

            /// <summary>Dall'ingresso al fuoco acceso, segnalando i quattro pericoli.</summary>
            public IEnumerator Giro()
            {
                yield return _conCodice ? _p.Inizia() : _p.Comincia();
                Assert.AreEqual(_variante, M.Variante.Id);
                Scatta("inizio");
                Assert.IsFalse(G.FuocoAcceso, "Prima dell'incendio non brucia nulla");
                foreach (var x in Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).Where(x => x.Presente).OrderBy(x => x.Chiave).ToArray())
                {
                    Davanti(x.transform.position, 2.2f);
                    yield return null;
                    Scatta("pericolo-" + x.Chiave);
                    Usa(x.GetComponentInChildren<Azionabile>());
                    Assert.IsFalse(x.Presente, x.name + " doveva risolversi");
                }
                Time.timeScale = 3;
                yield return Attendi(() => G.FuocoAcceso, 60);
                Time.timeScale = 1;
                Assert.AreEqual(0, M.Errori, string.Join(", ", G.Scenario.Errori.Where(e => G.HaCommesso(e.Codice)).Select(e => e.Codice)));
            }

            public IEnumerator Allarme()
            {
                var b = Object.FindObjectsByType<PulsanteAllarme>(FindObjectsSortMode.None).OrderBy(x => Vector3.Distance(x.transform.position, Fuoco)).First();
                Davanti(b.transform.position - Vector3.up * 1.35f, 1.6f, 1.35f);
                Usa(b.GetComponentInChildren<Azionabile>());
                yield return null;
                Scatta("allarme");
                Assert.IsTrue(M.Completato("dare-allarme"));
            }

            public IEnumerator Chiamata()
            {
                yield return null;
                Usa(Object.FindFirstObjectByType<Telefono>().GetComponentInChildren<Azionabile>());
                yield return Attendi(() => Aperta("informazioni-chiamata"));
                foreach (var o in G.Scenario.Scelte.First(s => s.Id == "informazioni-chiamata").Opzioni.Where(o => o.Corretta).ToArray())
                {
                    Premi(o.Etichetta);
                    yield return null;
                }
                Scatta("telefonata");
                Premi("Ho finito");
                Assert.IsTrue(M.Completato("chiamare-soccorsi"));
            }

            public IEnumerator Valuta(string opzione = "intervenire")
            {
                Davanti(Fuoco, 4.5f);
                yield return Attendi(() => Aperta("intervenire-o-evacuare"));
                Scatta("fuoco");
                Scegli("intervenire-o-evacuare", opzione);
            }

            public IEnumerator Tensione(string quadro = null)
            {
                var q = Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None).First(x => x.Sigla == (quadro ?? Punto("quadro")));
                Davanti(new Vector3(q.transform.position.x, 0, q.transform.position.z), 1.6f, 1.4f);
                var prima = G.Stato("tensione");
                Usa(q.GetComponentInChildren<Azionabile>());
                yield return new WaitForSeconds(0.7f);
                Assert.IsTrue(q.Aperto);
                Assert.AreEqual(prima, G.Stato("tensione"), "Il primo tocco apre solo lo sportello");
                Scatta("quadro-aperto");
                Usa(q.GetComponentInChildren<Azionabile>());
                yield return null;
                Scatta("quadro");
            }

            public IEnumerator Spegni(string tipo = "Polvere", bool finoInFondo = true)
            {
                var o = GameObject.Find($"Estintore_{tipo} {Punto("estintori")}");
                Davanti(o.transform.position, 1.8f);
                yield return null;
                Scatta("estintori");
                var regista = Object.FindFirstObjectByType<XRInteractionManager>();
                var presa = o.GetComponent<PresaVicina>();
                var mano = Mano(presa.attachTransform.position);
                regista.SelectEnter((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                yield return null;
                Assert.IsTrue(M.Completato("raggiungere-estintore"));
                var spina = o.GetComponentsInChildren<PresaFissa>().First(x => x.name == "Spina");
                var altra = Mano(spina.transform.position);
                regista.SelectEnter((IXRSelectInteractor)altra, (IXRSelectInteractable)spina);
                yield return null;
                Assert.IsTrue(M.Completato("preparare-mezzo"));
                Davanti(Fuoco, tipo == "CO2" ? 1.8f : 4, 0.1f);
                mano.transform.position = Testa + Giocatore.Attuale.Testa.rotation * new Vector3(0.2f, -0.35f, 0.4f);
                mano.transform.LookAt(Fuoco + Vector3.up * 0.12f);
                yield return null;
                presa.activated.Invoke(new ActivateEventArgs());
                yield return new WaitForSeconds(1);
                Scatta("getto-" + tipo);
                if (finoInFondo)
                {
                    var limite = Time.realtimeSinceStartup + 14;
                    while (G.FuocoAcceso && Time.realtimeSinceStartup < limite) yield return null;
                    var e = Erogatore.Attivo;
                    Assert.IsFalse(G.FuocoAcceso, $"{_variante}: fuoco {M.Fuoco:0.00}, getto {(e == null ? "fermo" : $"su {e.Bersaglio ?? "niente"} a {e.Distanza:0.0} m da {e.transform.position}, colpisce {e.PuntoColpito}")}, " +
                                                  $"mano {mano.transform.position}, fuoco in {Fuoco}, testa {Testa}");
                }
                else yield return new WaitForSeconds(2);
                presa.deactivated.Invoke(new DeactivateEventArgs());
                regista.SelectExit((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                Object.Destroy(mano.gameObject);
                Object.Destroy(altra.gameObject);
                if (!finoInFondo) yield break;
                Davanti(Fuoco, 3);
                yield return Attendi(() => M.Completato("verificare-spegnimento"), 12);
                Scatta("spento");
            }

            static XRDirectInteractor Mano(Vector3 dove)
            {
                var o = new GameObject("Mano di prova");
                o.transform.position = dove;
                o.AddComponent<SphereCollider>().isTrigger = true;
                return o.AddComponent<XRDirectInteractor>();
            }

            public IEnumerator Parla(string opzione = "rassicurare")
            {
                Davanti(Collega.transform.position, 1.8f, 1.3f);
                yield return Attendi(() => Aperta("dialogo-collega"));
                yield return new WaitForSeconds(0.5f);
                Scatta("collega-" + opzione);
                Scegli("dialogo-collega", opzione);
                yield return null;
            }

            static bool Imballaggi(Vector3 p) => p.x > 6.06f && p.x < 17.56f && p.z > -9.06f;

            /// <summary>Con il collega dietro, oltre la porta da chiudere se c'è, fino all'uscita libera più comoda.</summary>
            public IEnumerator Esci()
            {
                var ambiente = Object.FindFirstObjectByType<AmbienteMagazzino>();
                var dentro = false;
                Time.timeScale = 2;
                if (Punto("porta") != null)
                {
                    dentro = !Imballaggi(Fuoco);
                    Vai(10.8f, dentro ? -7.2f : -11.2f, dentro ? Vector3.back : Vector3.forward);
                    yield return Attendi(() => Imballaggi(Collega.transform.position) == dentro &&
                                               Vector3.Distance(Collega.transform.position, Testa) < 2.6f, 30);
                    var porta = ambiente.oggetti.Where(o => o.nome.Contains("porta")).OrderBy(o => Vector3.Distance(o.sensori[0].bounds.center, new Vector3(10, 1, -9.86f))).First();
                    ambiente.Usa(porta);
                    yield return Attendi(() => porta.Progresso < 0.01f);
                    Assert.IsFalse(M.Completato("chiudere-porte"), "Conta lo stato all'uscita");
                    Scatta("porta-chiusa");
                }
                else if (Imballaggi(Collega.transform.position)) dentro = false;
                var invasa = Punto("uscitaInvasa");
                var uscita = GameObject.Find("Uscite dello scenario").GetComponentsInChildren<Transform>()
                    .Where(u => u.name.Length == 2 && u.name != invasa && (dentro ? u.name == "U5" : u.position.z < -10))
                    .OrderBy(u => Vector3.Distance(u.position, Collega.transform.position)).First();
                Vai(uscita.position.x, uscita.position.z, uscita.forward);
                yield return Attendi(() => Vector3.Distance(Collega.transform.position, uscita.position) < 2.6f, 40);
                Scatta("uscita");
                var fuori = uscita.position + uscita.forward * 2;
                Vai(fuori.x, fuori.z, uscita.forward);
                yield return Attendi(() => M.Completato("raggiungere-uscita"), 12);
                Time.timeScale = 1;
            }

            public IEnumerator Raccolta(string appello = "tutti-presenti")
            {
                Vai(-6.5f, 4.5f, new Vector3(-1, 0, 2.6f));
                yield return Attendi(() => Aperta("esito-appello"));
                yield return new WaitForSeconds(0.5f);
                Scatta("appello");
                Scegli("esito-appello", appello);
                Time.timeScale = 3;
                yield return Attendi(() => Aperta("aiuto-vigili-del-fuoco"), 40);
                Time.timeScale = 1;
                Vai(-6.5f, 4.5f, new Vector3(3, 0, 1));
                yield return null;
                Scatta("vigili");
                Scegli("aiuto-vigili-del-fuoco", "descrivere-luoghi");
                yield return null;
            }

            public IEnumerator FinoAllaFine()
            {
                yield return Allarme();
                yield return Chiamata();
                yield return Valuta();
                yield return Tensione();
                Assert.IsFalse(G.Stato("tensione"));
                yield return Spegni();
                yield return Parla();
                yield return Esci();
                yield return Raccolta();
                Scatta("fine");
                Assert.IsFalse(G.InCorso, "Dovrebbe essere finito");
                Assert.AreEqual(0, M.Errori, string.Join(", ", G.Scenario.Errori.Where(e => G.HaCommesso(e.Codice)).Select(e => e.Codice)));
                StringAssert.Contains("Superato", Testi());
            }
        }
    }
}

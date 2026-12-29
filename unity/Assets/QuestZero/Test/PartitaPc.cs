using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    public abstract partial class ProvaInScena
    {
        private protected sealed partial class Partita
        {
            /// <summary>
            /// La stessa partita dal PC: tasti e mouse finti, un gesto alla volta. Gli spostamenti lunghi saltano sul posto,
            /// il resto passa tutto da ComandiPc.
            /// </summary>
            public sealed class Pc : System.IDisposable
            {
                readonly Partita _q;
                readonly Keyboard _tasti;
                readonly Mouse _mouse;
                readonly InputSettings.EditorInputBehaviorInPlayMode _prima = InputSystem.settings.editorInputBehaviorInPlayMode;
                readonly InputSettings.BackgroundBehavior _sfondo = InputSystem.settings.backgroundBehavior;
                readonly ComandiPc _pc;

                public Pc(Partita q)
                {
                    _q = q;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    // Dopo le impostazioni: senza finestra in primo piano nascerebbero spenti.
                    _tasti = InputSystem.AddDevice<Keyboard>();
                    _mouse = InputSystem.AddDevice<Mouse>();
                    InputSystem.EnableDevice(_tasti);
                    InputSystem.EnableDevice(_mouse);
                    _tasti.MakeCurrent();
                    _mouse.MakeCurrent();
                    _pc = Giocatore.Attuale.gameObject.AddComponent<ComandiPc>();
                }

                public void Dispose()
                {
                    InputSystem.RemoveDevice(_tasti);
                    InputSystem.RemoveDevice(_mouse);
                    InputSystem.settings.editorInputBehaviorInPlayMode = _prima;
                    InputSystem.settings.backgroundBehavior = _sfondo;
                }

                bool Fatto(string passo) => _q.M.Completato(passo);

                IEnumerator Tasto(Key k, float secondi = 0)
                {
                    InputSystem.QueueStateEvent(_tasti, new KeyboardState(k));
                    yield return null;
                    var fine = Time.time + secondi;
                    while (Time.time < fine) yield return null;
                    InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                    yield return null;
                    yield return null;
                }

                IEnumerator Clic(Vector2 dove = default)
                {
                    InputSystem.QueueStateEvent(_mouse, new MouseState { position = dove });
                    yield return null;
                    InputSystem.QueueStateEvent(_mouse, new MouseState { position = dove }.WithButton(MouseButton.Left));
                    yield return null;
                    InputSystem.QueueStateEvent(_mouse, new MouseState { position = dove });
                    yield return null;
                    yield return null;
                }

                IEnumerator ClicSu(Vector3 punto)
                {
                    _pc.Guarda(punto);
                    Physics.SyncTransforms();
                    yield return Clic();
                }

                static Button Pulsante(string etichetta)
                {
                    var b = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetComponentInChildren<TMP_Text>()?.text == etichetta);
                    Assert.IsNotNull(b, "Manca il pulsante " + etichetta + ". Testi: " + Testi());
                    return b;
                }

                static Vector3 Centro(Button b) => ((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center);

                IEnumerator SulPannello(string etichetta)
                {
                    _pc.Guarda(Centro(Pulsante(etichetta)));
                    yield return ClicSu(Centro(Pulsante(etichetta)));
                }

                IEnumerator SulTelefono(string etichetta) =>
                    Clic(Giocatore.Attuale.Testa.GetComponent<Camera>().WorldToScreenPoint(Centro(Pulsante(etichetta))));

                static Vector3 Centro(Component c)
                {
                    var t = c.GetComponentsInChildren<Collider>().Where(x => x.enabled).ToArray();
                    var b = t[0].bounds;
                    foreach (var x in t) b.Encapsulate(x.bounds);
                    return b.center;
                }

                /// <summary>Il codice della sessione dalla tastiera, con uno sbaglio corretto.</summary>
                public IEnumerator Codice(string codice)
                {
                    yield return new WaitForSeconds(1.5f);
                    for (var i = 0; i < 4 && !Testi().Contains("Inserisci il codice"); i++)
                    {
                        // Appena partiti, il primo clic finto a volte va perso.
                        yield return SulPannello("Entra in una sessione");
                        yield return new WaitForSeconds(0.3f);
                        Debug.Log($"Codice: clic {i + 1}, mouse giusto {Mouse.current == _mouse} acceso {_mouse.enabled}, tastiera giusta {Keyboard.current == _tasti} accesa {_tasti.enabled}, in primo piano {Application.isFocused}, cursore {Cursor.lockState}");
                    }
                    yield return Attendi(() => Testi().Contains("Inserisci il codice"));
                    yield return Tasto(Key.Digit7);
                    yield return Tasto(Key.Backspace);
                    foreach (var c in codice) yield return Tasto(c == '0' ? Key.Digit0 : Key.Digit1 + (c - '1'));
                    yield return Attendi(() => !Testi().Contains("Inserisci il codice"));
                }

                /// <summary>P interrompe subito (RNF-16); il tasto F preme il pulsante del polso.</summary>
                public IEnumerator Interrompi()
                {
                    yield return new WaitForSeconds(1.5f);
                    yield return SulPannello("Prova senza codice (sviluppo)");
                    yield return Attendi(() => Testi().Contains("Sessione trovata"));
                    StringAssert.DoesNotContain("Levetta", Testi());
                    _q._p.Gestore = Object.FindFirstObjectByType<GestoreScenario>();
                    yield return new WaitForSeconds(0.5f);
                    yield return SulPannello("Con la guida");
                    yield return Attendi(() => _q.G.Pratica != null);
                    yield return new WaitForSeconds(1);
                    StringAssert.Contains("W A S D", Testi());
                    Foto("pc-12-guida");
                    yield return Tasto(Key.F);
                    yield return Attendi(() => _q.G.InCorso);
                    yield return Tasto(Key.P);
                    yield return Attendi(() => !_q.G.InCorso);
                }

                public IEnumerator Gioca()
                {
                    yield return new WaitForSeconds(0.5f);
                    Foto("pc-01-ingresso");
                    yield return SulPannello("Prova senza codice (sviluppo)");
                    yield return Attendi(() => Testi().Contains("Sessione trovata"));
                    _q._p.Gestore = Object.FindFirstObjectByType<GestoreScenario>();
                    yield return Tasto(Key.Digit2);
                    Assert.AreEqual(_q.G.Scenario.Situazioni[1].Id, _q.G.Situazione.Id, "Il tasto 2 sceglie il secondo incendio");
                    if (!_q.ConNaspo) yield return Tasto(Key.Digit1);
                    yield return SulPannello("Inizia");
                    yield return _q._p.AttendiInizio();

                    // Si cammina davvero.
                    var da = Testa;
                    yield return Tasto(Key.W, 1.5f);
                    Assert.Greater(Vector3.ProjectOnPlane(Testa - da, Vector3.up).magnitude, 1.5f, "W fa camminare");
                    Assert.AreEqual(1.65f, Testa.y - Giocatore.Attuale.transform.position.y, 0.1f);
                    Foto("pc-02-cammina");

                    foreach (var x in Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).Where(x => x.Presente).OrderBy(x => x.Chiave).ToArray())
                    {
                        var via = 0;
                        foreach (var pezzo in x.Pezzi)
                        {
                            _q.Davanti(x.transform.position, 1.7f);
                            var qui = Testa;
                            for (var prova = 0; prova < 3 && !pezzo.InMano; prova++) yield return ClicSu(pezzo.Centro);
                            Assert.IsTrue(pezzo.InMano, $"{x.name}: {pezzo.name} non si prende da {qui}, è in {pezzo.Centro}");
                            yield return new WaitForSeconds(0.2f);
                            if (via == 0) Foto("pc-03-" + x.Chiave);
                            // Un passo indietro, di lato, e lo si lascia.
                            _pc.Guarda(qui + Quaternion.Euler(0, via++ % 2 == 0 ? 100 : -100, 0) * Vector3.ProjectOnPlane(x.transform.position - qui, Vector3.up).normalized * 2 + Vector3.down);
                            yield return new WaitForSeconds(0.3f);
                            for (var prova = 0; prova < 3 && pezzo.InMano; prova++) yield return Clic();
                            yield return new WaitForSeconds(0.3f);
                        }
                        Assert.IsFalse(x.Presente, x.name + " doveva risolversi: " + string.Join(", ", x.Pezzi.Select(p => $"{p.name} {p.Spostato:0.00}")));
                    }
                    Time.timeScale = 3;
                    yield return Attendi(() => _q.G.FuocoAcceso, 60);
                    Time.timeScale = 1;

                    var allarme = Object.FindObjectsByType<PulsanteAllarme>(FindObjectsSortMode.None).OrderBy(b => Vector3.Distance(b.transform.position, _q.Fuoco)).First();
                    _q.Davanti(allarme.transform.position - Vector3.up * 1.35f, 1.4f, 1.35f);
                    yield return ClicSu(Centro(allarme));
                    Assert.IsTrue(Fatto("dare-allarme"), "Clic sul pulsante d'allarme");

                    yield return Tasto(Key.T);
                    yield return new WaitForSeconds(0.4f);
                    foreach (var c in "115") yield return SulTelefono(c.ToString());
                    Foto("pc-04-telefono");
                    yield return SulTelefono("Chiama");
                    Assert.IsTrue(Telefono.InLinea, "Il 115 risponde. Testi: " + Testi());
                    foreach (var o in _q.G.Scenario.Scelte.First(s => s.Id == Vr.Telefono.Chiamata).Opzioni.Take(6).ToArray()) yield return SulTelefono(o.Etichetta);
                    yield return Attendi(() => Fatto("chiamare-soccorsi"));
                    yield return new WaitForSeconds(0.3f);
                    Assert.IsFalse(_pc.InMano, "Il telefono torna alla cintura");

                    var quadro = Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None).First(x => x.Sigla == (_q.Punto("quadro") ?? "QG"));
                    _q.Davanti(new Vector3(quadro.transform.position.x, 0, quadro.transform.position.z), 1.4f, 1.4f);
                    yield return ClicSu(Centro(quadro.GetComponentInChildren<Azionabile>()));
                    yield return new WaitForSeconds(0.8f);
                    Assert.IsTrue(quadro.Aperto, "Clic apre lo sportello");
                    yield return ClicSu(Centro(quadro.GetComponentInChildren<Azionabile>()));
                    Assert.IsFalse(_q.G.Stato("tensione"), "Secondo clic abbassa la leva");
                    Foto("pc-05-quadro");

                    if (_q.ConNaspo) yield return Naspo();
                    else yield return Estintore();
                    yield return DopoIlFuoco();
                }

                IEnumerator Estintore()
                {
                    var estintore = GameObject.Find("Estintore_Polvere " + _q.Punto("estintori"));
                    _q.Davanti(estintore.transform.position, 1.6f);
                    yield return ClicSu(Centro(estintore.GetComponent<PresaVicina>()));
                    Assert.IsTrue(_pc.InMano, "Clic prende l'estintore");
                    yield return Tasto(Key.R);
                    yield return new WaitForSeconds(0.2f);
                    Assert.IsTrue(Fatto("preparare-mezzo"), "R toglie la sicura");
                    _q.Davanti(_q.Fuoco, 3.6f, 0.1f, true);
                    _pc.Guarda(_q.Fuoco + Vector3.up * 0.1f);
                    var limite = Time.realtimeSinceStartup + 15;
                    InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Right));
                    yield return new WaitForSeconds(1);
                    Foto("pc-06-getto");
                    while (_q.G.FuocoAcceso && Time.realtimeSinceStartup < limite) yield return null;
                    InputSystem.QueueStateEvent(_mouse, new MouseState());
                    yield return null;
                    Assert.IsFalse(_q.G.FuocoAcceso, $"Fuoco {_q.M.Fuoco:0.00}, getto su {Erogatore.Attivo?.Bersaglio ?? "niente"}");
                    yield return Clic();
                    yield return null;
                    _q.Davanti(_q.Fuoco, 2.6f);
                    _pc.Guarda(_q.Fuoco);
                    yield return Attendi(() => Fatto("verificare-spegnimento"), 12);
                    if (_pc.InMano) yield return Clic();
                }

                /// <summary>Lancia, valvola e poi si cammina davvero fino al fuoco, con il tubo dietro.</summary>
                IEnumerator Naspo()
                {
                    var n = GameObject.Find("Naspo " + _q.Punto("naspo")).GetComponent<NaspoVr>();
                    _q.Davanti(new Vector3(n.transform.position.x, 0, n.transform.position.z), 1.5f, 1.2f);
                    for (var i = 0; i < 3 && !n.InMano; i++)
                    {
                        yield return ClicSu(n.GetComponentInChildren<PresaVicina>().attachTransform.position);
                        yield return new WaitForSeconds(0.5f);
                    }
                    Assert.IsTrue(n.InMano, "Clic prende la lancia");
                    for (var i = 0; i < 3 && !n.ValvolaAperta; i++)
                    {
                        yield return ClicSu(n.Valvola.position);
                        yield return new WaitForSeconds(0.4f);
                    }
                    Assert.IsTrue(n.ValvolaAperta, "Clic apre la valvola");
                    Foto("pc-05-naspo");
                    var fuoco = new Vector3(_q.Fuoco.x, 0, _q.Fuoco.z);
                    var angoli = new Vector3[64];
                    var qui = Giocatore.Attuale.transform.position;
                    var quanti = Object.FindFirstObjectByType<PercorsiFuga>().Cerca(new Vector3(Testa.x, 0, Testa.z), fuoco, angoli);
                    Assert.Greater(quanti, 1, "Dal naspo si arriva al fuoco");
                    var arrivati = false;
                    for (var i = 1; i < quanti && !arrivati; i++)
                    {
                        var fino = Time.time + 20;
                        while (!arrivati && Time.time < fino)
                        {
                            qui = new Vector3(Testa.x, 0, Testa.z);
                            if (Vector3.Distance(qui, angoli[i]) < 0.35f) break;
                            _pc.Guarda(new Vector3(angoli[i].x, Testa.y, angoli[i].z));
                            InputSystem.QueueStateEvent(_tasti, new KeyboardState(Key.W));
                            yield return null;
                            arrivati = Vector3.Distance(qui, fuoco) < 5.2f && GettoLibero(Testa, _q.Fuoco);
                        }
                    }
                    InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                    yield return null;
                    Assert.IsTrue(arrivati, $"A piedi si arriva a tiro: fermo a {qui}, fuoco {fuoco}");
                    Assert.IsTrue(n.InMano, $"Il tubo arriva ({n.Srotolato:0} m)");
                    _pc.Guarda(_q.Fuoco + Vector3.up * 0.1f);
                    InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Right));
                    yield return new WaitForSeconds(1);
                    Foto("pc-06-getto-naspo");
                    var limite = Time.realtimeSinceStartup + 20;
                    while (_q.G.FuocoAcceso && Time.realtimeSinceStartup < limite) yield return null;
                    InputSystem.QueueStateEvent(_mouse, new MouseState());
                    yield return null;
                    Assert.IsFalse(_q.G.FuocoAcceso, $"Fuoco {_q.M.Fuoco:0.00}, getto su {Erogatore.Attivo?.Bersaglio ?? "niente"}");
                    yield return Clic();
                    _q.Davanti(_q.Fuoco, 3);
                    _pc.Guarda(_q.Fuoco);
                    yield return Attendi(() => Fatto("verificare-spegnimento"), 12);
                    if (_pc.InMano) yield return Clic();
                }

                IEnumerator DopoIlFuoco()
                {
                    _q.Davanti(_q.Collega.transform.position, 1.2f, 1.3f);
                    yield return ClicSu(_q.Collega.transform.position + Vector3.up * 1.2f);
                    yield return new WaitForSeconds(1.5f);
                    Assert.IsTrue(_q.Collega.Calmo, "Clic sul collega lo tocca sulla spalla");
                    _pc.Guarda(_q.Collega.transform.position + Vector3.up * 1.2f);
                    Foto("pc-07-collega");
                    yield return _q.Esci();

                    var tabellone = Object.FindFirstObjectByType<Tabellone>();
                    Vai(tabellone.transform.position.x + 0.2f, tabellone.transform.position.z - 1.4f, Vector3.forward);
                    yield return null;
                    foreach (var riga in tabellone.Righe.Where(Tabellone.Presente)) yield return ClicSu(Centro(riga.sensore));
                    Assert.IsTrue(Fatto("fare-appello"), "Clic sulle righe del tabellone");
                    Foto("pc-08-appello");

                    var raccolta = Object.FindFirstObjectByType<PuntoRaccolta>();
                    yield return ClicSu(raccolta.Planimetria.Centro);
                    Assert.IsTrue(raccolta.Planimetria.InMano, "Clic stacca la planimetria");
                    Time.timeScale = 3;
                    yield return Attendi(() => raccolta.Arrivati && Vector3.ProjectOnPlane(raccolta.Mano.position - Testa, Vector3.up).magnitude < 1.6f, 40);
                    Time.timeScale = 1;
                    _pc.Guarda(raccolta.Mano.position);
                    Foto("pc-09-caposquadra");
                    yield return Clic();
                    yield return new WaitForSeconds(0.8f);
                    Assert.IsFalse(_q.G.InCorso, "Consegnata la planimetria la partita finisce");
                    Assert.AreEqual(0, _q.M.Errori, string.Join(", ", _q.G.Scenario.Errori.Where(e => _q.G.HaCommesso(e.Codice)).Select(e => e.Codice)));
                    yield return new WaitForSeconds(1);
                    Foto("pc-10-scheda");
                    yield return SulPannello("Avanti");
                    yield return new WaitForSeconds(0.3f);
                    Foto("pc-11-scheda");
                }
            }
        }
    }

    public class DalPcTests : ProvaInScena
    {
        /// <summary>Tutti i gesti riescono con mouse e tastiera, senza visore.</summary>
        [UnityEngine.TestTools.UnityTest]
        public IEnumerator SiGiocaConMouseETastiera([Values("banco-1", "etichette-corsia", "uscita-sud")] string variante)
        {
            var p = new Partita(this, variante);
            using (var pc = new Partita.Pc(p)) yield return pc.Gioca();
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RNF16_PInterrompeEFSalta()
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1"))) yield return pc.Interrompi();
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF11_IlCodiceSiScriveDallaTastiera()
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1"))) yield return pc.Codice(ServerFinto.Codice);
            Assert.AreEqual(1, Server.Abbinamenti, Testi());
        }
    }
}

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
                readonly Keyboard _tasti = InputSystem.AddDevice<Keyboard>();
                readonly Mouse _mouse = InputSystem.AddDevice<Mouse>();
                readonly InputSettings.EditorInputBehaviorInPlayMode _prima = InputSystem.settings.editorInputBehaviorInPlayMode;
                readonly InputSettings.BackgroundBehavior _sfondo = InputSystem.settings.backgroundBehavior;
                readonly ComandiPc _pc;

                public Pc(Partita q)
                {
                    _q = q;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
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
                    yield return SulPannello("Entra in una sessione");
                    yield return Attendi(() => Testi().Contains("Inserisci il codice"));
                    yield return Tasto(Key.Digit7);
                    yield return Tasto(Key.Backspace);
                    foreach (var c in codice) yield return Tasto(c == '0' ? Key.Digit0 : Key.Digit1 + (c - '1'));
                    yield return Attendi(() => !Testi().Contains("Inserisci il codice"));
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
                    yield return Tasto(Key.Digit1);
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
        public IEnumerator SiGiocaConMouseETastiera([Values("banco-1", "etichette-corsia")] string variante)
        {
            var p = new Partita(this, variante);
            using (var pc = new Partita.Pc(p)) yield return pc.Gioca();
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF11_IlCodiceSiScriveDallaTastiera()
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1"))) yield return pc.Codice(ServerFinto.Codice);
            Assert.AreEqual(1, Server.Abbinamenti, Testi());
        }
    }
}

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

                /// <summary>Risponde il vero a tutte le domande dell'operatore.</summary>
                IEnumerator Rispondi()
                {
                    for (var i = 0; i < 6; i++)
                    {
                        yield return Attendi(() => Telefono.Chiede != null);
                        yield return SulTelefono(_q.Vera(Telefono));
                        yield return new WaitForSeconds(0.2f);
                    }
                }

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
                    yield return Attendi(() => _q.G.InPausa);
                    Foto("pc-12-guida");
                    yield return Tasto(Key.P);
                    yield return Attendi(() => !_q.G.InCorso);
                    // Interrotta con la scheda aperta: ripetendo, la prima scheda torna davanti a chi gioca.
                    yield return new WaitForSeconds(0.5f);
                    yield return SulPannello("Ripeti con la guida");
                    yield return Attendi(() => _q.G.InPausa);
                    yield return new WaitForSeconds(0.5f);
                    Assert.Less(Vector3.Distance(Object.FindFirstObjectByType<Pannello>().transform.position, Testa), 2, "La scheda è davanti a chi gioca");
                    yield return SulPannello("Inizia");
                    yield return Attendi(() => !_q.G.InPausa && Giocatore.Attuale.PuoMuoversi);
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
                            _q.Davanti(x.Sigla == "PT2" ? new Vector3(pezzo.Centro.x, 0, x.transform.position.z) : x.transform.position, 1.7f);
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
                    yield return Rispondi();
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

                /// <summary>
                /// Chi non conosce la mappa: legge solo il cartello e va dove portano le frecce a terra, con i tasti. Se le frecce
                /// mancano o non portano all'oggetto, la prova si ferma e dice dove.
                /// </summary>
                public IEnumerator SegueLaGuida(bool lascia = false)
                {
                    yield return new WaitForSeconds(0.5f);
                    yield return _q.Apri();
                    yield return Attendi(() => _q.G.InCorso);
                    var guida = Object.FindFirstObjectByType<GuidaScena>();
                    var raccolta = Object.FindFirstObjectByType<PuntoRaccolta>();
                    var frecce = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "Freccia" && t.childCount > 0).ToArray();
                    var limite = Time.realtimeSinceStartup + (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("QZ_VIDEO")) ? 700 : 3000); // le riprese vanno più lente
                    var visti = new System.Collections.Generic.List<string>();
                    var angoli = new Vector3[64];
                    var ultimo = "";
                    var diario = 0f;
                    var urti = 0;
                    float dal = Time.time, senza = 0;
                    var fermoDa = Time.time;
                    var dovEra = Testa;
                    string Dove() => $"cartello «{ultimo}» in {Testa}, oggetto {(guida.Oggetto != null ? guida.Oggetto.name + " " + guida.Oggetto.position : "nessuno")}, collega {_q.Collega.transform.position} calmo {_q.Collega.Calmo}, getto {Getto()}, visti: {string.Join(", ", visti)}";
                    string Getto() => Erogatore.Attivo == null ? "chiuso" : $"{Erogatore.Attivo.Bersaglio} a {Erogatore.Attivo.Distanza:0.0} m, arriva in {Erogatore.Attivo.PuntoColpito}, sosta {guida.Sosta}, troppo esteso {Incendio.Logica?.Generalizzato}";
                    while (_q.G.InCorso)
                    {
                        Assert.Less(Time.realtimeSinceStartup, limite, "Tempo finito: " + Dove());
                        if (Time.realtimeSinceStartup > diario)
                        {
                            diario = Time.realtimeSinceStartup + 6;
                            Debug.Log($"NOVIZIO {_q._variante} grado {_q.G.Guida.Grado} frecce {frecce.Count(t => t.gameObject.activeInHierarchy)} fermo {Time.time - fermoDa:0} {Dove()} DAVANTI " + Davanti());
                        }
                        // Le schede si chiudono da sole; il novizio chiede aiuto finché non vede le frecce, mai «Fallo per me».
                        if (_q.G.Guida.Pulsante != null && _q.G.Guida.Grado != QuestZero.Scenario.GradoAiuto.Strada) _q.G.Guida.ChiediAiuto();
                        var c = _q.G.Cartello;
                        if (c == null) { yield return null; continue; }
                        if (c.Id != ultimo)
                        {
                            ultimo = c.Id;
                            visti.Add(c.Id);
                            dal = fermoDa = Time.time;
                            yield return new WaitForSeconds(0.8f);
                            Foto($"novizio-{_q._variante}-{visti.Count:00}-{c.Id}");
                            continue;
                        }
                        Assert.Less(Time.time - dal, 150, "Fermo troppo a lungo: " + Dove());
                        if (c.Id == "liquido-proiettato") // «fai qualche passo indietro»
                        {
                            _pc.Guarda(_q.Fuoco);
                            yield return Tasto(Key.S, 1.2f);
                            continue;
                        }
                        var o = guida.Oggetto;
                        var fuoco = c.Evidenzia is "base-fuoco" or "punto-spento";
                        var piano = o == null ? 99 : Vector3.ProjectOnPlane(o.position - Testa, Vector3.up).magnitude;
                        var pezzo = Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).FirstOrDefault(x => x.Presente && x.Chiave == c.Evidenzia)?.Pezzi
                            .FirstOrDefault(p => o != null && p.transform == o);
                        if (pezzo != null) piano = Vector3.ProjectOnPlane(pezzo.Centro - Testa, Vector3.up).magnitude;
                        if (lascia && c.Id == "spruzza" && _pc.InMano)
                        {
                            lascia = false;
                            yield return Tasto(Key.G);
                            yield return new WaitForSeconds(1);
                            Assert.IsFalse(_pc.InMano);
                            Assert.AreNotEqual(FuocoVr.Attuale.transform, guida.Oggetto, "La guida indica il mezzo a terra, non il fuoco");
                            Foto($"novizio-{_q._variante}-mezzo-a-terra", guida.Oggetto.position);
                            continue;
                        }
                        // Il mezzo è caduto: la guida indica quello, prima del fuoco.
                        if (c.Id == "spruzza" && !_pc.InMano && o != null && FuocoVr.Attuale != null && o != FuocoVr.Attuale.transform)
                        {
                            fuoco = false;
                            if (piano < 1.7f)
                            {
                                Debug.Log($"NOVIZIO riprende {o.name}");
                                InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                                yield return null;
                                yield return ClicSu(o.GetComponentInChildren<Collider>().bounds.center);
                                yield return new WaitForSeconds(0.5f);
                                continue;
                            }
                        }
                        if (c.Evidenzia is "telefono" or "spina" || c.Evidenzia != "uscita" && piano < (c.Evidenzia == "tabellone" ? 1.9f : 1.7f) || fuoco && piano < 6 && GettoLibero(Testa, _q.Fuoco))
                        {
                            InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                            yield return null;
                            yield return Gesto(c, o, pezzo, raccolta, guida);
                            fermoDa = Time.time;
                            continue;
                        }
                        // Dove portano le frecce.
                        var piedi = new Vector3(Testa.x, Giocatore.Attuale.transform.position.y, Testa.z);
                        var accese = frecce.Where(t => t.gameObject.activeInHierarchy && Mathf.Abs(t.position.y - piedi.y) < 1.5f).OrderBy(t => Vector3.Distance(t.position, piedi)).ToArray();
                        Vector3 meta;
                        if (accese.Length > 0)
                        {
                            senza = 0;
                            // Dalla freccia sotto i piedi alla successiva; se si è lontani, alla prima che si vede.
                            var qui = System.Array.FindLastIndex(frecce, t => accese.Contains(t) && Vector3.Distance(t.position, piedi) < 1.3f);
                            var poi = qui >= 0 ? frecce.Skip(qui + 1).FirstOrDefault(accese.Contains)
                                : accese.FirstOrDefault(t => !Physics.Linecast(Testa, t.position + Vector3.up * 0.3f, ~0, QueryTriggerInteraction.Ignore)) ?? accese[0];
                            meta = poi != null ? poi.position : c.Evidenzia != "uscita" && o != null ? (pezzo != null ? pezzo.Centro : o.position) : frecce[qui].position + frecce[qui].forward * 1.8f;
                            // Gli spigoli si girano, non ci si sbatte contro.
                            var n = Object.FindFirstObjectByType<PercorsiFuga>().Cerca(piedi, new Vector3(meta.x, piedi.y, meta.z), angoli);
                            for (var i = 1; i < n; i++)
                                if (Vector3.Distance(angoli[i], piedi) > 0.35f) { meta = angoli[i]; break; }
                        }
                        else if (c.Evidenzia == "uscita" && Porta(piedi) is Transform porta)
                        {
                            // Le frecce finiscono a un metro dalla porta: si attraversa la soglia.
                            senza = 0;
                            meta = porta.position + porta.forward * 2;
                        }
                        // Vicino al fuoco le frecce finiscono e a terra c'è il cerchio di dove fermarsi.
                        else if (fuoco && guida.Sosta != Vector3.zero && Vector3.ProjectOnPlane(guida.Sosta - Testa, Vector3.up).magnitude is > 0.4f and < 4.5f) meta = guida.Sosta;
                        else if (o != null && piano < 4.5f) meta = pezzo != null ? pezzo.Centro : o.position;
                        else
                        {
                            senza += Time.deltaTime;
                            Assert.Less(senza, 6, "Nessuna freccia: " + Dove());
                            InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                            yield return null;
                            continue;
                        }
                        _pc.Guarda(new Vector3(meta.x, Testa.y, meta.z));
                        InputSystem.QueueStateEvent(_tasti, new KeyboardState(Key.W, Key.LeftShift));
                        if (Vector3.Distance(Testa, dovEra) > 0.4f)
                        {
                            dovEra = Testa;
                            fermoDa = Time.time;
                        }
                        else if (Time.time - fermoDa > 2)
                        {
                            // Davanti a qualcosa: una porta si apre con un clic, altrimenti si gira attorno di un passo.
                            Debug.Log($"NOVIZIO urto {urti} in {Testa}, va verso {meta}, addosso: " + string.Join(", ", Physics.OverlapCapsule(piedi + Vector3.up * 0.1f, piedi + Vector3.up * 1.6f, 0.45f, ~0, QueryTriggerInteraction.Ignore)
                                .Where(x => !x.transform.IsChildOf(Giocatore.Attuale.transform)).Select(x => $"{x.transform.parent?.name}/{x.name} ignorato {Physics.GetIgnoreCollision(Giocatore.Attuale.GetComponentInChildren<CharacterController>(), x)} {x.bounds.center:0.00} {x.bounds.size:0.00}")));
                            InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                            yield return Clic();
                            yield return new WaitForSeconds(1.2f);
                            yield return Tasto(urti / 2 % 2 == 0 ? Key.A : Key.D, 0.35f + 0.3f * (urti++ % 4)); // anche attorno a uno scatolone lasciato in mezzo
                            fermoDa = Time.time;
                        }
                        yield return null;
                    }
                    Foto($"novizio-{_q._variante}-fine");
                    Assert.IsTrue(Fatto("raggiungere-uscita") && Fatto("informare-vigili-del-fuoco"), "Non è arrivato in fondo: " + Dove());
                    Debug.Log("Novizio " + _q._variante + ": " + string.Join(", ", visti));
                }

                /// <summary>Da ogni uscita di sicurezza si esce a piedi: clic sulla porta, anche standole addosso, e avanti.</summary>
                public IEnumerator EsceDaTutte()
                {
                    yield return _q.Apri();
                    var fermi = new System.Collections.Generic.List<string>(); // U5 all'inizio è ostruita dai rifiuti del giro
                    foreach (var u in GameObject.Find("Uscite dello scenario").transform.Cast<Transform>().ToArray())
                        foreach (var metri in new[] { 1.5f, 0.05f })
                        {
                            Vai(u.position.x - u.forward.x * metri, u.position.z - u.forward.z * metri, u.forward);
                            yield return new WaitForSeconds(0.5f);
                            // Come chi non sa: cammina contro la porta, poi clic, poi avanti.
                            if (metri < 1) yield return Tasto(Key.W, 0.8f);
                            var a = Testa;
                            var mira = new Ray(a, Giocatore.Attuale.Testa.forward);
                            var davanti = string.Join(", ", Physics.SphereCastAll(mira, 0.09f, 2.8f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance).Take(6).Select(h => $"{h.collider.transform.parent?.name}/{h.collider.name} {h.distance:0.00}{(h.collider.isTrigger ? " t" : "")}"));
                            yield return Clic();
                            yield return new WaitForSeconds(1.6f);
                            yield return Tasto(Key.W, 2);
                            var fuori = Vector3.Dot(Testa - u.position, u.forward);
                            Foto($"uscita-{u.name}-{(metri < 1 ? "addosso" : "lontano")}");
                            Debug.Log($"USCITA {u.name} da {metri}: arrivato a {fuori:0.00} m oltre, in {Testa}; davanti: {davanti}");
                            if (fuori < 0.8f && u.name != "U5") fermi.Add($"{u.name} da {metri}: {fuori:0.00}, davanti {davanti}");
                        }
                    Assert.IsEmpty(fermi, string.Join("\n", fermi));
                }

                /// <summary>Con la guida: il primo clic avvisa e basta, dopo tre secondi la porta si apre e si esce.</summary>
                public IEnumerator EsceDa(string sigla, bool addosso)
                {
                    yield return _q.Apri();
                    yield return _q.Giro();
                    yield return Attendi(() => _q.G.FuocoAcceso && !_q.G.InPausa && Giocatore.Attuale.PuoMuoversi, 60);
                    var u = GameObject.Find("Uscite dello scenario").transform.Find(sigla);
                    var metri = addosso ? 0.05f : 1.5f;
                    Vai(u.position.x - u.forward.x * metri, u.position.z - u.forward.z * metri, u.forward);
                    yield return new WaitForSeconds(1.5f);
                    if (addosso) yield return Tasto(Key.W, 0.8f);
                    yield return Clic();
                    yield return new WaitForSeconds(0.5f);
                    Assert.IsNotNull(_q.G.Cartello, "La porta avvisa: " + Davanti());
                    yield return new WaitForSeconds(3.2f);
                    yield return Clic();
                    yield return new WaitForSeconds(1.6f);
                    var porta = Davanti();
                    yield return Tasto(Key.W, 2);
                    Assert.IsTrue(Vector3.Dot(Testa - u.position, u.forward) > 0.8f || _q.G.Motore.Completato("raggiungere-uscita"), $"Non si esce: {Testa} {porta}");
                }

                static string Davanti()
                {
                    var ambiente = Object.FindFirstObjectByType<AmbienteMagazzino>();
                    var porta = ambiente.oggetti.Where(o => o.movimenti.Length > 0 && o.movimenti[0].parte != null).OrderBy(o => Vector3.Distance(o.movimenti[0].parte.position, Testa)).First();
                    var t = Giocatore.Attuale.Testa;
                    var colpi = Physics.SphereCastAll(t.position, 0.09f, t.forward, 1.5f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance);
                    return $"{porta.nome} aperta {porta.Aperto} {porta.Progresso:0.0} a {Vector3.Distance(porta.movimenti[0].parte.position, Testa):0.0}; verso {t.forward}: " +
                        string.Join(", ", colpi.Select(h => $"{h.collider.transform.parent?.name}/{h.collider.name} {h.distance:0.00}{(h.collider.isTrigger ? " t" : "")}"));
                }

                static Transform Porta(Vector3 piedi) => GameObject.Find("Uscite dello scenario").transform.Cast<Transform>()
                    .OrderBy(u => Vector3.Distance(u.position, piedi)).FirstOrDefault(u => Vector3.Distance(u.position, piedi) < 2.2f);

                IEnumerator Gesto(QuestZero.Scenario.Cartello c, Transform o, PezzoMobile pezzo, PuntoRaccolta raccolta, GuidaScena guida)
                {
                    switch (c.Id)
                    {
                        case "stacca-spina": case "sposta-rifiuti": case "libera-porta": case "libera-estintore":
                            if (pezzo == null) break;
                            for (var i = 0; i < 3 && !pezzo.InMano; i++) yield return ClicSu(pezzo.Centro);
                            if (!pezzo.InMano)
                            {
                                yield return Tasto(Key.A, 0.3f);
                                break;
                            }
                            // Portato indietro da dove si è venuti, e lasciato.
                            var via = Testa + Vector3.ProjectOnPlane(Testa - pezzo.Centro, Vector3.up).normalized * 3;
                            _pc.Guarda(via);
                            yield return Tasto(Key.W, 1.3f);
                            _pc.Guarda(Testa + (via - Testa).normalized * 2 + Vector3.down);
                            yield return new WaitForSeconds(0.3f);
                            yield return Tasto(Key.G);
                            yield return new WaitForSeconds(0.4f);
                            break;
                        case "componi-numero":
                            if (!_pc.InMano) yield return Tasto(Key.T);
                            yield return new WaitForSeconds(0.4f);
                            foreach (var n in "115") yield return SulTelefono(n.ToString());
                            yield return SulTelefono("Chiama");
                            break;
                        case "dai-informazioni":
                            yield return Rispondi();
                            yield return new WaitForSeconds(5);
                            break;
                        case "togli-sicura":
                            if (c.Evidenzia == "valvola") yield return ClicSu(o.position);
                            else yield return Tasto(Key.R);
                            yield return new WaitForSeconds(0.4f);
                            break;
                        case "spruzza":
                            // Al cerchio si va dritti solo se in mezzo non c'è il fuoco: altrimenti si spruzza da qui, il getto arriva.
                            var verso = Vector3.ProjectOnPlane(guida.Sosta - Testa, Vector3.up);
                            var alFuoco = Vector3.ProjectOnPlane(_q.Fuoco - Testa, Vector3.up);
                            var passa = Vector3.Distance(alFuoco, verso.normalized * Mathf.Clamp(Vector3.Dot(alFuoco, verso.normalized), 0, verso.magnitude)) > 1.8f;
                            for (var fine = Time.time + 4; passa && Time.time < fine && Vector3.ProjectOnPlane(guida.Sosta - Testa, Vector3.up).magnitude > 0.5f;)
                            {
                                _pc.Guarda(new Vector3(guida.Sosta.x, Testa.y, guida.Sosta.z));
                                InputSystem.QueueStateEvent(_tasti, new KeyboardState(Key.W));
                                yield return null;
                            }
                            InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                            yield return null;
                            _pc.Guarda(_q.Fuoco + Vector3.up * 0.1f);
                            InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Left));
                            for (var fine = Time.time + 12; Time.time < fine && _q.G.FuocoAcceso;) yield return null;
                            InputSystem.QueueStateEvent(_mouse, new MouseState());
                            yield return null;
                            break;
                        case "guarda-braci":
                            _pc.Guarda(_q.Fuoco);
                            yield return new WaitForSeconds(1);
                            if (_pc.InMano) yield return Tasto(Key.G);
                            break;
                        case "tocca-spalla":
                            yield return ClicSu(_q.Collega.transform.position + Vector3.up * 1.2f);
                            yield return new WaitForSeconds(1.5f);
                            break;
                        case "segna-presenti":
                            foreach (var riga in Object.FindFirstObjectByType<Tabellone>().Righe.Where(Tabellone.Presente).ToArray()) yield return ClicSu(Centro(riga.sensore));
                            yield return new WaitForSeconds(0.5f);
                            break;
                        default: // pulsante, leva, estintore, naspo, porta, planimetria, caposquadra
                            var presa = o == null ? null : o.GetComponentInChildren<PresaVicina>();
                            yield return ClicSu(c.Evidenzia == "caposquadra" ? o.position : c.Evidenzia == "planimetria" ? raccolta.Planimetria.Centro
                                : presa != null && presa.attachTransform != null && c.Mezzo == "naspo" ? presa.attachTransform.position
                                : o.GetComponentInChildren<Azionabile>() is Azionabile az ? Centro(az) : Centro(o));
                            yield return new WaitForSeconds(0.9f);
                            break;
                    }
                }

                /// <summary>Dagli ingressi si passa camminando davvero, prima e dopo che è scoppiato l'incendio (RF-2).</summary>
                public IEnumerator Ingressi()
                {
                    yield return new WaitForSeconds(0.5f);
                    var fermi = new System.Collections.Generic.List<string>();
                    if (_q._guidata)
                    {
                        yield return _q.Apri();
                        yield return Attendi(() => _q.G.InCorso && !_q.G.InPausa && Giocatore.Attuale.PuoMuoversi);
                        yield return Passa("prima", fermi);
                    }
                    else
                    {
                        yield return SulPannello("Prova senza codice (sviluppo)");
                        yield return Attendi(() => Testi().Contains("Sessione trovata"));
                        _q._p.Gestore = Object.FindFirstObjectByType<GestoreScenario>();
                        yield return new WaitForSeconds(0.6f);
                        yield return SulPannello("Inizia");
                        yield return _q._p.AttendiInizio();
                    }
                    yield return _q.Giro();
                    yield return Attendi(() => _q.G.FuocoAcceso && !_q.G.InPausa && Giocatore.Attuale.PuoMuoversi, 60);
                    yield return new WaitForSeconds(4);
                    Object.FindFirstObjectByType<AmbienteMagazzino>().Cambiata += (n, su) => Debug.Log($"PORTA {n} {su} da {Testa}\n{System.Environment.StackTrace}");
                    yield return Passa("dopo", fermi);
                    // Ciò che si ha in mano non deve mai fermare chi cammina.
                    foreach (var e in Object.FindObjectsByType<EstintoreVr>(FindObjectsSortMode.None).GroupBy(x => x.Agente).Select(g => g.First()).ToArray())
                    {
                        _pc.Impugna(e.GetComponent<PresaVicina>());
                        yield return null;
                        Assert.IsTrue(_pc.InMano, "Non ha preso " + e.name);
                        yield return null;
                        Foto("mano-" + e.Agente);
                        yield return Passa("con " + e.Agente, fermi);
                        // Lasciato a terra si riprende con un clic, da in piedi.
                        _pc.Lascia();
                        yield return new WaitForSeconds(1.5f);
                        var forma = e.GetComponent<Collider>();
                        yield return ClicSu(forma.bounds.center);
                        yield return new WaitForSeconds(0.3f);
                        Foto("ripreso-" + e.Agente);
                        if (!_pc.InMano) fermi.Add($"{_q._variante}: {e.name} a terra in {forma.bounds.center} non si riprende da {Testa}");
                        _pc.Lascia();
                        yield return null;
                    }
                    foreach (var pezzo in Object.FindObjectsByType<PezzoMobile>(FindObjectsSortMode.None).Where(x => x.GetComponent<PresaVicina>().isActiveAndEnabled).GroupBy(x => x.name).Select(g => g.First()).ToArray())
                    {
                        _pc.Impugna(pezzo.GetComponent<PresaVicina>());
                        yield return null;
                        yield return null;
                        Foto("mano-" + pezzo.name.Replace(' ', '-'));
                        yield return Passa("con " + pezzo.name, fermi);
                        _pc.Lascia();
                        yield return null;
                        // Lasciato in giro non chiude il passaggio, nemmeno dopo essersi allontanati; rimesso a posto sì.
                        var corpo = Giocatore.Attuale.GetComponentInChildren<CharacterController>();
                        var solido = pezzo.GetComponentsInChildren<Collider>().First(x => x.enabled);
                        Vai(18, -12.6f, Vector3.back);
                        yield return new WaitForSeconds(1.5f);
                        if (!Physics.GetIgnoreCollision(corpo, solido)) fermi.Add($"{_q._variante}: {pezzo.name} lasciato a terra blocca chi cammina");
                        pezzo.Rimetti();
                        if (Physics.GetIgnoreCollision(corpo, solido)) fermi.Add($"{_q._variante}: {pezzo.name} al suo posto non ingombra");
                        yield return null;
                    }
                    foreach (var n in Object.FindObjectsByType<NaspoVr>(FindObjectsSortMode.None).Take(1))
                    {
                        _pc.Impugna(n.GetComponentInChildren<PresaVicina>());
                        yield return null;
                        Foto("mano-naspo");
                        _pc.Lascia();
                    }
                    _pc.PrendiTelefono();
                    yield return new WaitForSeconds(0.3f);
                    Foto("mano-telefono");
                    _pc.PrendiTelefono();
                    Assert.IsEmpty(fermi, string.Join("\n", fermi));
                }

                /// <summary>Il collega visto di fronte, di lato e di spalle mentre segue, svolta e sale le scale.</summary>
                public IEnumerator Cammina()
                {
                    yield return _q.Apri();
                    yield return _q.Giro();
                    yield return Attendi(() => _q.G.FuocoAcceso, 60);
                    var c = _q.Collega;
                    c.transform.position = new Vector3(18, 0, -12.6f);
                    c.Calma();
                    var n = 0;
                    foreach (var (x, z) in new[] { (24f, -12.6f), (24f, -15.5f), (18f, -12.6f) })
                    {
                        Vai(x, z, Vector3.back);
                        yield return new WaitForSeconds(1.1f);
                        for (var i = 0; i < 3; i++)
                        {
                            var p = c.transform.position;
                            yield return new WaitForSeconds(0.27f);
                            var ossa = Object.FindObjectsByType<Figura>(FindObjectsSortMode.None).OrderBy(f => Vector3.Distance(f.transform.position, c.transform.position)).First();
                            var su = ossa.Osso(HumanBodyBones.Head).position - ossa.Osso(HumanBodyBones.Hips).position;
                            Debug.Log($"COLLEGA {n} stato {ossa.Stato} verso {(c.transform.position - p).normalized} fronte {c.transform.forward} busto {su.normalized} pendenza {Vector3.Angle(su, Vector3.up):0} spalle {(ossa.Osso(HumanBodyBones.RightUpperArm).position - ossa.Osso(HumanBodyBones.LeftUpperArm).position).normalized} piedi {ossa.Osso(HumanBodyBones.LeftFoot).position.y:0.00} {ossa.Osso(HumanBodyBones.RightFoot).position.y:0.00}");
                            Foto($"collega-cammina-{n++}", c.transform.position + Vector3.up);
                        }
                    }
                }

                IEnumerator Passa(string quando, System.Collections.Generic.List<string> fermi)
                {
                    Physics.SyncTransforms();
                    var visibili = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !(r is ParticleSystemRenderer)).Select(r => r.bounds).ToArray();
                    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger && c.bounds.min.y < 1.6f && !c.transform.IsChildOf(Giocatore.Attuale.transform)))
                    {
                        var b = c.bounds;
                        b.Expand(-0.02f);
                        if (visibili.Any(v => v.Contains(b.center) || v.Intersects(b) && v.size.x * v.size.z < 60)) continue;
                        Debug.Log($"INVISIBILE {quando} {c.transform.parent?.name}/{c.name} centro {c.bounds.center} misure {c.bounds.size}");
                    }
                    foreach (var c in Physics.OverlapBox(new Vector3(10.8f, 1, -9.06f), new Vector3(1.3f, 0.98f, 1.6f)))
                        Debug.Log($"VANO PT1 {quando} {c.transform.parent?.name}/{c.name} centro {c.bounds.center} misure {c.bounds.size} sensore {c.isTrigger}");
                    var corpo = Giocatore.Attuale.GetComponentInChildren<CharacterController>();
                    Debug.Log($"CORPO raggio {corpo.radius} alto {corpo.height} centro {corpo.center} gradino {corpo.stepOffset} pelle {corpo.skinWidth}");
                    foreach (var (nome, da, a) in new[]
                    {
                        ("PT1 dentro", new Vector3(10.8f, 0, -11.4f), new Vector3(10.8f, 0, -6.8f)), ("PT1 dentro a ovest", new Vector3(10.4f, 0, -11.4f), new Vector3(10.4f, 0, -6.8f)),
                        ("PT1 dentro a est", new Vector3(11.2f, 0, -11.4f), new Vector3(11.2f, 0, -6.8f)), 
                        ("PT1 fuori", new Vector3(10.8f, 0, -6.8f), new Vector3(10.8f, 0, -11.4f)), ("PT2 dentro", new Vector3(23.75f, 0, -9.2f), new Vector3(23.75f, 0, -5)),
                        ("PT2 fuori", new Vector3(23.75f, 0, -5), new Vector3(23.75f, 0, -9.2f)),
                    })
                    {
                        // Prima del giro gli scatoloni sotto la serranda devono proprio dare fastidio.
                        if (nome.StartsWith("PT2") && Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).Any(x => x.Presente && x.Sigla == "PT2")) continue;
                        Vai(da.x, da.z, a - da);
                        yield return null;
                        _pc.Guarda(new Vector3(a.x, Testa.y, a.z));
                        InputSystem.QueueStateEvent(_tasti, new KeyboardState(Key.W));
                        for (var fine = Time.time + 6; Time.time < fine && Vector3.ProjectOnPlane(a - Testa, Vector3.up).magnitude > 0.4f;) yield return null;
                        InputSystem.QueueStateEvent(_tasti, new KeyboardState());
                        yield return null;
                        if (Vector3.ProjectOnPlane(a - Testa, Vector3.up).magnitude < 0.5f) continue;
                        Foto($"ingresso-{_q._variante}-{quando.Replace(' ', '-')}-{nome.Replace(' ', '-')}");
                        fermi.Add($"{_q._variante} {quando}, {nome}: fermo in {Testa} vicino a " + string.Join(", ", Physics.OverlapSphere(Testa + Vector3.down * 0.8f + (a - da).normalized * 0.4f, 0.8f)
                            .Where(c => !c.transform.IsChildOf(Giocatore.Attuale.transform)).Select(c => $"{c.transform.parent?.name}/{c.name} {c.bounds.center} {c.bounds.size} {c.isTrigger}")));
                        Debug.Log("FERMO " + fermi.Last());
                    }
                }

                /// <summary>Con le porte aperte si entra in ogni stanza, e al soppalco si sale con le scale.</summary>
                public IEnumerator Stanze()
                {
                    yield return new WaitForSeconds(0.5f);
                    yield return SulPannello("Prova senza codice (sviluppo)");
                    yield return Attendi(() => Testi().Contains("Sessione trovata"));
                    _q._p.Gestore = Object.FindFirstObjectByType<GestoreScenario>();
                    yield return new WaitForSeconds(0.6f);
                    yield return SulPannello("Inizia");
                    yield return _q._p.AttendiInizio();
                    var vivo = Object.FindFirstObjectByType<AmbienteMagazzino>();
                    var testo = new System.Text.StringBuilder();
                    foreach (var o in vivo.oggetti.Where(o => o.movimenti.Length > 0))
                    {
                        if (!o.Aperto) vivo.Usa(o);
                        testo.AppendLine($"{o.nome}: {string.Join(" ", o.movimenti.Where(m => m.parte != null).Select(m => m.parte.position))} aperta {o.Aperto}");
                    }
                    yield return new WaitForSeconds(6);
                    Physics.SyncTransforms();
                    const float passo = 0.25f;
                    var chiuse = 0;
                    foreach (var (quota, x0, d0) in new[] { (0f, 5f, 11.3f), (4.08f, 5f, 1.2f) })
                    {
                        int nx = (int)(34.9f / passo), nd = (int)((quota > 0 ? 12.4f : 34.7f) / passo);
                        var stato = new char[nx, nd];
                        for (var i = 0; i < nx; i++)
                            for (var j = 0; j < nd; j++)
                            {
                                var p = new Vector3(i * passo, quota, -j * passo);
                                var pieno = Physics.CheckCapsule(p + Vector3.up * 0.65f, p + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
                                stato[i, j] = pieno || quota > 0 && !Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, 1, ~0, QueryTriggerInteraction.Ignore) ? '#' : 'o';
                            }
                        var coda = new System.Collections.Generic.Queue<(int, int)>();
                        coda.Enqueue(((int)(x0 / passo), (int)(d0 / passo)));
                        while (coda.Count > 0)
                        {
                            var (i, j) = coda.Dequeue();
                            if (i < 0 || j < 0 || i >= nx || j >= nd || stato[i, j] != 'o') continue;
                            stato[i, j] = '.';
                            coda.Enqueue((i + 1, j)); coda.Enqueue((i - 1, j)); coda.Enqueue((i, j + 1)); coda.Enqueue((i, j - 1));
                        }
                        testo.AppendLine($"quota {quota}");
                        for (var j = 0; j < nd; j++)
                        {
                            for (var i = 0; i < nx; i++)
                            {
                                testo.Append(stato[i, j]);
                                if (stato[i, j] == 'o') chiuse++;
                            }
                            testo.AppendLine();
                        }
                    }
                    System.IO.Directory.CreateDirectory("Build/rapporti");
                    System.IO.File.WriteAllText("Build/rapporti/piante.txt", testo.ToString());
                    Vai(5.05f, -11.2f, Vector3.forward);
                    yield return null;
                    _pc.Guarda(Testa + Vector3.forward * 5);
                    yield return Tasto(Key.W, 7);
                    Foto("pc-13-soppalco");
                    Assert.Greater(Giocatore.Attuale.transform.position.y, 3.9f, $"Le scale si salgono: fermo a {Giocatore.Attuale.transform.position}");
                    Assert.Less(chiuse * passo * passo, 15, // vani chiusi della pianta, più gli angoli dietro ai mobili
                         "Metri quadri in cui non si entra: vedi Build/rapporti/piante.txt");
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
                    InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Left));
                    yield return new WaitForSeconds(1);
                    Foto("pc-06-getto");
                    while (_q.G.FuocoAcceso && Time.realtimeSinceStartup < limite) yield return null;
                    InputSystem.QueueStateEvent(_mouse, new MouseState());
                    yield return null;
                    Assert.IsFalse(_q.G.FuocoAcceso, $"Fuoco {_q.M.Fuoco:0.00}, getto su {Erogatore.Attivo?.Bersaglio ?? "niente"}");
                    yield return Clic();
                    yield return null;
                    Assert.IsTrue(_pc.InMano, "Il clic non fa cadere l'estintore");
                    _q.Davanti(_q.Fuoco, 2.6f);
                    _pc.Guarda(_q.Fuoco);
                    yield return Attendi(() => Fatto("verificare-spegnimento"), 12);
                    if (_pc.InMano) yield return Tasto(Key.G);
                    Assert.IsFalse(_pc.InMano, "G lascia quello che si ha in mano");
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
                    InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Left));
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
                    if (_pc.InMano) yield return Tasto(Key.G);
                    Assert.IsFalse(_pc.InMano, "G lascia quello che si ha in mano");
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

        /// <summary>Prese, ciabatte e pulsanti visti da chi gioca, in piedi e chinato (RF-2).</summary>
        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF2_FotoDaVicino()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Apri();
            yield return new WaitForSeconds(2);
            var camera = Giocatore.Attuale.Testa.GetComponent<Camera>();
            var era = camera.fieldOfView;
            foreach (var (nome, dove) in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Presa ") || t.name.StartsWith("Pulsante ") || t.name.StartsWith("Comando") || t.name.StartsWith("Montacarichi_Pulsantiera") || t.GetComponent<QuadroElettrico>() != null)
                .GroupBy(t => t.name).SelectMany(g => g.Take(2).Select((t, i) => (g.Key + (i > 0 ? "-b" : ""), t))).ToArray())
            {
                var presa = nome.StartsWith("Presa ");
                var c = presa ? dove.TransformPoint(new Vector3(-0.3f, 0.12f, -0.15f)) : dove.position;
                var via = presa || nome.StartsWith("Pulsante") ? -dove.forward : Vector3.ProjectOnPlane(-dove.forward, Vector3.up).normalized;
                Vai(c.x + via.x * 1.3f, c.z + via.z * 1.3f, -via);
                yield return null;
                Foto("vicino-" + nome.Replace(' ', '-'), c);
                camera.fieldOfView = 32;
                Foto("vicino-" + nome.Replace(' ', '-') + "-zoom", c);
                camera.fieldOfView = era;
                if (!presa || nome.Contains("inserita")) continue;
                camera.fieldOfView = 48;
                Foto("vicino-" + nome.Replace(' ', '-') + "-sopra", dove.TransformPoint(new Vector3(nome.EndsWith("OP") ? 0.1f : nome.EndsWith("BE") || nome.EndsWith("BR") || nome.EndsWith("CR") ? -0.1f : -0.4f, 0.95f, 0.2f)));
                camera.fieldOfView = era;
            }
        }

        /// <summary>Le frecce non fanno giri inutili: tra l'atrio delle corsie e ogni cosa da usare la strada è quasi diritta.</summary>
        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF48_LeStradeSonoCorte()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Apri();
            yield return new WaitForSeconds(2);
            var percorsi = Object.FindFirstObjectByType<PercorsiFuga>();
            var angoli = new Vector3[64];
            var male = new System.Collections.Generic.List<string>();
            var mete = Object.FindObjectsByType<EstintoreVr>(FindObjectsSortMode.None).Select(e => (e.name, e.transform.position))
                .Concat(Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None).Select(q => (q.name, q.transform.position)))
                .Concat(Object.FindObjectsByType<PezzoMobile>(FindObjectsSortMode.None).Select(q => (q.name, q.Centro)))
                .Concat(GameObject.Find("Punti").GetComponentsInChildren<Transform>().Select(q => (q.name, q.position)))
                .Where(x => x.Item2.y < 3 && x.Item2.x > 0 && x.Item2.x < 34.8f && x.Item2.z < 0 && x.Item2.z > -34.8f).ToArray();
            foreach (var da in new[] { new Vector3(3.85f, 0, -21), new Vector3(31.35f, 0, -21) })
                foreach (var (nome, dove) in mete)
                {
                    var n = percorsi.Cerca(da, dove, angoli);
                    float metri = 0;
                    for (var i = 1; i < n; i++) metri += Vector3.Distance(angoli[i - 1], angoli[i]);
                    var diritta = Mathf.Abs(da.x - dove.x) + Mathf.Abs(da.z - dove.z);
                    if (n > 1 && metri < diritta * 1.3f + 8) continue;
                    male.Add($"{nome} {dove:0.0} da {da:0}: {metri:0} m invece di {diritta:0}, {string.Join(" ", angoli.Take(n).Select(a => a.ToString("0.0")))}");
                }
            Assert.IsEmpty(male, string.Join("\n", male.Take(12)));
            Assert.Greater(mete.Length, 20);
        }

        /// <summary>La partita guidata intera, a piedi, seguendo solo cartelli e frecce (RF-48).</summary>
        [UnityEngine.TestTools.UnityTest]
        [Timeout(600000)]
        public IEnumerator RF48_ChiNonConosceLaMappaArrivaInFondo([Values("banco-1", "etichette-corsia", "uscita-sud", "merci-ovest", "quadro-est", "scaffale-3")] string variante)
        {
            using (var pc = new Partita.Pc(new Partita(this, variante, guidata: true))) yield return pc.SegueLaGuida();
        }

        [UnityEngine.TestTools.UnityTest]
        [Timeout(600000)]
        public IEnumerator RF2_SiPassaDagliIngressi([Values("banco-1", "merci-ovest")] string variante, [Values] bool guidata)
        {
            using (var pc = new Partita.Pc(new Partita(this, variante, guidata: guidata))) yield return pc.Ingressi();
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF48_ConLaGuidaSiEsceAlSecondoClic([Values("U1", "U3", "U6")] string uscita, [Values] bool addosso)
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1", guidata: true))) yield return pc.EsceDa(uscita, addosso);
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF2_SiEsceDaTutteLeUscite()
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1"))) yield return pc.EsceDaTutte();
        }

        /// <summary>Le stanze viste ad altezza occhi: ogni zona ha i suoi arredi e la vista non è tappata.</summary>
        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF2_FotoDelleZone()
        {
            var p = new Partita(this, "banco-1");
            yield return p.Apri();
            var arredi = GameObject.Find("arredi_estetica");
            Assert.IsNotNull(arredi, "Mancano gli arredi in più");
            foreach (var (nome, da, a) in new[]
            {
                ("servizi", new Vector3(1.9f, 1.65f, -7.8f), new Vector3(2, 1, -3)), ("imballaggi", new Vector3(16.8f, 1.65f, -4.5f), new Vector3(11, 1, -3)),
                ("imballaggi-2", new Vector3(8, 1.65f, -1.2f), new Vector3(13, 1, -7.5f)), ("fondo", new Vector3(4, 1.65f, -30), new Vector3(10, 1.6f, -34)),
                ("corsia", new Vector3(12, 1.65f, -14), new Vector3(12.5f, 2.2f, -30)), ("corridoio", new Vector3(2, 1.65f, -11.5f), new Vector3(20, 1.5f, -11)),
                ("ricevimento", new Vector3(30.2f, 1.65f, -12.6f), new Vector3(34, 1.1f, -9)), ("ricarica", new Vector3(18.6f, 1.65f, -6.2f), new Vector3(25, 1, -1.5f)),
                ("pausa", new Vector3(6, 5.73f, -11), new Vector3(1, 4.9f, -8)), ("ufficio", new Vector3(8, 5.73f, -5.2f), new Vector3(13, 5, -1.5f)),
                ("deposito", new Vector3(28, 5.73f, -9), new Vector3(34, 5, -8.5f)), ("spedizioni", new Vector3(24, 1.65f, -22), new Vector3(27.5f, 1.2f, -33)),
                ("ufficio-2", new Vector3(14.8f, 5.73f, -0.9f), new Vector3(9, 5, -5.5f)), ("vetrata", new Vector3(12.8f, 5.73f, -10.5f), new Vector3(13.7f, 5.3f, -6)),
                ("soppalco", new Vector3(17, 5.73f, -11.5f), new Vector3(28, 4.8f, -9.5f)), ("serranda", new Vector3(23.7f, 1.65f, -11.8f), new Vector3(23.7f, 1.6f, -6.5f)),
                ("portone", new Vector3(23.7f, 1.65f, -28), new Vector3(23.7f, 1.9f, -34.8f)), ("estintori", new Vector3(14, 1.65f, -14.6f), new Vector3(14, 1, -12.2f)),
                ("montacarichi", new Vector3(31.2f, 1.65f, -6.6f), new Vector3(33.3f, 1.2f, -5)), ("fuori-ovest", new Vector3(-17, 1.65f, 3), new Vector3(-2, 2, -14)),
                ("fuori-auto", new Vector3(-4, 1.65f, -7), new Vector3(-10, 0.8f, -16)), ("fuori-sud", new Vector3(28, 1.65f, -41.5f), new Vector3(17, 2.5f, -35)),
                ("scaffali", new Vector3(17, 1.65f, -13.9f), new Vector3(9, 2.2f, -17)), ("alto", new Vector3(33.5f, 5.73f, -12), new Vector3(6, 3, -30)),
            })
            {
                yield return null;
                var t = Giocatore.Attuale.Testa;
                t.position = da;
                Foto("zona-" + nome, a);
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF2_IlCollegaCamminaDritto()
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1", guidata: true))) yield return pc.Cammina();
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF2_SiEntraInTutteLeStanze()
        {
            using (var pc = new Partita.Pc(new Partita(this, "banco-1"))) yield return pc.Stanze();
        }

        /// <summary>Se il mezzo cade di mano mentre si deve spruzzare, la guida porta a riprenderlo e la partita arriva in fondo.</summary>
        [UnityEngine.TestTools.UnityTest, Timeout(900000)]
        public IEnumerator RF48_IlMezzoCadutoSiRiprende([Values("uscita-sud", "banco-1")] string variante)
        {
            using (var pc = new Partita.Pc(new Partita(this, variante, guidata: true))) yield return pc.SegueLaGuida(lascia: true);
        }

        /// <summary>Ogni estintore del magazzino si guarda da vicino da più lati, senza niente davanti.</summary>
        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RF2_OgniEstintoreEATiro()
        {
            yield return new Partita(this, "banco-1").Giro();
            Physics.SyncTransforms();
            var male = new System.Collections.Generic.List<string>();
            foreach (var e in Object.FindObjectsByType<EstintoreVr>(FindObjectsSortMode.None))
            {
                var centro = e.GetComponentsInChildren<Collider>().First(c => c.enabled).bounds.center;
                int posti = 0, liberi = 0;
                for (var gradi = 0; gradi < 360; gradi += 10)
                    foreach (var metri in new[] { 1f, 1.5f, 2f })
                    {
                        var piedi = new Vector3(centro.x, centro.y > 3.7f ? 4.08f : 0, centro.z) + Quaternion.Euler(0, gradi, 0) * Vector3.forward * metri;
                        if (piedi.x < 0.3f || piedi.x > 34.5f || piedi.z > -0.3f || piedi.z < -34.5f) continue;
                        if (Physics.CheckCapsule(piedi + Vector3.up * 0.5f, piedi + Vector3.up * 1.6f, 0.28f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        posti++;
                        var occhi = piedi + Vector3.up * 1.65f;
                        if (Physics.Raycast(occhi, centro - occhi, out var urto, 3, ~0, QueryTriggerInteraction.Ignore) && urto.collider.GetComponentInParent<EstintoreVr>() == e) liberi++;
                    }
                Debug.Log($"ESTINTORE {e.name} in {e.transform.position}: a tiro da {liberi} posti su {posti}");
                if (liberi < 5) male.Add($"{e.name}: {liberi} posti su {posti}");
            }
            Assert.IsEmpty(male, string.Join("\n", male));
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

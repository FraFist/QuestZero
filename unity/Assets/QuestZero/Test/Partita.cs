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
        private protected sealed partial class Partita
        {
            public const int Passi = 12;

            readonly ProvaInScena _p;
            readonly bool _foto, _conCodice, _guidata;
            readonly string _variante, _prefisso;
            int _n;

            public Partita(ProvaInScena p, string variante, bool foto = false, bool conCodice = false, bool guidata = false, string prefisso = "g")
            {
                (_p, _variante, _foto, _conCodice, _guidata) = (p, variante, foto, conCodice, guidata);
                _prefisso = prefisso;
                GestoreScenario.VarianteDiProva = variante;
            }

            GestoreScenario G => _p.Gestore;
            MotoreScenario M => _p.Gestore.Motore;
            string Punto(string chiave) => M.Variante.Punti.TryGetValue(chiave, out var x) ? x : null;
            static Vector3 Testa => Giocatore.Attuale.Testa.position;
            public Vector3 Fuoco => GameObject.Find("Punti").transform.Find(Punto("innesco")).position;
            public Collega Collega => Object.FindFirstObjectByType<Collega>();

            void Scatta(string nome, Vector3? guarda = null)
            {
                if (_foto) Foto($"{_prefisso}{++_n:00}-{nome}", guarda);
            }

            /// <summary>Un posto libero da cui il bersaglio si vede, alla distanza chiesta, guardandolo.</summary>
            public bool Davanti(Vector3 bersaglio, float distanza, float quotaMira = 0.4f, bool conGetto = false, bool prova = false)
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
                    if (conGetto && !GettoLibero(occhi, bersaglio)) continue;
                    if (!Sicuro(piedi)) continue;
                    Vai(piedi.x, piedi.z, Vector3.ProjectOnPlane(mira - piedi, Vector3.up));
                    return true;
                }
                if (!prova) Assert.Fail($"{_variante}: nessun posto libero a {distanza} m da {bersaglio}");
                return false;
            }

            /// <summary>La mano è più bassa e di lato rispetto agli occhi: un pilastro può coprire il fuoco solo a lei.</summary>
            internal static bool GettoLibero(Vector3 occhi, Vector3 fuoco)
            {
                var giro = Quaternion.LookRotation(fuoco + Vector3.up * 0.1f - occhi);
                var mano = occhi + giro * DallaTesta;
                var verso = fuoco + Vector3.up * 0.12f - mano;
                // L'ultimo metro è occupato da ciò che brucia.
                return !Physics.CheckSphere(mano, 0.15f, ~0, QueryTriggerInteraction.Ignore) && // la mano non sta dentro un muro
                       !Physics.SphereCast(mano, 0.15f, verso, out _, verso.magnitude - 1.1f, ~0, QueryTriggerInteraction.Ignore);
            }

            internal static readonly Vector3 DallaTesta = new Vector3(0.27f, -0.2f, 0.62f);

            /// <summary>Un posto da cui si può ancora uscire senza passare dal fuoco, lontano dall'uscita piena di fumo.</summary>
            bool Sicuro(Vector3 piedi)
            {
                if (M == null || M.Percorso == MotoreScenario.Controllo || !G.FuocoAcceso || piedi.y > 1) return true;
                var percorsi = Object.FindFirstObjectByType<PercorsiFuga>();
                var angoli = new Vector3[64];
                var corta = float.MaxValue;
                var libera = true;
                foreach (var u in Uscite())
                {
                    if (u.name == Punto("uscitaInvasa"))
                    {
                        if (Vector3.Distance(u.position, piedi) < 2.2f) return false;
                        continue;
                    }
                    var n = percorsi.Cerca(piedi, u.position, angoli);
                    if (n < 2) continue;
                    float metri = 0;
                    for (var i = 1; i < n; i++) metri += Vector3.Distance(angoli[i - 1], angoli[i]);
                    if (metri >= corta) continue;
                    corta = metri;
                    libera = !Mira.PercorsoNelFuoco(angoli, n, Fuoco, 1.6f);
                }
                return libera;
            }

            static Transform[] Uscite() => GameObject.Find("Uscite dello scenario").GetComponentsInChildren<Transform>().Where(u => u.name.Length == 2).ToArray();

            /// <summary>Prende una cosa, la porta altrove e la lascia.</summary>
            public static IEnumerator Sposta(PezzoMobile p, Vector3 dove)
            {
                var regista = Object.FindFirstObjectByType<XRInteractionManager>();
                var presa = p.GetComponent<PresaVicina>();
                var mano = Mano(p.Centro);
                yield return null;
                regista.SelectEnter((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                yield return null;
                Assert.IsTrue(p.InMano, p.name + " non si prende");
                mano.transform.position = dove;
                yield return new WaitForSeconds(0.1f);
                if (presa.isSelected) regista.SelectExit((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                Object.Destroy(mano.gameObject);
                yield return null;
            }

            /// <summary>Da qui in poi le schede delle fasi si chiudono da sole.</summary>
            public void LeggiLeSchede() => G.StartCoroutine(Chiudi());

            IEnumerator Chiudi()
            {
                while (true)
                {
                    if (G.InPausa) G.Guida.Continua();
                    yield return null;
                }
            }

            /// <summary>Con la guida: dall'ingresso al giro di controllo.</summary>
            /// <param name="leggi">False se la prova vuole vedere le schede delle fasi.</param>
            public IEnumerator Apri(bool leggi = true)
            {
                Premi("Prova senza codice (sviluppo)");
                yield return Attendi(() => Testi().Contains("Con la guida"), 60);
                _p.Gestore = Object.FindFirstObjectByType<GestoreScenario>();
                Premi("Con la guida");
                yield return Attendi(() => G.InCorso);
                if (leggi) LeggiLeSchede();
                yield return Attendi(() => !GameObject.Find("Sipario").GetComponent<MeshRenderer>().enabled);
            }

            /// <summary>Dall'ingresso al fuoco acceso, sistemando con le mani i quattro pericoli.</summary>
            public IEnumerator Giro()
            {
                if (_guidata || _p.Gestore != null && G.InCorso) yield return Attendi(() => G.InCorso);
                else yield return _conCodice ? _p.Inizia() : _p.Comincia();
                Assert.AreEqual(_variante, M.Variante.Id);
                Scatta("inizio");
                Assert.IsFalse(G.FuocoAcceso, "Prima dell'incendio non brucia nulla");
                foreach (var x in Object.FindObjectsByType<PericoloGiro>(FindObjectsSortMode.None).Where(x => x.Presente).OrderBy(x => x.Chiave).ToArray())
                {
                    Davanti(x.transform.position, 2.2f);
                    yield return null;
                    Scatta("pericolo-" + x.Chiave, x.Pezzi[0].Centro);
                    var qui = Giocatore.Attuale.transform.position;
                    var lasciati = 0;
                    foreach (var pezzo in x.Pezzi)
                    {
                        Assert.IsTrue(x.Presente, x.name + " si è risolto troppo presto");
                        // Una da una parte e una dall'altra: due scatole nello stesso posto si spingono via.
                        yield return Sposta(pezzo, qui + Giocatore.Attuale.transform.right * (0.8f * (lasciati++ % 2 * 2 - 1)) + Vector3.up * (0.4f + 0.5f * (lasciati / 2)));
                    }
                    yield return null;
                    Assert.IsFalse(x.Presente, x.name + " doveva risolversi: " + string.Join(", ", x.Pezzi.Select(q => $"{x.transform.InverseTransformPoint(q.Centro)} spostato {q.Spostato:0.00}")));
                }
                Time.timeScale = 3;
                yield return Attendi(() => G.FuocoAcceso, 60);
                Time.timeScale = 1;
                Assert.AreEqual(0, M.Errori, string.Join(", ", G.Scenario.Errori.Where(e => G.HaCommesso(e.Codice)).Select(e => e.Codice)));
            }

            public IEnumerator Allarme()
            {
                // Il più vicino che si raggiunge senza avvicinarsi al fumo.
                var b = Object.FindObjectsByType<PulsanteAllarme>(FindObjectsSortMode.None).OrderBy(x => Vector3.Distance(x.transform.position, Fuoco))
                    .First(x => Davanti(x.transform.position - Vector3.up * 1.35f, 1.6f, 1.35f, prova: true));
                Usa(b.GetComponentInChildren<Azionabile>());
                yield return null;
                Scatta("allarme");
                Assert.IsTrue(M.Completato("dare-allarme"));
            }

            /// <param name="sbaglia">Il testo di una domanda a cui rispondere il falso.</param>
            public IEnumerator Chiamata(int quante = 6, Func<Opzione, bool> sbaglia = null)
            {
                yield return null;
                // Preso dalla cintura e portato davanti agli occhi.
                var regista = Object.FindFirstObjectByType<XRInteractionManager>();
                Assert.IsTrue(G.InCorso && !M.Completato("chiamare-soccorsi"), $"Il telefono non serve più: in corso {G.InCorso}, percorso {M.Percorso}, errori {M.Errori}");
                var presa = Telefono.GetComponentInChildren<PresaVicina>();
                Assert.IsNotNull(presa, "Telefono assente");
                Assert.IsNotNull(presa.attachTransform, "Telefono senza punto di presa");
                var mano = Mano(presa.attachTransform.position);
                regista.SelectEnter((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                var testa = Giocatore.Attuale.Testa;
                mano.transform.SetPositionAndRotation(Testa + testa.rotation * new Vector3(0, -0.12f, 0.36f), testa.rotation * Quaternion.Euler(-10, 0, 0));
                yield return new WaitForSeconds(0.3f);
                Assert.IsTrue(presa.isSelected);
                Componi("123");
                Assert.IsFalse(Telefono.InLinea, "Numero inesistente");
                StringAssert.Contains("Numero inesistente", Testi());
                Componi("115");
                Assert.IsTrue(Telefono.InLinea);
                for (var i = 0; i < quante; i++)
                {
                    yield return Attendi(() => Telefono.Chiede != null);
                    StringAssert.Contains(Telefono.Chiede.Domanda, Testi());
                    Premi(sbaglia != null && sbaglia(Telefono.Chiede) ? Telefono.Risposte.First(x => !M.Vera(x) && x.Insiste == null).Testo : Vera(Telefono));
                    yield return null;
                }
                Scatta("telefonata", GameObject.Find("Telefono in mano").transform.position);
                if (quante >= 6) yield return Attendi(() => M.Completato("chiamare-soccorsi")); // detto tutto, riaggancia l'operatore
                yield return null;
                Object.Destroy(mano.gameObject);
            }

            /// <summary>La risposta vera alla domanda di adesso.</summary>
            public string Vera(Telefono t) => t.Risposte.First(r => M.Vera(r)).Testo;

            static Telefono Telefono => Object.FindFirstObjectByType<Telefono>();

            void Componi(string numero)
            {
                foreach (var c in numero) Premi(c.ToString());
                Scatta("telefono-" + numero, GameObject.Find("Telefono in mano").transform.position);
                Premi("Chiama");
            }

            public IEnumerator Tensione(string quadro = null)
            {
                var q = Object.FindObjectsByType<QuadroElettrico>(FindObjectsSortMode.None).First(x => x.Sigla == (quadro ?? Punto("quadro") ?? "QG"));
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

            /// <param name="postazione">Da dove si prende l'estintore, se non da quella prevista.</param>
            /// <param name="metri">Da quanto lontano si spruzza, se non dalla distanza giusta.</param>
            public IEnumerator Spegni(string tipo = "Polvere", bool finoInFondo = true, string postazione = null, float metri = 0)
            {
                var o = GameObject.Find($"Estintore_{tipo} {postazione ?? Punto("estintori")}");
                Davanti(o.transform.position, 1.8f);
                yield return null;
                Scatta("estintori");
                var regista = Object.FindFirstObjectByType<XRInteractionManager>();
                var presa = o.GetComponent<PresaVicina>();
                var mano = Mano(presa.attachTransform.position);
                regista.SelectEnter((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                yield return null;
                Assert.IsTrue(!finoInFondo || M.Completato("raggiungere-estintore")); // se si deve evacuare il passo non c'è più
                var spina = o.GetComponentsInChildren<PresaFissa>().First(x => x.name == "Spina");
                var altra = Mano(spina.transform.position);
                regista.SelectEnter((IXRSelectInteractor)altra, (IXRSelectInteractable)spina);
                yield return null;
                Assert.IsTrue(!finoInFondo || M.Completato("preparare-mezzo"));
                // Chi sbaglia si mette dove può: un fuoco grande occupa anche i posti attorno.
                var giusta = metri > 0 ? metri : tipo == "CO2" ? 1.8f : M.Situazione.Id == "solvente-versato" ? 5 : 4;
                if (finoInFondo || !new[] { giusta, giusta + 1, giusta + 2, giusta - 0.7f }.Any(x => Davanti(Fuoco, x, 0.1f, true, true))) Davanti(Fuoco, giusta, 0.1f, true);
                mano.transform.position = Testa + Giocatore.Attuale.Testa.rotation * DallaTesta;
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

            /// <summary>Lancia in mano, valvola aperta, tubo srotolato lungo la strada fino al fuoco, acqua (RF-2).</summary>
            bool ConNaspo => _variante.StartsWith("uscita-");

            public IEnumerator Naspo(bool finoInFondo = true, string quale = null)
            {
                var n = GameObject.Find("Naspo " + (quale ?? Punto("naspo"))).GetComponent<NaspoVr>();
                Davanti(new Vector3(n.transform.position.x, 0, n.transform.position.z), 1.5f, 1.2f);
                yield return null;
                Scatta("naspo");
                var regista = Object.FindFirstObjectByType<XRInteractionManager>();
                var presa = n.GetComponentInChildren<PresaVicina>();
                var mano = Mano(presa.attachTransform.position);
                regista.SelectEnter((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                yield return null;
                Assert.IsTrue(!finoInFondo || M.Completato("raggiungere-estintore"));
                var valvola = n.GetComponentsInChildren<PresaFissa>().First(x => x.transform == n.Valvola || x.transform.IsChildOf(n.Valvola));
                var altra = Mano(n.Valvola.position);
                regista.SelectEnter((IXRSelectInteractor)altra, (IXRSelectInteractable)valvola);
                yield return null;
                Assert.IsTrue(n.ValvolaAperta);
                Object.Destroy(altra.gameObject);
                // Si cammina: il tubo resta dov'è passata la mano.
                var da = Giocatore.Attuale.transform.position;
                var arrivo = new Vector3(Fuoco.x, 0, Fuoco.z);
                var angoli = new Vector3[64];
                var quanti = Object.FindFirstObjectByType<PercorsiFuga>().Cerca(new Vector3(da.x, 0, da.z), arrivo, angoli);
                Assert.Greater(quanti, 1, $"{_variante}: dal naspo non si arriva al fuoco");
                var arrivati = false;
                for (var i = 1; i < quanti && !arrivati; i++)
                {
                    var tratto = angoli[i] - angoli[i - 1];
                    for (var m = 0f; m < tratto.magnitude && !arrivati; m += 0.4f)
                    {
                        var qui = angoli[i - 1] + tratto.normalized * m;
                        qui.y = 0;
                        arrivati = Vector3.Distance(qui, arrivo) < 5.8f && Sicuro(qui) && GettoLibero(qui + Vector3.up * 1.6f, Fuoco);
                        if (arrivati) arrivo = qui;
                        Vai(qui.x, qui.z, tratto);
                        mano.transform.position = Testa + Giocatore.Attuale.Testa.rotation * DallaTesta;
                        yield return null;
                    }
                }
                Assert.IsTrue(arrivati, $"{_variante}: dal naspo il fuoco non è mai a tiro");
                Vai(arrivo.x, arrivo.z, Vector3.ProjectOnPlane(Fuoco - arrivo, Vector3.up));
                mano.transform.position = Testa + Giocatore.Attuale.Testa.rotation * DallaTesta;
                mano.transform.LookAt(Fuoco + Vector3.up * 0.12f);
                yield return null;
                Assert.IsTrue(presa.isSelected, $"{_variante}: il tubo non arriva al fuoco ({n.Srotolato:0} m)");
                Assert.IsTrue(!finoInFondo || M.Completato("preparare-mezzo"));
                Scatta("naspo-srotolato", n.transform.position);
                presa.activated.Invoke(new ActivateEventArgs());
                yield return new WaitForSeconds(1);
                Scatta("getto-naspo");
                var limite = Time.realtimeSinceStartup + (finoInFondo ? 14 : 2);
                while (G.FuocoAcceso && Time.realtimeSinceStartup < limite) yield return null;
                if (finoInFondo) Assert.IsFalse(G.FuocoAcceso, $"{_variante}: fuoco {M.Fuoco:0.00}, getto su {Erogatore.Attivo?.Bersaglio ?? "niente"}");
                presa.deactivated.Invoke(new DeactivateEventArgs());
                regista.SelectExit((IXRSelectInteractor)mano, (IXRSelectInteractable)presa);
                Object.Destroy(mano.gameObject);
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

            /// <summary>Una mano sulla spalla per mezzo secondo.</summary>
            public IEnumerator Tocca()
            {
                Davanti(Collega.transform.position, 1, 1.3f);
                yield return new WaitForSeconds(0.5f);
                Assert.IsFalse(Collega.Calmo, "Avvicinarsi non basta");
                Scatta("collega");
                var mano = new GameObject("Mano").transform;
                Giocatore.ManiDiProva.Add(mano);
                var limite = Time.realtimeSinceStartup + 5;
                while (!Collega.Calmo && Time.realtimeSinceStartup < limite)
                {
                    mano.position = Collega.Spalla + Vector3.up * 0.05f;
                    yield return null;
                }
                Giocatore.ManiDiProva.Remove(mano);
                Object.Destroy(mano.gameObject);
                Assert.IsTrue(Collega.Calmo);
            }

            /// <summary>Dove si interrompe la strada e che cosa c'è lì, per i messaggi delle prove.</summary>
            static string Perche(Vector3 da, Vector3 a)
            {
                var p = new UnityEngine.AI.NavMeshPath();
                var su = UnityEngine.AI.NavMesh.SamplePosition(da, out var qui, 1.5f, -1);
                var giu = UnityEngine.AI.NavMesh.SamplePosition(a, out var la, 2, -1);
                if (!su || !giu) return $"mappa sotto i piedi {su}, all'arrivo {giu}";
                UnityEngine.AI.NavMesh.CalculatePath(qui.position, la.position, -1, p);
                var fine = p.corners.Length == 0 ? qui.position : p.corners[p.corners.Length - 1];
                return $"Da {qui.position} a {la.position}: {p.status}, si ferma in {fine} vicino a " + string.Join(", ",
                    Physics.OverlapSphere(fine + Vector3.up * 0.9f, 1.2f, ~0, QueryTriggerInteraction.Collide).Select(c => $"{c.transform.parent?.name}/{c.name} {c.bounds.center:0.0} {c.bounds.size:0.0} {c.isTrigger}"));
            }

            /// <summary>Cammina davanti al collega a tratti brevi: se ci si allontana troppo si ferma ad aspettare.</summary>
            IEnumerator Accompagna(Vector3 arrivo)
            {
                var percorsi = Object.FindFirstObjectByType<PercorsiFuga>();
                var angoli = new Vector3[64];
                for (var giri = 0; giri < 20; giri++)
                {
                    var da = Collega.transform.position;
                    var n = percorsi.Cerca(da, arrivo, angoli);
                    Assert.Greater(n, 1, $"{_variante}: il collega in {da} non arriva a {arrivo}. {Perche(da, arrivo)}");
                    var resto = 5f;
                    var meta = angoli[n - 1];
                    for (var i = 1; i < n; i++)
                    {
                        var tratto = Vector3.Distance(angoli[i - 1], angoli[i]);
                        if (tratto >= resto) { meta = Vector3.Lerp(angoli[i - 1], angoli[i], resto / tratto); break; }
                        resto -= tratto;
                    }
                    Vai(meta.x, meta.z, Vector3.ProjectOnPlane(meta - da, Vector3.up) + Vector3.forward * 0.001f);
                    yield return Attendi(() => Vector3.Distance(Collega.transform.position, Giocatore.Attuale.transform.position) < 2.6f, 20);
                    if (Vector3.Distance(meta, arrivo) < 0.8f) yield break;
                }
            }

            /// <summary>Le ante di PT1 (una finché non si monta il modello a due); la prima è quella che il cuneo blocca nel giro.</summary>
            public static AmbienteMagazzino.Oggetto[] Ante(AmbienteMagazzino ambiente) =>
                ambiente.oggetti.Where(o => o.nome.Contains("porta"))
                    .Where(o => Vector3.Distance(o.sensori[0].bounds.center, new Vector3(10.8f, 1, -9.46f)) < 1.8f)
                    .OrderBy(o => o.sensori[0].bounds.center.x).ToArray();

            static bool Imballaggi(Vector3 p) => p.x > 6.06f && p.x < 17.56f && p.z > -9.06f;
            static bool Ricarica(Vector3 p) => p.x > 17.56f && p.x < 29.5f && p.z > -7.06f;

            /// <summary>Con il collega dietro, oltre la porta da chiudere se c'è, fino all'uscita libera più comoda.</summary>
            public IEnumerator Esci()
            {
                var ambiente = Object.FindFirstObjectByType<AmbienteMagazzino>();
                var dentro = false;
                var ricarica = false;
                Time.timeScale = 2;
                if (Punto("porta") == "PT2")
                {
                    // La serranda si chiude con il pulsante, stando con il collega nella ricarica, che ha le sue uscite.
                    yield return Accompagna(new Vector3(21.6f, 0, -5.4f));
                    Vai(21.4f, -5.6f, Vector3.back);
                    yield return Attendi(() => Ricarica(Collega.transform.position) && Vector3.Distance(Collega.transform.position, Testa) < 2.6f, 30);
                    var pulsante = Object.FindObjectsByType<Azionabile>(FindObjectsSortMode.None).Where(a => a.transform.parent.name == "Pulsante porta PT2")
                        .OrderBy(a => Vector3.Distance(a.transform.position, Testa)).First();
                    Usa(pulsante);
                    yield return Attendi(() => M.Completato("chiudere-porte"), 12);
                    Scatta("serranda-chiusa");
                    ricarica = true;
                }
                else if (Punto("porta") != null)
                {
                    dentro = !Imballaggi(Fuoco);
                    yield return Accompagna(new Vector3(10.8f, 0, dentro ? -7.2f : -11.2f));
                    Vai(10.8f, dentro ? -7.2f : -11.2f, dentro ? Vector3.back : Vector3.forward);
                    yield return Attendi(() => Imballaggi(Collega.transform.position) == dentro &&
                                               Vector3.Distance(Collega.transform.position, Testa) < 2.6f, 30);
                    var ante = Ante(ambiente);
                    Assert.IsNotEmpty(ante);
                    foreach (var a in ante)
                    {
                        Assert.IsFalse(M.Completato("chiudere-porte"), "Con un'anta aperta la porta non è chiusa");
                        ambiente.Usa(a);
                        yield return Attendi(() => a.Progresso < 0.01f);
                    }
                    yield return Attendi(() => M.Completato("chiudere-porte"));
                    Scatta("porta-chiusa");
                }
                else if (Imballaggi(Collega.transform.position)) dentro = false;
                var invasa = Punto("uscitaInvasa");
                var uscita = Uscite()
                    .Where(u => u.name != invasa && (dentro ? u.name == "U5" : ricarica ? u.name == "U6" || u.name == "U7" : u.position.z < -10))
                    .OrderBy(u => Vector3.Distance(u.position, Collega.transform.position)).First();
                yield return Accompagna(uscita.position);
                Vai(uscita.position.x, uscita.position.z, uscita.forward);
                yield return Attendi(() => Vector3.Distance(Collega.transform.position, uscita.position) < 2.6f, 40);
                Scatta("uscita");
                var fuori = uscita.position + uscita.forward * 2;
                Vai(fuori.x, fuori.z, uscita.forward);
                yield return Attendi(() => M.Completato("raggiungere-uscita"), 12);
                Time.timeScale = 1;
            }

            public IEnumerator Appello(bool ancheGliAssenti = false)
            {
                var t = Object.FindFirstObjectByType<Tabellone>();
                Vai(t.transform.position.x + 0.3f, t.transform.position.z - 1.5f, Vector3.forward);
                yield return null;
                foreach (var riga in t.Righe.Where(x => ancheGliAssenti || Tabellone.Presente(x)))
                {
                    Usa(riga.sensore);
                    yield return null;
                }
                Scatta("appello");
            }

            public IEnumerator Consegna()
            {
                var r = Object.FindFirstObjectByType<PuntoRaccolta>();
                Time.timeScale = 3;
                yield return Attendi(() => r.Arrivati, 40);
                yield return Attendi(() => Vector3.ProjectOnPlane(r.Mano.position - Testa, Vector3.up).magnitude < 1.2f, 40);
                Time.timeScale = 1;
                var verso = Vector3.ProjectOnPlane(r.Mano.position - Testa, Vector3.up);
                Vai(Testa.x, Testa.z, verso);
                yield return new WaitForSeconds(0.8f);
                Scatta("caposquadra");
                yield return Sposta(r.Planimetria, r.Mano.position);
                Scatta("planimetria");
            }

            public IEnumerator FinoAllaFine(bool conNaspo = false)
            {
                yield return Allarme();
                yield return Chiamata();
                if (M.Situazione.Id == "ciabatta-imballaggi" || M.Situazione.Id == "quadro-elettrico")
                {
                    yield return Tensione();
                    Assert.IsFalse(G.Stato("tensione"));
                }
                if (M.Situazione.Id == "scaffalatura-estesa") Scatta("fuoco-esteso", Fuoco + Vector3.up * 2);
                else if (conNaspo) yield return Naspo();
                else yield return Spegni(M.Situazione.Id == "quadro-elettrico" ? "CO2" : "Polvere");
                yield return Tocca();
                yield return Esci();
                yield return Appello();
                Assert.IsTrue(M.Completato("fare-appello"));
                yield return Consegna();
                Scatta("fine");
                Assert.IsFalse(G.InCorso, "Dovrebbe essere finito");
                Assert.AreEqual(0, M.Errori, string.Join(", ", M.Esito.Errori.Select(e => $"{e.Codice} a {e.Ms} ms")));
                if (!_guidata) StringAssert.Contains("Superato", Testi());
            }
        }
    }
}

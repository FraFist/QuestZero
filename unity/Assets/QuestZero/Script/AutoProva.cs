using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>
    /// Controllo del programma già creato, senza toccare mouse e tastiera: "QuestZero.exe -autoprova 1 -foto cartella".
    /// Entra, aspetta l'incendio scelto e prova un estintore per tipo con gli stessi gesti di ComandiPc; scrive l'esito nel log.
    /// </summary>
    public sealed class AutoProva : MonoBehaviour
    {
        ComandiPc _pc;
        string _foto;

        public static string Argomento(string nome)
        {
            var a = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(a, nome);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        void Start()
        {
            Application.runInBackground = true;
            _pc = GetComponent<ComandiPc>();
            _foto = Argomento("-foto") ?? ".";
            StartCoroutine(Prova(int.Parse(Argomento("-autoprova")) - 1));
        }

        static void Scrivi(string testo) => Debug.Log("AUTOPROVA " + testo);

        IEnumerator Premi(string etichetta)
        {
            Button b = null;
            for (var fine = Time.realtimeSinceStartup + 40; b == null && Time.realtimeSinceStartup < fine;)
            {
                b = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x => x.IsInteractable() && x.GetComponentInChildren<TMP_Text>()?.text.StartsWith(etichetta) == true);
                yield return null;
            }
            Scrivi(b != null ? "premo " + etichetta : "MANCA il pulsante " + etichetta);
            yield return new WaitForSeconds(0.5f);
            if (b != null) b.onClick.Invoke();
        }

        void Foto(string nome) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_foto, "autoprova-" + Argomento("-autoprova") + "-" + nome + ".png"));

        /// <summary>In piedi a una certa distanza, con la vista libera.</summary>
        static bool Davanti(Vector3 punto, float metri)
        {
            for (var i = 0; i < 48; i++)
            {
                var piedi = new Vector3(punto.x, punto.y > 3.7f ? 4.08f : 0, punto.z) + Quaternion.Euler(0, 180 + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 7.5f, 0) * Vector3.forward * metri;
                if (Physics.CheckCapsule(piedi + Vector3.up * 0.5f, piedi + Vector3.up * 1.6f, 0.28f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var occhi = piedi + Vector3.up * 1.6f;
                if (Physics.Linecast(occhi, punto + Vector3.up * 0.15f, out var urto, ~0, QueryTriggerInteraction.Ignore) && Vector3.Distance(urto.point, punto) > 0.7f) continue;
                var t = new GameObject("arrivo").transform;
                t.SetPositionAndRotation(piedi, Quaternion.LookRotation(Vector3.ProjectOnPlane(punto - piedi, Vector3.up)));
                Giocatore.Attuale.Sposta(t);
                Destroy(t.gameObject);
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        IEnumerator Prova(int fuoco)
        {
            yield return new WaitForSeconds(2);
            yield return Premi("Prova senza codice");
            GestoreScenario g = null;
            while ((g = FindFirstObjectByType<GestoreScenario>()) == null) yield return null;
            yield return new WaitForSeconds(2);
            g.ScegliSituazione(g.Scenario.Situazioni[fuoco].Id);
            yield return Premi("Inizia");
            while (!g.InCorso) yield return null;
            yield return new WaitForSeconds(2);
            Foto("1-ingresso");
            Scrivi($"in corso, {g.Situazione.Id}, variante {g.Motore.Variante.Id}");
            Time.timeScale = 4;
            for (var fine = Time.realtimeSinceStartup + 90; !g.FuocoAcceso && Time.realtimeSinceStartup < fine;) yield return null;
            Time.timeScale = 1;
            Scrivi("fuoco acceso " + g.FuocoAcceso);
            foreach (var agente in new[] { "schiuma", "co2", "polvere" })
            {
                var e = FindObjectsByType<EstintoreVr>(FindObjectsSortMode.None).Where(x => x.Agente == agente && !x.Mosso)
                    .OrderBy(x => Vector3.Distance(x.transform.position, FuocoVr.Attuale.transform.position)).ToArray().FirstOrDefault(x => Davanti(x.transform.position + Vector3.up * 0.3f, 1.5f));
                if (e == null) { Scrivi(agente + ": nessuno raggiungibile"); continue; }
                yield return new WaitForSeconds(0.3f);
                var centro = e.GetComponentsInChildren<Collider>().First(c => c.enabled).bounds.center;
                for (var i = 0; i < 3 && !e.InMano; i++)
                {
                    _pc.Guarda(centro);
                    yield return null;
                    _pc.Clic();
                    yield return new WaitForSeconds(0.4f);
                }
                Scrivi($"{e.name} in {e.transform.position}, centro {centro}, testa {Giocatore.Attuale.Testa.position}, guarda {Giocatore.Attuale.Testa.forward}, davanti {string.Join(", ", Physics.RaycastAll(Giocatore.Attuale.Testa.position, Giocatore.Attuale.Testa.forward, 3, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance).Select(h => $"{h.collider.name} {h.distance:0.0}"))}");
                Foto("2-" + agente + "-in-mano");
                var preso = e.InMano;
                _pc.TogliSicura();
                yield return new WaitForSeconds(0.4f);
                var prima = g.Motore.Fuoco;
                var posto = Davanti(FuocoVr.Attuale.transform.position, agente == "co2" ? 1.9f : 3.5f);
                yield return new WaitForSeconds(0.2f);
                _pc.Guarda(FuocoVr.Attuale.transform.position + Vector3.up * 0.1f);
                yield return null;
                _pc.TieniPremuto = true;
                var getto = false;
                for (var fine = Time.time + 5; Time.time < fine && g.InCorso;)
                {
                    getto |= Erogatore.Attivo != null && Erogatore.Attivo.StaErogando;
                    if (Mathf.Abs(fine - Time.time - 3.5f) < 0.02f) Foto("3-" + agente + "-getto");
                    yield return null;
                }
                _pc.TieniPremuto = false;
                yield return null;
                Scrivi($"{e.name}: preso {preso}, sicura tolta {e.SpinaTolta}, posto {posto}, getto {getto}, bersaglio {Erogatore.Attivo?.Bersaglio ?? "niente"}, fuoco {prima:0.00} -> {g.Motore.Fuoco:0.00}, acceso {g.FuocoAcceso}");
                _pc.Lascia();
                yield return new WaitForSeconds(0.4f);
                if (!g.FuocoAcceso) break;
            }
            Foto("4-fine");
            Scrivi("fine, errori " + g.Motore.Errori);
            yield return new WaitForSeconds(1);
            Application.Quit();
        }
    }
}

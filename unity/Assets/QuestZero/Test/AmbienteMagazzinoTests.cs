using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuestZero.Vr.Tests
{
    /// <summary>Porte e montacarichi del magazzino dentro il percorso normale, e limiti di peso per il Quest (RNF-2).</summary>
    public class AmbienteMagazzinoTests : ProvaInScena
    {
        AmbienteMagazzino _magazzino;

        IEnumerator Entra()
        {
            yield return Comincia();
            _magazzino = Object.FindFirstObjectByType<AmbienteMagazzino>();
        }

        [UnityTest]
        public IEnumerator RNF2_LoScenarioRestaLeggero()
        {
            yield return Entra();
            var radice = _magazzino.transform;
            // Tutto il magazzino, non quello che si vede da un punto. Limiti alzati il 30/12 con gli arredi (erano 400 e 150 mila):
            // tengono fermo il peso di oggi su PC. Sul visore va misurato prima di pubblicare un'app.
            Assert.Less(radice.GetComponentsInChildren<Renderer>().Length, 700);
            Assert.Less(radice.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null)
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i)) / 3), 800000);
            Assert.IsEmpty(radice.GetComponentsInChildren<Light>().Where(l => l.enabled && l.bakingOutput.lightmapBakeType != LightmapBakeType.Baked));
            Assert.IsNotEmpty(LightmapSettings.lightmaps, "Mancano le luci precalcolate");
            Assert.IsEmpty(radice.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterials.Any(m => m == null)).Select(r => r.name));
        }

        [UnityTest]
        public IEnumerator LePorteSiMuovonoEAllaRipetizioneTornanoComPrima()
        {
            yield return Entra();
            var porte = _magazzino.oggetti.Where(o => o.movimenti.Length > 0 && _magazzino.PuoUsare(o)).ToArray(); // una è bloccata: è un pericolo del giro
            Assert.Greater(porte.Length, 5);
            foreach (var p in porte) _magazzino.Usa(p);
            yield return new WaitForSeconds(porte.Max(p => p.secondi) + 0.5f);
            foreach (var p in porte) Assert.AreEqual(p.iniziale ? 0 : 1, p.Progresso, 0.01f, p.nome);
            Gestore.Interrompi();
            Premi("Ripeti");
            yield return AttendiInizio();
            foreach (var p in porte) Assert.AreEqual(p.iniziale ? 1 : 0, p.Progresso, 0.01f, p.nome);
        }

        [UnityTest]
        public IEnumerator IlMontacarichiPortaSuChiCiEntra()
        {
            yield return Entra();
            var usato = 0;
            _magazzino.MontacarichiUsato += () => usato++;
            _magazzino.Chiama(0);
            yield return new WaitForSeconds(1.5f);
            var v = _magazzino.vano.position;
            Vai(v.x, v.z, Vector3.left);
            _magazzino.Chiama(1);
            yield return new WaitForSeconds(7);
            Assert.AreEqual(2, usato);
            Assert.AreEqual(4.08f, _magazzino.cabina.localPosition.y, 0.01f);
            Assert.Greater(Giocatore.Attuale.Testa.position.y, 5);
        }

        [UnityTest]
        public IEnumerator DallaPartenzaSiCamminaSulPavimento()
        {
            yield return Entra();
            yield return new WaitForSeconds(1);
            Assert.AreEqual(0, Giocatore.Attuale.transform.position.y, 0.15f);
            Foto("magazzino-inizio");
        }
    }
}

using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Conseguenze visibili e sonore dello scenario incendio (RF-2, RNF-3). Solo effetti: punti ed errori
    /// stanno nel motore. Le luci non lampeggiano (RNF-17).
    /// </summary>
    public sealed class EffettiMagazzino : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] ParticleSystem fuoco;
        [SerializeField] ParticleSystem fumo;
        [SerializeField] Light luceFuoco;
        [SerializeField] GameObject spiaAllarme;
        [SerializeField] ZonaPericolo zonaFumo;
        [SerializeField] AudioSource suoni;
        [SerializeField] AudioSource sirena;
        [Tooltip("Passa nella mano destra del partecipante quando sceglie l'estintore giusto.")]
        [SerializeField] GameObject estintoreInMano;

        AudioClip _giusto, _sbagliato;
        Vector3 _dimensioneFuoco;
        float _intensita;

        void Awake()
        {
            _giusto = Tono(880, 0.25f);
            _sbagliato = Tono(220, 0.5f);
            sirena.clip = Tono(660, 1f);
            sirena.loop = true;
            _dimensioneFuoco = fuoco.transform.localScale;
            _intensita = luceFuoco.intensity;
            gestore.Iniziato += Ripristina;
            gestore.ObiettivoCompletato += SuObiettivo;
            gestore.SceltaFatta += SuScelta;
            gestore.ZonaViolata += SuZona;
            gestore.Finito += SuFine;
            Ripristina();
        }

        void OnDestroy()
        {
            gestore.Iniziato -= Ripristina;
            gestore.ObiettivoCompletato -= SuObiettivo;
            gestore.SceltaFatta -= SuScelta;
            gestore.ZonaViolata -= SuZona;
            gestore.Finito -= SuFine;
            Destroy(estintoreInMano); // in mano è fuori da questa scena e non sparirebbe da solo
        }

        void Ripristina()
        {
            Fuoco(1);
            fuoco.Play();
            fumo.Play();
            luceFuoco.enabled = true;
            zonaFumo.Attiva = true;
            spiaAllarme.SetActive(false);
            estintoreInMano.SetActive(false);
            sirena.Stop();
        }

        void SuObiettivo(string obiettivo)
        {
            suoni.PlayOneShot(_giusto);
            switch (obiettivo)
            {
                case "dare-allarme":
                    spiaAllarme.SetActive(true);
                    sirena.Play();
                    break;
                case "raggiungere-estintore":
                    estintoreInMano.transform.SetParent(Giocatore.Attuale.ManoDestra, false);
                    estintoreInMano.SetActive(true);
                    break;
                case "spegnere-incendio":
                    fuoco.Stop();
                    fumo.Stop();
                    luceFuoco.enabled = false;
                    zonaFumo.Attiva = false;
                    break;
            }
        }

        void SuScelta(string scelta, Opzione opzione)
        {
            if (opzione.Corretta) return;
            suoni.PlayOneShot(_sbagliato);
            Fuoco(1.4f);
        }

        void SuZona(Zona zona) => suoni.PlayOneShot(_sbagliato);

        void SuFine(Risultato risultato)
        {
            sirena.Stop();
            estintoreInMano.SetActive(false);
        }

        void Fuoco(float scala)
        {
            fuoco.transform.localScale = _dimensioneFuoco * scala;
            luceFuoco.intensity = _intensita * scala;
        }

        // Suoni generati: segnaposto finché non ci sono file audio veri.
        static AudioClip Tono(float frequenza, float secondi)
        {
            const int campioni = 24000;
            var dati = new float[(int)(campioni * secondi)];
            for (var i = 0; i < dati.Length; i++)
            {
                var bordo = Mathf.Min(1, Mathf.Min(i, dati.Length - i) / 500f); // niente scatti all'inizio e alla fine
                dati[i] = 0.25f * bordo * Mathf.Sin(2 * Mathf.PI * frequenza * i / campioni);
            }
            var clip = AudioClip.Create("tono", dati.Length, 1, campioni, false);
            clip.SetData(dati, 0);
            return clip;
        }
    }
}

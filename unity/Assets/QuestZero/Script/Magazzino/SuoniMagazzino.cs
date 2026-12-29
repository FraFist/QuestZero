using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Sirena dopo l'allarme e due suoni brevi per giusto e sbagliato. Generati qui: nessun file di terzi.</summary>
    public sealed class SuoniMagazzino : ParteIncendio
    {
        [SerializeField] AudioSource suoni, sirena;

        AudioClip _giusto, _sbagliato;

        void Awake()
        {
            _giusto = Tono(0.25f, _ => 880);
            _sbagliato = Tono(0.5f, _ => 220);
            sirena.clip = Tono(2, t => t < 1 ? 720 : 960);
            sirena.loop = true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.ObiettivoCompletato += SuObiettivo;
            Incendio.Gestore.ErroreCommesso += SuErrore;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore == null) return;
            Incendio.Gestore.ObiettivoCompletato -= SuObiettivo;
            Incendio.Gestore.ErroreCommesso -= SuErrore;
        }

        void SuObiettivo(string obiettivo)
        {
            suoni.PlayOneShot(_giusto);
            if (obiettivo == "dare-allarme") sirena.Play();
        }

        void SuErrore(ErroreAvvenuto _) => suoni.PlayOneShot(_sbagliato);
        protected override void Ripristina() => sirena.Stop();
        protected override void Fine() => sirena.Stop();

        static AudioClip Tono(float secondi, System.Func<float, float> frequenza)
        {
            const int campioni = 24000;
            var dati = new float[(int)(campioni * secondi)];
            float fase = 0;
            for (var i = 0; i < dati.Length; i++)
            {
                fase += 2 * Mathf.PI * frequenza(i / (float)campioni) / campioni;
                dati[i] = 0.25f * Mathf.Min(1, Mathf.Min(i, dati.Length - i) / 500f) * Mathf.Sin(fase);
            }
            var clip = AudioClip.Create("tono", dati.Length, 1, campioni, false);
            clip.SetData(dati, 0);
            return clip;
        }
    }
}

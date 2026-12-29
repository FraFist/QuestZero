using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Sirena dopo l'allarme, generata qui, e voce degli altoparlanti quando si deve uscire. Nessun suono dice se si fa bene o male.</summary>
    public sealed class SuoniMagazzino : ParteIncendio
    {
        const float Volume = 0.25f; // si deve ancora sentire il collega

        [SerializeField] AudioSource sirena, altoparlanti;
        [SerializeField] AudioClip evacuazione, allarmeRicevuto;

        void Awake()
        {
            sirena.clip = Tono(2, t => t < 1 ? 720 : 960);
            sirena.loop = true;
        }

        void Update() => sirena.volume = altoparlanti.isPlaying ? Volume * 0.25f : Volume;

        void Voce(string _) => altoparlanti.PlayOneShot(evacuazione);

        protected override void OnEnable()
        {
            base.OnEnable();
            Incendio.Gestore.ObiettivoCompletato += SuObiettivo;
            Incendio.Gestore.Messaggio += Voce;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Incendio.Gestore == null) return;
            Incendio.Gestore.ObiettivoCompletato -= SuObiettivo;
            Incendio.Gestore.Messaggio -= Voce;
        }

        void SuObiettivo(string obiettivo)
        {
            if (obiettivo != "dare-allarme") return;
            sirena.Play();
            altoparlanti.clip = allarmeRicevuto;
            altoparlanti.PlayDelayed(1);
        }

        protected override void Ripristina() => Zitto();
        protected override void Fine() => Zitto();

        void Zitto()
        {
            sirena.Stop();
            altoparlanti.Stop();
        }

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

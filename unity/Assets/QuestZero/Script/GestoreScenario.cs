using System;
using QuestZero.Scenario;
using QuestZero.Tracciamento;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Collega gli oggetti della scena al motore dello scenario e avvisa chi mostra gli effetti.
    /// Vale per qualunque scenario: cambiano solo i due file JSON (RNF-14).
    /// </summary>
    public sealed class GestoreScenario : MonoBehaviour
    {
        [SerializeField] TextAsset catalogo;
        [SerializeField] TextAsset regia;
        [Tooltip("Tutto ciò che si vede e si sente: resta spento finché il partecipante non entra.")]
        [SerializeField] GameObject ambiente;
        [SerializeField] Transform partenza;

        public DefinizioneScenario Scenario { get; private set; }
        /// <summary>Tentativo in corso o appena finito; null prima del primo.</summary>
        public MotoreScenario Motore { get; private set; }
        public bool InCorso => Motore != null && Motore.InCorso;

        public event Action Iniziato;
        /// <summary>Dopo ogni azione: obiettivi, punti o errori possono essere cambiati.</summary>
        public event Action Cambiato;
        public event Action<string> ObiettivoCompletato;
        public event Action<string, Opzione> SceltaFatta;
        public event Action<Zona> ZonaViolata;
        public event Action<Risultato> Finito;
        /// <summary>Oggetto usato da troppo lontano: non conta come scelta né come errore.</summary>
        public event Action TroppoLontano;

        public Transform Partenza => partenza;

        void Awake()
        {
            Scenario = DefinizioneScenario.Leggi(catalogo.text, regia.text);
            MostraAmbiente(false);
        }

        public void MostraAmbiente(bool visibile) => ambiente.SetActive(visibile);

        public void Inizia(IRegistroEventi registro)
        {
            Motore = new MotoreScenario(Scenario, registro, () => (long)(Time.realtimeSinceStartupAsDouble * 1000));
            Motore.Inizia();
            Iniziato?.Invoke();
            Cambiato?.Invoke();
        }

        public void Completa(string obiettivo)
        {
            if (!InCorso || !Motore.CompletaObiettivo(obiettivo)) return;
            ObiettivoCompletato?.Invoke(obiettivo);
            Aggiorna();
        }

        public void Scegli(string scelta, string opzione)
        {
            if (!InCorso) return;
            var fatta = Motore.Scegli(scelta, opzione);
            if (fatta == null) return;
            SceltaFatta?.Invoke(scelta, fatta);
            if (fatta.Completa != null) ObiettivoCompletato?.Invoke(fatta.Completa);
            Aggiorna();
        }

        public void EntraInZona(string zona)
        {
            if (!InCorso) return;
            ZonaViolata?.Invoke(Motore.EntraInZona(zona));
            Aggiorna();
        }

        public void SegnalaLontano()
        {
            if (InCorso) TroppoLontano?.Invoke();
        }

        /// <summary>Comando di interruzione del partecipante: ha effetto subito (RNF-16).</summary>
        public void Interrompi()
        {
            if (!InCorso) return;
            Motore.Interrompi();
            Aggiorna();
        }

        void Aggiorna()
        {
            Cambiato?.Invoke();
            if (Motore.Esito != null) Finito?.Invoke(Motore.Esito);
        }
    }
}

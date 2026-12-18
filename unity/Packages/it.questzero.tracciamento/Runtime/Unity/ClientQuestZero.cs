using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace QuestZero.Tracciamento.Unity
{
    /// <summary>
    /// Punto di accesso per la scena: abbinamento, eventi e invio in background.
    /// Va messo una sola volta nella prima scena; resta attivo quando la scena cambia.
    /// </summary>
    public sealed class ClientQuestZero : MonoBehaviour
    {
        [SerializeField] ConfigurazioneBackend configurazione = null;

        readonly CancellationTokenSource _chiusura = new CancellationTokenSource();
        ArchivioSessioni _archivio;
        Abbinamento _abbinamento;
        InvioEventi _invio;

        public static ClientQuestZero Istanza { get; private set; }

        /// <summary>Sessione abbinata, anche prima di un riavvio; null se serve un codice.</summary>
        public ArchivioSessione Sessione => _archivio.Corrente;

        /// <summary>Il token non vale più: chiedere un nuovo codice al formatore. La coda resta su disco.</summary>
        public bool ServeNuovoCodice => _invio.ServeNuovoCodice;

        void Awake()
        {
            if (Istanza != null)
            {
                Destroy(gameObject);
                return;
            }
            Istanza = this;
            DontDestroyOnLoad(gameObject);

            var http = new TrasportoUnity();
            var cartella = Path.Combine(Application.persistentDataPath, "sessioni");
            _archivio = new ArchivioSessioni(cartella, () => DateTime.UtcNow, Avvisa);
            _abbinamento = new Abbinamento(http, configurazione.IndirizzoBase, Application.version, _archivio);
            _invio = new InvioEventi(http, configurazione.IndirizzoBase, _archivio, Avvisa);
            _ = _invio.EseguiAsync(_chiusura.Token);
        }

        void OnDestroy()
        {
            if (Istanza == this) Istanza = null;
            _chiusura.Cancel();
        }

        public Task<EsitoAbbinamento> AbbinaAsync(string codice) =>
            _abbinamento.AbbinaAsync(codice, _chiusura.Token);

        /// <summary>Registratore per la sessione corrente. La versione è quella del catalogo dello scenario.</summary>
        public RegistratoreEventi CreaRegistratore(string versioneScenario) =>
            new RegistratoreEventi(Sessione, versioneScenario, Application.version, () => DateTime.UtcNow);

        static void Avvisa(string messaggio) => Debug.LogWarning("[QuestZero] " + messaggio);
    }
}

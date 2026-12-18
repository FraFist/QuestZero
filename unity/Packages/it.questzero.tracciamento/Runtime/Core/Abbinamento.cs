using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace QuestZero.Tracciamento
{
    public enum EsitoAbbinamento
    {
        Abbinato,
        /// <summary>Non sono 6 cifre: "Inserisci 6 cifre".</summary>
        FormatoErrato,
        /// <summary>Sbagliato, scaduto o già usato: "Codice non valido, chiedi un nuovo codice al formatore".</summary>
        CodiceNonValido,
        /// <summary>"Riprova tra qualche minuto".</summary>
        TroppiTentativi,
        /// <summary>Rete assente o errore del server: riprovare tra qualche secondo.</summary>
        ProblemaTemporaneo,
    }

    /// <summary>Corpo della risposta 200 di "pair".</summary>
    internal sealed class RispostaAbbinamento
    {
        public string SessionId;
        public string SessionToken;
        public string ScenarioId;
        public bool PrivacyRichiesta;
        public string VersioneInformativa;
    }

    /// <summary>Abbinamento con il codice di 6 cifre (contratto, "Avvio sul visore"; RF-11, RNF-11).</summary>
    public sealed class Abbinamento
    {
        readonly ITrasportoHttp _http;
        readonly string _url;
        readonly string _versioneClient;
        readonly ArchivioSessioni _archivio;

        public Abbinamento(ITrasportoHttp http, string indirizzoBase, string versioneClient, ArchivioSessioni archivio)
        {
            _http = http;
            _url = IndirizzoBackend.Valida(indirizzoBase) + "/pair";
            _versioneClient = versioneClient;
            _archivio = archivio;
        }

        /// <summary>Se l'esito è Abbinato, token e sessione sono già salvati in ArchivioSessioni.Corrente.</summary>
        public async Task<EsitoAbbinamento> AbbinaAsync(string codice, CancellationToken ct = default)
        {
            if (codice == null || codice.Length != 6 || !codice.All(c => c >= '0' && c <= '9'))
                return EsitoAbbinamento.FormatoErrato;

            var corpo = new JObject { ["pairingCode"] = codice, ["clientVersion"] = _versioneClient };
            var risposta = await _http.PostJsonAsync(_url, corpo.ToString(Formatting.None), null, ct);
            switch (risposta.Status)
            {
                case 200: break;
                case 400: return EsitoAbbinamento.FormatoErrato;
                case 404: return EsitoAbbinamento.CodiceNonValido;
                case 429: return EsitoAbbinamento.TroppiTentativi;
                default: return EsitoAbbinamento.ProblemaTemporaneo;
            }

            var dati = Json.Oggetto(risposta.Corpo);
            var abbinamento = new RispostaAbbinamento
            {
                SessionId = Json.Testo(dati, "sessionId"),
                SessionToken = Json.Testo(dati, "sessionToken"),
                ScenarioId = Json.Testo(dati, "scenarioId"),
                PrivacyRichiesta = dati != null && Json.Vero(dati, "privacyRequired"),
                VersioneInformativa = Json.Testo(dati, "privacyNoticeVersion"),
            };
            // Un 200 senza i dati attesi non viene dal nostro backend (es. pagina di accesso di un Wi-Fi).
            if (!Guid.TryParse(abbinamento.SessionId, out _) || string.IsNullOrEmpty(abbinamento.SessionToken) ||
                string.IsNullOrEmpty(abbinamento.ScenarioId))
                return EsitoAbbinamento.ProblemaTemporaneo;

            _archivio.Abbina(abbinamento);
            return EsitoAbbinamento.Abbinato;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace QuestZero.Tracciamento.Tests
{
    /// <summary>Backend in memoria con le regole del contratto: codici, token, doppioni, seq unico.</summary>
    internal sealed class BackendFinto : ITrasportoHttp
    {
        public const string Url = "https://esempio.test/functions/v1";

        public readonly Dictionary<string, string> Codici = new Dictionary<string, string>();
        public readonly Dictionary<string, string> Token = new Dictionary<string, string>();
        public readonly List<JObject> Salvati = new List<JObject>();
        public readonly List<string> Richieste = new List<string>();
        public bool PrivacyRichiesta;
        /// <summary>Situazione restituita da "pair" (RF-37); null come uno scenario senza situazioni.</summary>
        public string Situazione = "quadro-elettrico";
        /// <summary>Null = backend che non conosce ancora la guida (prima della 0.12).</summary>
        public bool? Guidata;

        /// <summary>Guasto prima (la richiesta non arriva) o dopo il salvataggio (si perde la risposta).</summary>
        public Func<HttpRisposta?> PrimaDiSalvare = () => null;
        public Func<HttpRisposta?> DopoAverSalvato = () => null;
        public Func<JObject, string> Rifiuta = _ => null;

        public string NuovaSessione(string codice)
        {
            var id = Guid.NewGuid().ToString();
            Codici[codice] = id;
            return id;
        }

        public Task<HttpRisposta> PostJsonAsync(string url, string json, string bearer, CancellationToken ct)
        {
            Richieste.Add(json);
            return Task.FromResult(
                PrimaDiSalvare() ?? (url == Url + "/pair" ? Pair(json) : Events(url, json, bearer)));
        }

        HttpRisposta Pair(string json)
        {
            var codice = (string)JObject.Parse(json)["pairingCode"];
            if (!Codici.TryGetValue(codice, out var sessione)) return new HttpRisposta(404, "{}");
            Codici.Remove(codice);
            var token = "token-" + Guid.NewGuid();
            Token[token] = sessione;
            var risposta = new JObject
            {
                ["sessionId"] = sessione,
                ["sessionToken"] = token,
                ["scenarioId"] = "incendio-magazzino",
                ["situationId"] = Situazione,
                ["privacyRequired"] = PrivacyRichiesta,
                ["privacyNoticeVersion"] = "2026-12-01",
                // Come il backend: il massimo già salvato per la sessione.
                ["lastSeq"] = Salvati.Where(e => (string)e["sessionId"] == sessione)
                    .Select(e => (int)e["seq"]).DefaultIfEmpty(0).Max(),
                ["lastAttemptNumber"] = Salvati
                    .Where(e => (string)e["sessionId"] == sessione && (string)e["type"] == "scenario.started")
                    .Select(e => (int)e["payload"]["attemptNumber"]).DefaultIfEmpty(0).Max(),
            };
            if (Guidata != null) risposta["guided"] = Guidata;
            return new HttpRisposta(200, risposta.ToString());
        }

        HttpRisposta Events(string url, string json, string bearer)
        {
            if (url != Url + "/events") return new HttpRisposta(404, "");
            if (bearer == null || !Token.TryGetValue(bearer, out var sessione)) return new HttpRisposta(401, "{}");
            var eventi = JArray.Parse(json).Cast<JObject>().ToList();
            if (eventi.Count == 0) return new HttpRisposta(400, "{}");
            if (eventi.Count > 100) return new HttpRisposta(413, "{}");
            if (eventi.Any(e => (string)e["sessionId"] != sessione)) return new HttpRisposta(403, "{}");

            var accettati = new JArray();
            var rifiutati = new JArray();
            foreach (var e in eventi)
            {
                var id = (string)e["eventId"];
                var motivo = Rifiuta(e);
                if (motivo == null && Salvati.All(s => (string)s["eventId"] != id))
                {
                    if (Salvati.Any(s => (string)s["sessionId"] == sessione && (int)s["seq"] == (int)e["seq"]))
                        motivo = "seq già usato";
                    else
                        Salvati.Add(e);
                }
                if (motivo == null) accettati.Add(id);
                else rifiutati.Add(new JObject { ["eventId"] = id, ["reason"] = motivo });
            }
            return DopoAverSalvato() ??
                   new HttpRisposta(200, new JObject { ["accepted"] = accettati, ["rejected"] = rifiutati }.ToString());
        }
    }
}

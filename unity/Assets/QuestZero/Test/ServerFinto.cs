using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Server HTTP vero, solo su questo PC, che risponde come il contratto a /pair e /events.
    /// Non sostituisce la prova con Supabase.
    /// </summary>
    internal sealed class ServerFinto : IDisposable
    {
        public const string Codice = "482913";
        const string Token = "token-di-prova";

        readonly HttpListener _ascolto = new HttpListener();
        readonly string _sessione = Guid.NewGuid().ToString();
        readonly List<JObject> _eventi = new List<JObject>();

        public readonly string Indirizzo;
        public volatile string Scenario = "incendio-magazzino";
        public volatile bool Guasto;
        public volatile int Respinte;
        public volatile int Abbinamenti;

        public List<JObject> Eventi
        {
            get { lock (_eventi) return _eventi.ToList(); }
        }

        public ServerFinto()
        {
            var libera = new TcpListener(IPAddress.Loopback, 0);
            libera.Start();
            var porta = ((IPEndPoint)libera.LocalEndpoint).Port;
            libera.Stop();
            Indirizzo = $"http://127.0.0.1:{porta}/functions/v1";
            _ascolto.Prefixes.Add($"http://127.0.0.1:{porta}/");
            _ascolto.Start();
            Task.Run(Ascolta);
        }

        async Task Ascolta()
        {
            try
            {
                while (true)
                {
                    var c = await _ascolto.GetContextAsync();
                    string corpo;
                    using (var r = new StreamReader(c.Request.InputStream, Encoding.UTF8)) corpo = r.ReadToEnd();
                    var (stato, risposta) = Rispondi(c.Request, corpo);
                    var dati = Encoding.UTF8.GetBytes(risposta.ToString());
                    c.Response.StatusCode = stato;
                    c.Response.ContentType = "application/json";
                    c.Response.OutputStream.Write(dati, 0, dati.Length);
                    c.Response.Close();
                }
            }
            catch (ObjectDisposedException) { } // chiuso da Dispose
        }

        (int, JObject) Rispondi(HttpListenerRequest r, string corpo)
        {
            if (r.Url.AbsolutePath.EndsWith("/pair"))
            {
                Abbinamenti++;
                if ((string)JObject.Parse(corpo)["pairingCode"] != Codice) return (404, new JObject());
                return (200, new JObject
                {
                    ["sessionId"] = _sessione, ["sessionToken"] = Token, ["scenarioId"] = Scenario,
                    ["privacyRequired"] = true, ["privacyNoticeVersion"] = "2026-12-01",
                });
            }
            if (Guasto)
            {
                Respinte++;
                return (503, new JObject());
            }
            if (r.Headers["Authorization"] != "Bearer " + Token) return (401, new JObject());
            var accettati = new JArray();
            lock (_eventi)
                foreach (var e in JArray.Parse(corpo).Cast<JObject>())
                {
                    accettati.Add(e["eventId"]);
                    if (_eventi.All(x => (string)x["eventId"] != (string)e["eventId"])) _eventi.Add(e);
                }
            return (200, new JObject { ["accepted"] = accettati, ["rejected"] = new JArray() });
        }

        public void Dispose() => _ascolto.Close();
    }
}

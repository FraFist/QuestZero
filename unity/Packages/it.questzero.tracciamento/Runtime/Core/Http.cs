using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace QuestZero.Tracciamento
{
    /// <summary>Risposta HTTP. Status 0 = il server non ha risposto (rete assente, timeout).</summary>
    public readonly struct HttpRisposta
    {
        public readonly int Status;
        public readonly string Corpo;

        public HttpRisposta(int status, string corpo)
        {
            Status = status;
            Corpo = corpo ?? "";
        }
    }

    /// <summary>
    /// Chi fa davvero le chiamate di rete: UnityWebRequest sul visore, un finto backend nei test.
    /// Un problema di rete non lancia eccezioni: restituisce Status 0.
    /// </summary>
    public interface ITrasportoHttp
    {
        Task<HttpRisposta> PostJsonAsync(string url, string json, string bearer, CancellationToken ct);
    }

    public static class IndirizzoBackend
    {
        /// <summary>
        /// Controlla l'indirizzo base e toglie la barra finale. I dati viaggiano cifrati (RNF-12):
        /// http è ammesso solo verso il PC di sviluppo nella rete locale.
        /// </summary>
        public static string Valida(string indirizzo)
        {
            if (!Uri.TryCreate(indirizzo?.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != "https" && uri.Scheme != "http"))
                throw new ArgumentException("Indirizzo del backend non valido: " + indirizzo);
            if (uri.Scheme == "http" && !ReteLocale(uri))
                throw new ArgumentException("Fuori dalla rete locale serve https (RNF-12): " + indirizzo);
            return uri.AbsoluteUri.TrimEnd('/');
        }

        static bool ReteLocale(Uri uri)
        {
            if (uri.IsLoopback) return true;
            if (!IPAddress.TryParse(uri.Host, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
                return false;
            var b = ip.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }
    }

    /// <summary>
    /// Lettura del JSON campo per campo. Niente conversione automatica in classi: sul Quest (IL2CPP)
    /// Unity può togliere dalla build i campi usati solo per quella via.
    /// </summary>
    internal static class Json
    {
        /// <summary>L'oggetto JSON nel testo, oppure null se il testo è altro.</summary>
        public static JObject Oggetto(string testo)
        {
            try
            {
                // Le date restano testo: Json.NET altrimenti le riscrive in un altro formato.
                using (var lettore = new JsonTextReader(new StringReader(testo))
                           { DateParseHandling = DateParseHandling.None })
                    return JToken.ReadFrom(lettore) as JObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Il campo se è una stringa, altrimenti null.</summary>
        public static string Testo(JToken oggetto, string campo)
        {
            var valore = (oggetto as JObject)?[campo];
            return valore != null && valore.Type == JTokenType.String ? (string)valore : null;
        }

        /// <summary>Il campo se è un intero, altrimenti 0.</summary>
        public static int Intero(JObject oggetto, string campo)
        {
            var valore = oggetto[campo];
            return valore != null && valore.Type == JTokenType.Integer ? (int)valore : 0;
        }

        public static bool Vero(JObject oggetto, string campo)
        {
            var valore = oggetto[campo];
            return valore != null && valore.Type == JTokenType.Boolean && (bool)valore;
        }

        /// <summary>Null se il campo manca o non è un booleano.</summary>
        public static bool? VeroOFalso(JObject oggetto, string campo)
        {
            var valore = oggetto?[campo];
            return valore != null && valore.Type == JTokenType.Boolean ? (bool)valore : (bool?)null;
        }
    }
}

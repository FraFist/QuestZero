using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace QuestZero.Tracciamento.Unity
{
    /// <summary>Chiamate HTTP con UnityWebRequest. Da usare dal thread principale.</summary>
    public sealed class TrasportoUnity : ITrasportoHttp
    {
        const int TimeoutSecondi = 15;

        public async Task<HttpRisposta> PostJsonAsync(string url, string json, string bearer, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = TimeoutSecondi;
                // Il token non deve seguire un reindirizzamento verso un altro indirizzo.
                req.redirectLimit = 0;
                req.SetRequestHeader("Content-Type", "application/json");
                if (bearer != null) req.SetRequestHeader("Authorization", "Bearer " + bearer);

                var fine = new TaskCompletionSource<bool>();
                req.SendWebRequest().completed += _ => fine.TrySetResult(true);
                using (ct.Register(() => fine.TrySetCanceled()))
                    await fine.Task;
                // responseCode è 0 se il server non ha risposto.
                return new HttpRisposta((int)req.responseCode, req.downloadHandler.text);
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace QuestZero.Vr.Tests
{
    /// <summary>
    /// Riprese per il video di presentazione: partite automatiche viste dagli occhi di chi gioca. Non sono prove: senza la
    /// variabile QZ_VIDEO (la cartella dove scrivere) non fanno nulla.
    /// </summary>
    public class VideoTests : ProvaInScena
    {
        sealed class Ripresa : MonoBehaviour
        {
            const int Largo = 1920, Alto = 1080, Fps = 30;
            Camera _camera;
            RenderTexture _rt;
            Texture2D _foto;
            Process _ffmpeg;
            readonly List<string> _tempi = new List<string>();
            string _nome, _cartello;
            int _n;
            public Func<string> Cartello;
            Func<bool> _via;

            public static Ripresa Comincia(string nome, Func<bool> via = null)
            {
                var r = new GameObject("Ripresa").AddComponent<Ripresa>();
                DontDestroyOnLoad(r.gameObject);
                r._nome = Path.Combine(Environment.GetEnvironmentVariable("QZ_VIDEO"), nome);
                r._camera = r.gameObject.AddComponent<Camera>();
                r._rt = new RenderTexture(Largo, Alto, 24) { antiAliasing = 4 };
                r._foto = new Texture2D(Largo, Alto, TextureFormat.RGB24, false);
                r._ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg",
                    $"-v error -y -f rawvideo -pix_fmt rgb24 -s {Largo}x{Alto} -r {Fps} -i - -vf vflip -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p \"{r._nome}.mp4\"")
                { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
                r._via = via;
                if (via == null) r.Segui(1);
                r.StartCoroutine(r.Gira());
                return r;
            }

            /// <summary>Lo sguardo del giocatore automatico scatta da un punto all'altro: la ripresa lo segue con morbidezza.</summary>
            void Segui(float quanto)
            {
                var testa = Giocatore.Attuale.Testa;
                var lontano = Vector3.Distance(transform.position, testa.position) > 1.5f;
                transform.position = lontano ? testa.position : Vector3.Lerp(transform.position, testa.position, Mathf.Max(quanto, 0.4f));
                transform.rotation = lontano ? testa.rotation : Quaternion.Slerp(transform.rotation, testa.rotation, quanto);
            }

            IEnumerator Gira()
            {
                var fine = new WaitForEndOfFrame();
                // Il collegamento con il codice va a tempo vero: si riprende da quando la partita comincia.
                while (_via != null && !_via()) yield return null;
                if (_via != null) Segui(1);
                Time.captureFramerate = Fps;
                while (true)
                {
                    yield return Application.isBatchMode ? null : fine;
                    if (Giocatore.Attuale == null) continue;
                    var vera = Giocatore.Attuale.Testa.GetComponent<Camera>();
                    _camera.CopyFrom(vera);
                    _camera.enabled = false;
                    _camera.fieldOfView = 65;
                    _camera.targetTexture = _rt;
                    Segui(1 - Mathf.Exp(-5f / Fps));
                    _camera.Render();
                    RenderTexture.active = _rt;
                    _foto.ReadPixels(new Rect(0, 0, Largo, Alto), 0, 0);
                    RenderTexture.active = null;
                    var dati = _foto.GetRawTextureData();
                    _ffmpeg.StandardInput.BaseStream.Write(dati, 0, dati.Length);
                    var c = Cartello?.Invoke();
                    if (c != _cartello) _tempi.Add($"{_n / (float)Fps:0.0}\t{c}");
                    _cartello = c;
                    _n++;
                }
            }

            public void Fine()
            {
                StopAllCoroutines();
                Time.captureFramerate = 0;
                _ffmpeg.StandardInput.Close();
                _ffmpeg.WaitForExit(60000);
                File.WriteAllLines(_nome + ".txt", _tempi);
                Object.Destroy(gameObject);
            }
        }

        static void SoloSeRichiesto()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("QZ_VIDEO"))) Assert.Ignore("Serve QZ_VIDEO");
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator PartitaGuidata([Values("banco-1", "uscita-sud", "scaffale-3")] string variante)
        {
            SoloSeRichiesto();
            var r = Ripresa.Comincia("guidata-" + variante, () => Gestore != null && Gestore.InCorso);
            r.Cartello = () => Gestore == null || !Gestore.InCorso ? null : Gestore.Cartello?.Id;
            try
            {
                using (var pc = new Partita.Pc(new Partita(this, variante, guidata: true))) yield return pc.SegueLaGuida();
                yield return new WaitForSeconds(6); // la scheda finale
            }
            finally { r.Fine(); }
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Sbaglio([Values("schiuma-su-tensione", "acqua-su-solvente", "co2-sul-cartone")] string quale)
        {
            SoloSeRichiesto();
            var p = new Partita(this, quale == "schiuma-su-tensione" ? "banco-1" : quale == "acqua-su-solvente" ? "merci-ovest" : "uscita-sud-est-ovest");
            yield return p.Giro();
            yield return p.Allarme();
            yield return p.Chiamata();
            var r = Ripresa.Comincia("sbaglio-" + quale);
            try
            {
                if (quale == "acqua-su-solvente") yield return p.Naspo(false, "N1");
                else yield return p.Spegni(quale == "co2-sul-cartone" ? "CO2" : "Schiuma", false);
                yield return new WaitForSeconds(5);
            }
            finally { r.Fine(); }
        }
    }
}

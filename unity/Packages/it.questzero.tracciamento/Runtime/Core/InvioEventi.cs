using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace QuestZero.Tracciamento
{
    /// <summary>
    /// Svuota le code verso "events" (contratto, "Trasporto"; RF-12, RNF-9). Un evento lascia il disco
    /// solo quando il backend lo nomina tra gli accettati o i rifiutati.
    /// </summary>
    public sealed class InvioEventi
    {
        enum Esito { Inviato, Temporaneo, SenzaRete, Fermo }

        const int MassimoEventi = 100;
        static readonly TimeSpan Pausa = TimeSpan.FromMilliseconds(250);

        readonly ITrasportoHttp _http;
        readonly string _url;
        readonly ArchivioSessioni _archivio;
        readonly Action<string> _log;
        readonly Func<TimeSpan, CancellationToken, Task> _attendi;

        // Token che il backend ha rifiutato (401): un nuovo abbinamento ne porta uno nuovo e l'invio riparte.
        readonly HashSet<string> _tokenRifiutati = new HashSet<string>();
        // Sessioni ferme per un errore di programma (400, 403): la coda resta su disco fino al riavvio.
        readonly HashSet<string> _sessioniFerme = new HashSet<string>();
        int _dimensione = MassimoEventi;

        /// <summary>La sessione corrente ha bisogno di un nuovo codice dal formatore (401).</summary>
        public bool ServeNuovoCodice =>
            _archivio.Corrente != null && _tokenRifiutati.Contains(_archivio.Corrente.Token);

        public InvioEventi(ITrasportoHttp http, string indirizzoBase, ArchivioSessioni archivio, Action<string> log,
            Func<TimeSpan, CancellationToken, Task> attendi = null)
        {
            _http = http;
            _url = IndirizzoBackend.Valida(indirizzoBase) + "/events";
            _archivio = archivio;
            _log = log;
            _attendi = attendi ?? Task.Delay;
        }

        /// <summary>Attesa prima di riprovare: 2, 4, 8… fino a 60 secondi.</summary>
        internal static TimeSpan Attesa(int fallimentiDiFila) =>
            TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, Math.Min(fallimentiDiFila, 10))));

        /// <summary>Gira per tutta la vita dell'app, separato dal gioco, finché ct non viene annullato.</summary>
        public async Task EseguiAsync(CancellationToken ct)
        {
            var fallimenti = 0;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    bool riuscito;
                    try
                    {
                        riuscito = await InviaTuttoAsync(ct);
                    }
                    catch (Exception e) when (!(e is OperationCanceledException))
                    {
                        // Per esempio il disco che non risponde: l'invio non deve mai morire.
                        _log("Invio eventi: " + e.Message);
                        riuscito = false;
                    }
                    fallimenti = riuscito ? 0 : fallimenti + 1;
                    await _attendi(riuscito ? Pausa : Attesa(fallimenti), ct);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        /// <summary>Manda tutto ciò che può. False = problema temporaneo, conviene aspettare e riprovare.</summary>
        internal async Task<bool> InviaTuttoAsync(CancellationToken ct = default)
        {
            var riuscito = true;
            foreach (var sessione in _archivio.Tutte.ToList())
            {
                var esito = Esito.Inviato;
                while (esito == Esito.Inviato && sessione.InCoda > 0 && PuoInviare(sessione))
                {
                    ct.ThrowIfCancellationRequested();
                    esito = await InviaGruppoAsync(sessione, ct);
                }
                if (esito == Esito.SenzaRete) return false;
                if (esito == Esito.Temporaneo) riuscito = false;
            }
            return riuscito;
        }

        bool PuoInviare(ArchivioSessione s) =>
            !_tokenRifiutati.Contains(s.Token) && !_sessioniFerme.Contains(s.SessionId);

        async Task<Esito> InviaGruppoAsync(ArchivioSessione sessione, CancellationToken ct)
        {
            var gruppo = sessione.Primi(_dimensione);
            var token = sessione.Token;
            var corpo = "[" + string.Join(",", gruppo.Select(e => e.Json)) + "]";
            var risposta = await _http.PostJsonAsync(_url, corpo, token, ct);

            switch (risposta.Status)
            {
                case 200:
                    return Conferma(sessione, gruppo, risposta.Corpo);
                case 0:
                    return Esito.SenzaRete;
                case 401:
                    _tokenRifiutati.Add(token);
                    _log("Token di sessione rifiutato: serve un nuovo codice. Eventi in coda: " + sessione.InCoda);
                    return Esito.Fermo;
                case 413 when gruppo.Count > 1:
                    _dimensione = gruppo.Count / 2;
                    return Esito.Inviato; // il prossimo giro riprova con un gruppo più piccolo
                case 400:
                case 403:
                case 413:
                    _sessioniFerme.Add(sessione.SessionId);
                    _log($"Errore di programma nell'invio ({risposta.Status}): {risposta.Corpo}. " +
                         $"Gli eventi da seq {gruppo[0].Seq} restano su disco.");
                    return Esito.Fermo;
                default:
                    return Esito.Temporaneo;
            }
        }

        Esito Conferma(ArchivioSessione sessione, List<EventoInCoda> gruppo, string corpo)
        {
            var risposta = Json.Oggetto(corpo);
            // Un 200 che non è del nostro backend (es. pagina di accesso di un Wi-Fi) non conferma nulla.
            if (!(risposta?["accepted"] is JArray accettati) || !(risposta["rejected"] is JArray rifiutati))
                return Esito.Temporaneo;

            var gestiti = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in accettati) gestiti.Add(id.ToString());
            foreach (var r in rifiutati)
            {
                var id = Json.Testo(r, "eventId");
                _log($"Evento rifiutato {id}: {Json.Testo(r, "reason")}");
                if (id != null) gestiti.Add(id);
            }
            var daTogliere = gruppo.Where(e => gestiti.Contains(e.EventId)).ToList();
            if (daTogliere.Count > 0) sessione.Rimuovi(daTogliere);
            return daTogliere.Count == gruppo.Count ? Esito.Inviato : Esito.Temporaneo;
        }
    }
}

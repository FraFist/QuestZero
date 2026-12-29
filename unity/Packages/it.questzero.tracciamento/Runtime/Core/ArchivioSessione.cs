using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace QuestZero.Tracciamento
{
    /// <summary>Evento in coda: il JSON è già quello definitivo, un reinvio manda lo stesso testo.</summary>
    internal sealed class EventoInCoda
    {
        public readonly int Seq;
        public readonly string EventId;
        public readonly string Json;

        public EventoInCoda(int seq, string eventId, string json)
        {
            Seq = seq;
            EventId = eventId;
            Json = json;
        }
    }

    /// <summary>
    /// Una sessione sul disco del visore (RNF-9): stato (token, ultimo seq) e coda, un file per evento.
    /// Ogni sessione ha la propria cartella, perché i suoi eventi partono solo con il suo token.
    /// </summary>
    public sealed class ArchivioSessione
    {
        sealed class Stato
        {
            public string SessionId;
            public string Token;
            public string ScenarioId;
            public string SituationId;
            public bool? Guidata;
            public bool PrivacyRichiesta;
            public string VersioneInformativa;
            public string InformativaAccettata;
            public DateTime AbbinataIl;
            public int UltimoSeq;
            public int Tentativi;

            public Stato Copia() => (Stato)MemberwiseClone();

            public string InJson() => new JObject
            {
                ["sessionId"] = SessionId,
                ["sessionToken"] = Token,
                ["scenarioId"] = ScenarioId,
                ["situationId"] = SituationId,
                ["guided"] = Guidata,
                ["privacyRequired"] = PrivacyRichiesta,
                ["privacyNoticeVersion"] = VersioneInformativa,
                ["informativaAccettata"] = InformativaAccettata,
                ["abbinataIl"] = AbbinataIl.ToString("o", CultureInfo.InvariantCulture),
                ["ultimoSeq"] = UltimoSeq,
                ["tentativi"] = Tentativi,
            }.ToString(Formatting.None);

            public static Stato DaJson(string testo)
            {
                var o = Json.Oggetto(testo);
                if (o == null || !Guid.TryParse(Json.Testo(o, "sessionId"), out _) ||
                    !DateTime.TryParse(Json.Testo(o, "abbinataIl"), CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var abbinataIl))
                    return null;
                return new Stato
                {
                    SessionId = Json.Testo(o, "sessionId"),
                    Token = Json.Testo(o, "sessionToken"),
                    ScenarioId = Json.Testo(o, "scenarioId"),
                    SituationId = Json.Testo(o, "situationId"),
                    Guidata = Json.VeroOFalso(o, "guided"),
                    PrivacyRichiesta = Json.Vero(o, "privacyRequired"),
                    VersioneInformativa = Json.Testo(o, "privacyNoticeVersion"),
                    InformativaAccettata = Json.Testo(o, "informativaAccettata"),
                    AbbinataIl = abbinataIl,
                    UltimoSeq = Json.Intero(o, "ultimoSeq"),
                    Tentativi = Json.Intero(o, "tentativi"),
                };
            }
        }

        const string NomeStato = "sessione.json";
        static readonly Encoding Utf8 = new UTF8Encoding(false);

        readonly object _lucchetto = new object();
        readonly string _cartella;
        readonly Action<string> _log;
        readonly SortedDictionary<int, EventoInCoda> _coda = new SortedDictionary<int, EventoInCoda>();
        Stato _stato;
        int _ultimoSeq;

        public string SessionId => _stato.SessionId;
        public string ScenarioId => _stato.ScenarioId;

        /// <summary>Situazione da caricare, scelta dal formatore o estratta per "Casuale" (RF-37); null se nessuna.</summary>
        public string SituationId => _stato.SituationId;

        /// <summary>
        /// Come comincia la sessione (RF-49): true con la guida, false da soli. Null se il backend non conosce la guida:
        /// allora non va offerta, perché ne rifiuterebbe gli eventi.
        /// </summary>
        public bool? Guidata => _stato.Guidata;

        /// <summary>True se va mostrata l'informativa prima di iniziare (RNF-18).</summary>
        public bool PrivacyRichiesta => _stato.PrivacyRichiesta;
        public string VersioneInformativa => _stato.VersioneInformativa;

        /// <summary>Eventi sul disco non ancora confermati dal backend.</summary>
        public int InCoda
        {
            get { lock (_lucchetto) return _coda.Count; }
        }

        internal DateTime AbbinataIl => _stato.AbbinataIl;
        internal string Token => _stato.Token;

        ArchivioSessione(string cartella, Stato stato, Action<string> log)
        {
            _cartella = cartella;
            _stato = stato;
            _log = log;
            LeggiCoda();
        }

        /// <summary>Sessione nuova per questo visore. Va completata con AggiornaAbbinamento.</summary>
        internal static ArchivioSessione Crea(string cartella, string sessionId, Action<string> log)
        {
            Directory.CreateDirectory(cartella);
            return new ArchivioSessione(cartella, new Stato { SessionId = sessionId }, log);
        }

        /// <summary>Rilegge una sessione dopo un riavvio; null se la cartella non ne contiene una valida.</summary>
        internal static ArchivioSessione Carica(string cartella, Action<string> log)
        {
            var file = Path.Combine(cartella, NomeStato);
            if (!File.Exists(file)) return null;
            var stato = Stato.DaJson(File.ReadAllText(file, Utf8));
            if (stato != null) return new ArchivioSessione(cartella, stato, log);
            log("Stato di sessione illeggibile: " + cartella);
            return null;
        }

        /// <summary>
        /// Salva i dati ricevuti da "pair". Se la sessione era già su questo visore,
        /// coda, numerazione e tentativi continuano. Se continua da un altro visore, la numerazione
        /// riparte da quella già salvata dal backend (contratto 0.9): vale il più alto dei due.
        /// </summary>
        internal void AggiornaAbbinamento(RispostaAbbinamento r, DateTime ora)
        {
            lock (_lucchetto)
            {
                Modifica(s =>
                {
                    s.Token = r.SessionToken;
                    s.ScenarioId = r.ScenarioId;
                    s.SituationId = r.SituationId;
                    s.Guidata = r.Guidata;
                    s.UltimoSeq = Math.Max(Math.Max(s.UltimoSeq, _ultimoSeq), r.UltimoSeq);
                    s.Tentativi = Math.Max(s.Tentativi, r.UltimoTentativo);
                    s.VersioneInformativa = r.VersioneInformativa;
                    // L'accettazione può essere ancora in coda: non si chiede due volte.
                    s.PrivacyRichiesta = r.PrivacyRichiesta &&
                                         (s.InformativaAccettata == null || s.InformativaAccettata != r.VersioneInformativa);
                    s.AbbinataIl = ora;
                });
                _ultimoSeq = Math.Max(_ultimoSeq, _stato.UltimoSeq);
            }
        }

        void LeggiCoda()
        {
            _ultimoSeq = _stato.UltimoSeq;
            foreach (var file in Directory.GetFiles(_cartella, "evento-*.json"))
            {
                var numero = Path.GetFileNameWithoutExtension(file).Substring("evento-".Length);
                if (!int.TryParse(numero, NumberStyles.None, CultureInfo.InvariantCulture, out var seq)) continue;
                _ultimoSeq = Math.Max(_ultimoSeq, seq);
                var json = File.ReadAllText(file, Utf8);
                var evento = Json.Oggetto(json);
                var id = Json.Testo(evento, "eventId");
                if (id != null && Json.Intero(evento, "seq") == seq)
                    _coda[seq] = new EventoInCoda(seq, id, json);
                else
                    // Non si cancella: resta sul visore per poterlo esaminare.
                    _log($"Evento {seq} illeggibile, escluso dalla coda: {file}");
            }
        }

        /// <summary>
        /// Assegna il prossimo seq e scrive l'evento su disco. Quando ritorna, l'evento è salvo;
        /// se la scrittura fallisce lancia un'eccezione e il seq non è consumato (niente buchi).
        /// </summary>
        internal void Accoda(JObject evento)
        {
            lock (_lucchetto)
            {
                var seq = _ultimoSeq + 1;
                evento["seq"] = seq;
                var json = evento.ToString(Formatting.None);
                ScriviFile(FileEvento(seq), json);
                _ultimoSeq = seq;
                _coda[seq] = new EventoInCoda(seq, (string)evento["eventId"], json);
            }
        }

        internal List<EventoInCoda> Primi(int quanti)
        {
            lock (_lucchetto) return _coda.Values.Take(quanti).ToList();
        }

        /// <summary>Toglie dalla coda gli eventi a cui il backend ha risposto.</summary>
        internal void Rimuovi(IEnumerable<EventoInCoda> eventi)
        {
            lock (_lucchetto)
            {
                // L'ultimo seq va su disco PRIMA di cancellare i file: dopo un riavvio
                // a coda vuota la numerazione non deve ripartire da 1.
                if (_stato.UltimoSeq < _ultimoSeq) Modifica(s => s.UltimoSeq = _ultimoSeq);
                foreach (var e in eventi)
                {
                    File.Delete(FileEvento(e.Seq));
                    _coda.Remove(e.Seq);
                }
            }
        }

        /// <summary>Numero del prossimo tentativo, già salvato su disco.</summary>
        internal int NuovoTentativo()
        {
            Modifica(s => s.Tentativi++);
            return _stato.Tentativi;
        }

        internal void SegnaInformativaAccettata() => Modifica(s =>
        {
            s.InformativaAccettata = s.VersioneInformativa;
            s.PrivacyRichiesta = false;
        });

        internal void Elimina()
        {
            lock (_lucchetto) Directory.Delete(_cartella, true);
        }

        string FileEvento(int seq) =>
            Path.Combine(_cartella, "evento-" + seq.ToString("D8", CultureInfo.InvariantCulture) + ".json");

        void Modifica(Action<Stato> modifica)
        {
            lock (_lucchetto)
            {
                // Si lavora su una copia: se il disco fallisce, la memoria resta uguale al disco.
                var copia = _stato.Copia();
                modifica(copia);
                ScriviFile(Path.Combine(_cartella, NomeStato), copia.InJson());
                _stato = copia;
            }
        }

        /// <summary>Scrive tutto o niente: file provvisorio, scarico su disco, poi cambio di nome.</summary>
        static void ScriviFile(string destinazione, string testo)
        {
            var provvisorio = destinazione + ".tmp";
            var dati = Utf8.GetBytes(testo);
            using (var f = new FileStream(provvisorio, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(dati, 0, dati.Length);
                f.Flush(true);
            }
            if (File.Exists(destinazione)) File.Replace(provvisorio, destinazione, null);
            else File.Move(provvisorio, destinazione);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace QuestZero.Tracciamento
{
    /// <summary>Tutte le sessioni su questo visore. Le vecchie restano finché la loro coda non è vuota (RNF-9).</summary>
    public sealed class ArchivioSessioni
    {
        // Il token scade comunque 7 giorni dopo l'abbinamento (contratto, "Avvio sul visore").
        static readonly TimeSpan DurataMassimaToken = TimeSpan.FromDays(7);

        readonly string _radice;
        readonly Func<DateTime> _ora;
        readonly Action<string> _log;
        readonly List<ArchivioSessione> _sessioni = new List<ArchivioSessione>();

        /// <summary>Ultima sessione abbinata, anche dopo un riavvio; null se non ce n'è nessuna.</summary>
        public ArchivioSessione Corrente => _sessioni.FirstOrDefault();

        /// <summary>La corrente per prima, così una sessione vecchia non rallenta la vista dal vivo.</summary>
        internal IReadOnlyList<ArchivioSessione> Tutte => _sessioni;

        public ArchivioSessioni(string radice, Func<DateTime> oraUtc, Action<string> log)
        {
            _radice = radice;
            _ora = oraUtc;
            _log = log;
            Directory.CreateDirectory(radice);
            foreach (var cartella in Directory.GetDirectories(radice))
            {
                var sessione = ArchivioSessione.Carica(cartella, _log);
                if (sessione != null) _sessioni.Add(sessione);
            }
            _sessioni.Sort((a, b) => b.AbbinataIl.CompareTo(a.AbbinataIl));

            foreach (var s in _sessioni.Skip(1).Where(Superata).ToList())
            {
                s.Elimina();
                _sessioni.Remove(s);
            }
        }

        bool Superata(ArchivioSessione s) => s.InCoda == 0 && _ora() - s.AbbinataIl > DurataMassimaToken;

        internal void Abbina(RispostaAbbinamento risposta)
        {
            // Il sessionId diventa il nome di una cartella: si accetta solo un UUID.
            var id = Guid.Parse(risposta.SessionId);
            // Per una sessione già presente si tiene lo stesso oggetto: lo scenario in corso lo sta usando.
            var sessione = _sessioni.Find(s => Guid.Parse(s.SessionId) == id) ??
                           ArchivioSessione.Crea(Path.Combine(_radice, id.ToString("D")), risposta.SessionId, _log);
            // Sempre dopo la corrente, anche se l'orologio del visore è tornato indietro:
            // al riavvio l'ultima abbinata deve restare la corrente.
            var ora = _ora();
            if (Corrente != null && ora <= Corrente.AbbinataIl) ora = Corrente.AbbinataIl.AddTicks(1);
            sessione.AggiornaAbbinamento(risposta, ora);
            _sessioni.Remove(sessione);
            _sessioni.Insert(0, sessione);
        }
    }
}

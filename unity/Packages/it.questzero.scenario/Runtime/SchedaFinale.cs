using System.Collections.Generic;
using System.Linq;

namespace QuestZero.Scenario
{
    /// <summary>
    /// I testi della scheda di fine partita, divisi in pagine: esito, passi, errori con le conseguenze.
    /// È l'unico posto in cui il partecipante legge risultati: durante la partita non compare nulla.
    /// </summary>
    public static class SchedaFinale
    {
        const int PassiPerPagina = 9;
        const int ErroriPerPagina = 3;

        public static IReadOnlyList<(string Titolo, string Testo)> Pagine(Risultato r)
        {
            var pagine = new List<(string, string)>
            {
                (r.Interrotto ? "Partita interrotta" : r.Superato ? "Superato" : "Non superato", Esito(r)),
            };
            Aggiungi(pagine, "Cosa hai fatto", r.Passi.Select(Passo).ToList(), PassiPerPagina, "\n");
            Aggiungi(pagine, "Cosa è andato storto", r.Errori.GroupBy(e => e.Codice).Select(Errore).ToList(),
                ErroriPerPagina, "\n\n");
            return pagine;
        }

        /// <summary>Partita con la guida: passi fatti e dove è servito aiuto. Niente esito, punti o livello.</summary>
        public static IReadOnlyList<(string Titolo, string Testo)> PagineGuida(Risultato r, IReadOnlyList<Aiuto> aiuti)
        {
            var pagine = new List<(string, string)>
            {
                (r.Interrotto ? "Partita interrotta" : "Hai completato la guida",
                    $"{r.Situazione}\n\nPassi: {r.Passi.Count(p => p.Fatto)} su {r.Passi.Count}\nAiuti ricevuti: {aiuti.Count}" +
                    "\n\nOra prova da solo: niente cartelli, e il fuoco non aspetta."),
            };
            Aggiungi(pagine, "Cosa hai fatto", r.Passi.Select(p => PassoGuidato(p, aiuti)).ToList(), PassiPerPagina, "\n");
            Aggiungi(pagine, "Da ricordare", aiuti.Where(a => a.Sbaglio != null).GroupBy(a => a.Sbaglio.Id)
                .Select(g => $"<b>{g.First().Sbaglio.Testo}</b>\n{g.First().Sbaglio.Perche}").ToList(), ErroriPerPagina, "\n\n");
            return pagine;
        }

        static string PassoGuidato(PassoRiepilogo p, IEnumerable<Aiuto> aiuti)
        {
            // Basta il più grande: chi ha visto il gesto ha già visto anche la spiegazione semplice.
            var tipi = aiuti.Where(a => a.Passo == p.Id && a.Sbaglio == null).Select(a => a.Tipo).ToList();
            var aiuto = tipi.Contains(TipoAiuto.FattoPerMe) ? " (fatto dalla guida)"
                : tipi.Contains(TipoAiuto.GestoMostrato) ? " (gesto mostrato)"
                : tipi.Count > 0 ? " (spiegazione più semplice)" : "";
            return $"{(p.Fatto ? "" : "–  ")}{p.Etichetta}{(p.Fatto ? aiuto : ": non fatto")}";
        }

        public static string Tempo(int ms) => $"{ms / 60000}:{ms / 1000 % 60:00}";

        static string Esito(Risultato r)
        {
            var i = r.Indicatori;
            var righe = new List<string> { r.Situazione, "" };
            righe.AddRange(r.Motivi);
            if (r.Motivi.Count > 0) righe.Add("");
            righe.Add("Tempo: " + Tempo(i.TempoMs));
            righe.Add($"Passi: {r.Passi.Count(p => p.Fatto)} su {r.Passi.Count}");
            righe.Add("Errori: " + i.Errori + (i.ErroriCritici > 0 ? $", di cui gravi {i.ErroriCritici}" : ""));
            righe.Add($"Punti: {r.Punti}   Livello: {r.Livello}");
            return string.Join("\n", righe);
        }

        static string Passo(PassoRiepilogo p) => p.Fatto
            ? $"{Tempo(p.Ms)}  {p.Etichetta}{(p.FuoriSequenza ? " (troppo presto)" : "")}"
            : $"–  {p.Etichetta}: non fatto";

        static string Errore(IGrouping<string, ErroreAvvenuto> errori)
        {
            var e = errori.First();
            var volte = errori.Count();
            return $"<b>{Tempo(e.Ms)}  {e.Etichetta}</b>{(e.Critico ? " (grave)" : "")}{(volte > 1 ? $", {volte} volte" : "")}\n{e.Conseguenza}";
        }

        static void Aggiungi(List<(string, string)> pagine, string titolo, IReadOnlyList<string> righe, int perPagina,
            string separatore)
        {
            for (var i = 0; i < righe.Count; i += perPagina)
                pagine.Add((titolo, string.Join(separatore, righe.Skip(i).Take(perPagina))));
        }
    }
}

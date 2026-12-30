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
            var righe = ComeAndata(r.Passi.Where(p => p.Fatto).Select(p => (p.Id, p.Etichetta)), aiuti);
            var mancano = r.Passi.Where(p => !p.Fatto).Select(p => p.Etichetta).ToList();
            if (mancano.Count > 0) righe.Add(Gruppo("Non fatto", mancano));
            foreach (var pagina in InPagine(righe)) pagine.Add(("Com'è andata", pagina));
            Aggiungi(pagine, "Da ricordare", aiuti.Where(a => a.Sbaglio != null).GroupBy(a => a.Sbaglio.Id)
                .Select(g => $"<b>{g.First().Sbaglio.Testo}</b>\n{g.First().Sbaglio.Perche}").ToList(), ErroriPerPagina, "\n\n");
            return pagine;
        }

        /// <summary>I passi fatti divisi per quanto aiuto è servito.</summary>
        internal static List<string> ComeAndata(IEnumerable<(string Id, string Etichetta)> passi, IReadOnlyList<Aiuto> aiuti)
        {
            // Conta il più grande: chi ha visto le frecce ha già letto anche il suggerimento.
            int Peso(string id) => aiuti.Where(a => a.Passo == id && a.Sbaglio == null).Select(a => (int)a.Tipo + 1).DefaultIfEmpty(0).Max();
            return passi.GroupBy(p => Peso(p.Id)).OrderBy(g => g.Key).Select(g => Gruppo(
                g.Key == 0 ? "Senza aiuti" : g.Key == 1 + (int)TipoAiuto.TestoSemplice ? "Con un suggerimento"
                : g.Key == 1 + (int)TipoAiuto.GestoMostrato ? "Seguendo le frecce" : "Fatto dalla guida", g.Select(p => p.Etichetta))).ToList();
        }

        internal const int RighePerPagina = 11;

        /// <summary>Quante righe occupa sul pannello, contando quelle lunghe che vanno a capo.</summary>
        internal static int Righe(string testo) => testo.Split('\n').Sum(r => 1 + System.Math.Max(0, r.Length - 1) / 70);

        /// <summary>Più gruppi nella stessa pagina finché ci stanno; uno lungo continua in quella dopo, con il suo titolo.</summary>
        internal static IEnumerable<string> InPagine(IEnumerable<string> gruppi)
        {
            var pagina = "";
            foreach (var g in gruppi)
            {
                if (pagina == "" || Righe(pagina) + 1 + Righe(g) <= RighePerPagina)
                {
                    pagina += (pagina == "" ? "" : "\n\n") + g;
                    if (Righe(pagina) <= RighePerPagina) continue;
                    pagina = "";
                }
                if (pagina != "") yield return pagina;
                var righe = g.Split('\n');
                pagina = righe[0];
                foreach (var r in righe.Skip(1))
                {
                    if (pagina != righe[0] && Righe(pagina) + Righe(r) > RighePerPagina)
                    {
                        yield return pagina;
                        pagina = righe[0];
                    }
                    pagina += "\n" + r;
                }
            }
            if (pagina != "") yield return pagina;
        }

        static string Gruppo(string titolo, IEnumerable<string> passi) => $"<b>{titolo}</b>\n{string.Join("\n", passi)}";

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

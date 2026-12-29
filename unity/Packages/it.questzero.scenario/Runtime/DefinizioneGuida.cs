using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace QuestZero.Scenario
{
    /// <summary>Un cartello della modalità guidata: che cosa fare e perché.</summary>
    public sealed class Cartello
    {
        /// <summary>Per gli sbagli è il codice dell'errore o della zona.</summary>
        public string Id;
        public string Testo, Perche;
        /// <summary>Al posto di Perche quando ci si blocca.</summary>
        public string Semplice;
        /// <summary>Quale pulsante usare; null se non serve.</summary>
        public string Comando;
        /// <summary>Oggetto da illuminare: lo trova la scena (docs/scenari/guida.md).</summary>
        public string Evidenzia;
        /// <summary>Mezzo consigliato: polvere, co2, schiuma o naspo; null negli altri cartelli.</summary>
        public string Mezzo;
        internal Casi<Cartello> Casi;
    }

    /// <summary>
    /// Testi e tempi della modalità guidata, da un file a parte: catalogo e regia non cambiano e la partita normale
    /// non lo legge. Come la regia, un file incoerente viene rifiutato subito.
    /// </summary>
    public sealed class DefinizioneGuida
    {
        /// <summary>Uscita tentata con altri passi da fare: non è un errore del catalogo.</summary>
        public const string UscitaAnticipata = "uscita-anticipata";

        /// <summary>Secondi fermi sullo stesso cartello prima di ogni aiuto.</summary>
        public double TestoSempliceS { get; private set; }
        public double GestoS { get; private set; }
        public double FalloPerMeS { get; private set; }
        /// <summary>Quanto resta il cartello di uno sbaglio.</summary>
        public double SpiegazioneS { get; private set; }
        public string Titolo { get; private set; }
        public string Introduzione { get; private set; }
        public IReadOnlyList<Cartello> Pratica { get; private set; }
        /// <summary>Passo del catalogo → i suoi cartelli, in ordine.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<Cartello>> Passi { get; private set; }
        /// <summary>Sbagli impediti prima che succedano.</summary>
        public IReadOnlyDictionary<string, Cartello> Fermati { get; private set; }
        /// <summary>Sbagli che succedono, con la spiegazione.</summary>
        public IReadOnlyDictionary<string, Cartello> Spiegati { get; private set; }

        DefinizioneGuida() { }

        public static DefinizioneGuida Leggi(string json, DefinizioneScenario s)
        {
            var g = JObject.Parse(json);
            DefinizioneScenario.SoloCampi(g, "scenarioId", "tempi", "introduzione", "pratica", "passi", "fermati",
                "spiegati", "nonPossibili");
            Verifica(DefinizioneScenario.Testo(g, "scenarioId") == s.Id, "è di un altro scenario");
            var t = DefinizioneScenario.Campo(g, "tempi");
            DefinizioneScenario.SoloCampi(t, "testoSemplice", "gesto", "falloPerMe", "spiegazione");
            var i = DefinizioneScenario.Campo(g, "introduzione");
            DefinizioneScenario.SoloCampi(i, "titolo", "testo");
            var d = new DefinizioneGuida
            {
                TestoSempliceS = (double)DefinizioneScenario.Campo(t, "testoSemplice"),
                GestoS = (double)DefinizioneScenario.Campo(t, "gesto"),
                FalloPerMeS = (double)DefinizioneScenario.Campo(t, "falloPerMe"),
                SpiegazioneS = (double)DefinizioneScenario.Campo(t, "spiegazione"),
                Titolo = DefinizioneScenario.Testo(i, "titolo"),
                Introduzione = DefinizioneScenario.Testo(i, "testo"),
                Pratica = DefinizioneScenario.Campo(g, "pratica").Select(c => Leggi(c, s, false)).ToList(),
                Passi = Voci(g, "passi").ToDictionary(p => p.Name,
                    p => (IReadOnlyList<Cartello>)p.Value.Select(c => Leggi(c, s, true)).ToList()),
                Fermati = Voci(g, "fermati").ToDictionary(p => p.Name, p => Sbaglio(p, s)),
                Spiegati = Voci(g, "spiegati").ToDictionary(p => p.Name, p => Sbaglio(p, s)),
            };
            Verifica(0 < d.TestoSempliceS && d.TestoSempliceS < d.GestoS && d.GestoS < d.FalloPerMeS && d.SpiegazioneS > 0,
                "i tempi degli aiuti devono crescere");
            Verifica(d.Passi.Count == s.Obiettivi.Count && s.Obiettivi.All(o => d.Passi.TryGetValue(o.Id, out var c) && c.Count > 0),
                "ogni passo del catalogo deve avere i suoi cartelli");
            var id = d.Pratica.Concat(d.Passi.Values.SelectMany(c => c)).Select(c => c.Id).ToList();
            Verifica(id.Distinct().Count() == id.Count, "cartelli con lo stesso ID");
            // Ogni sbaglio va in un gruppo solo: dimenticarne uno vorrebbe dire non spiegarlo.
            var divisi = d.Fermati.Keys.Where(c => c != UscitaAnticipata).Concat(d.Spiegati.Keys)
                .Concat(DefinizioneScenario.Elenco(g["nonPossibili"])).OrderBy(c => c, StringComparer.Ordinal);
            var tutti = s.Errori.Select(e => e.Codice).Concat(s.Zone.Select(z => z.Id)).OrderBy(c => c, StringComparer.Ordinal);
            Verifica(d.Fermati.ContainsKey(UscitaAnticipata), "manca il cartello " + UscitaAnticipata);
            Verifica(divisi.SequenceEqual(tutti), "ogni errore e zona va fermato, spiegato o dichiarato non possibile, una volta sola");
            return d;
        }

        static IEnumerable<JProperty> Voci(JObject g, string nome) => ((JObject)DefinizioneScenario.Campo(g, nome)).Properties();

        static Cartello Sbaglio(JProperty p, DefinizioneScenario s)
        {
            var o = (JObject)p.Value.DeepClone();
            o["id"] = p.Name;
            return Leggi(o, s, false);
        }

        static Cartello Leggi(JToken voce, DefinizioneScenario s, bool passo)
        {
            var semplice = (JObject)voce.DeepClone();
            semplice.Remove("casi");
            var c = Uno(semplice, passo);
            c.Casi = new Casi<Cartello>();
            foreach (var caso in voce["casi"] ?? new JArray())
            {
                DefinizioneScenario.Campo(caso, "se");
                var se = new Condizione(DefinizioneScenario.Elenco(caso["se"]));
                foreach (var t in se.Termini) Verifica(s.Conosciuto(t.TrimStart('!')), "stato mai impostato: " + t);
                var unita = (JObject)semplice.DeepClone();
                foreach (var p in ((JObject)caso).Properties().Where(p => p.Name != "se")) unita[p.Name] = p.Value;
                c.Casi.Elenco.Add((se, Uno(unita, passo)));
            }
            return c;
        }

        static Cartello Uno(JToken o, bool passo)
        {
            DefinizioneScenario.SoloCampi(o, "id", "testo", "perche", "semplice", "comando", "evidenzia", "mezzo");
            var c = new Cartello
            {
                Id = DefinizioneScenario.Testo(o, "id"), Testo = DefinizioneScenario.Testo(o, "testo"),
                Perche = (string)o["perche"], Semplice = (string)o["semplice"], Comando = (string)o["comando"],
                Evidenzia = (string)o["evidenzia"], Mezzo = (string)o["mezzo"],
            };
            Verifica(!passo || c.Perche != null && c.Semplice != null && c.Evidenzia != null,
                c.Id + ": servono perche, semplice ed evidenzia");
            return c;
        }

        static void Verifica(bool condizione, string messaggio)
        {
            if (!condizione) throw new ArgumentException("Guida: " + messaggio);
        }
    }
}

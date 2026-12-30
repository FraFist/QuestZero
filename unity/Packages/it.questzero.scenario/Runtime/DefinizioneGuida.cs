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
        /// <summary>Al posto di Perche quando si vedono anche le frecce.</summary>
        public string Semplice;
        /// <summary>Il passo in due parole, per l'elenco della fase: solo nel primo cartello di ogni passo.</summary>
        public string Promemoria;
        /// <summary>Voce di "punti" della variante, o sigla di "luoghi", per dire dov'è; null se non serve.</summary>
        internal string Dove;
        /// <summary>Oggetto da illuminare: lo trova la scena (docs/scenari/guida.md).</summary>
        public string Evidenzia;
        /// <summary>Mezzo consigliato: polvere, co2, schiuma o naspo; null negli altri cartelli.</summary>
        public string Mezzo;
        internal Casi<Cartello> Casi;
    }

    /// <summary>Una fase della guida: si spiega, si lascia fare, alla fine si commenta.</summary>
    public sealed class Fase
    {
        public string Id;
        public string Titolo, Situazione, Obiettivo, Perche;
        /// <summary>Che cosa ricordare, nel commento finale.</summary>
        public string Fine;
        /// <summary>Al posto di Fine se i suoi passi non servono più: si è scelta un'altra strada.</summary>
        public string Lasciata;
        /// <summary>Passi del catalogo.</summary>
        public IReadOnlyList<string> Passi;
        internal Casi<Fase> Casi;
    }

    /// <summary>
    /// Testi e tempi della modalità guidata, da un file a parte: catalogo e regia non cambiano e la partita normale
    /// non lo legge. Come la regia, un file incoerente viene rifiutato subito.
    /// </summary>
    public sealed class DefinizioneGuida
    {
        /// <summary>Uscita tentata con altri passi da fare: non è un errore del catalogo.</summary>
        public const string UscitaAnticipata = "uscita-anticipata";

        /// <summary>Secondi senza progressi prima che ogni aiuto arrivi da solo.</summary>
        public double SuggerimentoS { get; private set; }
        public double StradaS { get; private set; }
        /// <summary>Fra l'ultimo gesto di una fase e la scheda che ferma il gioco.</summary>
        public double PausaS { get; private set; }
        /// <summary>Quanto resta il cartello di uno sbaglio.</summary>
        public double SpiegazioneS { get; private set; }
        public string Titolo { get; private set; }
        public string Introduzione { get; private set; }
        /// <summary>Le fasi, in ordine. Insieme contengono tutti i passi del catalogo.</summary>
        public IReadOnlyList<Fase> Fasi { get; private set; }
        /// <summary>L'incendio è scoppiato ma chi gioca non l'ha ancora visto: si aiuta a cercarlo, senza annunciarlo.</summary>
        public Cartello Scoperta { get; private set; }
        /// <summary>Sigla di un punto del magazzino → dov'è, in parole.</summary>
        public IReadOnlyDictionary<string, string> Luoghi { get; private set; }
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
            DefinizioneScenario.SoloCampi(g, "scenarioId", "tempi", "introduzione", "scoperta", "fasi", "luoghi", "passi", "fermati",
                "spiegati", "nonPossibili");
            Verifica(DefinizioneScenario.Testo(g, "scenarioId") == s.Id, "è di un altro scenario");
            var t = DefinizioneScenario.Campo(g, "tempi");
            DefinizioneScenario.SoloCampi(t, "suggerimento", "strada", "spiegazione", "pausa");
            var i = DefinizioneScenario.Campo(g, "introduzione");
            DefinizioneScenario.SoloCampi(i, "titolo", "testo");
            var d = new DefinizioneGuida
            {
                SuggerimentoS = (double)DefinizioneScenario.Campo(t, "suggerimento"),
                StradaS = (double)DefinizioneScenario.Campo(t, "strada"),
                PausaS = (double)DefinizioneScenario.Campo(t, "pausa"),
                SpiegazioneS = (double)DefinizioneScenario.Campo(t, "spiegazione"),
                Titolo = DefinizioneScenario.Testo(i, "titolo"),
                Introduzione = DefinizioneScenario.Testo(i, "testo"),
                Fasi = DefinizioneScenario.Campo(g, "fasi").Select(f => LeggiFase(f, s)).ToList(),
                Scoperta = Leggi(DefinizioneScenario.Campo(g, "scoperta"), s, true),
                Luoghi = Voci(g, "luoghi").ToDictionary(p => p.Name, p => (string)p.Value),
                Passi = Voci(g, "passi").ToDictionary(p => p.Name,
                    p => (IReadOnlyList<Cartello>)p.Value.Select(c => Leggi(c, s, true)).ToList()),
                Fermati = Voci(g, "fermati").ToDictionary(p => p.Name, p => Sbaglio(p, s)),
                Spiegati = Voci(g, "spiegati").ToDictionary(p => p.Name, p => Sbaglio(p, s)),
            };
            Verifica(0 < d.SuggerimentoS && d.SuggerimentoS < d.StradaS && d.SpiegazioneS > 0 && d.PausaS >= 0,
                "i tempi degli aiuti devono crescere");
            Verifica(d.Passi.Count == s.Obiettivi.Count && s.Obiettivi.All(o => d.Passi.TryGetValue(o.Id, out var c) && c.Count > 0),
                "ogni passo del catalogo deve avere i suoi cartelli");
            Verifica(d.Passi.Values.All(c => Forme(c[0]).All(x => !string.IsNullOrWhiteSpace(x.Promemoria))), "ogni passo deve avere il suo promemoria");
            Verifica(d.Fasi.SelectMany(f => f.Passi).SequenceEqual(s.Obiettivi.Select(o => o.Id)),
                "le fasi devono contenere tutti i passi del catalogo, nello stesso ordine");
            Verifica(!string.IsNullOrWhiteSpace(d.Scoperta.Promemoria), "manca il promemoria della scoperta");
            var dove = d.Passi.Values.SelectMany(c => c).Append(d.Scoperta).SelectMany(Forme).Select(c => c.Dove).Where(x => x != null).Distinct().ToList();
            var senzaNome = s.Situazioni.SelectMany(x => x.Varianti).SelectMany(v => dove.Where(v.Punti.ContainsKey).Select(x => v.Punti[x]))
                .Concat(dove.Where(x => !s.Situazioni.Any(y => y.Varianti.Any(v => v.Punti.ContainsKey(x))))).FirstOrDefault(x => !d.Luoghi.ContainsKey(x));
            Verifica(senzaNome == null, "luogo senza nome: " + senzaNome);
            var id = d.Passi.Values.SelectMany(c => c).Append(d.Scoperta).Select(c => c.Id).ToList();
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

        /// <summary>Dov'è ciò di cui parla il cartello, in parole; null se non è in un punto fisso.</summary>
        internal string Luogo(Cartello c, Variante v)
        {
            if (c.Dove == null) return null;
            var sigla = v != null && v.Punti.TryGetValue(c.Dove, out var p) ? p : c.Dove;
            return Luoghi.TryGetValue(sigla, out var luogo) ? luogo : null;
        }

        static IEnumerable<Cartello> Forme(Cartello c) => c.Casi.Elenco.Select(x => x.voce).Prepend(c);

        static Fase LeggiFase(JToken voce, DefinizioneScenario s)
        {
            var semplice = (JObject)voce.DeepClone();
            semplice.Remove("casi");
            var f = UnaFase(semplice);
            f.Casi = LeggiCasi(voce, semplice, s, UnaFase);
            return f;
        }

        static Fase UnaFase(JToken o)
        {
            DefinizioneScenario.SoloCampi(o, "id", "titolo", "passi", "situazione", "obiettivo", "perche", "fine", "lasciata");
            return new Fase
            {
                Id = DefinizioneScenario.Testo(o, "id"), Titolo = DefinizioneScenario.Testo(o, "titolo"),
                Situazione = DefinizioneScenario.Testo(o, "situazione"), Obiettivo = DefinizioneScenario.Testo(o, "obiettivo"),
                Perche = DefinizioneScenario.Testo(o, "perche"), Fine = DefinizioneScenario.Testo(o, "fine"),
                Lasciata = (string)o["lasciata"], Passi = DefinizioneScenario.Elenco(o["passi"]),
            };
        }

        static Cartello Leggi(JToken voce, DefinizioneScenario s, bool passo)
        {
            var semplice = (JObject)voce.DeepClone();
            semplice.Remove("casi");
            var c = Uno(semplice, passo);
            c.Casi = LeggiCasi(voce, semplice, s, o => Uno(o, passo));
            return c;
        }

        /// <summary>Ogni caso scrive solo i campi che cambiano; gli altri restano quelli della voce.</summary>
        static Casi<T> LeggiCasi<T>(JToken voce, JObject semplice, DefinizioneScenario s, Func<JToken, T> leggi)
        {
            var casi = new Casi<T>();
            foreach (var caso in voce["casi"] ?? new JArray())
            {
                DefinizioneScenario.Campo(caso, "se");
                var se = new Condizione(DefinizioneScenario.Elenco(caso["se"]));
                foreach (var t in se.Termini) Verifica(s.Conosciuto(t.TrimStart('!')), "stato mai impostato: " + t);
                var unita = (JObject)semplice.DeepClone();
                foreach (var p in ((JObject)caso).Properties().Where(p => p.Name != "se")) unita[p.Name] = p.Value;
                casi.Elenco.Add((se, leggi(unita)));
            }
            return casi;
        }

        static Cartello Uno(JToken o, bool passo)
        {
            DefinizioneScenario.SoloCampi(o, "id", "testo", "perche", "semplice", "dove", "evidenzia", "mezzo", "promemoria");
            var c = new Cartello
            {
                Id = DefinizioneScenario.Testo(o, "id"), Testo = DefinizioneScenario.Testo(o, "testo"),
                Perche = (string)o["perche"], Semplice = (string)o["semplice"], Dove = (string)o["dove"],
                Evidenzia = (string)o["evidenzia"], Mezzo = (string)o["mezzo"], Promemoria = (string)o["promemoria"],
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

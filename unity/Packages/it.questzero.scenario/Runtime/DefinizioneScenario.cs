using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace QuestZero.Scenario
{
    public sealed class Obiettivo
    {
        public string Id;
        public string Etichetta;
        public string Istruzione;
        public int Punti;
    }

    public sealed class Opzione
    {
        public string Id;
        public string Etichetta;
        public bool Corretta;
        public int Punti;
        /// <summary>Cosa succede dopo la scelta (RF-2).</summary>
        public string Conseguenza;
        /// <summary>Codice di errore del catalogo; solo se la scelta è sbagliata.</summary>
        public string Errore;
        /// <summary>Obiettivo che la scelta completa; null se nessuno.</summary>
        public string Completa;
    }

    public sealed class Scelta
    {
        public string Id;
        public string Etichetta;
        /// <summary>Obiettivo senza il quale la scelta non è ancora possibile; null se è sempre possibile.</summary>
        public string Richiede;
        public IReadOnlyList<Opzione> Opzioni;
    }

    public sealed class Zona
    {
        public string Id;
        public string Etichetta;
        public string Conseguenza;
    }

    /// <summary>
    /// Uno scenario letto da due file JSON (RNF-14):
    /// - il catalogo del contratto (docs/eventi-xapi.md), uguale a quello pubblicato nel database:
    ///   ID, etichette e criteri di superamento (RNF-15);
    /// - la regia, che serve solo al visore: punti, risposte corrette, conseguenze, livelli.
    /// Un file incoerente viene rifiutato subito, non a metà scenario.
    /// </summary>
    public sealed class DefinizioneScenario
    {
        public string Id { get; private set; }
        public string Versione { get; private set; }
        public string Nome { get; private set; }
        /// <summary>Obiettivo di apprendimento da dichiarare al partecipante (RF-1).</summary>
        public string Apprendimento { get; private set; }
        /// <summary>Nell'ordine della sequenza di sicurezza. L'ultimo conclude lo scenario.</summary>
        public IReadOnlyList<Obiettivo> Obiettivi { get; private set; }
        public IReadOnlyList<Scelta> Scelte { get; private set; }
        public IReadOnlyList<Zona> Zone { get; private set; }
        public string ErroreSequenza { get; private set; }
        /// <summary>Punti necessari per i livelli 1, 2, 3… (RF-7).</summary>
        public IReadOnlyList<int> SoglieLivelli { get; private set; }
        public int ErroriMassimi { get; private set; }
        public int TempoMassimoMs { get; private set; }
        public bool SequenzaObbligatoria { get; private set; }

        public static DefinizioneScenario Leggi(string catalogoJson, string regiaJson)
        {
            var c = JObject.Parse(catalogoJson);
            var r = JObject.Parse(regiaJson);
            var criteri = Campo(c, "passCriteria");
            var errori = new HashSet<string>(Campo(c, "errors").Select(e => Testo(e, "code")));

            var s = new DefinizioneScenario
            {
                Id = Testo(c, "scenarioId"),
                Versione = Testo(c, "scenarioVersion"),
                Nome = Testo(c, "name"),
                Apprendimento = Testo(r, "apprendimento"),
                ErroreSequenza = Testo(r, "erroreSequenza"),
                SoglieLivelli = Campo(r, "livelli").Select(l => (int)l).ToList(),
                ErroriMassimi = (int)Campo(criteri, "maxErrors"),
                TempoMassimoMs = (int)Campo(criteri, "maxCompletionTimeMs"),
                SequenzaObbligatoria = (bool)Campo(criteri, "sequenceRequired"),
            };
            Verifica(Testo(r, "scenarioId") == s.Id, "catalogo e regia sono di scenari diversi");
            Verifica(errori.Contains(s.ErroreSequenza), "errore di sequenza non nel catalogo: " + s.ErroreSequenza);

            s.Obiettivi = Campo(c, "objectives").Select(o =>
            {
                var id = Testo(o, "id");
                var regia = Campo(Campo(r, "obiettivi"), id);
                return new Obiettivo
                {
                    Id = id, Etichetta = Testo(o, "label"),
                    Istruzione = Testo(regia, "istruzione"), Punti = (int)Campo(regia, "punti"),
                };
            }).ToList();
            Verifica(s.Obiettivi.Count > 0, "nessun obiettivo");
            var obiettivi = new HashSet<string>(s.Obiettivi.Select(o => o.Id));

            s.Scelte = Campo(c, "choices").Select(x =>
            {
                var id = Testo(x, "id");
                var regia = Campo(Campo(r, "scelte"), id);
                var scelta = new Scelta
                {
                    Id = id, Etichetta = Testo(x, "label"), Richiede = (string)regia["richiede"],
                    Opzioni = Campo(x, "options").Select(o => LeggiOpzione((string)o, regia)).ToList(),
                };
                Verifica(scelta.Richiede == null || obiettivi.Contains(scelta.Richiede), id + ": obiettivo sconosciuto");
                foreach (var o in scelta.Opzioni)
                {
                    Verifica(o.Corretta ? o.Errore == null : errori.Contains(o.Errore),
                        $"{id}/{o.Id}: serve un codice di errore del catalogo solo se la scelta è sbagliata");
                    Verifica(o.Corretta || o.Punti == 0, $"{id}/{o.Id}: una scelta sbagliata non dà punti");
                    Verifica(o.Completa == null || obiettivi.Contains(o.Completa), $"{id}/{o.Id}: obiettivo sconosciuto");
                }
                return scelta;
            }).ToList();

            s.Zone = Campo(c, "zones").Select(z =>
            {
                var id = Testo(z, "id");
                return new Zona
                {
                    Id = id, Etichetta = Testo(z, "label"),
                    Conseguenza = Testo(Campo(Campo(r, "zone"), id), "conseguenza"),
                };
            }).ToList();
            return s;
        }

        static Opzione LeggiOpzione(string id, JToken regia)
        {
            var o = Campo(Campo(regia, "opzioni"), id);
            return new Opzione
            {
                Id = id,
                Etichetta = Testo(o, "etichetta"),
                Corretta = (bool)Campo(o, "corretta"),
                Punti = (int?)o["punti"] ?? 0,
                Conseguenza = Testo(o, "conseguenza"),
                Errore = (string)o["errore"],
                Completa = (string)o["completa"],
            };
        }

        static JToken Campo(JToken o, string nome) =>
            o[nome] ?? throw new ArgumentException($"Scenario: manca \"{nome}\" in {o.Path}");

        static string Testo(JToken o, string nome) => (string)Campo(o, nome);

        static void Verifica(bool condizione, string messaggio)
        {
            if (!condizione) throw new ArgumentException("Scenario: " + messaggio);
        }
    }
}

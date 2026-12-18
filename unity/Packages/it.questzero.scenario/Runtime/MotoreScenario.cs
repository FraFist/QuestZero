using System;
using System.Collections.Generic;
using System.Linq;
using QuestZero.Tracciamento;

namespace QuestZero.Scenario
{
    /// <summary>Riepilogo da mostrare alla fine del tentativo.</summary>
    public sealed class Risultato
    {
        public bool Interrotto;
        public bool Superato;
        public Indicatori Indicatori;
        public int Punti;
        public int Livello;
    }

    /// <summary>
    /// Un tentativo: tiene il conto di obiettivi, punti, errori e tempo, e registra gli eventi (RF-12).
    /// Non conosce lo scenario incendio: tutto arriva da DefinizioneScenario (RNF-14).
    /// Per ripetere lo scenario si crea un motore nuovo (RF-3).
    /// </summary>
    public sealed class MotoreScenario
    {
        readonly DefinizioneScenario _scenario;
        readonly IRegistroEventi _registro;
        readonly Func<long> _millisecondi;
        readonly HashSet<string> _completati = new HashSet<string>();
        readonly HashSet<string> _saltati = new HashSet<string>();
        readonly HashSet<string> _scelteFatte = new HashSet<string>();
        long _inizio;
        bool _iniziato;

        public int Punti { get; private set; }
        public int Errori { get; private set; }
        public bool SequenzaRispettata { get; private set; } = true;
        public bool InCorso => _iniziato && Esito == null;
        /// <summary>Null finché il tentativo non è finito.</summary>
        public Risultato Esito { get; private set; }

        /// <summary>Livello in base ai punti (RF-7). Non entra mai nell'esito (RF-8).</summary>
        public int Livello => _scenario.SoglieLivelli.Count(soglia => Punti >= soglia);
        public int ObiettiviCompletati => _completati.Count;

        /// <summary>Primo obiettivo ancora da completare; null se sono finiti.</summary>
        public Obiettivo Prossimo => _scenario.Obiettivi.FirstOrDefault(o => !_completati.Contains(o.Id));

        /// <param name="millisecondi">Orologio che va solo avanti, per misurare il tempo di completamento.</param>
        public MotoreScenario(DefinizioneScenario scenario, IRegistroEventi registro, Func<long> millisecondi)
        {
            _scenario = scenario;
            _registro = registro;
            _millisecondi = millisecondi;
        }

        public bool Completato(string obiettivo) => _completati.Contains(obiettivo);

        public void Inizia()
        {
            if (_iniziato) throw new InvalidOperationException("Tentativo già iniziato");
            _registro.ScenarioIniziato();
            _inizio = _millisecondi();
            _iniziato = true;
        }

        /// <summary>Completa un obiettivo (RF-5). L'ultimo della sequenza conclude lo scenario.</summary>
        /// <returns>False se non è cambiato nulla: tentativo non in corso o obiettivo già completato.</returns>
        public bool CompletaObiettivo(string id)
        {
            var obiettivo = _scenario.Obiettivi.First(o => o.Id == id);
            if (!InCorso || _completati.Contains(id)) return false;

            // Obiettivi precedenti non ancora fatti: la sequenza è saltata (RF-13). Ognuno conta una volta sola.
            var nuoviSaltati = _scenario.Obiettivi.TakeWhile(o => o.Id != id)
                .Where(o => !_completati.Contains(o.Id) && _saltati.Add(o.Id)).ToList();
            if (nuoviSaltati.Count > 0)
            {
                SequenzaRispettata = false;
                _registro.ErroreCommesso(_scenario.ErroreSequenza, ++Errori);
            }

            _completati.Add(id);
            // Un'azione fuori sequenza non è corretta: niente punti (RF-6).
            var punti = nuoviSaltati.Count > 0 ? 0 : obiettivo.Punti;
            Punti += punti;
            _registro.ObiettivoCompletato(id, _completati.Count, _scenario.Obiettivi.Count, punti, Punti);

            if (id == _scenario.Obiettivi[_scenario.Obiettivi.Count - 1].Id) Concludi();
            return true;
        }

        /// <summary>True se la scelta si può fare adesso: non ancora risolta e senza prerequisiti mancanti.</summary>
        public bool Disponibile(string sceltaId)
        {
            var scelta = _scenario.Scelte.First(s => s.Id == sceltaId);
            return InCorso && !_scelteFatte.Contains(sceltaId) &&
                   (scelta.Richiede == null || _completati.Contains(scelta.Richiede));
        }

        /// <summary>Registra una scelta. Se è sbagliata conta come errore e si può riprovare.</summary>
        /// <returns>L'opzione scelta, con la conseguenza da mostrare (RF-2); null se non è disponibile.</returns>
        public Opzione Scegli(string sceltaId, string opzioneId)
        {
            var opzione = _scenario.Scelte.First(s => s.Id == sceltaId).Opzioni.First(o => o.Id == opzioneId);
            if (!Disponibile(sceltaId)) return null;

            Punti += opzione.Punti;
            _registro.SceltaEffettuata(sceltaId, opzioneId, opzione.Corretta, opzione.Punti, Punti);
            if (opzione.Corretta) _scelteFatte.Add(sceltaId);
            else _registro.ErroreCommesso(opzione.Errore, ++Errori, sceltaId);
            if (opzione.Completa != null) CompletaObiettivo(opzione.Completa);
            return opzione;
        }

        /// <summary>Il partecipante è entrato in una zona di pericolo: conta come errore.</summary>
        public Zona EntraInZona(string zonaId)
        {
            var zona = _scenario.Zone.First(z => z.Id == zonaId);
            if (!InCorso) return null;
            _registro.DistanzaViolata(zonaId, ++Errori);
            return zona;
        }

        /// <summary>Comando di interruzione del partecipante, immediato (RNF-16).</summary>
        public void Interrompi()
        {
            if (!InCorso) return;
            Esito = new Risultato { Interrotto = true, Indicatori = Misura(), Punti = Punti, Livello = Livello };
            _registro.ScenarioInterrotto(Esito.Indicatori, Punti, Livello, _completati.Count, _scenario.Obiettivi.Count);
        }

        void Concludi()
        {
            var i = Misura();
            Esito = new Risultato { Superato = Superato(_scenario, i), Indicatori = i, Punti = Punti, Livello = Livello };
            _registro.ScenarioCompletato(i, Esito.Superato, Punti, Livello, _completati.Count, _scenario.Obiettivi.Count);
        }

        Indicatori Misura() =>
            new Indicatori(Errori, (int)Math.Min(int.MaxValue, _millisecondi() - _inizio), SequenzaRispettata);

        /// <summary>Esito dai soli indicatori e criteri del catalogo (RF-8, RF-14, RNF-15).</summary>
        public static bool Superato(DefinizioneScenario s, Indicatori i) =>
            i.Errori <= s.ErroriMassimi && i.TempoMs <= s.TempoMassimoMs &&
            (i.SequenzaRispettata || !s.SequenzaObbligatoria);
    }
}

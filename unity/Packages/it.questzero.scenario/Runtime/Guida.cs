using System;
using System.Collections.Generic;
using System.Linq;

namespace QuestZero.Scenario
{
    public enum TipoAiuto { TestoSemplice, GestoMostrato, FattoPerMe, Spiegato, Fermato }

    /// <summary>Un aiuto ricevuto: nella guidata prende il posto degli errori.</summary>
    public sealed class Aiuto
    {
        /// <summary>Passo in corso in quel momento; null se nessuno.</summary>
        public string Passo;
        public TipoAiuto Tipo;
        /// <summary>Solo per Spiegato e Fermato: il cartello dello sbaglio, con il codice come Id.</summary>
        public Cartello Sbaglio;
        public int Ms;
    }

    /// <summary>Quanto aiuto si vede adesso. Ogni grado comprende i precedenti.</summary>
    public enum GradoAiuto { Cartello, TestoSemplice, Gesto, FalloPerMe }

    /// <summary>
    /// La modalità guidata di un tentativo: quale cartello mostrare e quanto aiutare. Regole in docs/scenari/guida.md.
    /// Il motore decide cosa è fatto e cosa è impedito; la scena riferisce i gesti a metà di un passo (Fatto).
    /// </summary>
    public sealed class Guida
    {
        /// <summary>"kind" del contratto, nell'ordine di TipoAiuto.</summary>
        static readonly string[] Codici = { "simpler-text", "gesture-shown", "done-for-you", "explained", "stopped" };

        readonly DefinizioneGuida _testi;
        readonly MotoreScenario _motore;
        readonly HashSet<string> _fatti = new HashSet<string>();
        readonly HashSet<string> _pronti = new HashSet<string>();
        readonly List<Aiuto> _aiuti = new List<Aiuto>();
        Cartello _delPasso, _sbaglio;
        string _mezzo;
        double _fermo, _restaSbaglio;

        /// <summary>L'unico cartello da mostrare; null = nessuno, per esempio nei secondi prima che scoppi l'incendio.</summary>
        public Cartello Cartello => _sbaglio ?? _delPasso;
        /// <summary>Il cartello spiega uno sbaglio e fra poco se ne va.</summary>
        public bool Spiega => _sbaglio != null;
        /// <summary>Passo del catalogo a cui si riferisce la guida; null se nessuno.</summary>
        public string Passo { get; private set; }
        public GradoAiuto Grado { get; private set; }
        public IReadOnlyList<Aiuto> Aiuti => _aiuti;

        /// <summary>Cartello o grado di aiuto cambiati.</summary>
        public event Action Cambiato;
        public event Action<Aiuto> AiutoDato;
        /// <summary>«Fallo per me» su questo cartello: il motore ha già finito, la scena mette le cose a posto.</summary>
        public event Action<Cartello> FattoPerMe;

        /// <param name="motore">Creato con la stessa guida e non ancora iniziato.</param>
        public Guida(DefinizioneGuida testi, MotoreScenario motore)
        {
            if (!motore.Guidata) throw new ArgumentException("Il motore non è in modalità guidata");
            _testi = testi;
            _motore = motore;
            motore.StatoCambiato += (_, __) => Aggiorna();
            motore.SceltaFatta += (_, __) => Aggiorna();
            motore.Finito += _ => Aggiorna();
            motore.SbaglioFermato += c => Sbaglio(c, TipoAiuto.Fermato);
            motore.SbaglioSpiegato += c => Sbaglio(c, TipoAiuto.Spiegato);
        }

        // --- Che cosa riferisce la scena ---

        /// <summary>Il gesto di un cartello è fatto ma il passo non è ancora finito: es. "tocca-spalla", "stacca-planimetria".</summary>
        public void Fatto(string cartello) => Segna(_fatti, cartello, true);

        /// <summary>Il gesto è da rifare: es. planimetria caduta, porta riaperta.</summary>
        public void DaRifare(string cartello) => Segna(_fatti, cartello, false);

        /// <summary>
        /// Mentre si accompagna il collega, un passo che sta in mezzo si può fare adesso: es. "chiudere-porte" quando
        /// sono passati tutti e due.
        /// </summary>
        public void Pronto(string passo, bool adesso) => Segna(_pronti, passo, adesso);

        /// <summary>Mezzo in mano, anche diverso da quello consigliato; null se lasciato. Decide fra sicura e valvola.</summary>
        public void MezzoInMano(string agente)
        {
            _mezzo = agente;
            Aggiorna();
        }

        void Segna(HashSet<string> insieme, string id, bool acceso)
        {
            if (acceso ? insieme.Add(id) : insieme.Remove(id)) Aggiorna();
        }

        /// <summary>Da chiamare a ogni fotogramma.</summary>
        /// <param name="procede">Va nella direzione giusta, ha in mano la cosa giusta, spruzza o telefona: gli aiuti aspettano.</param>
        public void Avanza(double secondi, bool procede = false)
        {
            Aggiorna();
            if (!_motore.InCorso || !(secondi > 0)) return;
            if (_sbaglio != null)
            {
                _restaSbaglio -= secondi;
                if (_restaSbaglio > 1e-9) return;
                _sbaglio = null;
                _fermo = 0;
                Grado = GradoAiuto.Cartello;
                Cambiato?.Invoke();
                return;
            }
            if (_delPasso == null || procede) return;
            _fermo += secondi;
            var prima = Grado;
            if (Grado < GradoAiuto.TestoSemplice && _fermo >= _testi.TestoSempliceS - 1e-9) Sali(GradoAiuto.TestoSemplice, TipoAiuto.TestoSemplice);
            if (Grado < GradoAiuto.Gesto && _fermo >= _testi.GestoS - 1e-9) Sali(GradoAiuto.Gesto, TipoAiuto.GestoMostrato);
            // Il pulsante che compare non è ancora un aiuto: conta quando lo si preme.
            if (_fermo >= _testi.FalloPerMeS - 1e-9) Grado = GradoAiuto.FalloPerMe;
            if (Grado != prima) Cambiato?.Invoke();
        }

        void Sali(GradoAiuto grado, TipoAiuto tipo)
        {
            Grado = grado;
            Aggiungi(tipo, null);
        }

        /// <summary>Completa il passo al posto di chi gioca. Vale solo quando il grado lo permette.</summary>
        public bool FalloPerMe()
        {
            if (Grado != GradoAiuto.FalloPerMe || _delPasso == null || !_motore.InCorso) return false;
            var cartello = _delPasso;
            var passo = Passo;
            _sbaglio = null;
            var uscita = _motore.PassoUscita;
            var compagno = _motore.PassoCompagno;
            if (passo == compagno && !Accompagna)
            {
                // Il collega comincia a seguire; il passo finisce quando è fuori.
                Aggiungi(TipoAiuto.FattoPerMe, null);
                _fatti.Add(cartello.Id);
            }
            else if (passo == compagno || passo == uscita)
            {
                // Si riparte fuori, collega compreso.
                var insieme = _motore.DaFare.TakeWhile(o => o.Id != uscita).Select(o => o.Id).Append(uscita).ToList();
                foreach (var o in insieme) Aggiungi(TipoAiuto.FattoPerMe, null, o); // un aiuto per ogni passo finito così
                foreach (var o in insieme) _motore.CompletaPerMe(o);
            }
            else
            {
                Aggiungi(TipoAiuto.FattoPerMe, null);
                _motore.CompletaPerMe(passo);
            }
            Aggiorna();
            FattoPerMe?.Invoke(cartello);
            return true;
        }

        // --- Quale cartello ---

        bool Accompagna => _motore.PassoCompagno is string c && _fatti.Contains(_testi.Passi[c][0].Id);

        /// <summary>Ricalcola il cartello del passo. Se è cambiato, il conto degli aiuti riparte.</summary>
        public void Aggiorna()
        {
            var (passo, cartello) = _motore.InCorso ? Trova() : (null, null);
            if (!_motore.InCorso) _sbaglio = null;
            if (cartello == _delPasso && passo == Passo) return;
            if (cartello?.Id != _delPasso?.Id)
            {
                _fermo = 0;
                Grado = GradoAiuto.Cartello;
            }
            _delPasso = cartello;
            Passo = passo;
            Cambiato?.Invoke();
        }

        (string, Cartello) Trova()
        {
            var daFare = _motore.DaFare.Select(o => o.Id).ToList();
            var compagno = _motore.PassoCompagno;
            foreach (var passo in daFare)
            {
                if (passo == compagno && Accompagna)
                {
                    // Il passo si chiude solo in salvo, spesso all'uscita: intanto si fa ciò che sta in mezzo.
                    foreach (var mezzo in daFare.SkipWhile(p => p != passo).Skip(1).TakeWhile(p => p != _motore.PassoUscita))
                        if (_pronti.Contains(mezzo) && Primo(mezzo) is Cartello c) return (mezzo, c);
                    return (passo, Adatta(_testi.Passi[passo].Last()));
                }
                if (Primo(passo) is Cartello primo) return (passo, primo);
            }
            return (null, null);
        }

        /// <summary>Primo cartello del passo non ancora fatto; null se restano solo cose che completa il motore.</summary>
        Cartello Primo(string passo)
        {
            var cartelli = _testi.Passi[passo];
            // Telefonata: detta la prima frase, il numero è fatto.
            if (_motore.TelefonataCominciata(passo)) return Adatta(cartelli.Last());
            return cartelli.Where(c => !_fatti.Contains(c.Id)).Select(Adatta).FirstOrDefault();
        }

        Cartello Adatta(Cartello c)
        {
            if (_mezzo != null)
            {
                // Sicura o valvola: conta ciò che si ha in mano, non che cosa brucia.
                var forme = c.Casi.Elenco.Select(x => x.voce).Prepend(c).ToList();
                if (forme.Any(x => x.Evidenzia == "spina") && forme.Any(x => x.Evidenzia == "valvola"))
                    return forme.First(x => x.Evidenzia == (_motore.SenzaLimite(_mezzo) ? "valvola" : "spina"));
            }
            return _motore.Adatta(c);
        }

        void Sbaglio(string codice, TipoAiuto tipo)
        {
            // Lo stesso sbaglio ripetuto mentre si legge il cartello è un aiuto solo.
            if (_sbaglio?.Id == codice) return;
            Aggiorna();
            _sbaglio = _motore.Adatta(tipo == TipoAiuto.Fermato ? _testi.Fermati[codice] : _testi.Spiegati[codice]);
            _restaSbaglio = _testi.SpiegazioneS;
            Aggiungi(tipo, _sbaglio);
            Cambiato?.Invoke();
        }

        void Aggiungi(TipoAiuto tipo, Cartello sbaglio, string passo = null)
        {
            passo ??= Passo;
            if (!_motore.RegistraAiuto(passo, Codici[(int)tipo], sbaglio?.Id)) return;
            var a = new Aiuto { Passo = passo, Tipo = tipo, Sbaglio = sbaglio, Ms = _motore.TempoMs };
            _aiuti.Add(a);
            AiutoDato?.Invoke(a);
        }
    }

    /// <summary>I cartelli per provare i comandi, prima che il tentativo cominci. «Salta» la chiude.</summary>
    public sealed class Pratica
    {
        readonly IReadOnlyList<Cartello> _cartelli;
        int _n;

        public Pratica(DefinizioneGuida testi) => _cartelli = testi.Pratica;

        /// <summary>Null quando è finita.</summary>
        public Cartello Cartello => _n < _cartelli.Count ? _cartelli[_n] : null;
        public bool Finita => Cartello == null;

        /// <summary>Vale solo per il cartello mostrato.</summary>
        public bool Fatto(string id)
        {
            if (Cartello?.Id != id) return false;
            _n++;
            return true;
        }

        public void Salta() => _n = _cartelli.Count;
    }
}

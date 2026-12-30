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
    public enum GradoAiuto
    {
        /// <summary>Si gioca da soli: resta solo il promemoria della fase.</summary>
        Nessuno,
        /// <summary>Un cartello dice qual è il prossimo passo, perché e dove.</summary>
        Suggerimento,
        /// <summary>In più frecce, contorno e mani che mostrano il gesto.</summary>
        Strada,
    }

    /// <summary>Una scheda che ferma il gioco: spiega una fase che comincia o commenta quella finita.</summary>
    public sealed class SchedaFase
    {
        public string Titolo, Testo;
        /// <summary>Scritta del pulsante che la chiude.</summary>
        public string Pulsante;
    }

    /// <summary>
    /// La modalità guidata di un tentativo, come un istruttore: a ogni fase il gioco si ferma, si dice che cosa succede,
    /// che cosa fare e perché; poi si gioca da soli, e l'aiuto arriva se si tarda o lo si chiede; alla fine un commento.
    /// Regole in docs/scenari/guida.md. Il motore decide cosa è fatto e cosa è impedito; la scena riferisce i gesti a
    /// metà di un passo (Fatto).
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
        readonly Queue<SchedaFase> _schede = new Queue<SchedaFase>();
        readonly HashSet<string> _commentate = new HashSet<string>();
        readonly IReadOnlyList<Fase> _fasi; // solo quelle che servono in questa partita
        Cartello _delPasso, _sbaglio;
        Fase _fase;
        string _mezzo;
        double _fermo, _restaSbaglio, _pausa;
        bool _scoperto; // l'incendio: finché non lo si vede, la guida non ne parla

        /// <summary>Brucia, ma chi gioca non se n'è ancora accorto.</summary>
        public bool Cerca => !_scoperto && _motore.InCorso && _motore.Percorso != MotoreScenario.Controllo;

        /// <summary>Scheda che ferma il gioco: finché c'è, il motore non va avanti e chi gioca non cammina. Null = si gioca.</summary>
        public SchedaFase Scheda => _motore.InCorso && _schede.Count > 0 ? _schede.Peek() : null;
        /// <summary>Il cartello da mostrare: uno sbaglio da spiegare, o il prossimo passo se serve aiuto. Null = nessuno.</summary>
        public Cartello Cartello => Scheda != null ? null : _sbaglio ?? (Grado == GradoAiuto.Nessuno ? null : _delPasso);
        /// <summary>Il cartello spiega uno sbaglio e fra poco se ne va.</summary>
        public bool Spiega => _sbaglio != null;
        /// <summary>Prossimo passo del catalogo, anche se nessun cartello lo dice; null se per ora non ce n'è.</summary>
        public string Passo { get; private set; }
        /// <summary>Il cartello di Passo, anche quando non si vede.</summary>
        public Cartello Prossimo => _delPasso;
        public GradoAiuto Grado { get; private set; }
        /// <summary>Dov'è il prossimo passo, in parole: es. "nel reparto imballaggi". Null se non è in un punto fisso.</summary>
        public string Dove => _delPasso == null || Cerca && Grado != GradoAiuto.Strada ? null : _testi.Luogo(_delPasso, _motore.Variante);
        public IReadOnlyList<Aiuto> Aiuti => _aiuti;

        /// <summary>Scheda, cartello, grado di aiuto o promemoria cambiati.</summary>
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
            _scoperto = motore.Percorso != MotoreScenario.Controllo;
            var passi = motore.TuttiIPassi.Select(o => o.Id).ToList();
            _fasi = testi.Fasi.Where(f => f.Passi.Any(passi.Contains)).ToList();
            motore.StatoCambiato += (_, __) => Aggiorna();
            motore.SceltaFatta += (_, __) => Scoperto();
            motore.ObiettivoCompletato += o =>
            {
                if (o.Fase != MotoreScenario.Controllo) _scoperto = true; // ha già cominciato a reagire
                if (Grado == GradoAiuto.Nessuno) _fermo = 0; // va avanti, anche in un altro ordine
                Aggiorna();
                Cambiato?.Invoke(); // il promemoria
            };
            motore.Finito += _ => Aggiorna();
            motore.SbaglioFermato += c => Sbaglio(c, TipoAiuto.Fermato);
            motore.SbaglioSpiegato += c => Sbaglio(c, TipoAiuto.Spiegato);
            motore.LasciatoAllaGuida += p =>
            {
                Aggiungi(TipoAiuto.FattoPerMe, null, p);
                _daSistemare.Add(_motore.Adatta(_testi.Passi[p].Last()));
            };
        }

        readonly List<Cartello> _daSistemare = new List<Cartello>();

        // --- Fasi ---

        /// <summary>Sempre in vista mentre si gioca: fase, passi fatti e da fare. Null se non c'è una fase in corso.</summary>
        public string Promemoria
        {
            get
            {
                if (Scheda != null || !_motore.InCorso) return null;
                if (_fase == null) return _scoperto || _commentate.Count == 0 ? null : _testi.Scoperta.Promemoria; // uguale prima e dopo lo scoppio
                var passi = PassiDi(_fase).Where(p => _motore.Completato(p) || _motore.DaFare.Any(o => o.Id == p));
                return $"<b>{Titolo(_fase)}</b>\n" + string.Join("\n", passi.Select(p =>
                    _motore.Completato(p) ? $"<color=#8FE3A5>{_motore.Etichetta(p)}: fatto</color>" : Adatta(_testi.Passi[p][0]).Promemoria));
            }
        }

        string Titolo(Fase f) => $"Fase {_fasi.ToList().IndexOf(f) + 1} di {_fasi.Count}: {f.Titolo}";

        IEnumerable<string> PassiDi(Fase f) => _motore.TuttiIPassi.Select(o => o.Id).Where(f.Passi.Contains);

        /// <summary>Pulsante della scheda: si passa alla successiva o si torna a giocare.</summary>
        public void Continua()
        {
            if (Scheda == null) return;
            _schede.Dequeue();
            Cambiato?.Invoke();
        }

        /// <summary>Quando una fase è finita la commenta, e spiega la prossima.</summary>
        void CambiaFase(double secondi)
        {
            if (Cerca) return;
            var daFare = _motore.DaFare.Select(o => o.Id).ToList();
            var prossima = _fasi.FirstOrDefault(f => f.Passi.Any(daFare.Contains));
            if (prossima == _fase) return;
            _pausa += secondi;
            if (_pausa < _testi.PausaS - 1e-9 && _aiuti.Count + _motore.ObiettiviCompletati > 0) return; // la prima scheda è subito lì
            _pausa = 0;
            var fino = prossima == null ? _fasi.Count : _fasi.ToList().IndexOf(prossima);
            foreach (var f in _fasi.Take(fino).Where(f => prossima != null || PassiDi(f).Any(_motore.Completato)))
                if (_commentate.Add(f.Id))
                    foreach (var pagina in Commento(f)) _schede.Enqueue(pagina);
            if (prossima != null)
            {
                var f = _motore.Adatta(prossima);
                _schede.Enqueue(new SchedaFase
                {
                    Titolo = Titolo(prossima), Pulsante = "Inizia",
                    Testo = $"{f.Situazione}\n\n<b>Che cosa fare</b>\n{f.Obiettivo}\n\n<b>Perché</b>\n{f.Perche}",
                });
            }
            _fase = prossima;
            _fermo = 0;
            Grado = GradoAiuto.Nessuno;
            Cambiato?.Invoke();
        }

        /// <summary>Di solito una scheda; se aiuti e sbagli sono tanti, continua in quella dopo.</summary>
        IEnumerable<SchedaFase> Commento(Fase f)
        {
            var passi = PassiDi(f).ToList();
            var righe = SchedaFinale.ComeAndata(passi.Where(_motore.Completato).Select(p => (p, _motore.Etichetta(p))), _aiuti);
            var sbagli = _aiuti.Where(a => a.Sbaglio != null && f.Passi.Contains(a.Passo)).GroupBy(a => a.Sbaglio.Id).Select(g => g.First().Sbaglio)
                .Take(2).Select(x => $"<b>{x.Testo}</b> {x.Perche}").ToList();
            var ricorda = sbagli.Count > 0 ? "<b>Da ricordare</b>\n" + string.Join("\n", sbagli) + "\n\n" : "";
            var testo = _motore.Adatta(f);
            righe.Add(ricorda + (passi.All(_motore.Completato) ? testo.Fine : testo.Lasciata ?? testo.Fine));
            return SchedaFinale.InPagine(righe).Select(t => new SchedaFase { Titolo = "Com'è andata: " + f.Titolo, Testo = t, Pulsante = "Avanti" });
        }

        /// <summary>Scritta del pulsante di aiuto; null = nessun pulsante. A ogni pressione si vede qualcosa in più.</summary>
        public string Pulsante => Scheda != null || Spiega || _delPasso == null || _fase == null && !Cerca ? null
            : Grado == GradoAiuto.Nessuno ? "Aiuto" : Grado == GradoAiuto.Suggerimento ? "Mostrami dove" : "Fallo per me";

        /// <summary>Pulsante di aiuto premuto. Funziona subito, senza aspettare i tempi.</summary>
        public void ChiediAiuto()
        {
            if (Pulsante == null) return;
            if (Grado == GradoAiuto.Strada)
            {
                FalloPerMe();
                return;
            }
            Sali();
            _fermo = Grado == GradoAiuto.Suggerimento ? _testi.SuggerimentoS : _testi.StradaS;
            Cambiato?.Invoke();
        }

        // --- Che cosa riferisce la scena ---

        /// <summary>Chi gioca ha visto il fuoco o il fumo, o ci è arrivato vicino: adesso la guida ne parla.</summary>
        public void Scoperto()
        {
            if (_motore.Percorso != MotoreScenario.Controllo) _scoperto = true;
            Aggiorna();
        }

        /// <summary>Il gesto di un cartello è fatto ma il passo non è ancora finito: es. "tocca-spalla", "stacca-planimetria".</summary>
        public void Fatto(string cartello) => Segna(_fatti, cartello, true);

        /// <summary>Il gesto è da rifare: es. planimetria caduta, porta riaperta.</summary>
        public void DaRifare(string cartello) => Segna(_fatti, cartello, false);

        /// <summary>
        /// Mentre si accompagna il collega, un passo che sta in mezzo si può fare adesso: es. "chiudere-porte" quando
        /// sono passati tutti e due.
        /// </summary>
        public void Pronto(string passo, bool adesso) => Segna(_pronti, passo, adesso);

        /// <summary>Il cartello che dice quale mezzo prendere per ciò che brucia.</summary>
        public Cartello MezzoConsigliato => _motore.Adatta(_testi.Passi.Values.SelectMany(p => p).First(c => c.Id == "prendi-mezzo"));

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
            if (!_motore.InCorso || Scheda != null || !(secondi > 0)) return;
            if (_sbaglio != null)
            {
                _restaSbaglio -= secondi;
                if (_restaSbaglio > 1e-9) return;
                _sbaglio = null;
                _fermo = 0;
                Cambiato?.Invoke();
                return;
            }
            CambiaFase(secondi);
            if (_delPasso == null || _fase == null && !Cerca || Scheda != null || procede) return;
            _fermo += secondi;
            var prima = Grado;
            if (Grado < GradoAiuto.Suggerimento && _fermo >= _testi.SuggerimentoS - 1e-9) Sali();
            if (Grado < GradoAiuto.Strada && _fermo >= _testi.StradaS - 1e-9) Sali();
            if (Grado != prima) Cambiato?.Invoke();
        }

        void Sali()
        {
            Grado++;
            Aggiungi(Grado == GradoAiuto.Suggerimento ? TipoAiuto.TestoSemplice : TipoAiuto.GestoMostrato, null);
        }

        /// <summary>Completa il passo al posto di chi gioca. Vale solo quando si vedono già le frecce.</summary>
        public bool FalloPerMe()
        {
            if (Grado != GradoAiuto.Strada || _delPasso == null || !_motore.InCorso || Scheda != null) return false;
            if (Cerca)
            {
                Scoperto();
                return true;
            }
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
            if (_daSistemare.Count > 0) Sistema();
            var (passo, cartello) = _motore.InCorso ? Trova() : (null, null);
            if (!_motore.InCorso) _sbaglio = null;
            if (cartello == _delPasso && passo == Passo) return;
            if (cartello?.Id != _delPasso?.Id)
            {
                _fermo = 0;
                Grado = GradoAiuto.Nessuno;
            }
            _delPasso = cartello;
            Passo = passo;
            Cambiato?.Invoke();
        }

        /// <summary>Usciti prima: la scena mette a posto ciò che ha finito la guida.</summary>
        void Sistema()
        {
            var fatti = _daSistemare.ToList();
            _daSistemare.Clear();
            foreach (var c in fatti) FattoPerMe?.Invoke(c);
        }

        (string, Cartello) Trova()
        {
            var daFare = _motore.DaFare.Select(o => o.Id).ToList();
            if (Cerca) return (daFare.FirstOrDefault(), Adatta(_testi.Scoperta));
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
}

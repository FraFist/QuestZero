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
        /// <summary>Errori e zone del tentativo, in ordine, per la revisione finale.</summary>
        public IReadOnlyList<ErroreAvvenuto> Errori;
        /// <summary>Tutti i passi della partita, fatti e no, in ordine di percorso.</summary>
        public IReadOnlyList<PassoRiepilogo> Passi;
        /// <summary>Perché non è superato, in parole; vuoto se superato o interrotto.</summary>
        public IReadOnlyList<string> Motivi;
        /// <summary>Etichetta dell'incendio giocato.</summary>
        public string Situazione;
        /// <summary>Partita con la guida: niente esito, punti ed errori.</summary>
        public bool Guidata;
    }

    public sealed class PassoRiepilogo
    {
        public string Id;
        public string Etichetta;
        public bool Fatto;
        /// <summary>Fatto prima di un passo che doveva precederlo.</summary>
        public bool FuoriSequenza;
        /// <summary>Millisecondi dall'inizio; 0 se non fatto.</summary>
        public int Ms;
    }

    public sealed class ErroreAvvenuto
    {
        /// <summary>Codice dell'errore oppure ID della zona.</summary>
        public string Codice;
        public string Etichetta;
        public string Conseguenza;
        public bool Critico;
        /// <summary>Scelta da cui nasce; null se non nasce da una scelta.</summary>
        public string Scelta;
        /// <summary>Estinguente che stava uscendo in quel momento; null se nessuno.</summary>
        public string Agente;
        /// <summary>Millisecondi dall'inizio.</summary>
        public int Ms;
    }

    /// <summary>
    /// Un tentativo: tiene il conto di obiettivi, punti, errori, fuoco e tempo, e registra gli eventi (RF-12).
    /// Non conosce lo scenario incendio: tutto arriva da DefinizioneScenario (RNF-14).
    /// Per ripetere lo scenario si crea un motore nuovo (RF-3).
    /// Gli avvisi partono a fine azione, quando tutti i valori sono già aggiornati.
    /// </summary>
    public sealed class MotoreScenario
    {
        public const string FuocoAcceso = "fuoco-acceso";
        public const string FuocoEsteso = "fuoco-esteso";
        /// <summary>Né piccolo né grande: a occhio si può dire in tutti e due i modi.</summary>
        public const string FuocoMedio = "fuoco-medio";
        /// <summary>Il collega è stato raggiunto e viene con chi gioca, dentro o fuori. Lo accende anche la regia, a passo finito.</summary>
        public const string CompagnoCon = "collega-con-me";
        public const string FuocoGeneralizzato = "fuoco-generalizzato";
        public const string FuocoSpento = "fuoco-spento";
        public const string EstintoreScarico = "estintore-scarico";
        /// <summary>L'agente ha tolto le fiamme ma non le braci: il fuoco riparte appena smette.</summary>
        public const string FuocoBraci = "fuoco-braci";
        /// <summary>Vero finché l'estinguente sta uscendo.</summary>
        public const string GettoAttivo = "getto-attivo";
        /// <summary>Percorso del giro iniziale: finché è attivo contano solo i passi di fase "controllo".</summary>
        public const string Controllo = "controllo";
        /// <summary>Getto da troppo lontano: non arriva al fuoco.</summary>
        public const string GettoCorto = "getto-corto";
        /// <summary>Getto da più vicino della distanza di sicurezza.</summary>
        public const string GettoVicino = "getto-vicino";
        /// <summary>L'unica mira che spegne: il getto va alla base delle fiamme.</summary>
        public const string MiraBase = "base";

        /// <summary>Nella guidata le regole che aspettano almeno così tanto non valgono: puniscono chi sta fermo.</summary>
        const double AttesaLunga = 60;
        /// <summary>Nella guidata: secondi dopo l'avviso in cui l'uscita si apre anche se manca qualcosa.</summary>
        const double RiprovaUscita = 3;
        /// <summary>Chi intanto è tornato a fare altro viene avvisato di nuovo.</summary>
        const double DimenticaUscita = 30;
        const double Passo = 0.1; // secondi: più corto di così il fuoco non cambia in modo visibile

        readonly DefinizioneScenario _scenario;
        readonly DefinizioneGuida _guida;
        readonly IRegistroEventi _registro;
        readonly Func<long> _millisecondi;
        readonly HashSet<string> _stati = new HashSet<string>();
        readonly HashSet<string> _completati = new HashSet<string>();
        readonly HashSet<string> _saltati = new HashSet<string>();
        readonly HashSet<string> _scelteFatte = new HashSet<string>();
        readonly HashSet<(string, string)> _opzioniPrese = new HashSet<(string, string)>();
        readonly Dictionary<string, PassoRiepilogo> _passi = new Dictionary<string, PassoRiepilogo>();
        readonly List<ErroreAvvenuto> _errori = new List<ErroreAvvenuto>();
        readonly Dictionary<string, double> _usati = new Dictionary<string, double>();
        readonly HashSet<(string, string)> _erogati = new HashSet<(string, string)>();
        readonly HashSet<string> _scelteConPunti = new HashSet<string>();
        readonly Dictionary<string, List<Obiettivo>> _percorsi; // senza i passi tolti dalla variante
        readonly double[] _attesaRegole; // secondi da cui vale la condizione; NaN = già scattata
        readonly Queue<Action> _avvisi = new Queue<Action>();
        long _inizio;
        int _aiuti;
        bool _iniziato, _avvisando, _sottoGetto, _gettoVisto;
        string _mira, _agente;
        double _avvisoUscita = double.NaN; // secondi dall'avviso di chi vuole uscire presto; NaN = non ancora avvisato
        string _gettoFermato; // codice dello sbaglio che lo ha fermato, finché non si rilascia la leva
        double _secondiMira;

        public Situazione Situazione { get; }
        /// <summary>Null se la situazione non ha varianti.</summary>
        public Variante Variante { get; }
        public string Percorso { get; private set; }
        public int Punti { get; private set; }
        public int Errori { get; private set; }
        public int ErroriCritici { get; private set; }
        public bool SequenzaRispettata { get; private set; } = true;
        public bool InCorso => _iniziato && Esito == null;
        /// <summary>Null finché il tentativo non è finito.</summary>
        public Risultato Esito { get; private set; }
        /// <summary>Intensità del fuoco, da 0 (spento) a 1 (generalizzato).</summary>
        public double Fuoco { get; private set; }

        /// <summary>Livello in base ai punti (RF-7). Non entra mai nell'esito (RF-8).</summary>
        public int Livello => Guidata ? 0 : Situazione.SoglieLivelli.Count(soglia => Punti >= soglia);
        public int ObiettiviCompletati => _completati.Count;
        /// <summary>Obiettivi del percorso attivo più quelli già fatti in un altro percorso.</summary>
        public int ObiettiviTotali => _completati.Count + PercorsoAttivo.Count(o => !_completati.Contains(o.Id));
        IReadOnlyList<Obiettivo> PercorsoAttivo => _percorsi[Percorso];

        /// <summary>Obiettivi da mostrare: quelli del percorso attivo, con i testi adatti al momento.</summary>
        public IEnumerable<Obiettivo> ObiettiviAttivi => PercorsoAttivo.Select(o => o.Casi.Scegli(o, _stati));
        /// <summary>Primo obiettivo ancora da completare; null se sono finiti.</summary>
        public Obiettivo Prossimo => ObiettiviAttivi.FirstOrDefault(o => !_completati.Contains(o.Id));
        /// <summary>"controllo", "incendio" o "evacuazione".</summary>
        public string Fase => Percorso == Controllo ? Controllo : (Prossimo ?? PercorsoAttivo[PercorsoAttivo.Count - 1]).Fase;

        public event Action<Obiettivo> ObiettivoCompletato;
        public event Action<Scelta, Opzione> SceltaFatta;
        /// <summary>Ogni errore, zona compresa. Per quelli nati da una scelta arriva dopo SceltaFatta.</summary>
        public event Action<ErroreAvvenuto> ErroreCommesso;
        public event Action<string> PercorsoCambiato;
        public event Action<string> FaseCambiata;
        /// <summary>Uno stato si è acceso (true) o spento (false).</summary>
        public event Action<string, bool> StatoCambiato;
        /// <summary>Testo di una regola da mostrare al partecipante.</summary>
        public event Action<string> Messaggio;
        public event Action<Risultato> Finito;
        /// <summary>Solo nella guidata: gesto impedito (codice dell'errore o DefinizioneGuida.UscitaAnticipata).</summary>
        public event Action<string> SbaglioFermato;
        /// <summary>Solo nella guidata: sbaglio successo, da spiegare. Arriva anche ErroreCommesso, per gli effetti in scena.</summary>
        public event Action<string> SbaglioSpiegato;

        public bool Guidata => _guida != null;

        /// <param name="millisecondi">Orologio che va solo avanti, per misurare il tempo di completamento.</param>
        /// <param name="situazione">Null = la prima dello scenario.</param>
        /// <param name="variante">Quella estratta per il tentativo, con Situazione.Estrai.</param>
        /// <param name="guida">Null = partita normale. Con la guida nessuno sbaglio conta: al loro posto si
        /// registrano gli aiuti (RF-48, RF-50).</param>
        public MotoreScenario(DefinizioneScenario scenario, IRegistroEventi registro, Func<long> millisecondi,
            Situazione situazione = null, Variante variante = null, DefinizioneGuida guida = null)
        {
            _scenario = scenario;
            _guida = guida;
            _registro = registro;
            _millisecondi = millisecondi;
            Situazione = situazione ?? scenario.Situazioni[0];
            if (variante != null && !Situazione.Varianti.Contains(variante))
                throw new ArgumentException("La variante non è di questa situazione: " + variante.Id);
            Variante = variante;
            _percorsi = Situazione.Percorsi.ToDictionary(p => p.Key,
                p => p.Value.Where(o => variante == null || !variante.Senza.Contains(o.Id)).ToList());
            Percorso = Situazione.PercorsoIniziale;
            _attesaRegole = new double[Situazione.Regole.Count];
            _stati.Add("situazione:" + Situazione.Id);
            _stati.Add("percorso:" + Percorso);
            if (variante == null) return;
            _stati.Add("variante:" + variante.Id);
            if (variante.Innesco != null) _stati.Add("innesco:" + variante.Innesco);
            _stati.UnionWith(variante.Stati);
        }

        public bool Completato(string obiettivo) => _completati.Contains(obiettivo);
        public bool Stato(string stato) => _stati.Contains(stato);

        public void Inizia()
        {
            if (_iniziato) throw new InvalidOperationException("Tentativo già iniziato");
            _registro.ScenarioIniziato(Variante?.Id, Guidata);
            _inizio = _millisecondi();
            _iniziato = true;
            Azione(() => { });
        }

        /// <summary>Completa un obiettivo (RF-5). L'ultimo del percorso conclude lo scenario.</summary>
        /// <returns>False se non è cambiato nulla: tentativo non in corso, obiettivo già completato o di un altro percorso.</returns>
        public bool CompletaObiettivo(string id)
        {
            if (_scenario.Obiettivi.All(o => o.Id != id)) throw new ArgumentException("Obiettivo sconosciuto: " + id);
            if (!Completabile(id)) return false;
            if (Impedimento(id) is string codice)
            {
                Azione(() => Ferma(codice));
                return false;
            }
            Azione(() =>
            {
                if (Guidata && id == PassoUscita) LasciaIndietro(id);
                Completa(id);
            });
            return true;
        }

        /// <summary>True se la scelta si può fare adesso: prevista, non ancora risolta e senza prerequisiti mancanti.</summary>
        public bool Disponibile(string sceltaId)
        {
            var scelta = TrovaScelta(sceltaId);
            return InCorso && Situazione.Scelte.Contains(scelta) && !_scelteFatte.Contains(sceltaId) &&
                   scelta.Se.Vale(_stati) && (scelta.Multipla || OpzioniDisponibili(sceltaId).Any());
        }

        /// <summary>Le opzioni da mostrare adesso, con i testi adatti al momento.</summary>
        public IEnumerable<Opzione> OpzioniDisponibili(string sceltaId) =>
            Opzioni(sceltaId).Where(o => !Presa(sceltaId, o.Id));

        /// <summary>Come OpzioniDisponibili, ma con anche quelle già prese di una scelta multipla: vedi Presa.</summary>
        public IEnumerable<Opzione> Opzioni(string sceltaId) => TrovaScelta(sceltaId).Opzioni
            .Select(o => o.Casi.Scegli(o, _stati)).Where(o => o.Se.Vale(_stati));

        /// <summary>Opzione già presa in una scelta multipla, per esempio una frase già detta. Non dice se va bene.</summary>
        public bool Presa(string sceltaId, string opzioneId) => _opzioniPrese.Contains((sceltaId, opzioneId));

        /// <summary>Registra una scelta. Se è sbagliata conta come errore e, di norma, si può riprovare.</summary>
        /// <returns>L'opzione scelta, con la conseguenza da mostrare (RF-2); null se non è disponibile.</returns>
        public Opzione Scegli(string sceltaId, string opzioneId)
        {
            if (TrovaScelta(sceltaId).Opzioni.All(o => o.Id != opzioneId))
                throw new ArgumentException($"Opzione sconosciuta: {sceltaId}/{opzioneId}");
            if (!Disponibile(sceltaId)) return null;
            var opzione = OpzioniDisponibili(sceltaId).FirstOrDefault(o => o.Id == opzioneId);
            if (opzione != null) Azione(() => Registra(TrovaScelta(sceltaId), opzione));
            return opzione;
        }

        // --- Telefonata: l'operatore chiede un dato alla volta ---

        /// <summary>Il prossimo dato che chiede l'operatore; null se li ha tutti o se la scelta non è una telefonata.</summary>
        public Opzione Domanda(string sceltaId) =>
            Disponibile(sceltaId) ? OpzioniDisponibili(sceltaId).FirstOrDefault(o => o.Domanda != null) : null;

        public string TrovaCommiato(string sceltaId) => TrovaScelta(sceltaId).Commiato;

        /// <summary>
        /// Le frasi fra cui rispondere, al massimo quattro: quella vera adesso, quelle vaghe in fondo e altre plausibili.
        /// L'ordine cambia con la variante, non durante la partita.
        /// </summary>
        public IReadOnlyList<Risposta> Risposte(Opzione dato)
        {
            const int Massimo = 4;
            var tutte = dato.Risposte.Where(r => r.SiPropone(_stati)).ToList();
            var vaghe = tutte.Where(r => r.Insiste != null).ToList();
            var nette = tutte.Where(r => r.Insiste == null).OrderBy(Caso).ToList();
            var posti = Massimo - vaghe.Count;
            if (nette.Count > posti)
                nette = nette.OrderByDescending(r => r.Vera(_stati)).Take(posti).OrderBy(Caso).ToList();
            return nette.Concat(vaghe).ToList();
        }

        /// <summary>Per le prove automatiche: la risposta è quella giusta adesso. La scena non lo mostra mai.</summary>
        public bool Vera(Risposta risposta) => risposta.Vera(_stati);

        /// <summary>Sempre lo stesso numero per la stessa frase nella stessa variante, su ogni dispositivo.</summary>
        uint Caso(Risposta r) => (Variante?.Id + "/" + r.Testo).Aggregate(2166136261, (h, c) => unchecked((h ^ c) * 16777619));

        /// <summary>
        /// Risponde all'operatore. Una frase vaga non registra nulla: si resta sulla stessa domanda. Una frase non vera
        /// conta come dato sbagliato; con la guida invece si spiega e l'operatore richiede lo stesso dato.
        /// </summary>
        /// <returns>False se la domanda è ancora aperta.</returns>
        public bool Rispondi(string sceltaId, string opzioneId, Risposta risposta)
        {
            var dato = Domanda(sceltaId);
            if (dato == null || dato.Id != opzioneId) return false;
            if (!dato.Risposte.Contains(risposta)) throw new ArgumentException($"Risposta sconosciuta: {sceltaId}/{opzioneId}");
            if (risposta.Insiste != null) return false;
            var scelta = TrovaScelta(sceltaId);
            if (risposta.Vera(_stati))
            {
                Azione(() => Registra(scelta, dato));
                return true;
            }
            if (Guidata)
            {
                Azione(() => Annuncia(() => SbaglioSpiegato?.Invoke(scelta.SeIncompleta)));
                return false;
            }
            Azione(() => Registra(scelta, new Opzione
            {
                Id = dato.Id, Etichetta = dato.Etichetta, Corretta = false, Conseguenza = dato.ConseguenzaSbagliata,
                Errore = scelta.SeIncompleta, Effetti = new Effetti { Imposta = Array.Empty<string>(), Togli = Array.Empty<string>() },
            }));
            return true;
        }

        /// <summary>Lo riferisce la scena: il collega viene con chi gioca, oppure è rimasto indietro.</summary>
        public void Compagno(bool conMe)
        {
            if (!InCorso || Stato(CompagnoCon) == conMe || !conMe && _scenario.Obiettivi.Any(o => Completato(o.Id) && o.Effetti.Imposta.Contains(CompagnoCon))) return; // in salvo, resta così
            Azione(() => Cambia(CompagnoCon, conMe));
        }

        /// <summary>Chiude una scelta multipla, per esempio quando si riaggancia il telefono.</summary>
        public bool Conferma(string sceltaId)
        {
            var scelta = TrovaScelta(sceltaId);
            if (!scelta.Multipla) throw new ArgumentException("Non è una scelta multipla: " + sceltaId);
            if (!Disponibile(sceltaId)) return false;
            if (Guidata && OpzioniDisponibili(sceltaId).Any(o => o.Corretta))
            {
                // La linea non cade: si continua la stessa telefonata, quindi niente effetti in scena.
                if (_guida.Spiegati.ContainsKey(scelta.SeIncompleta ?? "")) Azione(() => Annuncia(() => SbaglioSpiegato?.Invoke(scelta.SeIncompleta)));
                return false;
            }
            Azione(() => Chiudi(scelta));
            return true;
        }

        /// <summary>
        /// Errore visto dalla scena, per esempio l'uso del montacarichi. Conta una volta per tentativo,
        /// salvo gli errori ripetibili.
        /// </summary>
        /// <returns>False se non è stato contato.</returns>
        public bool SegnalaErrore(string codice)
        {
            if (Guidata && _guida.Fermati.ContainsKey(codice))
            {
                if (!InCorso) return false;
                Azione(() => Ferma(codice));
                return true;
            }
            var errore = _scenario.Errori.FirstOrDefault(e => e.Codice == codice)
                         ?? throw new ArgumentException("Errore sconosciuto: " + codice);
            if (!InCorso || GiaContato(errore)) return false;
            Azione(() => Sbaglia(errore));
            return true;
        }

        /// <summary>Il partecipante è entrato in una zona di pericolo: conta come errore.</summary>
        public Zona EntraInZona(string zonaId)
        {
            var zona = _scenario.Zone.First(z => z.Id == zonaId);
            if (!InCorso) return null;
            Azione(() =>
            {
                Conta(zona.Id, zona.Etichetta, zona.Conseguenza, zona.Critica, null);
                if (!Guidata) _registro.DistanzaViolata(zonaId, Errori, zona.Critica);
            });
            return zona;
        }

        /// <summary>Stato deciso dalla scena, per esempio il collega già al sicuro. Quelli automatici non si toccano.</summary>
        public void ImpostaStato(string stato, bool acceso)
        {
            if (DefinizioneScenario.Automatico(stato)) throw new ArgumentException("Stato gestito dal motore: " + stato);
            if (InCorso) Azione(() => Cambia(stato, acceso));
        }

        /// <summary>Fa passare il tempo per fuoco e regole. Da chiamare a ogni fotogramma.</summary>
        public void Avanza(double secondi)
        {
            if (!InCorso || !(secondi > 0)) return;
            _avvisoUscita += secondi;
            if (_avvisoUscita > DimenticaUscita) _avvisoUscita = double.NaN;
            Azione(() =>
            {
                // La scena ha smesso di chiamare Getto senza avvisare.
                if (!_gettoVisto) SmettiGetto();
                for (; secondi > 1e-9 && InCorso; secondi -= Passo)
                {
                    var dt = Math.Min(secondi, Passo);
                    if (Stato(FuocoAcceso) && !_sottoGetto) Cresci(dt);
                    ApplicaRegole(dt);
                }
                _sottoGetto = _gettoVisto = false;
            });
        }

        /// <summary>L'estinguente sta uscendo. Da chiamare a ogni fotogramma finché la leva è premuta.</summary>
        /// <param name="mira">MiraBase, oppure un'altra opzione della scelta del getto (es. "fiamme", "fumo"); null se il getto va altrove.</param>
        /// <param name="metri">Distanza dal fuoco; null se la scena non la misura.</param>
        /// <returns>False se non esce nulla: estintore scarico o tentativo non in corso.</returns>
        public bool Getto(string agenteId, string mira, double secondi, double? metri = null)
        {
            var fuoco = Situazione.Fuoco;
            if (!InCorso || fuoco == null || !(secondi > 0)) return false;
            if (!fuoco.Agenti.TryGetValue(agenteId, out var agente))
                throw new ArgumentException("Estinguente sconosciuto: " + agenteId);
            agente = agente.Casi.Scegli(agente, _stati);
            if (GettoFermato(agenteId) is string codice)
            {
                _gettoVisto = true;
                if (_gettoFermato != null) return false; // un aiuto solo per ogni pressione
                _gettoFermato = codice;
                Azione(() => Ferma(codice));
                return false;
            }
            if (Carica(agenteId) <= 0) return false;
            Azione(() =>
            {
                if (agente.CaricaS > 0)
                {
                    _usati.TryGetValue(agenteId, out var usati);
                    _usati[agenteId] = usati + secondi;
                }
                _gettoVisto = true;
                Cambia(GettoAttivo, true);
                // Una volta per getto, appena è rivolto al fuoco: a vuoto non è ancora una scelta.
                if (mira != null && agenteId != _agente && Stato(FuocoAcceso))
                {
                    _agente = agenteId;
                    Eroga(agente);
                }
                if (!InCorso) return;
                var corto = mira != null && agente.DistanzaMassima > 0 && metri > agente.DistanzaMassima;
                Cambia(GettoCorto, corto);
                Cambia(GettoVicino, mira != null && metri < agente.DistanzaMinima);
                if (!corto) Mira(mira, secondi);
                // Generalizzato: nessun estintore basta più.
                if (!corto && InCorso && Stato(FuocoAcceso) && !Stato(FuocoGeneralizzato)) Bagna(agente, mira, secondi);
                if (!InCorso || Carica(agenteId) > 0) return;
                if (Guidata) _usati.Remove(agenteId); // si riempie da solo
                else Cambia(EstintoreScarico, true);
            });
            return true;
        }

        /// <summary>La leva è stata rilasciata: la mira riparte da zero.</summary>
        public void FermaGetto()
        {
            if (InCorso) Azione(SmettiGetto);
        }

        /// <summary>Quanto resta nell'estintore in uso, da 1 a 0. Il naspo resta sempre a 1.</summary>
        public double Carica(string agenteId)
        {
            if (Situazione.Fuoco == null || !Situazione.Fuoco.Agenti.TryGetValue(agenteId, out var a) || a.CaricaS <= 0) return 1;
            _usati.TryGetValue(agenteId, out var usati);
            var resto = 1 - usati / a.CaricaS;
            return resto < 1e-9 ? 0 : resto;
        }

        /// <summary>Il partecipante ha preso un altro estintore dello stesso tipo, pieno.</summary>
        public void NuovoEstintore(string agenteId)
        {
            if (!InCorso) return;
            _usati.Remove(agenteId);
            Azione(() => Cambia(EstintoreScarico, false));
        }

        /// <summary>Comando di interruzione del partecipante, immediato (RNF-16).</summary>
        public void Interrompi()
        {
            if (!InCorso) return;
            Azione(() =>
            {
                Esito = Riepilogo(Misura());
                Esito.Interrotto = true;
                _registro.ScenarioInterrotto(Esito.Indicatori, Punti, Livello, ObiettiviCompletati, ObiettiviTotali,
                    Guidata ? _aiuti : (int?)null);
                Annuncia(() => Finito?.Invoke(Esito));
            });
        }

        // --- Solo per la modalità guidata ---

        /// <summary>Vero se questo mezzo è una scelta giusta per ciò che brucia adesso.</summary>
        public bool MezzoGiusto(string agenteId) => Situazione.Fuoco.Agenti.TryGetValue(agenteId, out var a) &&
            (a.Scelta == null || Opzioni(a.Scelta).Any(o => o.Id == a.Opzione && o.Corretta));

        /// <summary>
        /// Perché questo estinguente non può uscire adesso; null se può. Vale prima di premere la leva e, dopo un getto
        /// fermato, finché non la si rilascia (FermaGetto).
        /// </summary>
        public string GettoFermato(string agenteId)
        {
            if (!Guidata || !InCorso || !Stato(FuocoAcceso)) return null;
            if (_gettoFermato != null) return _gettoFermato;
            if (!Situazione.Fuoco.Agenti.TryGetValue(agenteId, out var a) || a.Scelta == null) return null;
            var errore = Opzioni(a.Scelta).FirstOrDefault(o => o.Id == a.Opzione)?.Errore;
            return errore != null && _guida.Fermati.ContainsKey(errore) ? errore : null;
        }

        /// <summary>
        /// Perché conviene non uscire ancora; null se si può. Avvisa una volta sola: dopo qualche secondo si può uscire
        /// lo stesso, e la guida finisce ciò che manca. La scena lo chiede per aprire la porta.
        /// </summary>
        /// <param name="staPerFare">Passi che si completano insieme a questo, es. il collega già accanto alla porta.</param>
        public string Impedimento(string id, params string[] staPerFare)
        {
            if (!Guidata || !InCorso || id != PassoUscita) return null;
            if (_avvisoUscita >= RiprovaUscita) return null;
            var manca = DaFare.TakeWhile(o => o.Id != id).Where(o => !staPerFare.Contains(o.Id)).ToList();
            if (manca.Count == 0) return null;
            // Una persona lasciata dentro viene prima di tutto il resto.
            return manca.Select(o => o.SeSaltato).FirstOrDefault(e => e != null && _guida.Fermati.ContainsKey(e)) ?? DefinizioneGuida.UscitaAnticipata;
        }

        /// <summary>Passi finiti dalla guida perché si è usciti prima: chi ascolta li segna come aiuti.</summary>
        internal event Action<string> LasciatoAllaGuida;

        /// <summary>
        /// Si esce anche se manca qualcosa: chi non ha spento sta evacuando, e il resto non si potrebbe più fare da fuori.
        /// </summary>
        void LasciaIndietro(string uscita)
        {
            var o = PercorsoAttivo.First(x => x.Id == uscita);
            CambiaPercorso(o.Casi.Scegli(o, _stati).Effetti.Percorso);
            foreach (var id in DaFare.TakeWhile(x => x.Id != uscita).Select(x => x.Id).ToList())
            {
                LasciatoAllaGuida?.Invoke(id);
                Finisci(id);
            }
        }

        /// <summary>Completa un passo al posto di chi gioca, telefonata e fuoco compresi.</summary>
        internal void CompletaPerMe(string id)
        {
            if (!Guidata || !Completabile(id)) return;
            Azione(() => Finisci(id));
        }

        void Finisci(string id)
        {
            var scelta = Situazione.Scelte.FirstOrDefault(s => s.Multipla && s.Completa == id);
            if (scelta != null)
            {
                foreach (var o in OpzioniDisponibili(scelta.Id).Where(o => o.Corretta).ToList()) Registra(scelta, o);
                Chiudi(scelta);
            }
            else if (id == Situazione.Fuoco?.Completa && Stato(FuocoAcceso)) CambiaFuoco(-Fuoco);
            else Completa(id);
        }

        /// <summary>I passi di questa partita, giro compreso: in fondo alla lista ci sono quelli dopo l'incendio.</summary>
        internal IEnumerable<Obiettivo> TuttiIPassi => _percorsi[Situazione.PercorsoIniziale];

        /// <summary>I passi che si possono fare adesso, in ordine: durante il giro solo quelli del giro.</summary>
        internal IEnumerable<Obiettivo> DaFare => PercorsoAttivo.Where(o => Completabile(o.Id));

        /// <summary>Il passo che non si può fare lasciando indietro qualcuno: saltare il suo passo prima è uno sbaglio da fermare.</summary>
        internal string PassoUscita => PercorsoAttivo.FirstOrDefault(o => Compagno(o.Id) != null)?.Id;
        internal string PassoCompagno => PassoUscita is string u ? Compagno(u) : null;
        string Compagno(string id) => Precedenti(id).FirstOrDefault(o => _guida.Fermati.ContainsKey(o.SeSaltato))?.Id;

        internal bool TelefonataCominciata(string passo) =>
            Situazione.Scelte.Any(s => s.Multipla && s.Completa == passo && s.Opzioni.Any(o => Presa(s.Id, o.Id)));

        internal bool SenzaLimite(string agenteId) =>
            Situazione.Fuoco != null && Situazione.Fuoco.Agenti.TryGetValue(agenteId, out var a) && a.CaricaS <= 0;

        internal Cartello Adatta(Cartello c) => c.Casi.Scegli(c, _stati);
        internal Fase Adatta(Fase f) => f.Casi.Scegli(f, _stati);
        internal string Etichetta(string id) => _scenario.Obiettivi.First(o => o.Id == id).Etichetta;
        internal int TempoMs => Trascorsi();

        /// <summary>Conta e registra un aiuto della guida. False se il tentativo è già finito.</summary>
        internal bool RegistraAiuto(string passo, string tipo, string codice)
        {
            if (!InCorso) return false;
            _registro.AiutoDato(passo ?? Prossimo.Id, tipo, ++_aiuti, codice);
            return true;
        }

        void Ferma(string codice)
        {
            if (Stato(GettoAttivo))
            {
                _gettoFermato = codice;
                Cambia(GettoAttivo, false);
            }
            var compagno = PercorsoAttivo.FirstOrDefault(o => o.Id == PassoCompagno)?.SeSaltato;
            if (double.IsNaN(_avvisoUscita) && (codice == DefinizioneGuida.UscitaAnticipata || codice == compagno)) _avvisoUscita = 0;
            Annuncia(() => SbaglioFermato?.Invoke(codice));
        }

        // --- Regole interne: qui dentro nessun avviso parte subito, si accodano tutti ---

        void Azione(Action azione)
        {
            var fase = Fase;
            azione();
            if (InCorso) ApplicaRegole(0);
            if (Fase != fase)
            {
                var nuova = Fase;
                Annuncia(() => FaseCambiata?.Invoke(nuova));
            }
            if (_avvisando) return; // chi ascolta ha chiamato il motore: gli avvisi li finisce il ciclo già aperto
            _avvisando = true;
            try
            {
                while (_avvisi.Count > 0) _avvisi.Dequeue()();
            }
            finally
            {
                _avvisando = false;
            }
        }

        void Annuncia(Action avviso) => _avvisi.Enqueue(avviso);

        Scelta TrovaScelta(string id) => _scenario.Scelte.FirstOrDefault(s => s.Id == id)
                                         ?? throw new ArgumentException("Scelta sconosciuta: " + id);

        bool Completabile(string id) =>
            InCorso && !_completati.Contains(id) &&
            PercorsoAttivo.Any(o => o.Id == id && (Percorso != Controllo || o.Fase == Controllo));

        void Chiudi(Scelta scelta)
        {
            _scelteFatte.Add(scelta.Id);
            if (scelta.SeIncompleta != null && OpzioniDisponibili(scelta.Id).Any(o => o.Corretta) &&
                !GiaDetto(scelta, scelta.SeIncompleta, scelta.ConseguenzaIncompleta))
            {
                var e = _scenario.TrovaErrore(scelta.SeIncompleta);
                Conta(e.Codice, e.Etichetta, scelta.ConseguenzaIncompleta, e.Critico, scelta.Id);
                _registro.ErroreCommesso(e.Codice, Errori, scelta.Id, e.Critico);
            }
            if (scelta.Completa != null) Completa(scelta.Completa);
        }

        void Completa(string id)
        {
            if (!Completabile(id)) return;
            var obiettivo = PercorsoAttivo.First(o => o.Id == id);
            obiettivo = obiettivo.Casi.Scegli(obiettivo, _stati);
            // Prima il percorso: chi esce senza aver spento sta evacuando e non ha saltato lo spegnimento.
            CambiaPercorso(obiettivo.Effetti.Percorso);

            // Chi esce con la telefonata ancora aperta ha chiamato: vale ciò che ha già detto, non «mai chiamati».
            var prima = Precedenti(id).Select(o => o.Id).ToList();
            foreach (var s in Situazione.Scelte.Where(s => !Guidata && s.Multipla && prima.Contains(s.Completa) &&
                         !_scelteFatte.Contains(s.Id) && s.Opzioni.Any(o => Presa(s.Id, o.Id))).ToList()) Chiudi(s);

            // Passi precedenti non ancora fatti: la sequenza è saltata (RF-13). Ognuno conta una volta sola,
            // e più passi saltati insieme con lo stesso codice sono un errore solo.
            // Nella guidata basta il cartello, che torna al passo che manca.
            var nuoviSaltati = Precedenti(id).Where(o => !Guidata && !_completati.Contains(o.Id) && _saltati.Add(o.Id)).ToList();
            if (nuoviSaltati.Any(o => o.Sequenza)) SequenzaRispettata = false;
            foreach (var codice in nuoviSaltati.Select(o => o.SeSaltato).Distinct()) Sbaglia(_scenario.TrovaErrore(codice));

            _completati.Add(id);
            _passi[id] = new PassoRiepilogo
            {
                Id = id, Etichetta = obiettivo.Etichetta, Fatto = true, FuoriSequenza = nuoviSaltati.Count > 0, Ms = Trascorsi(),
            };
            // Un'azione fuori sequenza non è corretta: niente punti (RF-6).
            var punti = nuoviSaltati.Count > 0 || Guidata ? 0 : obiettivo.Punti;
            Punti += punti;
            _registro.ObiettivoCompletato(id, ObiettiviCompletati, ObiettiviTotali, punti, Punti);
            Annuncia(() => ObiettivoCompletato?.Invoke(obiettivo));
            Cambia("fatto:" + id, true);
            Applica(obiettivo.Effetti);
            ConcludiSeFinito();
        }

        /// <summary>I passi del percorso attivo che vengono prima, anche a catena, in ordine di percorso.</summary>
        IEnumerable<Obiettivo> Precedenti(string id)
        {
            var trovati = new HashSet<string>();
            var daVedere = new Stack<string>(new[] { id });
            while (daVedere.Count > 0)
            {
                var visto = daVedere.Pop();
                var voce = _scenario.Obiettivi.First(o => o.Id == visto);
                foreach (var prima in voce.Casi.Scegli(voce, _stati).Dopo)
                    if (trovati.Add(prima)) daVedere.Push(prima);
            }
            return PercorsoAttivo.Where(o => o.Id != id && trovati.Contains(o.Id) && o.SeSaltato != null).ToList();
        }

        void Registra(Scelta scelta, Opzione opzione)
        {
            _erogati.Add((opzione.Id, opzione.Errore));
            // Due dati sbagliati nella stessa telefonata sono una telefonata sbagliata, non due errori.
            var giaDetto = GiaDetto(scelta, opzione.Errore, opzione.Conseguenza);
            // Cambiare una risposta giusta con un'altra giusta non raddoppia i punti.
            var punti = Guidata || opzione.Corretta && !scelta.Multipla && !_scelteConPunti.Add(scelta.Id) ? 0 : opzione.Punti;
            Punti += punti;
            // Un dato falso al telefono è solo un errore: con l'etichetta del dato, nel sito sembrerebbe sbagliato quello vero.
            if (opzione.Corretta || !Guidata && scelta.Commiato == null) _registro.SceltaEffettuata(scelta.Id, opzione.Id, opzione.Corretta, punti, Punti);
            Annuncia(() => SceltaFatta?.Invoke(scelta, opzione));
            if (scelta.Multipla) _opzioniPrese.Add((scelta.Id, opzione.Id));
            else if (opzione.Corretta && !scelta.Riapribile || scelta.Definitiva) _scelteFatte.Add(scelta.Id);
            if (!opzione.Corretta && !giaDetto)
            {
                var e = _scenario.TrovaErrore(opzione.Errore);
                Conta(e.Codice, e.Etichetta, opzione.Conseguenza, e.Critico, scelta.Id);
                if (!Guidata) _registro.ErroreCommesso(e.Codice, Errori, scelta.Id, e.Critico);
                Applica(e.Effetti);
            }
            Applica(opzione.Effetti);
            if (opzione.Completa != null) Completa(opzione.Completa);
        }

        /// <summary>Errore già contato per questa scelta: non si conta di nuovo, ma la scheda finale spiega anche il nuovo motivo.</summary>
        bool GiaDetto(Scelta scelta, string codice, string conseguenza)
        {
            if (codice == null || !scelta.ErroreUnaVolta) return false;
            var prima = _errori.FirstOrDefault(x => x.Scelta == scelta.Id && x.Codice == codice);
            if (prima == null) return false;
            if (conseguenza != null && !prima.Conseguenza.Contains(conseguenza)) prima.Conseguenza += "\n" + conseguenza;
            return true;
        }

        bool GiaContato(Errore errore) => !errore.Ripetibile && _errori.Any(e => e.Codice == errore.Codice);

        /// <summary>Errore di una regola, della scena o di un passo saltato: conta una volta per tentativo.</summary>
        void Sbaglia(Errore errore)
        {
            if (GiaContato(errore)) return;
            Conta(errore.Codice, errore.Etichetta, errore.Conseguenza, errore.Critico, null);
            if (!Guidata) _registro.ErroreCommesso(errore.Codice, Errori, null, errore.Critico);
            Applica(errore.Effetti);
        }

        void Conta(string codice, string etichetta, string conseguenza, bool critico, string scelta)
        {
            if (Guidata && !_guida.Spiegati.ContainsKey(codice)) return; // con la guida non può capitare
            if (!Guidata)
            {
                Errori++;
                if (critico) ErroriCritici++;
            }
            var errore = new ErroreAvvenuto
            {
                Codice = codice, Etichetta = etichetta, Conseguenza = conseguenza, Critico = critico, Scelta = scelta,
                Ms = Trascorsi(), Agente = Stato(GettoAttivo) ? _agente : null,
            };
            if (!Guidata) _errori.Add(errore);
            Annuncia(() => ErroreCommesso?.Invoke(errore));
            if (Guidata) Annuncia(() => SbaglioSpiegato?.Invoke(codice));
        }

        void Applica(Effetti effetti)
        {
            foreach (var stato in effetti.Togli) Cambia(stato, false);
            foreach (var stato in effetti.Imposta) Cambia(stato, true);
            CambiaPercorso(effetti.Percorso);
            ConcludiSeFinito();
        }

        void CambiaPercorso(string nuovo)
        {
            // Una situazione può non avere tutti i percorsi: allora resta dov'è.
            if (nuovo == null || nuovo == Percorso || !InCorso || !Situazione.Percorsi.ContainsKey(nuovo)) return;
            Cambia("percorso:" + Percorso, false);
            Percorso = nuovo;
            Cambia("percorso:" + Percorso, true);
            Annuncia(() => PercorsoCambiato?.Invoke(nuovo));
        }

        void Cambia(string stato, bool acceso)
        {
            if (acceso ? !_stati.Add(stato) : !_stati.Remove(stato)) return;
            Annuncia(() => StatoCambiato?.Invoke(stato, acceso));
        }

        /// <summary>Accende il fuoco e fa scattare le regole, finché non cambia più nulla.</summary>
        void ApplicaRegole(double dt)
        {
            var f = Situazione.Fuoco;
            for (var i = 0; i < _attesaRegole.Length; i++)
            {
                if (double.IsNaN(_attesaRegole[i])) continue;
                _attesaRegole[i] = Situazione.Regole[i].Se.Vale(_stati) ? _attesaRegole[i] + dt : 0;
            }
            var cambiato = true;
            while (cambiato && InCorso)
            {
                cambiato = false;
                if (f != null && !Stato(FuocoAcceso) && !Stato(FuocoSpento) && f.Se.Vale(_stati))
                {
                    Cambia(FuocoAcceso, true);
                    CambiaFuoco(f.Iniziale);
                    cambiato = true;
                }
                for (var i = 0; i < _attesaRegole.Length && InCorso; i++)
                {
                    var r = Situazione.Regole[i];
                    if (double.IsNaN(_attesaRegole[i]) || !r.Se.Vale(_stati) || _attesaRegole[i] < r.DopoS - 1e-9) continue;
                    if (Guidata && r.DopoS >= AttesaLunga) continue;
                    // Nella guidata uno sbaglio si rispiega ogni volta che ricapita: la regola riparte quando la condizione cade.
                    _attesaRegole[i] = Guidata && r.Errore != null ? double.NegativeInfinity : double.NaN;
                    cambiato = true;
                    if (r.Messaggio != null) Annuncia(() => Messaggio?.Invoke(r.Messaggio));
                    if (r.Errore != null) Sbaglia(_scenario.TrovaErrore(r.Errore));
                    Applica(r.Effetti);
                    if (r.Completa != null) Completa(r.Completa);
                }
            }
        }

        /// <summary>Scelta dell'estinguente, registrata quando esce. Lo stesso errore non si ripete a ogni pressione.</summary>
        void Eroga(Agente agente)
        {
            var id = agente.Scelta;
            if (id == null || !Disponibile(id)) return;
            var opzione = OpzioniDisponibili(id).FirstOrDefault(o => o.Id == agente.Opzione);
            if (opzione != null && !_erogati.Contains((opzione.Id, opzione.Errore))) Registra(TrovaScelta(id), opzione);
        }

        void SmettiGetto()
        {
            _mira = _agente = _gettoFermato = null;
            Cambia(GettoAttivo, false);
            Cambia(GettoCorto, false);
            Cambia(GettoVicino, false);
        }

        void Mira(string mira, double secondi)
        {
            if (mira != _mira)
            {
                _mira = mira;
                _secondiMira = 0;
            }
            var prima = _secondiMira;
            _secondiMira += secondi;
            var dopo = Situazione.Fuoco.GettoDopoS;
            // Una mira sbagliata tenuta a lungo resta un errore solo: conta il momento in cui supera la soglia.
            if (prima < dopo && _secondiMira >= dopo || prima == 0 && dopo <= 0) RegistraMira(mira);
        }

        void RegistraMira(string mira)
        {
            var scelta = Situazione.Fuoco.SceltaGetto;
            if (scelta == null || !Stato(FuocoAcceso) || !Disponibile(scelta)) return;
            var opzione = OpzioniDisponibili(scelta).FirstOrDefault(o => o.Id == mira);
            if (opzione != null) Registra(TrovaScelta(scelta), opzione);
        }

        void Bagna(Agente agente, string mira, double secondi)
        {
            if (agente.AlSecondo < 0)
            {
                CambiaFuoco(-agente.AlSecondo * secondi); // l'agente sbagliato alimenta il fuoco, dovunque si miri
                return;
            }
            if (mira != MiraBase || agente.AlSecondo == 0) return;
            _sottoGetto = true;
            if (Fuoco <= agente.Minimo)
            {
                Cambia(FuocoBraci, true);
                return;
            }
            var nuovo = Math.Max(agente.Minimo, Fuoco - agente.AlSecondo * secondi);
            if (nuovo < 1e-9) RegistraMira(mira); // spento prima della soglia della mira: la scelta giusta va contata lo stesso
            CambiaFuoco(nuovo - Fuoco);
        }

        void Cresci(double dt)
        {
            var f = Situazione.Fuoco;
            // Con la guida il fuoco aspetta: se lo si lascia a metà riprende, ma non supera mai com'era all'inizio.
            CambiaFuoco(Guidata ? Math.Min(f.CrescitaAlSecondo * dt, Math.Max(0, f.Iniziale - Fuoco)) : f.CrescitaAlSecondo * dt);
        }

        void CambiaFuoco(double differenza)
        {
            var f = Situazione.Fuoco;
            if (Stato(FuocoGeneralizzato)) return;
            Fuoco = Math.Max(0, Math.Min(1, Fuoco + differenza));
            Cambia(FuocoEsteso, Fuoco >= f.SogliaEsteso);
            Cambia(FuocoMedio, Math.Abs(Fuoco - f.SogliaEsteso) <= 0.15 + 1e-9);
            if (Fuoco >= 1 - 1e-9)
            {
                Fuoco = 1;
                Cambia(FuocoGeneralizzato, true);
            }
            if (Fuoco >= 1e-9) return;
            Fuoco = 0;
            Cambia(FuocoAcceso, false);
            Cambia(FuocoBraci, false);
            Cambia(FuocoEsteso, false);
            Cambia(FuocoSpento, true);
            if (f.Completa != null) Completa(f.Completa);
        }

        void ConcludiSeFinito()
        {
            if (!InCorso || !_completati.Contains(PercorsoAttivo[PercorsoAttivo.Count - 1].Id)) return;
            if (Guidata && PercorsoAttivo.Any(o => !_completati.Contains(o.Id))) return;
            var i = Misura();
            Esito = Riepilogo(i);
            if (Guidata)
            {
                _registro.ScenarioCompletato(i, false, Punti, Livello, ObiettiviCompletati, ObiettiviTotali, _aiuti);
                Annuncia(() => Finito?.Invoke(Esito));
                return;
            }
            Esito.Superato = Superato(_scenario, i);
            Esito.Motivi = Motivi(i);
            _registro.ScenarioCompletato(i, Esito.Superato, Punti, Livello, ObiettiviCompletati, ObiettiviTotali);
            Annuncia(() => Finito?.Invoke(Esito));
        }

        Risultato Riepilogo(Indicatori i) =>
            new Risultato
            {
                Indicatori = i, Punti = Punti, Livello = Livello, Errori = _errori.ToList(),
                Situazione = Situazione.Etichetta, Motivi = Array.Empty<string>(), Guidata = Guidata,
                Passi = _scenario.Obiettivi.Where(o => _completati.Contains(o.Id) || PercorsoAttivo.Any(x => x.Id == o.Id))
                    .Select(o => _passi.TryGetValue(o.Id, out var p) ? p : new PassoRiepilogo { Id = o.Id, Etichetta = o.Etichetta })
                    .ToList(),
            };

        IReadOnlyList<string> Motivi(Indicatori i)
        {
            var motivi = new List<string>();
            if (i.ErroriCritici > _scenario.ErroriCriticiMassimi) motivi.Add("Hai fatto un errore che mette in pericolo la vita.");
            if (i.Errori > _scenario.ErroriMassimi) motivi.Add($"Troppi errori: se ne possono fare al massimo {_scenario.ErroriMassimi}.");
            if (i.TempoMs > _scenario.TempoMassimoMs) motivi.Add($"Troppo tempo: il massimo è {SchedaFinale.Tempo(_scenario.TempoMassimoMs)}.");
            if (!i.SequenzaRispettata && _scenario.SequenzaObbligatoria) motivi.Add("Non hai rispettato l'ordine di sicurezza.");
            return motivi;
        }

        int Trascorsi() => (int)Math.Min(int.MaxValue, _millisecondi() - _inizio);


        Indicatori Misura() => new Indicatori(Errori, Trascorsi(),
            SequenzaRispettata, ErroriCritici);

        /// <summary>Esito dai soli indicatori e criteri del catalogo (RF-8, RF-14, RNF-15).</summary>
        public static bool Superato(DefinizioneScenario s, Indicatori i) =>
            i.Errori <= s.ErroriMassimi && i.TempoMs <= s.TempoMassimoMs &&
            i.ErroriCritici <= s.ErroriCriticiMassimi &&
            (i.SequenzaRispettata || !s.SequenzaObbligatoria);
    }
}

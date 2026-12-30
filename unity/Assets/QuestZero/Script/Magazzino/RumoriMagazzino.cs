using System.Collections.Generic;
using System.Linq;
using QuestZero.Scenario;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// I rumori delle cose: porte, montacarichi, telefono, passi, tosse, camion. Guarda la scena e non la cambia; quando
    /// parte ognuno è in Suoni/LEGGIMI.md. Nessun rumore dice se si fa bene o male.
    /// </summary>
    public sealed class RumoriMagazzino : ParteIncendio
    {
        [Tooltip("Tutti i suoni, cercati per nome")]
        [SerializeField] AudioClip[] suoni;
        [SerializeField] AmbienteMagazzino ambiente;
        [SerializeField] Telefono telefono;
        [SerializeField] Collega collega;
        [SerializeField] PuntoRaccolta raccolta;
        [SerializeField] Tabellone tabellone;

        /// <summary>Un suono che si ripete finché serve, e poi sfuma in 0,2 s.</summary>
        sealed class Continuo
        {
            readonly AudioSource _s;
            public Continuo(AudioSource s, AudioClip clip, float lontano)
            {
                _s = s;
                s.clip = clip;
                s.loop = true;
                s.maxDistance = lontano;
                s.volume = 0;
            }

            public void Porta(float volume, Vector3? dove = null, float tono = 1, float secondi = 0.2f)
            {
                if (dove is Vector3 p) _s.transform.position = p;
                _s.pitch = tono;
                _s.volume = Mathf.MoveTowards(_s.volume, volume, Time.deltaTime / secondi * Mathf.Max(volume, 0.3f));
                if (volume > 0 && !_s.isPlaying) _s.Play();
                else if (_s.volume <= 0 && _s.isPlaying) _s.Stop();
            }
        }

        readonly Dictionary<string, AudioClip[]> _versioni = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, int> _ultima = new Dictionary<string, int>();
        readonly Dictionary<AmbienteMagazzino.Oggetto, float> _porte = new Dictionary<AmbienteMagazzino.Oggetto, float>();
        readonly Dictionary<PezzoMobile, bool> _pezzi = new Dictionary<PezzoMobile, bool>();
        readonly Dictionary<QuadroElettrico, bool> _quadri = new Dictionary<QuadroElettrico, bool>();
        AudioSource[] _voci;
        Continuo _serranda, _cabina, _occupato, _sirena, _motore, _dentro, _fuori;
        PulsanteAllarme[] _allarmi;
        PersonaColpibile _persona;
        Vector3 _piedi, _piediCollega;
        float _strada, _stradaCollega, _tosse, _bussa;
        int _voce, _segni, _fase;
        bool _senzaCorrente, _fuoriOra, _arrivati, _planimetria, _consegnata, _abbandonato, _pronto;

        void Awake()
        {
            foreach (var g in suoni.Where(s => s != null).GroupBy(s => System.Text.RegularExpressions.Regex.Replace(s.name, @"-\d+$", "")))
                _versioni[g.Key] = g.ToArray();
            _voci = Enumerable.Range(0, 12).Select(i => Sorgente("Voce " + i, 1)).ToArray();
            _serranda = Ripete("serranda-corsa", 25);
            _cabina = Ripete("montacarichi-motore", 25);
            _occupato = Ripete("telefono-occupato", 10);
            _sirena = Ripete("vigili-sirena", 80);
            _motore = Ripete("vigili-motore", 50);
            _dentro = Ripete("ambiente-magazzino", 25, 0);
            _fuori = Ripete("ambiente-esterno", 25, 0);

            var gioco = transform.parent;
            _allarmi = gioco.GetComponentsInChildren<PulsanteAllarme>(true);
            foreach (var q in gioco.GetComponentsInChildren<QuadroElettrico>(true)) _quadri[q] = false;
            foreach (var p in gioco.GetComponentsInChildren<PezzoMobile>(true)) _pezzi[p] = false;
            _persona = collega.GetComponentInChildren<PersonaColpibile>(true);
            telefono.Suona += nome => Suona(nome, telefono.Corpo.position, nome == "telefono-caduta" ? 0.6f : 0.4f);
            _pronto = true;
        }

        AudioSource Sorgente(string nome, float spazio)
        {
            var o = new GameObject(nome);
            o.transform.SetParent(transform, false);
            var s = o.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spazio;
            s.minDistance = 1.5f;
            s.maxDistance = 25;
            s.dopplerLevel = 0;
            return s;
        }

        Continuo Ripete(string nome, float lontano, float spazio = 1) => new Continuo(Sorgente(nome, spazio), _versioni[nome][0], lontano);

        /// <summary>Una volta sola; con più versioni mai due volte di fila la stessa.</summary>
        void Suona(string nome, Vector3 dove, float volume, bool inTesta = false)
        {
            if (!_versioni.TryGetValue(nome, out var tra)) return;
            var i = 0;
            if (tra.Length > 1)
            {
                i = Random.Range(0, tra.Length);
                if (_ultima.TryGetValue(nome, out var prima) && prima == i) i = (i + 1) % tra.Length;
                _ultima[nome] = i;
            }
            var s = _voci[_voce++ % _voci.Length];
            s.transform.position = dove;
            s.spatialBlend = inTesta ? 0 : 1;
            s.pitch = tra.Length > 1 ? Random.Range(0.95f, 1.05f) : 1;
            s.clip = tra[i];
            s.volume = volume;
            s.Play();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            var g = Incendio.Gestore;
            g.ObiettivoCompletato += SuObiettivo;
            g.ErroreCommesso += SuErrore;
            ambiente.Cambiata += SuPorta;
            ambiente.MontacarichiFermo += SuBlocco;
            QuadroElettrico.Abbassato += SuLeva;
            Erogatore.Sbuffo += SuSbuffo;
            FuocoVr.Divampa += SuVampata;
            _persona.Colpita += SuColpo;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            QuadroElettrico.Abbassato -= SuLeva;
            Erogatore.Sbuffo -= SuSbuffo;
            FuocoVr.Divampa -= SuVampata;
            if (_persona != null) _persona.Colpita -= SuColpo;
            if (ambiente != null)
            {
                ambiente.Cambiata -= SuPorta;
                ambiente.MontacarichiFermo -= SuBlocco;
            }
            var g = Incendio.Gestore;
            if (g == null) return;
            g.ObiettivoCompletato -= SuObiettivo;
            g.ErroreCommesso -= SuErrore;
        }

        protected override void Ripristina()
        {
            if (!_pronto) return;
            _senzaCorrente = _fuoriOra = _arrivati = _planimetria = _consegnata = _abbandonato = false;
            _tosse = _bussa = _strada = _stradaCollega = 0;
            _segni = _fase = 0;
            _porte.Clear();
            foreach (var p in _pezzi.Keys.ToArray()) _pezzi[p] = false;
            foreach (var q in _quadri.Keys.ToArray()) _quadri[q] = false;
        }

        static Vector3 Testa => Giocatore.Attuale.Testa.position;

        void SuObiettivo(string obiettivo)
        {
            if (obiettivo == "dare-allarme") Suona("allarme-vetrino", _allarmi.OrderBy(a => Vector3.Distance(a.transform.position, Testa)).First().transform.position, 0.8f);
            else if (obiettivo == "raggiungere-uscita") _fuoriOra = true;
        }

        void SuErrore(ErroreAvvenuto e)
        {
            if (e.Codice == "chiamata-incompleta" && !Incendio.Gestore.Motore.Disponibile(Telefono.Chiamata)) Suona("telefono-caduta", telefono.Corpo.position, 0.6f);
            else if (e.Codice == "rientro-prima-cessato-allarme") Suona("tosse-grave", Testa, 0.5f, true);
            else if (e.Codice == "collega-abbandonato") _abbandonato = true;
        }

        void SuPorta(string nome, bool aperta)
        {
            var o = ambiente.oggetti.Where(x => x.nome == nome && x.movimenti.Length > 0 && x.Aperto == aperta)
                .OrderByDescending(x => x.UltimoUso).FirstOrDefault();
            if (o != null && aperta && !Serranda(o)) Suona("porta-apre", o.movimenti[0].parte.position, 0.7f);
        }

        static bool Serranda(AmbienteMagazzino.Oggetto o) => o.movimenti.Any(m => m.lamella != null);

        void SuBlocco(bool fermo)
        {
            if (fermo) Invoke(nameof(Blocco), 1.1f);
        }

        void Blocco() => Suona("montacarichi-blocco", ambiente.cabina.position + Vector3.up, 0.9f);
        void SuLeva(string sigla)
        {
            var q = _quadri.Keys.FirstOrDefault(x => x.Sigla == sigla);
            if (q != null) Suona("quadro-leva", q.transform.position, 0.9f);
            if (sigla == "QG") _senzaCorrente = true;
        }

        void SuSbuffo(Vector3 dove) => Suona("estintore-sbuffo", dove, 0.5f);
        void SuVampata(Vector3 dove) => Suona("vampata", dove, 0.9f);
        void SuColpo() => Suona("tosse-acuta", collega.transform.position + Vector3.up * 1.6f, 0.8f);

        void Update()
        {
            var g = Incendio.Gestore;
            var gioca = g.InCorso;
            _dentro.Porta(!gioca || _fuoriOra ? 0 : _senzaCorrente ? 0.05f : 0.15f, null, 1, 1);
            _fuori.Porta(gioca && _fuoriOra ? 0.2f : 0, null, 1, 1);
            _occupato.Porta(gioca && telefono.Occupato ? 0.4f : 0, telefono.Corpo.position);
            Porte(gioca);
            Montacarichi(gioca);
            Camion(gioca);
            if (!gioca) return;
            Passi();
            Cose();
            _tosse -= Time.deltaTime;
            if (FumoAmbiente.AgliOcchi > 0.2f && _tosse <= 0)
            {
                _tosse = Random.Range(5f, 8f);
                Suona("tosse-grave", Testa, 0.5f, true);
            }
            if (!_abbandonato) return;
            _bussa -= Time.deltaTime;
            if (_bussa > 0) return;
            _bussa = Random.Range(4f, 6f);
            Suona("collega-bussa", collega.transform.position + collega.transform.forward * 0.5f + Vector3.up * 1.3f, 0.8f);
        }

        void Porte(bool gioca)
        {
            Vector3? corre = null;
            foreach (var o in ambiente.oggetti)
            {
                if (o.movimenti.Length == 0 || o.movimenti[0].parte == null) continue;
                var ora = o.Progresso;
                var prima = _porte.TryGetValue(o, out var p) ? p : ora;
                _porte[o] = ora;
                if (Mathf.Approximately(prima, ora) || !gioca) continue;
                var dove = o.movimenti[0].parte.position;
                if (Serranda(o))
                {
                    corre = dove;
                    if (ora <= 0 || ora >= 1) Suona("serranda-fine", dove, ora <= 0 ? 0.8f : 0.4f);
                }
                else if (ora < prima && prima > 0.2f && ora <= 0.2f) Suona("porta-chiude", dove, 0.9f); // il colpo arriva 0,28 s dopo
            }
            _serranda.Porta(corre != null ? 0.6f : 0, corre);
        }

        void Montacarichi(bool gioca)
        {
            var qui = ambiente.cabina.position + Vector3.up;
            var fase = !gioca ? 0 : ambiente.CabinaInViaggio ? 2 : ambiente.CabinaPorteInMoto ? 1 : 0;
            if (fase == 1 && _fase != 1)
            {
                if (_fase == 2) Suona("montacarichi-arrivo", qui, 0.5f);
                Suona("montacarichi-porte", qui, 0.6f);
            }
            _fase = fase;
            _cabina.Porta(fase == 2 ? 0.5f : 0, qui);
        }

        void Camion(bool gioca)
        {
            var qui = raccolta.Mezzo.position + Vector3.up * 2;
            var arriva = gioca && raccolta.Mezzo.gameObject.activeInHierarchy;
            var fermo = raccolta.Arrivati;
            _sirena.Porta(arriva && !fermo ? 0.5f : 0, qui);
            _motore.Porta(!arriva ? 0 : fermo ? 0.3f : 0.6f, qui, fermo ? 0.75f : 1);
            if (arriva && fermo && !_arrivati) Suona("vigili-freno", qui, 0.7f);
            _arrivati = arriva && fermo;
        }

        void Passi()
        {
            var testa = Testa;
            var piedi = new Vector3(testa.x, Giocatore.Attuale.transform.position.y, testa.z);
            Passo(piedi, ref _piedi, ref _strada, 0.25f);
            if (collega.isActiveAndEnabled) Passo(collega.transform.position, ref _piediCollega, ref _stradaCollega, 0.4f);
        }

        void Passo(Vector3 qui, ref Vector3 prima, ref float strada, float volume)
        {
            var fatto = Vector3.Distance(qui, prima);
            prima = qui;
            if (fatto > 0.5f) return; // spostato di colpo
            strada += fatto;
            if (strada < 0.7f) return;
            strada = 0;
            Suona(qui.y > 0.2f ? "passo-metallo" : "passo-cemento", qui, volume); // scale e soppalco sono di metallo
        }

        void Cose()
        {
            foreach (var p in _pezzi.Keys.ToArray())
            {
                var ora = p.InMano;
                if (ora == _pezzi[p]) continue;
                _pezzi[p] = ora;
                if (p == raccolta.Planimetria) continue;
                if (ora && p.name.Contains("Spina")) Suona("spina-corrente", p.Centro, 0.7f);
                else if (ora && p.name.Contains("Cuneo")) Suona("cuneo", p.Centro, 0.7f);
                else if (!ora && !p.name.Contains("Spina") && !p.name.Contains("Cuneo")) Suona("scatola", p.Centro, 0.6f);
            }
            foreach (var q in _quadri.Keys.ToArray())
            {
                if (q.Aperto == _quadri[q]) continue;
                _quadri[q] = q.Aperto;
                if (q.Aperto) Suona("quadro-sportello", q.transform.position, 0.7f);
            }
            var segni = tabellone.Righe.Count(r => r.segno.activeSelf);
            if (segni != _segni) Suona("pennarello", tabellone.transform.position + Vector3.up * 1.4f, 0.4f);
            _segni = segni;
            var foglio = raccolta.Planimetria.InMano;
            if (foglio && !_planimetria || raccolta.Consegnata && !_consegnata) Suona("foglio", raccolta.Planimetria.transform.position, 0.5f);
            _planimetria = foglio;
            _consegnata = raccolta.Consegnata;
        }
    }
}

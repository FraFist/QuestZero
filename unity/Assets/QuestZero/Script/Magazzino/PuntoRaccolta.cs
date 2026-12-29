using System.Linq;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Fuori: appello e arrivo dei Vigili del Fuoco. Quando e dove arrivano dipende dalla telefonata: presto se era
    /// completa, tardi e nel posto sbagliato se mancava qualcosa, molto tardi se nessuno li ha chiamati (RF-2).
    /// </summary>
    public sealed class PuntoRaccolta : ParteIncendio
    {
        const float Raggio = 5, Velocita = 11;

        [SerializeField] PannelloScelta appello, aiuto;
        [SerializeField] Transform mezzo;
        [SerializeField] GameObject squadra;
        [SerializeField] Transform inizioCorsa, arrivoGiusto, arrivoSbagliato;

        float _attesa;
        bool _chiamati;
        Transform _arrivo;

        public bool Arrivati { get; private set; }

        void Awake()
        {
            appello.Condizione = () => Lontananza < Raggio;
            aiuto.Condizione = () => Arrivati && Lontananza < Raggio * 2;
        }

        float Lontananza
        {
            get
            {
                var d = Giocatore.Attuale.Testa.position - transform.position;
                return new Vector2(d.x, d.z).magnitude;
            }
        }

        protected override void Ripristina()
        {
            Arrivati = _chiamati = false;
            mezzo.gameObject.SetActive(false);
            squadra.SetActive(false);
        }

        void Update()
        {
            var g = Incendio.Gestore;
            if (Arrivati || !g.InCorso || !g.Motore.Completato("fare-appello")) return;
            if (!_chiamati)
            {
                _chiamati = true;
                var errori = g.Scenario.Errori.Select(e => e.Codice).Where(g.HaCommesso).ToArray();
                var mai = errori.Contains("soccorsi-non-chiamati");
                var male = errori.Contains("chiamata-incompleta");
                _attesa = mai ? 10 : male ? 5 : 1.5f;
                _arrivo = male ? arrivoSbagliato : arrivoGiusto;
            }
            _attesa -= Time.deltaTime;
            if (_attesa > 0) return;
            if (!mezzo.gameObject.activeSelf)
            {
                mezzo.SetPositionAndRotation(inizioCorsa.position, inizioCorsa.rotation);
                mezzo.gameObject.SetActive(true);
            }
            var manca = Vector3.Distance(mezzo.position, _arrivo.position);
            mezzo.position = Vector3.MoveTowards(mezzo.position, _arrivo.position, Mathf.Clamp(manca, 1, Velocita) * Time.deltaTime);
            if (manca > 0.05f) return;
            squadra.SetActive(true);
            Arrivati = true;
        }
    }
}

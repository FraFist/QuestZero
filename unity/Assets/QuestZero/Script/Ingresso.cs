using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il pannello unico che si vede prima dello scenario: Home, codice di 6 cifre e messaggi. Disegna e basta:
    /// che cosa succede dopo lo decide <see cref="FlussoApp"/>.
    /// </summary>
    public sealed class Ingresso : MonoBehaviour
    {
        const float Distanza = 1.2f;
        const float SottoGliOcchi = 0.15f;
        const float DurataScossa = 0.45f;
        const float AmpiezzaScossa = 26;
        const float GiriAlSecondo = 0.8f;

        [Header("Home")]
        [SerializeField] GameObject home;
        [SerializeField] Button entra;
        [SerializeField] Button riprendi;
        [Tooltip("Solo nell'editor e nelle build di sviluppo")]
        [SerializeField] Button prova;

        [Header("Codice")]
        [SerializeField] GameObject codice;
        [SerializeField] TMP_Text[] caselle;
        [SerializeField] Image[] bordi;
        [SerializeField] RectTransform rigaCaselle;
        [SerializeField] TMP_Text stato;
        [SerializeField] RectTransform rotella;
        [Tooltip("In ordine: da 0 a 9")]
        [SerializeField] Button[] cifre;
        [SerializeField] Button cancella;
        [SerializeField] Button indietro;
        [SerializeField] CanvasGroup tastierino;

        [Header("Messaggi")]
        [SerializeField] GameObject messaggio;
        [SerializeField] TMP_Text titolo;
        [SerializeField] TMP_Text testo;
        [SerializeField] Button principale;
        [SerializeField] Button secondario;

        [Header("Colori")]
        [SerializeField] Color normale = Color.white;
        [SerializeField] Color errore = Color.red;
        [SerializeField] Color bordoSpento = Color.gray;
        [SerializeField] Color bordoAcceso = Color.blue;

        string _cifre = "";
        float _scossa;
        Vector2 _postoCaselle;

        public event Action Entra, Riprendi, Prova, Indietro;
        /// <summary>Arrivata la sesta cifra: la verifica parte da sola.</summary>
        public event Action<string> CodiceCompleto;

        void Awake()
        {
            _postoCaselle = rigaCaselle.anchoredPosition;
            entra.onClick.AddListener(() => Entra?.Invoke());
            riprendi.onClick.AddListener(() => Riprendi?.Invoke());
            prova.onClick.AddListener(() => Prova?.Invoke());
            indietro.onClick.AddListener(() => Indietro?.Invoke());
            cancella.onClick.AddListener(() => Scrivi(_cifre.Length > 0 ? _cifre.Substring(0, _cifre.Length - 1) : ""));
            for (var i = 0; i < cifre.Length; i++)
            {
                var n = i;
                cifre[i].onClick.AddListener(() => Cifra(n));
            }
        }

        void Update()
        {
            if (rotella.gameObject.activeSelf) rotella.Rotate(0, 0, -360 * GiriAlSecondo * Time.unscaledDeltaTime);
            if (_scossa <= 0) return;
            _scossa = Mathf.Max(0, _scossa - Time.unscaledDeltaTime);
            var x = Mathf.Sin(_scossa * 45) * AmpiezzaScossa * (_scossa / DurataScossa);
            rigaCaselle.anchoredPosition = _postoCaselle + Vector2.right * x;
        }

        public void MostraHome(bool conSessioneSalvata, bool conProva)
        {
            Vista(home);
            riprendi.gameObject.SetActive(conSessioneSalvata);
            prova.gameObject.SetActive(conProva);
        }

        public void ChiediCodice()
        {
            Vista(codice);
            Tastierino(true);
            Scrivi("");
        }

        /// <summary>Caselle svuotate, scossa e motivo. Il motivo resta finché non si ricomincia a scrivere.</summary>
        public void CodiceRifiutato(string motivo)
        {
            ChiediCodice();
            Stato(motivo, errore);
            _scossa = DurataScossa;
        }

        /// <summary>Attesa: le cifre restano visibili e il tastierino non risponde.</summary>
        public void MostraAttesa(string motivo)
        {
            Vista(codice);
            Tastierino(false);
            Stato(motivo, normale);
        }

        public void MostraMessaggio(string nuovoTitolo, string nuovoTesto, (string Etichetta, Action Azione) si,
            (string Etichetta, Action Azione)? no = null)
        {
            Vista(messaggio);
            titolo.text = nuovoTitolo;
            testo.text = nuovoTesto;
            Prepara(principale, si);
            secondario.gameObject.SetActive(no != null);
            if (no != null) Prepara(secondario, no.Value);
        }

        public void Nascondi() => gameObject.SetActive(false);

        /// <summary>Davanti agli occhi e un po' più in basso, rivolto verso il viso. Poi resta fermo.</summary>
        public void Ricentra(Transform testa)
        {
            var avanti = Vector3.ProjectOnPlane(testa.forward, Vector3.up).normalized;
            if (avanti == Vector3.zero) avanti = Vector3.ProjectOnPlane(testa.up, Vector3.up).normalized; // guarda in basso
            var posto = testa.position + avanti * Distanza + Vector3.down * SottoGliOcchi;
            transform.SetPositionAndRotation(posto, Quaternion.LookRotation(posto - testa.position));
        }

        void Vista(GameObject quale)
        {
            gameObject.SetActive(true);
            home.SetActive(quale == home);
            codice.SetActive(quale == codice);
            messaggio.SetActive(quale == messaggio);
        }

        static void Prepara(Button pulsante, (string Etichetta, Action Azione) voce)
        {
            pulsante.GetComponentInChildren<TMP_Text>(true).text = voce.Etichetta;
            pulsante.onClick.RemoveAllListeners();
            pulsante.onClick.AddListener(() => voce.Azione());
        }

        /// <summary>Dal PC: il codice si scrive anche con la tastiera. Da 0 a 9, -1 cancella. False se adesso non si scrive.</summary>
        public bool Tasto(int n)
        {
            if (!isActiveAndEnabled || !codice.activeSelf || !tastierino.interactable) return false;
            (n < 0 ? cancella : cifre[n]).onClick.Invoke();
            return true;
        }

        void Cifra(int n)
        {
            if (_cifre.Length >= caselle.Length) return;
            Scrivi(_cifre + n);
            if (_cifre.Length == caselle.Length) CodiceCompleto?.Invoke(_cifre);
        }

        void Scrivi(string cifreNuove)
        {
            _cifre = cifreNuove;
            for (var i = 0; i < caselle.Length; i++)
            {
                caselle[i].text = i < _cifre.Length ? _cifre[i].ToString() : "";
                bordi[i].color = i == _cifre.Length ? bordoAcceso : bordoSpento;
            }
            Stato("Te lo dà il formatore", normale);
        }

        void Stato(string frase, Color colore)
        {
            stato.text = frase;
            stato.color = colore;
        }

        void Tastierino(bool acceso)
        {
            tastierino.interactable = acceso;
            tastierino.alpha = acceso ? 1 : 0.3f;
            rotella.gameObject.SetActive(!acceso);
        }
    }
}

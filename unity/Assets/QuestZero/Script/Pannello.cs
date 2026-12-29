using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestZero.Vr
{
    /// <summary>Pannello nel mondo 3D con titolo, testo e fino a 12 pulsanti, da usare con il raggio del controller.</summary>
    public sealed class Pannello : MonoBehaviour
    {
        const float Distanza = 1.6f;
        const float DistanzaMinima = 0.4f;

        [SerializeField] TMP_Text titolo;
        [SerializeField] TMP_Text testo;
        [SerializeField] Button[] pulsanti;
        [SerializeField] GridLayoutGroup griglia;

        Vector3 _scala;

        public string Testo
        {
            set => testo.text = value;
        }

        public void Mostra(string nuovoTitolo, string nuovoTesto, params (string Etichetta, Action Azione)[] voci)
        {
            gameObject.SetActive(true);
            titolo.text = nuovoTitolo;
            testo.text = nuovoTesto;
            griglia.constraintCount = voci.Length > 4 ? 3 : Mathf.Max(1, voci.Length);
            var larghezza = ((RectTransform)griglia.transform).rect.width;
            var colonne = griglia.constraintCount;
            griglia.cellSize = new Vector2((larghezza - griglia.spacing.x * (colonne - 1)) / colonne, griglia.cellSize.y);
            for (var i = 0; i < pulsanti.Length; i++)
            {
                pulsanti[i].gameObject.SetActive(i < voci.Length);
                pulsanti[i].onClick.RemoveAllListeners();
                if (i >= voci.Length) continue;
                var azione = voci[i].Azione;
                pulsanti[i].GetComponentInChildren<TMP_Text>(true).text = voci[i].Etichetta;
                pulsanti[i].onClick.AddListener(() => azione());
            }
        }

        public void Nascondi() => gameObject.SetActive(false);

        /// <summary>
        /// Mette il pannello davanti agli occhi, dritto, senza seguirli poi (meno fastidio in VR). Davanti a un
        /// muro si avvicina e rimpicciolisce: si vede grande uguale e non finisce dietro.
        /// </summary>
        /// <param name="gradi">Di quanto spostarlo di lato, per non coprire gli avvisi.</param>
        public void PortaDavanti(Transform testa, float gradi = 0)
        {
            var avanti = Vector3.ProjectOnPlane(testa.forward, Vector3.up).normalized;
            if (avanti == Vector3.zero) avanti = Vector3.forward;
            avanti = Quaternion.Euler(0, gradi, 0) * avanti;
            var verso = Quaternion.LookRotation(avanti);
            if (_scala == Vector3.zero) _scala = transform.localScale;
            var meta = Vector2.Scale(((RectTransform)transform).rect.size, _scala) / 2;

            var distanza = Distanza;
            if (Physics.BoxCast(testa.position, new Vector3(meta.x, meta.y, 0.01f), avanti, out var ostacolo, verso,
                    Distanza, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distanza = Mathf.Max(DistanzaMinima, ostacolo.distance - 0.1f);
            transform.SetPositionAndRotation(testa.position + avanti * distanza, verso);
            transform.localScale = _scala * (distanza / Distanza);
        }
    }
}

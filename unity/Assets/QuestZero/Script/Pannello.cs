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

        [SerializeField] TMP_Text titolo;
        [SerializeField] TMP_Text testo;
        [SerializeField] Button[] pulsanti;
        [SerializeField] GridLayoutGroup griglia;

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

        /// <summary>Mette il pannello davanti agli occhi, dritto, senza seguirli poi (meno fastidio in VR).</summary>
        public void PortaDavanti(Transform testa)
        {
            var avanti = Vector3.ProjectOnPlane(testa.forward, Vector3.up).normalized;
            if (avanti == Vector3.zero) avanti = Vector3.forward;
            transform.SetPositionAndRotation(testa.position + avanti * Distanza, Quaternion.LookRotation(avanti));
        }
    }
}

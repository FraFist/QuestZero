using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Obiettivi completati, punti e livello sul controller sinistro (RF-5, RF-6, RF-7).</summary>
    public sealed class PannelloProgressi : MonoBehaviour
    {
        [SerializeField] TMP_Text testo;

        GestoreScenario _gestore;

        /// <summary>Da chiamare a ogni scenario caricato, prima che inizi. Nella scena il pannello è spento.</summary>
        public void Collega(GestoreScenario gestore)
        {
            _gestore = gestore;
            gestore.Cambiato += Aggiorna;
        }

        void Aggiorna()
        {
            var m = _gestore.Motore;
            gameObject.SetActive(m.InCorso);
            if (!m.InCorso) return;
            var t = new StringBuilder($"Punti {m.Punti}   Livello {m.Livello}\n");
            // Solo i passi della fase in corso: durante il giro non si svela cosa succederà.
            foreach (var o in m.ObiettiviAttivi.Where(o => o.Fase == m.Fase))
                t.Append(m.Completato(o.Id) ? "<color=#7CE38B>[X] " : "<color=#FFFFFF>[  ] ").Append(o.Etichetta).Append("</color>\n");
            if (m.Prossimo != null) t.Append("\n<color=#FFD866>").Append(m.Prossimo.Istruzione).Append("</color>");
            testo.text = t.ToString();
        }
    }
}

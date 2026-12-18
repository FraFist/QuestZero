using System.Text;
using TMPro;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Obiettivi completati, punti e livello sul controller sinistro (RF-5, RF-6, RF-7).</summary>
    public sealed class PannelloProgressi : MonoBehaviour
    {
        [SerializeField] GestoreScenario gestore;
        [SerializeField] TMP_Text testo;

        void Start()
        {
            gestore.Cambiato += Aggiorna;
            // Il controller può accendersi anche a scenario già iniziato.
            if (gestore.Motore != null) Aggiorna();
            else gameObject.SetActive(false);
        }

        void OnDestroy() => gestore.Cambiato -= Aggiorna;

        void Aggiorna()
        {
            var m = gestore.Motore;
            gameObject.SetActive(m.InCorso);
            if (!m.InCorso) return;
            var t = new StringBuilder($"Punti {m.Punti}   Livello {m.Livello}\n");
            foreach (var o in gestore.Scenario.Obiettivi)
                t.Append(m.Completato(o.Id) ? "<color=#7CE38B>[X] " : "<color=#FFFFFF>[  ] ").Append(o.Etichetta).Append("</color>\n");
            if (m.Prossimo != null) t.Append("\n<color=#FFD866>").Append(m.Prossimo.Istruzione).Append("</color>");
            testo.text = t.ToString();
        }
    }
}

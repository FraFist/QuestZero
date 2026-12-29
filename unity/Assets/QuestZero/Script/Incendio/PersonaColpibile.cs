using System;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Va sul collega, insieme a un collider non trigger. Avvisa quando il getto gli arriva addosso: chi lo anima
    /// lo fa coprire il viso e indietreggiare.
    /// </summary>
    public sealed class PersonaColpibile : MonoBehaviour
    {
        const float Pausa = 3;
        float _prossima;

        public event Action Colpita;
        public static event Action<PersonaColpibile> UnaColpita;

        public void Colpisci()
        {
            if (Time.time < _prossima) return;
            _prossima = Time.time + Pausa;
            Colpita?.Invoke();
            UnaColpita?.Invoke(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Azzera() => UnaColpita = null;
    }
}

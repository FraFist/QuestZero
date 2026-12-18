using UnityEngine;

namespace QuestZero.Tracciamento.Unity
{
    /// <summary>Unico punto in cui si sceglie l'indirizzo del backend, online o locale (docs/guida-unity.md).</summary>
    [CreateAssetMenu(menuName = "QuestZero/Configurazione backend", fileName = "ConfigurazioneBackend")]
    public sealed class ConfigurazioneBackend : ScriptableObject
    {
        [Tooltip("Online: https://….supabase.co/functions/v1. In locale: http://<IP del PC>:44321/functions/v1")]
        [SerializeField] string indirizzoBase = "https://xqwcjnvbptrcjjsnmnjc.supabase.co/functions/v1";

        public string IndirizzoBase => indirizzoBase;
    }
}

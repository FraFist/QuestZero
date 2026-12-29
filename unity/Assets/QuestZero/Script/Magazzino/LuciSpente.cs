using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Luce precalcolata su ciò che si muove, con ogni quadro spento. La scrive MagazzinoQuest.Illumina.</summary>
    public sealed class LuciSpente : ScriptableObject
    {
        [System.Serializable]
        public sealed class Serie
        {
            [Tooltip("27 numeri per punto di luce")]
            public float[] valori;
        }

        public Vector3[] punti;
        public Serie[] serie;
    }
}

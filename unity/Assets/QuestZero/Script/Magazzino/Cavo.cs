using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Cavo molle tra due punti, che segue la spina quando la si stacca.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class Cavo : MonoBehaviour
    {
        const int Tratti = 10;

        [SerializeField] Transform da, a;
        [SerializeField] float lungo = 1.2f;

        void LateUpdate()
        {
            var linea = GetComponent<LineRenderer>();
            linea.positionCount = Tratti + 1;
            var molle = Mathf.Max(0, lungo - Vector3.Distance(da.position, a.position)) * 0.5f;
            for (var i = 0; i <= Tratti; i++)
            {
                var t = i / (float)Tratti;
                var p = Vector3.Lerp(da.position, a.position, t);
                p.y = Mathf.Max(0.008f, p.y - 4 * t * (1 - t) * molle);
                linea.SetPosition(i, p);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace QuestZero.Vr
{
    /// <summary>
    /// Arco azzurro che risale il getto quando acqua o schiuma toccano un impianto sotto tensione. Cambia forma 2
    /// volte al secondo e la luminosità sale e scende una volta sola: non lampeggia (RNF-17).
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ArcoElettrico : MonoBehaviour
    {
        const int Punti = 14;

        LineRenderer _linea;
        readonly Vector3[] _scarti = new Vector3[Punti];
        readonly Vector3[] _punti = new Vector3[Punti];
        float _alfa, _fino, _prossimaForma;
        Vector3 _da, _a;

        void Awake()
        {
            _linea = GetComponent<LineRenderer>();
            _linea.positionCount = Punti;
            _linea.useWorldSpace = true;
            _linea.shadowCastingMode = ShadowCastingMode.Off;
            _linea.widthMultiplier = 0.025f;
            _linea.enabled = false;
        }

        public void Mostra(Vector3 da, Vector3 a)
        {
            _da = da;
            _a = a;
            _fino = Time.time + 0.4f;
        }

        void LateUpdate()
        {
            _alfa = Mathf.MoveTowards(_alfa, Time.time < _fino ? 1 : 0, Time.deltaTime * 4);
            _linea.enabled = _alfa > 0;
            if (_alfa <= 0) return;
            if (Time.time >= _prossimaForma)
            {
                _prossimaForma = Time.time + 0.5f;
                for (var i = 1; i < Punti - 1; i++) _scarti[i] = Random.insideUnitSphere * 0.09f;
            }
            for (var i = 0; i < Punti; i++) _punti[i] = Vector3.Lerp(_da, _a, i / (Punti - 1f)) + _scarti[i];
            _linea.SetPositions(_punti);
            var c = new Color(0.55f, 0.8f, 1, _alfa * 0.9f);
            _linea.startColor = c;
            _linea.endColor = c;
        }
    }
}

using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Dissolvenza al nero davanti agli occhi, per cambiare luogo senza scatti. Sta sulla camera.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class Sipario : MonoBehaviour
    {
        const float Durata = 0.5f;

        MeshRenderer _telo;
        float _arrivo = 1;
        float _nero = 1; // l'app parte al buio, finché il visore non dà la posizione della testa

        void Awake()
        {
            _telo = GetComponent<MeshRenderer>();
            Applica();
        }

        public Awaitable Chiudi() => Porta(1);
        public Awaitable Apri() => Porta(0);

        async Awaitable Porta(float arrivo)
        {
            _arrivo = arrivo;
            // Se intanto arriva un comando opposto vince l'ultimo.
            while (_arrivo == arrivo && _nero != arrivo)
            {
                _nero = Mathf.MoveTowards(_nero, arrivo, Time.unscaledDeltaTime / Durata);
                Applica();
                await Awaitable.NextFrameAsync();
                if (this == null) return;
            }
        }

        void Applica()
        {
            _telo.enabled = _nero > 0;
            _telo.material.SetColor("_BaseColor", new Color(0, 0, 0, _nero));
        }
    }
}

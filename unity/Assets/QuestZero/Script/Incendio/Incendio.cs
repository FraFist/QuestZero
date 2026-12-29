using System;
using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>
    /// Punto d'incontro tra effetti e partita: trova la logica e il gestore della scena, così estintori e fuochi
    /// si possono posare in scena senza collegarli a mano.
    /// </summary>
    public static class Incendio
    {
        static MonoBehaviour _logica;
        static GestoreScenario _gestore;

        public static ILogicaFuoco Logica
        {
            get
            {
                if (_logica == null)
                {
                    if (Gestore is ILogicaFuoco) _logica = Gestore;
                    else // scena di prova senza scenario
                        foreach (var c in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                            if (c is ILogicaFuoco) { _logica = c; break; }
                }
                return _logica as ILogicaFuoco;
            }
        }

        public static GestoreScenario Gestore
        {
            get
            {
                if (_gestore == null) _gestore = UnityEngine.Object.FindFirstObjectByType<GestoreScenario>();
                return _gestore;
            }
        }

        /// <summary>Segnala un passo fatto. Senza scenario (scena di prova) non fa nulla.</summary>
        public static void Completa(string obiettivo)
        {
            if (Gestore != null) Gestore.Completa(obiettivo);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Azzera()
        {
            _logica = null;
            _gestore = null;
        }
    }

    /// <summary>Base di ciò che va rimesso a posto a ogni nuovo tentativo.</summary>
    public abstract class ParteIncendio : MonoBehaviour
    {
        GestoreScenario _ascoltato;

        protected virtual void OnEnable()
        {
            _ascoltato = Incendio.Gestore;
            if (_ascoltato != null)
            {
                _ascoltato.Iniziato += Ripristina;
                _ascoltato.Preparazione += Ripristina;
                _ascoltato.Finito += SuFinito;
            }
        }

        protected virtual void OnDisable()
        {
            if (_ascoltato == null) return;
            _ascoltato.Iniziato -= Ripristina;
            _ascoltato.Preparazione -= Ripristina;
            _ascoltato.Finito -= SuFinito;
        }

        void SuFinito(Scenario.Risultato _) => Fine();

        /// <summary>Nuovo tentativo: tutto come all'inizio.</summary>
        protected abstract void Ripristina();

        /// <summary>Tentativo finito.</summary>
        protected virtual void Fine() { }
    }
}

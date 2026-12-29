using System;

namespace QuestZero.Vr
{
    /// <summary>
    /// Il fuoco visto da chi lo disegna e dagli estintori. Decide tutto il motore dello scenario:
    /// la scena mostra i valori e riferisce cosa fa il partecipante.
    /// </summary>
    public interface ILogicaFuoco
    {
        /// <summary>Da 0 (spento) a 1 (generalizzato).</summary>
        float Intensita { get; }
        bool FuocoAcceso { get; }
        /// <summary>Fiamme quasi sparite ma braci ancora accese: senza un altro estinguente ripartono.</summary>
        bool Braci { get; }
        /// <summary>Troppo esteso: nessun getto lo ferma più.</summary>
        bool Generalizzato { get; }

        /// <summary>Quanto resta, da 1 a 0. Sempre 1 per il naspo.</summary>
        float Carica(string agente);
        /// <summary>Metri a cui arriva il getto.</summary>
        float PortataMassima(string agente);

        /// <summary>A ogni fotogramma, mentre l'estinguente esce davvero.</summary>
        /// <param name="agente">"polvere", "co2", "schiuma" o "naspo".</param>
        /// <param name="mira">"base", "fiamme", "fumo"; null se il getto non è rivolto al fuoco.</param>
        /// <param name="distanza">Metri dall'ugello alla base del fuoco, in orizzontale.</param>
        void Eroga(string agente, string mira, float distanza, float secondi);
        void FineErogazione();
        /// <summary>Il partecipante ha preso un altro estintore dello stesso tipo, pieno.</summary>
        void NuovoEstintore(string agente);

        /// <summary>Uno stato si accende o si spegne: "fuoco-acceso", "getto-corto", "tensione"…</summary>
        event Action<string, bool> StatoCambiato;
    }
}

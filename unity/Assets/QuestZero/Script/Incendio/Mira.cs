using UnityEngine;

namespace QuestZero.Vr
{
    /// <summary>Calcoli del getto e della via di fuga. Solo geometria: che cosa vale lo decide il motore.</summary>
    public static class Mira
    {
        public const string Base = "base";
        public const string Fiamme = "fiamme";
        public const string Fumo = "fumo";

        /// <summary>Quanto può essere impreciso il getto, che in realtà è un cono largo.</summary>
        public const float Tolleranza = 0.35f;
        const float AltezzaFumo = 3;

        /// <summary>
        /// Che cosa colpisce un getto dritto verso un fuoco a forma di cilindro; null se non è rivolto al fuoco.
        /// La distanza è in orizzontale, dall'ugello al bordo della base.
        /// </summary>
        public static string Valuta(Vector3 ugello, Vector3 verso, Vector3 centro, float raggio, float altezza,
            out float distanza)
        {
            var dx = centro.x - ugello.x;
            var dz = centro.z - ugello.z;
            var lontano = Mathf.Sqrt(dx * dx + dz * dz);
            distanza = Mathf.Max(0, lontano - raggio);
            var largo = raggio + Tolleranza;
            var piano = Mathf.Sqrt(verso.x * verso.x + verso.z * verso.z);
            if (piano < 0.05f) return null; // quasi verticale

            // Il getto che scende a terra dentro la base conta come base, anche se la supera di traverso.
            if (verso.y < -0.01f)
            {
                var t = (centro.y - ugello.y) / verso.y;
                if (t > 0)
                {
                    var ax = ugello.x + verso.x * t - centro.x;
                    var az = ugello.z + verso.z * t - centro.z;
                    if (ax * ax + az * az <= largo * largo) return Base;
                }
            }

            var avanti = (dx * verso.x + dz * verso.z) / piano; // metri in orizzontale fino al punto più vicino
            var laterale2 = lontano * lontano - avanti * avanti;
            if (laterale2 > largo * largo || (avanti <= 0 && lontano > largo)) return null;
            var ingresso = Mathf.Max(0, avanti - Mathf.Sqrt(Mathf.Max(0, raggio * raggio - Mathf.Max(0, laterale2))));
            var quota = ugello.y + verso.y / piano * ingresso - centro.y;
            if (quota < -Tolleranza) return null; // finisce a terra prima del fuoco
            if (quota <= Mathf.Max(0.35f, altezza * 0.25f)) return Base;
            if (quota <= altezza) return Fiamme;
            return quota <= altezza + AltezzaFumo ? Fumo : null;
        }

        /// <summary>Vero se andando dritti verso l'uscita si passa dal fuoco.</summary>
        public static bool PassaDalFuoco(Vector3 chi, Vector3 uscita, Vector3 fuoco, float raggio)
        {
            float ux = uscita.x - chi.x, uz = uscita.z - chi.z, fx = fuoco.x - chi.x, fz = fuoco.z - chi.z;
            var lungo2 = ux * ux + uz * uz;
            if (lungo2 < 0.01f) return false;
            var t = (fx * ux + fz * uz) / lungo2;
            if (t <= 0 || t >= 1) return false; // il fuoco è alle spalle o oltre l'uscita
            float px = fx - ux * t, pz = fz - uz * t;
            return px * px + pz * pz < raggio * raggio;
        }

        /// <summary>
        /// Vero se le fiamme sono in mezzo a un percorso a piedi, dato dai suoi angoli. Vicino al fuoco conta solo se
        /// ci si va incontro: chi spruzza la CO2 da mezzo metro e può andarsene di lato ha la via libera.
        /// </summary>
        public static bool PercorsoNelFuoco(Vector3[] angoli, int quanti, Vector3 fuoco, float raggio)
        {
            if (quanti < 2) return false;
            float dx = angoli[0].x - fuoco.x, dz = angoli[0].z - fuoco.z;
            var largo = Mathf.Min(raggio, Mathf.Sqrt(dx * dx + dz * dz) * 0.7f);
            for (var i = 1; i < quanti; i++)
            {
                if (PassaDalFuoco(angoli[i - 1], angoli[i], fuoco, largo)) return true;
                // Un angolo dentro il cerchio non è "in mezzo" a nessuno dei due tratti.
                if (i == quanti - 1) break;
                float ax = angoli[i].x - fuoco.x, az = angoli[i].z - fuoco.z;
                if (ax * ax + az * az < largo * largo) return true;
            }
            return false;
        }

        /// <summary>Quota del fumo, dal soffitto (0) alla più bassa (1).</summary>
        public static float QuotaFumo(float soffitto, float minima, float quantita) =>
            Mathf.Lerp(soffitto, minima, quantita);

        /// <summary>Quanto fumo c'è alla quota degli occhi: 0 sotto lo strato, 1 bene dentro.</summary>
        public static float FumoAgliOcchi(float occhi, float quotaFumo, float sfumatura = 0.5f)
        {
            var t = Mathf.Clamp01((occhi - quotaFumo + sfumatura / 2) / sfumatura);
            return t * t * (3 - 2 * t);
        }

        /// <summary>Densità della nebbia dentro la nuvola di polvere: si distingue bene fino a 2–3 metri.</summary>
        public const float DensitaPolvere = 0.3f;

        /// <summary>La nuvola di polvere è piena in meno di un secondo di getto e si dirada in 6.</summary>
        public static float Polvere(float quantita, bool spruzza, float secondi) =>
            Mathf.Clamp01(quantita + (spruzza ? secondi / 0.8f : -secondi / 6));

        /// <summary>Densità della nebbia a questa distanza dal centro della nuvola, che copre circa 4 metri.</summary>
        public static float PolvereAgliOcchi(float distanza, float quantita)
        {
            var t = Mathf.Clamp01((5 - distanza) / 2);
            return DensitaPolvere * quantita * t * t * (3 - 2 * t);
        }

        /// <summary>Fumo e polvere insieme. Il fumo fitto resta com'è: la polvere non deve accecare chi è già al limite.</summary>
        public static float SommaNebbia(float fumo, float polvere) =>
            Mathf.Max(fumo, Mathf.Min(0.35f, Mathf.Sqrt(fumo * fumo + polvere * polvere)));
    }
}

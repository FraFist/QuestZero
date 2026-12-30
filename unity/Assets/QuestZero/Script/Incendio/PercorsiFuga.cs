using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace QuestZero.Vr
{
    /// <summary>
    /// Percorsi a piedi verso le uscite, attorno a muri e scaffali. La mappa si calcola da sola dai collider quando
    /// si accende l'ambiente, in sottofondo: niente da preparare nell'editor.
    /// </summary>
    public sealed class PercorsiFuga : MonoBehaviour
    {
        [Tooltip("Centro e misure della zona, in metri: tutto il magazzino, uscite comprese")]
        [SerializeField] Bounds zona = new Bounds(new Vector3(18, 2, -18), new Vector3(44, 8, 44));
        [Tooltip("Porte che si possono aprire e cose che si spostano: non chiudono un percorso")]
        [SerializeField] Transform[] apribili = new Transform[0];

        const int Piazzale = 3;

        NavMeshData _dati;
        NavMeshDataInstance _mappa;
        NavMeshPath _percorso;

        void OnEnable()
        {
            _percorso ??= new NavMeshPath();
            var esclusi = new List<NavMeshBuildMarkup>();
            foreach (var a in apribili)
                if (a != null) esclusi.Add(new NavMeshBuildMarkup { root = a, ignoreFromBuild = true });
            // Ciò che si prende in mano non è un muro: la mappa si calcola una volta, e una scatola davanti a una porta
            // la chiuderebbe anche dopo averla spostata.
            foreach (var p in FindObjectsByType<PresaVicina>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                esclusi.Add(new NavMeshBuildMarkup { root = p.transform, ignoreFromBuild = true });
            if (Giocatore.Attuale != null)
                esclusi.Add(new NavMeshBuildMarkup { root = Giocatore.Attuale.transform, ignoreFromBuild = true });

            var forme = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(zona, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, esclusi, forme);
            // Dal piazzale si passa solo quando serve uscire: tra due punti interni la strada resta dentro.
            NavMesh.SetAreaCost(Piazzale, 30);
            var fuori = new Bounds(new Vector3(17.4f, 2, -17.4f), new Vector3(35.4f, 8, 35.4f));
            foreach (var lato in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                forme.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox, area = Piazzale, size = lato.x != 0 ? new Vector3(20, 12, 80) : new Vector3(80, 12, 20),
                    transform = Matrix4x4.Translate(fuori.center + lato * (fuori.extents.x + 10)),
                });
            var chi = NavMesh.GetSettingsByIndex(0);
            chi.agentRadius = 0.3f;
            chi.agentHeight = 1.8f;
            _dati = new NavMeshData(chi.agentTypeID);
            _mappa = NavMesh.AddNavMeshData(_dati);
            NavMeshBuilder.UpdateNavMeshDataAsync(_dati, chi, forme, zona);
        }

        void OnDisable()
        {
            _mappa.Remove();
            if (_dati != null) Destroy(_dati);
        }

        /// <summary>Un posto in cui si cammina, a "scarto" da qualcuno e raggiungibile da lui.</summary>
        public bool Alle(Vector3 piedi, Vector3 scarto, out Vector3 posto)
        {
            var buono = NavMesh.SamplePosition(piedi + scarto, out var p, 2.5f, NavMesh.AllAreas);
            posto = p.position;
            return buono && Mathf.Abs(posto.y - piedi.y) < 1;
        }

        static bool Dentro(Vector3 p) => p.x > 0 && p.x < 34.8f && p.z < 0 && p.z > -34.8f;

        /// <summary>Un quadro appeso a un muro esterno è più vicino al piazzale che al pavimento: chi è dentro ci arriva da dentro.</summary>
        static bool Vicino(Vector3 p, out NavMeshHit posto, float metri)
        {
            return Dentro(p) && NavMesh.SamplePosition(p, out posto, metri, ~(1 << Piazzale)) || NavMesh.SamplePosition(p, out posto, metri, NavMesh.AllAreas);
        }

        /// <summary>Angoli del percorso a piedi, scritti in "angoli". 0 se non si arriva.</summary>
        public int Cerca(Vector3 da, Vector3 a, Vector3[] angoli)
        {
            if (!Vicino(da, out var qui, 1.5f) || !Vicino(a, out var la, 2)) return 0;
            // Tra due punti del piazzale si gira attorno all'edificio: rientrare a incendio in corso è un errore.
            if (!Dentro(da) && !Dentro(a) && NavMesh.CalculatePath(qui.position, la.position, 1 << Piazzale, _percorso) &&
                _percorso.status == NavMeshPathStatus.PathComplete) return _percorso.GetCornersNonAlloc(angoli);
            if (!NavMesh.CalculatePath(qui.position, la.position, NavMesh.AllAreas, _percorso) || _percorso.status != NavMeshPathStatus.PathComplete) return 0;
            return _percorso.GetCornersNonAlloc(angoli);
        }

        readonly Vector3[] _prima = new Vector3[64], _dopo = new Vector3[64];

        /// <summary>
        /// Per le frecce della guida: attorno al fuoco se la strada diritta ci passa, 0 se un giro non c'è. Quando a piedi
        /// non si arriva fino in fondo resta almeno la direzione.
        /// </summary>
        public int Indica(Vector3 da, Vector3 a, Vector3[] angoli, Vector3? fuoco, float raggio)
        {
            var n = Cerca(da, a, angoli);
            if (n > 1 && (fuoco == null || !Mira.PercorsoNelFuoco(angoli, n, fuoco.Value, raggio))) return n;
            if (n > 1)
            {
                var corta = float.MaxValue;
                var giro = 0;
                for (var i = 0; i < 24; i++)
                {
                    var tappa = new Vector3(2 + i % 6 * 6.2f, 0, -new[] { 11.3f, 17, 24, 32.5f }[i / 6]);
                    int p = Cerca(da, tappa, _prima), d = p < 2 ? 0 : Cerca(tappa, a, _dopo);
                    if (d < 2 || p + d - 1 > angoli.Length || Mira.PercorsoNelFuoco(_prima, p, fuoco.Value, raggio) || Mira.PercorsoNelFuoco(_dopo, d, fuoco.Value, raggio)) continue;
                    var metri = Lunga(_prima, p) + Lunga(_dopo, d);
                    if (metri >= corta) continue;
                    corta = metri;
                    System.Array.Copy(_prima, angoli, p);
                    System.Array.Copy(_dopo, 1, angoli, p, d - 1);
                    giro = p + d - 1;
                }
                return giro; // nessun giro possibile: niente frecce, mai attraverso il fuoco
            }
            if (Vicino(da, out var qui, 3) && Vicino(a, out var la, 5) &&
                NavMesh.CalculatePath(qui.position, la.position, NavMesh.AllAreas, _percorso) && (n = _percorso.GetCornersNonAlloc(angoli)) > 1) return n;
            angoli[0] = da;
            angoli[1] = new Vector3(a.x, da.y, a.z);
            return 2;
        }

        static float Lunga(Vector3[] angoli, int quanti)
        {
            float metri = 0;
            for (var i = 1; i < quanti; i++) metri += Vector3.Distance(angoli[i - 1], angoli[i]);
            return metri;
        }
    }
}

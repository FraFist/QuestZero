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

        /// <summary>Angoli del percorso a piedi, scritti in "angoli". 0 se non si arriva.</summary>
        public int Cerca(Vector3 da, Vector3 a, Vector3[] angoli)
        {
            if (!NavMesh.SamplePosition(da, out var qui, 1.5f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(a, out var la, 2, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(qui.position, la.position, NavMesh.AllAreas, _percorso) ||
                _percorso.status != NavMeshPathStatus.PathComplete) return 0;
            return _percorso.GetCornersNonAlloc(angoli);
        }
    }
}

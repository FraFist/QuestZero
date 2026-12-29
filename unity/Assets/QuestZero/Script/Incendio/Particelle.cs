using UnityEngine;
using UnityEngine.Rendering;

namespace QuestZero.Vr
{
    /// <summary>
    /// Crea sistemi di particelle da codice. Non emettono da soli: chi li usa chiama Emit, così il numero resta
    /// sotto controllo e nel ciclo non si alloca memoria.
    /// </summary>
    static class Particelle
    {
        static Mesh _quadrato;

        public static ParticleSystem Crea(Transform padre, string nome, Material materiale, int massimo, float gravita = 0)
        {
            var o = new GameObject(nome) { layer = padre.gameObject.layer };
            o.SetActive(false);
            o.transform.SetParent(padre, false);
            var p = o.AddComponent<ParticleSystem>();
            var m = p.main;
            m.maxParticles = massimo;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Shape;
            m.gravityModifier = gravita;
            m.startSpeed = 0;
            m.loop = true;
            var e = p.emission;
            e.rateOverTime = 0;
            var s = p.shape;
            s.enabled = false;
            var r = o.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = materiale;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.maxParticleSize = 1.5f;
            r.sortMode = ParticleSystemSortMode.None;
            o.SetActive(true);
            return p;
        }

        /// <summary>Trasparenza nella vita della particella: entra, resta, esce.</summary>
        public static void Sfuma(ParticleSystem p, float entra, float esce)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[]
                {
                    new GradientAlphaKey(0, 0), new GradientAlphaKey(1, entra),
                    new GradientAlphaKey(1, esce), new GradientAlphaKey(0, 1)
                });
            var c = p.colorOverLifetime;
            c.enabled = true;
            c.color = g;
        }

        public static void Cresci(ParticleSystem p, float da, float a)
        {
            var s = p.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, da, 1, a));
        }

        /// <summary>Particelle piatte appoggiate a una superficie (schiuma, polvere, acqua).</summary>
        public static void Piatte(ParticleSystem p)
        {
            var r = p.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Quadrato;
            r.alignment = ParticleSystemRenderSpace.World;
            var m = p.main;
            m.startRotation3D = true;
        }

        /// <summary>Quadrato di lato 1, visibile dal lato -Z.</summary>
        public static Mesh Quadrato
        {
            get
            {
                if (_quadrato != null) return _quadrato;
                _quadrato = new Mesh { name = "Quadrato", hideFlags = HideFlags.DontSave };
                _quadrato.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f)
                };
                _quadrato.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                _quadrato.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                _quadrato.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                return _quadrato;
            }
        }

        /// <summary>Quadrato steso a terra, visto da sopra (o dal soffitto, visto da sotto).</summary>
        public static MeshRenderer Lastra(Transform padre, string nome, Material materiale, bool vistaDaSotto = false)
        {
            var o = new GameObject(nome) { layer = padre.gameObject.layer };
            o.transform.SetParent(padre, false);
            o.transform.localRotation = Quaternion.Euler(vistaDaSotto ? -90 : 90, 0, 0);
            o.AddComponent<MeshFilter>().sharedMesh = Quadrato;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = materiale;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public static AudioSource Suono(Transform padre, AudioClip clip, bool continuo)
        {
            var s = padre.gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = continuo;
            s.playOnAwake = false;
            s.spatialBlend = 1;
            s.minDistance = 1.5f;
            s.maxDistance = 25;
            s.dopplerLevel = 0;
            return s;
        }

        /// <summary>Quante particelle emettere in questo fotogramma per averne "alSecondo" in media.</summary>
        public static int Quante(ref float resto, float alSecondo, float secondi)
        {
            resto += alSecondo * Mathf.Min(secondi, 0.1f);
            var n = (int)resto;
            resto -= n;
            return n;
        }
    }
}

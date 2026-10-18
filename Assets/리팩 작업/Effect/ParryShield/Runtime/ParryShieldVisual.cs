using Battle;
using SkySeoul.CombatPresentation;
using UnityEngine;

namespace SkySeoul.Effects.ParryShield
{
    public sealed class ParryShieldVisual : MonoBehaviour, IParryVisual
    {
        public GameObject shieldSurface;
        public ParticleSystem hitFlash;
        public ParticleSystem interruptShockwave;
        public ParticleSystem guardBreak;
        public Vector3 defenderOffset = new(0, 1.15f, .65f);
        readonly Vector4[] impacts = new Vector4[5];
        readonly Vector4[] timings = new Vector4[5];
        readonly ParticleSystem[] flashes = new ParticleSystem[5];
        Renderer surface;
        MaterialPropertyBlock properties;
        Transform defender;
        GameObject surfaceInstance;
        ParticleSystem shockwaveInstance, breakInstance;
        Mesh mesh;
        float started, until, duration;
        int nextImpact;

        #region Lifecycle
        void Awake()
        {
            properties = new MaterialPropertyBlock();
            if (shieldSurface == null) { Debug.LogError("[ParryShield] Assign a surface prefab.", this); return; }
            surfaceInstance = Instantiate(shieldSurface, transform);
            surface = surfaceInstance.GetComponentInChildren<Renderer>();
            var filter = surfaceInstance.GetComponentInChildren<MeshFilter>();
            if (filter != null && filter.sharedMesh == null) { mesh = BuildCap(); filter.sharedMesh = mesh; }
            for (int i = 0; i < flashes.Length; i++)
                if (hitFlash != null) flashes[i] = Instantiate(hitFlash, transform);
            if (interruptShockwave != null) shockwaveInstance = Instantiate(interruptShockwave, transform);
            if (guardBreak != null) breakInstance = Instantiate(guardBreak, transform);
        }
        void OnEnable() { started = Time.unscaledTime; nextImpact = 0; System.Array.Clear(timings, 0, 5); }
        void LateUpdate()
        {
            if (defender != null)
            {
                if (!defender.gameObject.activeInHierarchy) { gameObject.SetActive(false); return; }
                FollowDefender();
            }
            if (Time.unscaledTime >= until) { gameObject.SetActive(false); return; }
            Apply();
        }
        void OnDisable()
        {
            defender = null;
            foreach (var p in GetComponentsInChildren<ParticleSystem>()) p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var a in GetComponentsInChildren<AudioSource>()) a.Stop();
            if (surface != null) surface.SetPropertyBlock(null);
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
        #endregion

        #region Playback
        public void Play(ParryFeedback feedback, Color color, float seconds)
        {
            defender = (feedback.Defender as IGameObject)?.transform;
            if (defender != null) FollowDefender();
            duration = Mathf.Max(.05f, seconds); until = Time.unscaledTime + duration;
            Vector3 p = transform.InverseTransformPoint(feedback.Position);
            Vector2 xy = Vector2.ClampMagnitude(new Vector2(p.x, p.y), .99f);
            p = new Vector3(xy.x, xy.y, Mathf.Sqrt(2.25f - xy.sqrMagnitude) - Mathf.Sqrt(1.25f));
            impacts[nextImpact] = new Vector4(p.x, p.y, p.z, 1);
            timings[nextImpact] = new Vector4(Time.unscaledTime, duration, feedback.Outcome == DefenseOutcome.Guard ? .5f : 1f, 1);
            Emit(flashes[nextImpact], feedback.Position, feedback.Normal, color);
            nextImpact = (nextImpact + 1) % 5;
            if (feedback.AttackInterrupted) Emit(shockwaveInstance, transform.position, transform.forward, color);
            if (feedback.Outcome == DefenseOutcome.GuardBreak) Emit(breakInstance, transform.position, transform.forward, color);
            properties.SetColor("_Tint", color);
            float ratio = feedback.MaximumStamina > 0 ? Mathf.Clamp01(feedback.Stamina / feedback.MaximumStamina) : 1;
            properties.SetFloat("_Cracks", feedback.Outcome == DefenseOutcome.GuardBreak ? 1 : 1 - ratio);
            Apply();
        }
        void FollowDefender() => transform.SetPositionAndRotation(defender.TransformPoint(defenderOffset), defender.rotation);
        void Apply()
        {
            if (surface == null) return;
            properties.SetVectorArray("_Impacts", impacts); properties.SetVectorArray("_ImpactTimes", timings);
            properties.SetFloat("_Clock", Time.unscaledTime);
            properties.SetFloat("_Visibility", Mathf.Min(Mathf.Clamp01((Time.unscaledTime - started) / .07f), Mathf.Clamp01((until - Time.unscaledTime) / .18f)));
            surface.SetPropertyBlock(properties);
        }
        static void Emit(ParticleSystem particle, Vector3 point, Vector3 normal, Color color)
        {
            if (particle == null) return;
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal));
            var main = particle.main; main.startColor = color; particle.Play(true);
        }
        #endregion

        #region Geometry
        static Mesh BuildCap()
        {
            const int rings = 20, sides = 64;
            var vertices = new Vector3[(rings + 1) * (sides + 1)];
            var uv = new Vector2[vertices.Length]; var indices = new int[rings * sides * 6];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float radius = (float)r / rings, angle = s * Mathf.PI * 2 / sides;
                    int i = r * (sides + 1) + s;
                    vertices[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, Mathf.Sqrt(2.25f - radius * radius) - Mathf.Sqrt(1.25f));
                    uv[i] = new Vector2(vertices[i].x, vertices[i].y) * .5f + Vector2.one * .5f;
                }
            int at = 0;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = a + sides + 1;
                    indices[at++] = a; indices[at++] = b; indices[at++] = a + 1;
                    indices[at++] = a + 1; indices[at++] = b; indices[at++] = b + 1;
                }
            var result = new Mesh { name = "Parry spherical cap", vertices = vertices, uv = uv, triangles = indices };
            result.RecalculateNormals(); result.RecalculateBounds(); return result;
        }
        #endregion
    }
}

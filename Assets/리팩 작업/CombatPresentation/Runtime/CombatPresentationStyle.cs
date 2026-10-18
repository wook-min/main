using Battle;
using UnityEngine;

namespace SkySeoul.CombatPresentation
{
    [CreateAssetMenu(menuName = "SkySeoul/Combat Presentation/Style")]
    public sealed class CombatPresentationStyle : ScriptableObject
    {
        public Color healthy = new Color(.24f, 1f, .62f);
        public Color warning = new Color(1f, .79f, .22f);
        public Color critical = new Color(1f, .24f, .29f);
        public Color broken = new Color(.32f, .38f, .43f, .38f);
        public Color unavailable = new Color(.22f, .29f, .34f, .25f);
        [Header("Parry Feedback")]
        public Color guardColor = new Color(.22f, .78f, 1f);
        public Color justColor = new Color(.28f, 1f, .55f);
        [Header("HUD")]
        public Vector2 scanHudOffset = new Vector2(-28f, -110f);
        [Range(.5f, 1.5f)] public float scanHudScale = 1f;
        [Range(0, 1)] public float warningAt = .66f;
        [Range(0, 1)] public float criticalAt = .33f;
        [Min(.05f)] public float effectDuration = .55f;
        [Min(.1f)] public float effectScale = .65f;
        [Min(1)] public int maxActiveEffects = 8;
        [Min(0)] public float targetTimeout = 8f;
        public GameObject parryEffectPrefab;
        public AudioClip parrySound;
        [Range(0, 1)] public float soundVolume = .65f;
        public HumanoidSilhouetteProfile defaultSilhouette;

        public Color Evaluate(float current, float maximum, bool available = true)
        {
            if (!available || maximum <= 0 || float.IsNaN(current) || float.IsNaN(maximum)) return unavailable;
            if (current <= 0) return broken;
            float ratio = Mathf.Clamp01(current / maximum);
            if (ratio <= Mathf.Min(criticalAt, warningAt)) return critical;
            return ratio <= Mathf.Max(criticalAt, warningAt) ? warning : healthy;
        }

        public Color EvaluateDefense(DefenseOutcome outcome, float current, float maximum)
        {
            if (outcome == DefenseOutcome.GuardBreak) return critical;
            Color baseColor = outcome == DefenseOutcome.Guard ? guardColor : justColor;
            if (maximum <= 0f || float.IsNaN(current) || float.IsNaN(maximum)) return baseColor;

            float ratio = Mathf.Clamp01(current / maximum);
            if (ratio <= Mathf.Min(criticalAt, warningAt)) return Color.Lerp(baseColor, critical, .85f);
            if (ratio <= Mathf.Max(criticalAt, warningAt)) return Color.Lerp(baseColor, warning, .65f);
            return baseColor;
        }
    }

    public readonly struct ParryFeedback
    {
        public readonly IActor Attacker, Defender;
        public readonly Vector3 Position, Normal;
        public readonly float Stamina, MaximumStamina;
        public readonly DefenseOutcome Outcome;
        public readonly bool AttackInterrupted;
        public ParryFeedback(IActor attacker, IActor defender, Vector3 position, Vector3 normal,
            float stamina, float maximumStamina, DefenseOutcome outcome = DefenseOutcome.Just, bool attackInterrupted = false)
        {
            Attacker = attacker; Defender = defender; Position = position;
            Normal = normal.sqrMagnitude > .0001f ? normal.normalized : Vector3.forward;
            Stamina = stamina; MaximumStamina = maximumStamina;
            Outcome = outcome; AttackInterrupted = attackInterrupted;
        }
    }

    public interface IParryVisual { void Play(ParryFeedback feedback, Color color, float duration); }
}

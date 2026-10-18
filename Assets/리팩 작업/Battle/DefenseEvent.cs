using Character;
using UnityEngine;

namespace Battle
{
    public readonly struct DefenseEvent
    {
        public readonly IActor Attacker, Defender;
        public readonly BodyPart Part;
        public readonly Vector3 Point;
        public readonly DefenseOutcome Outcome;
        public readonly bool AttackInterrupted;
        public readonly float Stamina, MaximumStamina;
        public DefenseEvent(IActor attacker, IActor defender, BodyPart part, Vector3 point, DefenseOutcome outcome, bool attackInterrupted = false)
        {
            Attacker = attacker; Defender = defender; Part = part; Point = point; Outcome = outcome;
            AttackInterrupted = attackInterrupted;
            var stamina = ActorComponentResolver.Find<IStamina>(defender)?.Stamina;
            Stamina = stamina?.Value ?? 0; MaximumStamina = stamina?.MaxValue ?? 0;
        }
    }
    public readonly struct DeferredDefense
    {
        public readonly IActor Attacker, Defender;
        public readonly HitBoxCollision Collision;
        public readonly HitDefinition Hit;
        public readonly DefenseReport Report;
        public DeferredDefense(IActor attacker, IActor defender, HitBoxCollision collision, HitDefinition hit, DefenseReport report)
        { Attacker = attacker; Defender = defender; Collision = collision; Hit = hit; Report = report; }
    }
}

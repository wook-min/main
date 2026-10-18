using System.Collections.Generic;
using Battle;
using Character;
using UnityEngine;

namespace SkySeoul.Effects.DurabilityHUD.Editor
{
    public sealed class EffectsValidationActor : IActor, IGameObject, IDurability, IHP
    {
        public readonly GameObject gameObject;
        public Transform transform => gameObject.transform;
        public EffectsValidationActor(string name) { gameObject = new GameObject(name); }
        readonly Dictionary<BodyPart,Statistics> parts = new();
        public Statistics HP { get; } = new(100);
        public bool TryGetDurability(BodyPart part,out Statistics stat)
        {
            if (!parts.TryGetValue(part,out stat)) { stat = new Statistics(100); parts.Add(part,stat); }
            return true;
        }
    }
}

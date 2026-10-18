using System;
using Battle;
using UnityEngine;

namespace SkySeoul.CombatPresentation
{
    [Serializable]
    public sealed class SilhouetteRegion
    {
        public BodyPart part;
        public string label;
        [Tooltip("Convex polygon in full-texture UV coordinates (bottom-left = 0,0).")]
        public Vector2[] polygon;
        public SkySeoul.Effects.DurabilityHUD.SilhouetteSegment[] segments;
    }

    [CreateAssetMenu(menuName = "SkySeoul/Combat Presentation/Silhouette")]
    public sealed class HumanoidSilhouetteProfile : ScriptableObject
    {
        public Texture2D texture;
        public Texture2D frame;
        public SilhouetteRegion[] regions = DefaultRegions();
        public static SilhouetteRegion[] DefaultRegions() => new[]
        {
            Region(BodyPart.Head, "HEAD", .405f,.85f, .605f,.85f, .605f,1f, .405f,1f),
            Region(BodyPart.Body, "TORSO", .405f,.85f, .605f,.85f, .637f,.566f, .5f,.475f, .363f,.566f),
            Region(BodyPart.RightArm, "R. ARM", .405f,.85f, .363f,.566f, .278f,.413f, .14f,.433f, .31f,.85f),
            Region(BodyPart.LeftArm, "L. ARM", .605f,.85f, .70f,.85f, .86f,.433f, .722f,.413f, .637f,.566f),
            Region(BodyPart.RightLeg, "R. LEG", .363f,.566f, .5f,.475f, .5f,0f, .25f,0f),
            Region(BodyPart.LeftLeg, "L. LEG", .5f,.475f, .637f,.566f, .75f,0f, .5f,0f)
        };
        static SilhouetteRegion Region(BodyPart part, string label, params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return new SilhouetteRegion { part = part, label = label, polygon = points };
        }
    }

}

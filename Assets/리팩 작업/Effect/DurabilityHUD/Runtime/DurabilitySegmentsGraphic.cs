using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkySeoul.Effects.DurabilityHUD
{
    [Serializable]
    public sealed class SilhouetteSegment { public Vector2[] polygon; }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DurabilitySegmentsGraphic : MaskableGraphic
    {
        SilhouetteSegment[] segments;
        float ratio;
        bool available;
        public int LitCount => available && ratio > 0 && segments != null ? Mathf.CeilToInt(ratio * segments.Length) : 0;
        public int SegmentCount => segments?.Length ?? 0;
        public void Configure(SilhouetteSegment[] source) { segments = source; raycastTarget = false; SetVerticesDirty(); }
        public void SetValue(float value, float maximum, Color tint)
        {
            available = maximum > 0 && !float.IsNaN(value) && !float.IsNaN(maximum);
            ratio = available ? Mathf.Clamp01(value / maximum) : 0;
            color = tint; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (segments == null) return;
            var rect = GetPixelAdjustedRect();
            for (int n = 0; n < segments.Length; n++)
            {
                var polygon = segments[n]?.polygon;
                if (polygon == null || polygon.Length < 3) continue;
                if (n < LitCount)
                {
                    Color fill = color; fill.a *= .7f; int start = vh.currentVertCount;
                    foreach (var p in polygon) vh.AddVert(Point(rect,p),fill,Vector2.zero);
                    for (int i = 1; i < polygon.Length - 1; i++) vh.AddTriangle(start,start+i,start+i+1);
                }
                Color outline = color;
                outline.a *= !available ? .12f : ratio <= 0 || n < LitCount ? .95f : .18f;
                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector2 a = Point(rect,polygon[i]), b = Point(rect,polygon[(i+1)%polygon.Length]);
                    Vector2 normal = new Vector2(-(b-a).y,(b-a).x).normalized * .32f;
                    int start = vh.currentVertCount;
                    vh.AddVert(a-normal,outline,Vector2.zero); vh.AddVert(a+normal,outline,Vector2.zero);
                    vh.AddVert(b+normal,outline,Vector2.zero); vh.AddVert(b-normal,outline,Vector2.zero);
                    vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
                }
            }
        }
        static Vector2 Point(Rect rect,Vector2 uv) => new(rect.xMin+uv.x*rect.width,rect.yMin+uv.y*rect.height);
    }
}

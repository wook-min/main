using System.Collections.Generic;
using Battle;
using Character;
using GameUI;
using SkySeoul.Effects.DurabilityHUD;
using UnityEngine;
using UnityEngine.UI;

namespace SkySeoul.CombatPresentation
{
    [RequireComponent(typeof(RectTransform),typeof(CanvasGroup))]
    public sealed class EnemyDurabilityWidget : UIWidget
    {
        [SerializeField] CombatPresentationStyle style;
        readonly Dictionary<BodyPart,Statistics> values = new();
        readonly HashSet<Statistics> subscriptions = new();
        readonly List<Row> rows = new();
        sealed class Row { public BodyPart part; public DurabilitySegmentsGraphic segments; public SilhouetteRegionGraphic outline; }
        CanvasGroup visibility;
        RectTransform silhouette;
        RawImage baseImage, frame;
        HumanoidSilhouetteProfile profile;
        IActor actor;
        Transform target;
        IDurability durability;
        float nextRefresh;
        public IActor TargetActor => actor;

        #region Binding
        public void Configure(CombatPresentationStyle settings)
        { style = settings; EnsureLayout(); ApplyProfile(style != null ? style.defaultSilhouette : null); ApplyHudTransform(); }
        void Awake() => EnsureLayout();
        public override bool Init()
        { if (!base.Init()) return false; EnsureLayout(); SetVisible(actor != null); return true; }
        public void Bind(IActor next)
        {
            Unsubscribe(); values.Clear(); actor = CombatPresentationUtility.Root(next); target = null; durability = null;
            if (actor == null || !actor.TryGetTransform(out target)) { ClearTarget(); return; }
            EnsureLayout(); durability = ActorComponentResolver.Find<IDurability>(actor);
            var art = target.GetComponent<EnemySilhouetteOverride>();
            ApplyProfile(art != null && art.profile != null ? art.profile : style != null ? style.defaultSilhouette : null);
            RebindStatistics(); Refresh(); SetVisible(true);
        }
        public void ClearTarget()
        { Unsubscribe(); values.Clear(); actor = null; target = null; durability = null; if (visibility != null) SetVisible(false); }
        void OnDisable() => Unsubscribe();
        void OnEnable() { if (actor != null) { RebindStatistics(); Refresh(); } }
        void OnDestroy() => Unsubscribe();
        void Update()
        {
            if (actor == null) return;
            ApplyHudTransform();
            if (target == null || !target.gameObject.activeInHierarchy || ActorComponentResolver.Find<IHP>(actor)?.HP is { Value: <= 0 }) { ClearTarget(); return; }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .2f; RebindStatistics(); Refresh();
        }
        void RebindStatistics()
        {
            var wanted = new HashSet<Statistics>(); values.Clear();
            foreach (var row in rows)
                if (durability != null && durability.TryGetDurability(row.part,out var stat) && stat != null) { values[row.part] = stat; wanted.Add(stat); }
            foreach (var old in subscriptions) if (!wanted.Contains(old)) old.OnValueChanged -= Changed;
            foreach (var stat in wanted) if (!subscriptions.Contains(stat)) stat.OnValueChanged += Changed;
            subscriptions.Clear(); foreach (var stat in wanted) subscriptions.Add(stat);
        }
        void Changed(Statistics unused) => Refresh();
        void Unsubscribe() { foreach (var stat in subscriptions) stat.OnValueChanged -= Changed; subscriptions.Clear(); }
        #endregion

        #region Presentation
        void Refresh()
        {
            foreach (var row in rows)
            {
                bool available = values.TryGetValue(row.part,out var stat) && stat.MaxValue > 0;
                float value = available ? stat.Value : 0, max = available ? stat.MaxValue : 0;
                Color tint = style != null ? style.Evaluate(value,max,available) : Color.white;
                row.segments.SetValue(value,max,tint);
                tint.a = available && value <= 0 ? .9f : .08f; row.outline.color = tint;
            }
        }
        void SetVisible(bool show) { visibility.alpha = show ? 1 : 0; visibility.interactable = false; visibility.blocksRaycasts = false; }
        void EnsureLayout()
        {
            if (visibility != null) return;
            visibility = GetComponent<CanvasGroup>();
            if (visibility == null) visibility = gameObject.AddComponent<CanvasGroup>();
            var root = (RectTransform)transform; root.anchorMin = root.anchorMax = root.pivot = new Vector2(0,1); root.sizeDelta = new Vector2(170,255);
            frame = Rect("Hologram frame",root,-40,-55,250,375).gameObject.AddComponent<RawImage>(); frame.raycastTarget = false;
            silhouette = Rect("Silhouette",root,0,0,170,255);
            baseImage = Rect("Neutral silhouette",silhouette,0,0,170,255).gameObject.AddComponent<RawImage>();
            baseImage.raycastTarget = false; baseImage.color = new Color(1,1,1,.55f);
            ApplyProfile(style != null ? style.defaultSilhouette : null); ApplyHudTransform(); SetVisible(false);
        }
        void ApplyHudTransform()
        {
            var canvas = GetComponentInParent<Canvas>(); float scale = 1;
            if (canvas != null)
            {
                canvas = canvas.rootCanvas;
                scale = Mathf.Min(canvas.pixelRect.width / 1920f,canvas.pixelRect.height / 1080f) / Mathf.Max(.001f,canvas.scaleFactor);
            }
            var root = (RectTransform)transform;
            root.anchoredPosition = (style != null ? style.scanHudOffset : new Vector2(70,-80)) * scale;
            root.localScale = Vector3.one * scale * (style != null ? style.scanHudScale : 1);
        }
        void ApplyProfile(HumanoidSilhouetteProfile selected)
        {
            if (profile == selected && rows.Count > 0) return;
            foreach (var row in rows) { row.segments.gameObject.SetActive(false); row.outline.gameObject.SetActive(false); Destroy(row.segments.gameObject); Destroy(row.outline.gameObject); }
            rows.Clear(); profile = selected;
            baseImage.texture = selected != null ? selected.texture : null; baseImage.enabled = baseImage.texture != null;
            frame.texture = selected != null ? selected.frame : null; frame.enabled = frame.texture != null;
            if (selected == null || selected.regions == null) return;
            foreach (var region in selected.regions)
            {
                if (region == null || region.part == BodyPart.None) continue;
                var outline = Rect(region.part + " outline",silhouette,0,0,170,255).gameObject.AddComponent<SilhouetteRegionGraphic>();
                outline.Configure(selected.texture,region.polygon);
                var segments = Rect(region.part + " cells",silhouette,0,0,170,255).gameObject.AddComponent<DurabilitySegmentsGraphic>();
                segments.Configure(region.segments);
                rows.Add(new Row {part = region.part,segments = segments,outline = outline});
                if (region.segments == null || region.segments.Length == 0) Debug.LogWarning($"[DurabilityHUD] {selected.name}/{region.part} requires traced segment polygons.",selected);
            }
        }
        internal static RectTransform Rect(string name,RectTransform parent,float x,float y,float w,float h)
        {
            var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y); rect.sizeDelta = new Vector2(w,h); return rect;
        }
        #endregion
    }
}

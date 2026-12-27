using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace QuestMarkers
{
    internal struct MarkerTarget
    {
        public string Id;
        public Vector3 Position;
        public string Label;
        public string Kind;
        public string State;
        public bool Quest;
        public Transform Anchor;
        public float Lift;
    }
    internal sealed class MarkerHud : IDisposable
    {
        private const float FadeSeconds = 0.25f;
        private const float KeepSeconds = 10f;
        private const float LineHeight = 1.3f;
        private const float Ascent = 0.992f;

        private static readonly Color32 textColor = rgb(0xd0, 0xcd, 0xbd);
        private static readonly Color32 dimColor = rgb(0x91, 0x8e, 0x7e);

        private readonly MarkerArt art = new MarkerArt();
        private readonly MarkerFont fonts;
        private readonly List<(MarkerTarget target, Vector3 viewport, float distance)> visible
            = new List<(MarkerTarget, Vector3, float)>();
        private readonly Dictionary<string, Marker> known = new Dictionary<string, Marker>(StringComparer.Ordinal);
        private readonly List<Marker> gone = new List<Marker>();
        private readonly List<Marker> order = new List<Marker>();
        private readonly List<Marker> lastOrder = new List<Marker>();
        private GameObject root;
        private int frame;
        private float density = 1f;

        public bool Labels = true;
        public bool Distance = true;
        public bool EdgeIndicators = true;
        public float Scale = 1f;
        public float FarScale = 0.8f;
        public float FarDistance = 250f;
        public bool GameFont;

        public MarkerHud(Action<string> logWarning)
        {
            fonts = new MarkerFont(logWarning);
        }
        public bool IsBusy { get; private set; }

        public void Show()
        {
            if (root != null)
                return;
            root = new GameObject("QuestMarkers") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(root);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
            fonts.Get(GameFont);
        }
        public void Hide()
        {
            known.Clear();
            lastOrder.Clear();
            IsBusy = false;
            if (root != null)
                Object.Destroy(root);
            root = null;
            art.Clear();
        }
        public void Push(Camera camera, IReadOnlyList<MarkerTarget> targets, int maxMarkers, float maxDistance)
        {
            if (root == null)
                return;
            frame++;
            art.BeginFrame();
            float dpi = Screen.dpi;
            density = dpi > 0f ? Math.Clamp(dpi / 96f, 0.5f, 4f) : 1f;
            float width = Screen.width, height = Screen.height;

            visible.Clear();
            order.Clear();
            if (camera != null)
                collect(camera, targets, maxDistance);
            visible.Sort((a, b) => a.distance.CompareTo(b.distance));
            int questShown = 0;
            for (int i = 0; i < visible.Count; i++)
            {
                (MarkerTarget item, Vector3 viewport, float distance) = visible[i];
                if (item.Quest && item.State == null)
                {
                    if (questShown >= maxMarkers)
                        continue;
                    questShown++;
                }
                if (!known.TryGetValue(item.Id, out Marker marker))
                {
                    if (!art.MayWork)
                        continue;
                    art.CountWork();
                    marker = new Marker(this, item.Kind);
                    known[item.Id] = marker;
                }
                marker.Seen = frame;
                marker.Place(item, viewport, distance, width, height);
                order.Add(marker);
            }
            stack();

            float step = Time.unscaledDeltaTime / FadeSeconds;
            bool busy = false;
            foreach (KeyValuePair<string, Marker> pair in known)
            {
                Marker marker = pair.Value;
                if (marker.Seen != frame)
                    marker.Leave(camera, width, height);
                if (marker.Fade(step))
                    busy = true;
                else if (marker.Seen != frame && Time.unscaledTime - marker.LastShown > KeepSeconds)
                    gone.Add(marker);
            }
            foreach (Marker marker in gone)
            {
                known.Remove(marker.Id);
                marker.Destroy();
            }
            gone.Clear();
            IsBusy = busy;
        }

        private void collect(Camera camera, IReadOnlyList<MarkerTarget> targets, float maxDistance)
        {
            Vector3 origin = camera.transform.position;
            for (int i = 0; i < targets.Count; i++)
            {
                MarkerTarget goal = targets[i];
                if ((object)goal.Anchor != null)
                {
                    if (goal.Anchor == null || !goal.Anchor.gameObject.activeInHierarchy)
                        continue;
                    goal.Position = goal.Anchor.position + Vector3.up * goal.Lift;
                }
                float distance = Vector3.Distance(origin, goal.Position);
                if (maxDistance > 0f && distance > maxDistance)
                    continue;
                Vector3 viewport = camera.WorldToViewportPoint(goal.Position);
                if (!float.IsFinite(viewport.x) || !float.IsFinite(viewport.y)
                    || !float.IsFinite(viewport.z) || !float.IsFinite(distance))
                    continue;
                visible.Add((goal, viewport, distance));
            }
        }
        private void stack()
        {
            bool same = order.Count == lastOrder.Count;
            for (int i = 0; same && i < order.Count; i++)
                same = ReferenceEquals(order[i], lastOrder[i]);
            if (same)
                return;
            for (int i = order.Count - 1; i >= 0; i--)
                order[i].ToFront();
            lastOrder.Clear();
            lastOrder.AddRange(order);
        }

        public void Dispose()
        {
            Hide();
            art.Dispose();
        }

        private static Color32 rgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        private static string format(int meters)
        {
            return meters >= 1000
                ? (meters / 1000f).ToString("F1", CultureInfo.InvariantCulture) + " km"
                : meters.ToString(CultureInfo.InvariantCulture) + " m";
        }

        private static RectTransform child(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave }.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private static Image picture(Transform parent, string name)
        {
            Image image = child(parent, name).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }
        private sealed class Piece
        {
            public readonly RectTransform Rect;
            public float Target;
            private readonly CanvasGroup group;
            private float alpha;
            private bool active = true;

            public Piece(Transform parent, string name)
            {
                Rect = child(parent, name);
                group = Rect.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }

            public bool Showing => alpha > 0f || Target > 0f;

            public void MoveTo(float x, float y) => Rect.anchoredPosition = new Vector2(x, y);
            public bool Fade(float step)
            {
                float next = alpha < Target ? Math.Min(Target, alpha + step) : Math.Max(Target, alpha - step);
                if (next != alpha)
                {
                    alpha = next;
                    group.alpha = alpha;
                }
                bool wanted = Showing;
                if (wanted != active)
                {
                    active = wanted;
                    Rect.gameObject.SetActive(wanted);
                }
                return wanted;
            }
        }
        private sealed class Tag
        {
            private readonly MarkerHud hud;
            private readonly bool bordered;
            private readonly RectTransform rect;
            private readonly Image panel;
            private readonly TextMeshProUGUI name;
            private readonly TextMeshProUGUI distance;
            private string nameText = "";
            private int meters = -1;
            private bool withDistance;
            private int fontSize;
            private float density;
            private TMP_FontAsset font;
            private float nameWidth;
            private float distanceWidth;
            private int panelPercent;
            private int width;

            public Tag(MarkerHud hud, Transform parent, bool withName)
            {
                this.hud = hud;
                bordered = withName;
                rect = child(parent, "Tag");
                panel = picture(rect, "Panel");
                panel.type = Image.Type.Sliced;
                if (withName)
                    name = text("Name", textColor);
                distance = text("Distance", dimColor);
            }

            private TextMeshProUGUI text(string objectName, Color32 color)
            {
                TextMeshProUGUI text = child(rect, objectName).gameObject.AddComponent<TextMeshProUGUI>();
                text.raycastTarget = false;
                text.richText = false;
#if SPT50
                text.textWrappingMode = TextWrappingModes.NoWrap;
#else
                text.enableWordWrapping = false;
#endif
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.alignment = TextAlignmentOptions.BaselineLeft;
                text.color = color;
                return text;
            }
            public void Set(string label, int newMeters, bool showDistance, int newFontSize, int top)
            {
                bool changed = false;
                TMP_FontAsset wanted = hud.fonts.Get(hud.GameFont);
                if (font != wanted)
                {
                    font = wanted;
                    if (name != null)
                        name.font = wanted;
                    distance.font = wanted;
                    changed = true;
                }
                if (fontSize != newFontSize || density != hud.density)
                {
                    fontSize = newFontSize;
                    density = hud.density;
                    if (name != null)
                        name.fontSize = newFontSize;
                    distance.fontSize = newFontSize;
                    changed = true;
                }
                label = label ?? "";
                bool nameChanged = name != null && !string.Equals(nameText, label, StringComparison.Ordinal);
                if (nameChanged)
                {
                    nameText = label;
                    name.text = label.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
                }
                bool distanceChanged = meters != newMeters || withDistance != showDistance;
                if (distanceChanged)
                {
                    meters = newMeters;
                    withDistance = showDistance;
                    distance.text = showDistance ? format(newMeters) : "";
                }
                if (changed || nameChanged)
                    nameWidth = nameText.Length == 0 ? 0f : Math.Min((float)Math.Ceiling(name.preferredWidth), 16f * fontSize);
                if (changed || distanceChanged)
                    distanceWidth = showDistance ? (float)Math.Ceiling(distance.preferredWidth) : 0f;
                if (changed || nameChanged || distanceChanged)
                    layout();
                if (width > 0)
                {
                    rect.anchoredPosition = new Vector2(-(width / 2), top);
                    drawPanel();
                }
            }

            private void layout()
            {
                bool hasName = nameWidth > 0f, hasDistance = distanceWidth > 0f;
                rect.gameObject.SetActive(hasName || hasDistance);
                if (!hasName && !hasDistance)
                {
                    width = 0;
                    return;
                }
                float padX = pixels(bordered ? 9f : 5f), padY = pixels(bordered ? 3f : 1f);
                float gap = hasName && hasDistance ? pixels(6f) : 0f;
                float height = (float)Math.Round(LineHeight * fontSize) + padY * 2f;
                width = (int)(padX * 2f + nameWidth + gap + distanceWidth);

                float margin = pixels(MarkerArt.PanelMargin(bordered));
                panel.rectTransform.anchoredPosition = new Vector2(-margin, -height - margin);
                panel.rectTransform.sizeDelta = new Vector2(width + margin * 2f, height + margin * 2f);

                float baseline = -padY - (float)Math.Round(Ascent * fontSize);
                if (name != null)
                    line(name, padX, baseline, nameWidth);
                line(distance, padX + nameWidth + gap, baseline, distanceWidth);
            }

            private void line(TextMeshProUGUI text, float x, float baseline, float lineWidth)
            {
                text.rectTransform.anchoredPosition = new Vector2(x, baseline - fontSize);
                text.rectTransform.sizeDelta = new Vector2(lineWidth + 1f, fontSize * 2f);
            }

            private void drawPanel()
            {
                int percent = (int)Math.Round(density * 100f);
                if (panelPercent == percent)
                    return;
                Stamp stamp = hud.art.Panel(bordered, percent);
                panel.enabled = stamp != null;
                if (stamp == null)
                    return;
                panel.sprite = stamp.Sprite;
                panelPercent = stamp.Size;
            }

            private float pixels(float design) => (float)Math.Round(design * density);
        }
        private sealed class Marker
        {
            private readonly MarkerHud hud;
            private readonly string kind;
            private readonly Piece pinPiece;
            private readonly Piece edgePiece;
            private readonly Image glow;
            private readonly Image pin;
            private readonly Image arrow;
            private readonly Tag tag;
            private readonly Tag edgeTag;
            private string state;
            private Vector3 world;
            private int pinSize;
            private int glowSize;
            private int arrowSize;
            private string pinState;
            private string arrowState;

            public string Id { get; private set; }
            public int Seen;
            public float LastShown;

            public Marker(MarkerHud hud, string kind)
            {
                this.hud = hud;
                this.kind = kind;
                Transform parent = hud.root.transform;
                edgePiece = new Piece(parent, "Edge " + kind);
                arrow = picture(edgePiece.Rect, "Arrow");
                edgeTag = new Tag(hud, edgePiece.Rect, false);
                pinPiece = new Piece(parent, "Pin " + kind);
                glow = picture(pinPiece.Rect, "Glow");
                glow.enabled = false;
                pin = picture(pinPiece.Rect, "Pin");
                pin.enabled = arrow.enabled = false;
                tag = new Tag(hud, pinPiece.Rect, true);
            }

            public void ToFront()
            {
                edgePiece.Rect.SetAsLastSibling();
                pinPiece.Rect.SetAsLastSibling();
            }

            public void Destroy()
            {
                Object.Destroy(pinPiece.Rect.gameObject);
                Object.Destroy(edgePiece.Rect.gameObject);
            }

            public void Place(MarkerTarget target, Vector3 viewport, float distance, float width, float height)
            {
                Id = target.Id;
                state = target.State;
                world = target.Position;
                LastShown = Time.unscaledTime;
                bool onScreen = viewport.z >= 0f && viewport.x >= 0f && viewport.x <= 1f
                    && viewport.y >= 0f && viewport.y <= 1f;
                if (onScreen)
                {
                    placePin(target, viewport, distance, width, height);
                    edgePiece.Target = 0f;
                }
                else
                {
                    pinPiece.Target = 0f;
                    if (hud.EdgeIndicators)
                        placeEdge(viewport, distance, width, height);
                    else
                        edgePiece.Target = 0f;
                }
            }
            public void Leave(Camera camera, float width, float height)
            {
                bool showing = pinPiece.Showing;
                pinPiece.Target = edgePiece.Target = 0f;
                if (!showing || camera == null)
                    return;
                Vector3 viewport = camera.WorldToViewportPoint(world);
                if (viewport.z > 0f && float.IsFinite(viewport.x) && float.IsFinite(viewport.y))
                    pinPiece.MoveTo((float)Math.Round(viewport.x * width), (float)Math.Round(viewport.y * height));
            }

            public bool Fade(float step)
            {
                bool pinShows = pinPiece.Fade(step), edgeShows = edgePiece.Fade(step);
                return pinShows || edgeShows;
            }

            private void placePin(MarkerTarget target, Vector3 viewport, float distance, float width, float height)
            {
                float near = Math.Clamp(distance / hud.FarDistance, 0f, 1f);
                float scale = hud.Scale * (1f - near * (1f - hud.FarScale));
                drawPin(Math.Max(8, (int)Math.Round(MarkerArt.PinSize * scale * hud.density)));

                int fontSize = (int)Math.Round(Math.Max(9.0, Math.Round(12f * scale)) * hud.density);
                int top = -(int)Math.Round(Math.Round(7f * scale) * hud.density);
                tag.Set(hud.Labels ? target.Label : "", (int)distance, hud.Distance, fontSize, top);
                pinPiece.MoveTo((float)Math.Round(viewport.x * width), (float)Math.Round(viewport.y * height));
                pinPiece.Target = pin.enabled ? Math.Max(0.85f, 1f - distance / 4000f) : 0f;
            }

            private void drawPin(int size)
            {
                if (pinSize != size || !string.Equals(pinState, state, StringComparison.Ordinal))
                {
                    Stamp stamp = hud.art.Pin(kind, state, size);
                    if (stamp != null)
                    {
                        show(pin, stamp, size);
                        pinSize = stamp.Size;
                        pinState = state;
                    }
                }
                bool counting = state == "countdown";
                if (counting && glowSize != size)
                {
                    Stamp stamp = hud.art.Glow(kind, size);
                    if (stamp != null)
                    {
                        show(glow, stamp, size);
                        glowSize = stamp.Size;
                    }
                }
                bool glowing = counting && glowSize != 0;
                if (glow.enabled != glowing)
                    glow.enabled = glowing;
                if (glowing)
                {
                    float beat = 0.5f - 0.5f * (float)Math.Cos(Time.unscaledTime * (2.0 * Math.PI / 1.1));
                    glow.color = new Color(1f, 1f, 1f, beat);
                }
            }

            private void placeEdge(Vector3 viewport, float distance, float width, float height)
            {
                float x = viewport.x - 0.5f, y = viewport.y - 0.5f;
                if (viewport.z < 0f)
                {
                    x = -x;
                    y = -y;
                }
                float reach = Math.Max(Math.Max(Math.Abs(x) / 0.46f, Math.Abs(y) / 0.44f), 1e-6f);
                int size = Math.Max(8, (int)Math.Round(MarkerArt.PinSize * hud.Scale * hud.density));
                if (arrowSize != size || !string.Equals(arrowState, state, StringComparison.Ordinal))
                {
                    Stamp stamp = hud.art.Arrow(kind, state, size);
                    if (stamp != null)
                    {
                        show(arrow, stamp, size);
                        arrowSize = stamp.Size;
                        arrowState = state;
                    }
                }
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f,
                    (float)(Math.Atan2(y * height, x * width) * (180.0 / Math.PI)) - 90f);

                int fontSize = (int)Math.Round(Math.Max(9.0, Math.Round(11f * hud.Scale)) * hud.density);
                edgeTag.Set("", (int)distance, hud.Distance, fontSize,
                    -(int)Math.Round((9f * hud.Scale + 3f) * hud.density));
                edgePiece.MoveTo((float)Math.Round((0.5f + x / reach) * width), (float)Math.Round((0.5f + y / reach) * height));
                edgePiece.Target = arrow.enabled ? 1f : 0f;
            }

            private static void show(Image image, Stamp stamp, int size)
            {
                float scale = size / (float)stamp.Size;
                RectTransform rect = image.rectTransform;
                rect.pivot = new Vector2(stamp.AnchorX / (float)stamp.Width, stamp.AnchorY / (float)stamp.Height);
                rect.sizeDelta = new Vector2(stamp.Width * scale, stamp.Height * scale);
                rect.anchoredPosition = Vector2.zero;
                image.sprite = stamp.Sprite;
                image.enabled = true;
            }
        }
    }
}

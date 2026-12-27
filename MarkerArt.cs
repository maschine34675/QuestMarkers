using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace QuestMarkers
{
    internal sealed class Stamp
    {
        public Sprite Sprite;
        public Texture2D Texture;
        public int Width;
        public int Height;
        public int AnchorX;
        public int AnchorY;
        public int Size;
    }
    internal sealed class MarkerArt : IDisposable
    {
        public const int PinSize = 28;

        private const MethodImplOptions Fast = (MethodImplOptions)512;
        private const float Half = 14f;
        private const float TipToCenter = 19.799f;
        private const float RoundToCenter = 14.41f;
        private const float IconScale = 0.625f;
        private const float IconStroke = 0.625f;
        private const float InkAlpha = 0.92f;

        private static readonly Rgb ink = new Rgb(0x10110d);
        private static readonly Rgb gold = new Rgb(0xc2ad6d);
        private static readonly Rgb black = new Rgb(0x000000);
        private static readonly Rgb amber = new Rgb(0xf0b429);

        private readonly Dictionary<(string, int), Stamp> stamps = new Dictionary<(string, int), Stamp>();
        private readonly Stopwatch clock = new Stopwatch();
        private int madeThisFrame;
        public void BeginFrame()
        {
            madeThisFrame = 0;
            clock.Restart();
        }
        public bool MayWork => madeThisFrame == 0 || clock.Elapsed.TotalMilliseconds < 1.5;

        public void CountWork() => madeThisFrame++;
        public Stamp Pin(string kind, string state, int size)
        {
            return get("pin/" + kind + "/" + stateKey(kind, state), size, s => drawPin(kind, state, s, false));
        }
        public Stamp Glow(string kind, int size)
        {
            return get("glow/" + shapeOf(kind), size, s => drawPin(kind, null, s, true));
        }
        public Stamp Arrow(string kind, string state, int size)
        {
            return get("arrow/" + kind + "/" + stateKey(kind, state), size, s => drawArrow(accentOf(kind, state), s));
        }
        public Stamp Panel(bool bordered, int percent)
        {
            return get(bordered ? "panel" : "plain", percent, s => drawPanel(bordered, s / 100f));
        }
        public static float PanelMargin(bool bordered) => bordered ? 11f : 1f;

        private Stamp get(string name, int size, Func<int, Stamp> draw)
        {
            if (stamps.TryGetValue((name, size), out Stamp stamp))
                return stamp;
            if (!MayWork)
            {
                Stamp closest = null;
                foreach (KeyValuePair<(string name, int size), Stamp> pair in stamps)
                    if (pair.Key.name == name
                        && (closest == null || Math.Abs(pair.Key.size - size) < Math.Abs(closest.Size - size)))
                        closest = pair.Value;
                return closest;
            }
            CountWork();
            stamp = draw(size);
            stamp.Size = size;
            stamps[(name, size)] = stamp;
            return stamp;
        }

        public void Clear()
        {
            foreach (Stamp stamp in stamps.Values)
            {
                Object.Destroy(stamp.Sprite);
                Object.Destroy(stamp.Texture);
            }
            stamps.Clear();
        }

        public void Dispose() => Clear();

        private enum Shape
        {
            Drop,
            Diamond,
            Round,
        }

        private static Shape shapeOf(string kind)
        {
            switch (kind)
            {
                case "extract": return Shape.Diamond;
                case "airdrop":
                case "btr": return Shape.Round;
                default: return Shape.Drop;
            }
        }
        private static string stateKey(string kind, string state)
        {
            if (state == "locked" || (kind == "extract" && state == "countdown"))
                return state;
            return "";
        }
        private static Rgb accentOf(string kind, string state)
        {
            switch (kind)
            {
                case "plant": return new Rgb(0x86b96a);
                case "beacon": return new Rgb(0xb699e0);
                case "flare": return new Rgb(0xe0a35c);
                case "item": return new Rgb(0x8fc7f2);
                case "exit": return new Rgb(0xe0888a);
                case "airdrop": return new Rgb(0x4cc3d9);
                case "btr": return new Rgb(0xe0604f);
                case "extract":
                    return state == "locked" ? new Rgb(0x9a9a8e)
                        : state == "countdown" ? amber
                        : new Rgb(0x5fd068);
                default: return gold;
            }
        }

        [MethodImpl(Fast)]
        private static Stamp drawPin(string kind, string state, int size, bool glow)
        {
            float s = size / (float)PinSize;
            Shape shape = shapeOf(kind);
            Rgb accent = accentOf(kind, state);
            Stroke[] icon = iconOf(kind);
            bool locked = state == "locked";
            float center = shape == Shape.Round ? RoundToCenter : TipToCenter;
            float radius = shape == Shape.Diamond ? 4f : Half;
            float reach = shape == Shape.Diamond ? 18.2f : Half;
            float margin = glow ? 17f : 13f;
            int left = (int)MathF.Ceiling((reach + margin) * s);
            int below = (int)MathF.Ceiling(margin * s);
            int above = (int)MathF.Ceiling((center + reach + margin) * s);
            int width = left * 2, height = below + above;
            var pixels = new Color32[width * height];

            for (int py = 0; py < height; py++)
            {
                float v = (py + 0.5f - below) / s - center;
                for (int px = 0; px < width; px++)
                {
                    float u = (px + 0.5f - left) / s;
                    float d = boxDistance(shape, radius, u, v);
                    float cover = clamp01(0.5f - d * s);
                    var pixel = new Pixel();
                    if (glow)
                    {
                        pixel.Over(amber, 0.6f * blurred(d - 5f, 6f) * (1f - cover));
                        pixels[py * width + px] = pixel.Result();
                        continue;
                    }
                    if (cover < 1f)
                        pixel.Over(black, 0.7f * (1f - cover)
                            * blurred(boxDistance(shape, radius, u - 1.41f, v + 1.41f), 6f));
                    if (cover > 0f)
                    {
                        pixel.Over(ink, InkAlpha * cover);
                        float border = cover - clamp01(0.5f - (d + 1f) * s);
                        if (border > 0f)
                            pixel.Over(accent, locked ? border * dash(shape, radius, u, v, s) : border);
                        if (MathF.Abs(u) < 9f && MathF.Abs(v) < 9f)
                            drawIcon(ref pixel, icon, accent, u / IconScale + 12f, 12f - v / IconScale, s, locked ? 0.55f : 1f);
                    }
                    pixels[py * width + px] = pixel.Result();
                }
            }
            return stampOf(pixels, width, height, left, below, 0);
        }

        [MethodImpl(Fast)]
        private static Stamp drawArrow(Rgb accent, int size)
        {
            float s = size / (float)PinSize;
            var triangle = new Stroke(true, true, -8f, -7f, 0f, 7f, 8f, -7f);
            int half = (int)MathF.Ceiling((8f + 6f) * s);
            int width = half * 2;
            var pixels = new Color32[width * width];
            for (int py = 0; py < width; py++)
                for (int px = 0; px < width; px++)
                {
                    float u = (px + 0.5f - half) / s, v = (py + 0.5f - half) / s;
                    var pixel = new Pixel();
                    pixel.Over(black, 0.7f * blurred(triangle.Signed(u, v + 1f), 1.5f));
                    pixel.Over(accent, clamp01(0.5f - triangle.Signed(u, v) * s));
                    pixels[py * width + px] = pixel.Result();
                }
            return stampOf(pixels, width, width, half, half, 0);
        }

        [MethodImpl(Fast)]
        private static Stamp drawPanel(bool bordered, float s)
        {
            float margin = PanelMargin(bordered), radius = bordered ? 4f : 3f;
            int corner = (int)MathF.Ceiling((margin + radius + 2f) * s);
            int width = corner * 2 + 2;
            float half = width / 2f / s - margin;
            var pixels = new Color32[width * width];
            for (int py = 0; py < width; py++)
                for (int px = 0; px < width; px++)
                {
                    float u = (px + 0.5f - width / 2f) / s, v = (py + 0.5f - width / 2f) / s;
                    float d = roundedBox(u, v, half, radius);
                    float cover = clamp01(0.5f - d * s);
                    var pixel = new Pixel();
                    if (bordered && cover < 1f)
                        pixel.Over(black, 0.5f * (1f - cover) * blurred(roundedBox(u, v + 2f, half, radius), 4f));
                    pixel.Over(ink, InkAlpha * cover);
                    if (bordered)
                        pixel.Over(gold, 0.55f * (cover - clamp01(0.5f - (d + 1f) * s)));
                    pixels[py * width + px] = pixel.Result();
                }
            return stampOf(pixels, width, width, 0, 0, corner);
        }

        private static Stamp stampOf(Color32[] pixels, int width, int height, int anchorX, int anchorY, int border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "QuestMarkers",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels32(pixels, 0);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border), false);
            sprite.name = "QuestMarkers";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return new Stamp
            {
                Sprite = sprite, Texture = texture, Width = width, Height = height, AnchorX = anchorX, AnchorY = anchorY,
            };
        }
        [MethodImpl(Fast)]
        private static float boxDistance(Shape shape, float radius, float u, float v)
        {
            if (shape == Shape.Round)
                return MathF.Sqrt(u * u + v * v) - Half;
            float x = (u + v) * 0.70710678f, y = (v - u) * 0.70710678f;
            return roundedBox(x, y, Half, shape == Shape.Drop && x < 0f && y < 0f ? 0f : radius);
        }

        [MethodImpl(Fast)]
        private static float roundedBox(float x, float y, float half, float radius)
        {
            float qx = MathF.Abs(x) - half + radius, qy = MathF.Abs(y) - half + radius;
            float ox = MathF.Max(qx, 0f), oy = MathF.Max(qy, 0f);
            return MathF.Min(MathF.Max(qx, qy), 0f) + MathF.Sqrt(ox * ox + oy * oy) - radius;
        }
        [MethodImpl(Fast)]
        private static float dash(Shape shape, float radius, float u, float v, float s)
        {
            float x = (u + v) * 0.70710678f, y = (v - u) * 0.70710678f;
            float r = shape == Shape.Drop && x < 0f && y < 0f ? 0.01f : radius;
            float ax = MathF.Abs(x), ay = MathF.Abs(y), straight = Half - r;
            float arc = r * 1.5707963f, length = straight * 2f + arc;
            float along;
            if (ax > straight && ay > straight)
                along = straight + r * MathF.Atan2(ay - straight, ax - straight);
            else if (ax >= ay)
                along = ay;
            else
                along = straight + arc + (straight - ax);
            float period = length / MathF.Round(length / 5f);
            float phase = along / period;
            float offCenter = MathF.Abs(phase - MathF.Round(phase)) * period;
            return clamp01(0.5f - (offCenter - 1.5f) * s);
        }

        [MethodImpl(Fast)]
        private static void drawIcon(ref Pixel pixel, Stroke[] icon, Rgb color, float x, float y, float s, float opacity)
        {
            float line = float.MaxValue, fill = float.MaxValue;
            foreach (Stroke stroke in icon)
            {
                if (stroke.Filled)
                {
                    float signed = stroke.Signed(x, y);
                    fill = MathF.Min(fill, signed);
                    line = MathF.Min(line, MathF.Abs(signed));
                }
                else
                {
                    line = MathF.Min(line, stroke.Distance(x, y));
                }
            }
            float scale = IconScale * s;
            if (fill < float.MaxValue)
                pixel.Over(color, 0.25f * opacity * clamp01(0.5f - fill * scale));
            pixel.Over(color, opacity * clamp01(0.5f - (line * scale - IconStroke * s)));
        }
        private static float blurred(float distance, float sigma) => 1f / (1f + MathF.Exp(1.702f * distance / sigma));

        private static float clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        private readonly struct Rgb
        {
            public readonly float R, G, B;

            public Rgb(int hex)
            {
                R = hex >> 16 & 255;
                G = hex >> 8 & 255;
                B = hex & 255;
            }
        }
        private struct Pixel
        {
            private float r, g, b, a;

            public void Over(Rgb color, float alpha)
            {
                float keep = 1f - alpha;
                r = color.R * alpha + r * keep;
                g = color.G * alpha + g * keep;
                b = color.B * alpha + b * keep;
                a = alpha + a * keep;
            }

            public Color32 Result()
            {
                Color32 result = default;
                if (a > 0.001f)
                {
                    result.r = (byte)(r / a + 0.5f);
                    result.g = (byte)(g / a + 0.5f);
                    result.b = (byte)(b / a + 0.5f);
                    result.a = (byte)(MathF.Min(a, 1f) * 255f + 0.5f);
                }
                return result;
            }
        }
        private sealed class Stroke
        {
            private readonly float[] points;
            private readonly bool closed;
            public readonly bool Filled;

            public Stroke(bool closed, bool filled, params float[] points)
            {
                this.closed = closed;
                this.points = points;
                Filled = filled;
            }

            [MethodImpl(Fast)]
            public float Distance(float x, float y)
            {
                float best = float.MaxValue;
                int count = points.Length / 2, last = closed ? count : count - 1;
                for (int i = 0; i < last; i++)
                {
                    int j = (i + 1) % count;
                    float ax = points[i * 2], ay = points[i * 2 + 1];
                    float bx = points[j * 2] - ax, by = points[j * 2 + 1] - ay;
                    float px = x - ax, py = y - ay;
                    float length = bx * bx + by * by;
                    float t = length > 0f ? clamp01((px * bx + py * by) / length) : 0f;
                    px -= bx * t;
                    py -= by * t;
                    best = MathF.Min(best, px * px + py * py);
                }
                return MathF.Sqrt(best);
            }
            [MethodImpl(Fast)]
            public float Signed(float x, float y)
            {
                bool inside = false;
                int count = points.Length / 2;
                for (int i = 0, j = count - 1; i < count; j = i++)
                {
                    float iy = points[i * 2 + 1], jy = points[j * 2 + 1];
                    if (iy > y != jy > y
                        && x < (points[j * 2] - points[i * 2]) * (y - iy) / (jy - iy) + points[i * 2])
                        inside = !inside;
                }
                float distance = Distance(x, y);
                return inside ? -distance : distance;
            }
        }

        private static Stroke line(params float[] points) => new Stroke(false, false, points);

        private static Stroke area(params float[] points) => new Stroke(true, true, points);
        private static float[] arc(float cx, float cy, float rx, float ry, float from, float to)
        {
            int steps = Math.Max(4, (int)(MathF.Abs(to - from) / 20f));
            var points = new float[(steps + 1) * 2];
            for (int i = 0; i <= steps; i++)
            {
                float angle = (from + (to - from) * i / steps) * (MathF.PI / 180f);
                points[i * 2] = cx + rx * MathF.Cos(angle);
                points[i * 2 + 1] = cy + ry * MathF.Sin(angle);
            }
            return points;
        }

        private static Stroke circle(float cx, float cy, float radius, bool filled = false) =>
            new Stroke(true, filled, arc(cx, cy, radius, radius, 0f, 360f));

        private static Stroke box(float x, float y, float width, float height) =>
            new Stroke(true, false, x, y, x + width, y, x + width, y + height, x, y + height);
        private static readonly Dictionary<string, Stroke[]> icons = new Dictionary<string, Stroke[]>
        {
            ["zone"] = new[]
            {
                line(6f, 21f, 6f, 3.5f),
                area(6f, 4.5f, 17f, 4.5f, 14.5f, 8f, 17f, 11.5f, 6f, 11.5f),
            },
            ["plant"] = new[]
            {
                line(12f, 3f, 12f, 11.5f), line(8f, 8f, 12f, 12f, 16f, 8f),
                line(4f, 14.5f, 4f, 20f, 20f, 20f, 20f, 14.5f),
            },
            ["beacon"] = new[]
            {
                circle(12f, 7f, 2f), line(12f, 10.5f, 12f, 20f), line(8f, 20f, 16f, 20f),
                line(arc(11.885f, 7f, 6f, 6f, 135.6f, 224.4f)), line(arc(12.115f, 7f, 6f, 6f, -44.4f, 44.4f)),
            },
            ["flare"] = new[]
            {
                circle(12f, 12f, 3.2f, true),
                line(12f, 2.5f, 12f, 5.5f), line(12f, 18.5f, 12f, 21.5f),
                line(2.5f, 12f, 5.5f, 12f), line(18.5f, 12f, 21.5f, 12f),
                line(5.4f, 5.4f, 7.5f, 7.5f), line(16.5f, 16.5f, 18.6f, 18.6f),
                line(18.6f, 5.4f, 16.5f, 7.5f), line(7.5f, 16.5f, 5.4f, 18.6f),
            },
            ["item"] = new[]
            {
                box(3.5f, 7.5f, 17f, 12f), line(3.5f, 12.5f, 20.5f, 12.5f),
                line(9f, 7.5f, 9f, 6f), line(arc(12f, 6f, 3f, 3f, 180f, 360f)), line(15f, 6f, 15f, 7.5f),
            },
            ["exit"] = new[]
            {
                line(13f, 3.5f, 5.5f, 3.5f, 5.5f, 20.5f, 13f, 20.5f),
                line(10.5f, 12f, 19.5f, 12f), line(16.5f, 8.5f, 20f, 12f, 16.5f, 15.5f),
            },
            ["extract"] = new[]
            {
                line(5.5f, 6f, 11.5f, 12f, 5.5f, 18f), line(12.5f, 6f, 18.5f, 12f, 12.5f, 18f),
            },
            ["airdrop"] = new[]
            {
                area(arc(12f, 10f, 8.5f, 6.5f, 180f, 360f)),
                line(3.5f, 10f, 9.5f, 16.5f), line(20.5f, 10f, 14.5f, 16.5f), line(12f, 10f, 12f, 16.5f),
                box(9f, 16.5f, 6f, 4.5f),
            },
            ["btr"] = new[]
            {
                area(2.5f, 15.5f, 21.5f, 15.5f, 19.9f, 11.3f, 15.2f, 11.3f, 14.3f, 9f, 9.7f, 9f, 8.8f, 11.3f, 4.1f, 11.3f),
                line(14.3f, 9f, 20.5f, 9f),
                circle(6.5f, 18.6f, 1.7f), circle(12f, 18.6f, 1.7f), circle(17.5f, 18.6f, 1.7f),
            },
        };

        private static Stroke[] iconOf(string kind) => icons.TryGetValue(kind, out Stroke[] icon) ? icon : icons["zone"];
    }
}

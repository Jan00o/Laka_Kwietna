using System.Collections.Generic;
using LakaKwietna.Client.Board;
using LakaKwietna.Core.Content;
using LakaKwietna.Core.Domain;
using UnityEngine;

namespace LakaKwietna.Client.Game
{
    public static class Ui
    {
        public static readonly Color Background = Hex("#F3F0E7");
        public static readonly Color Green = Hex("#56744C");
        public static readonly Color GreenDark = Hex("#2F4A2A");
        public static readonly Color GreenLight = Hex("#E7EFE2");
        public static readonly Color Border = Hex("#C9C3B5");
        public static readonly Color Text = Hex("#2B2B2B");
        public static readonly Color Muted = Hex("#77746C");
        public static readonly Color Error = Hex("#B3261E");
        public static readonly Color Ok = Hex("#4CAF50");
        public static readonly Color Warning = Hex("#E0A020");

        private static readonly Dictionary<string, GUIStyle> Cache = new Dictionary<string, GUIStyle>();
        private static Font _font;

        public static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.7f, 3f);

        public static GUIStyle Panel => Get("panel", () => Box(Color.white, Border, 10));

        public static GUIStyle Frame => Get("frame", () => Box(new Color(1f, 1f, 1f, 0f), Border, 10));

        public static GUIStyle Bar => Get("bar", () => Box(Green, Green, 0));

        public static GUIStyle Row => Get("row", () =>
        {
            var style = Box(Hex("#F6F4EE"), Hex("#E2DDD2"), 6);
            style.hover.background = Rounded(GreenLight, Hex("#E2DDD2"), 6);
            style.alignment = TextAnchor.MiddleLeft;
            style.padding = new RectOffset(12, 10, 4, 4);
            style.fontSize = 15;
            style.normal.textColor = Text;
            style.hover.textColor = Text;
            style.richText = true;
            return style;
        });

        public static GUIStyle RowSelected => Get("rowSelected", () =>
        {
            var style = new GUIStyle(Row);
            style.normal.background = Rounded(GreenLight, Green, 6, 2);
            style.hover.background = style.normal.background;
            return style;
        });

        public static GUIStyle Primary => Get("primary", () => Button(Green, Color.white, Green, Hex("#4A6741")));

        public static GUIStyle Secondary => Get("secondary", () => Button(Color.white, Green, Green, GreenLight));

        public static GUIStyle Small => Get("small", () =>
        {
            var style = Button(Color.white, Green, Hex("#B9C7B2"), GreenLight);
            style.fontSize = 13;
            style.fontStyle = FontStyle.Normal;
            return style;
        });

        public static GUIStyle Field => Get("field", () =>
        {
            var style = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 17,
                padding = new RectOffset(10, 10, 6, 6),
                alignment = TextAnchor.MiddleLeft,
            };
            style.normal.background = Rounded(Color.white, Border, 6);
            style.hover.background = style.normal.background;
            style.focused.background = Rounded(Color.white, Green, 6, 2);
            style.normal.textColor = Text;
            style.hover.textColor = Text;
            style.focused.textColor = Text;
            ApplyFont(style);
            return style;
        });

        public static GUIStyle Title => Get("title", () => Label(28, Hex("#2F4A2A"), FontStyle.Bold, TextAnchor.MiddleCenter));

        public static GUIStyle Header => Get("header", () => Label(17, Text, FontStyle.Bold));

        public static GUIStyle Body => Get("body", () => Label(15, Text));

        public static GUIStyle BodyCenter => Get("bodyCenter", () => Label(15, Text, FontStyle.Normal, TextAnchor.MiddleCenter));

        public static GUIStyle MutedText => Get("muted", () => Label(13, Muted));

        public static GUIStyle MutedCenter => Get("mutedCenter", () => Label(13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter));

        public static GUIStyle MutedRight => Get("mutedRight", () => Label(13, Muted, FontStyle.Normal, TextAnchor.MiddleRight));

        public static GUIStyle BarText => Get("barText", () => Label(16, Color.white, FontStyle.Bold));

        public static GUIStyle BarCenter => Get("barCenter", () => Label(15, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter));

        public static GUIStyle BarRight => Get("barRight", () => Label(14, Color.white, FontStyle.Normal, TextAnchor.MiddleRight));

        public static GUIStyle Code => Get("code", () => Label(46, Hex("#2F4A2A"), FontStyle.Bold, TextAnchor.MiddleCenter));

        public static GUIStyle Aligned(GUIStyle style, TextAnchor anchor)
        {
            if (style.alignment == anchor)
            {
                return style;
            }

            var key = (style, anchor);
            if (!AlignedCopies.TryGetValue(key, out var copy))
            {
                copy = new GUIStyle(style) { alignment = anchor };
                AlignedCopies[key] = copy;
            }

            return copy;
        }

        private static readonly Dictionary<(GUIStyle, TextAnchor), GUIStyle> AlignedCopies = new Dictionary<(GUIStyle, TextAnchor), GUIStyle>();

        // ---------- rysowanie ----------

        public static void HexShape(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, HexSprites.Hex.texture, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        public static void InsectToken(Rect rect, InsectType insect, float alpha = 1f)
        {
            HexShape(Grow(rect, 1.12f), WithAlpha(BoardPalette.TokenBorder, alpha));
            HexShape(rect, WithAlpha(BoardPalette.Insect(insect), alpha));
            Icon(Grow(rect, 0.72f), insect, alpha);
        }

        public static void FlowerTile(Rect rect, TileKind tile)
        {
            HexShape(rect, BoardPalette.Flower(tile.Color));
            HexShape(Grow(rect, 0.58f), BoardPalette.FlowerPale(tile.Color));
            Icon(Grow(rect, 0.44f), tile.Symbol);
        }

        public static void GoalChip(Rect rect, GoalTarget target)
        {
            if (target.Flower is FlowerColor flower)
            {
                HexShape(rect, BoardPalette.Flower(flower));
            }
            else if (target.Insect is InsectType insect)
            {
                InsectToken(Grow(rect, 0.9f), insect);
            }
        }

        public static void PersonalGoalShape(Rect rect, PersonalGoalDefinition goal)
        {
            if (goal.Cells.Count == 0)
            {
                return;
            }

            var points = new List<Vector2>();
            foreach (var cell in goal.Cells)
            {
                var p = HexLayout.ToWorld(new HexCoord(cell.Q, cell.R), 1f);
                points.Add(new Vector2(p.x, -p.y));
            }

            var min = points[0];
            var max = points[0];
            foreach (var p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            // Promień heksa w pikselach: kształt z marginesem jednego heksa mieści się w prostokącie.
            var width = max.x - min.x + Mathf.Sqrt(3f);
            var height = max.y - min.y + 2f;
            var size = Mathf.Min(rect.width / width, rect.height / height);
            var center = (min + max) / 2f;
            for (var i = 0; i < goal.Cells.Count; i++)
            {
                var cell = goal.Cells[i];
                var at = rect.center + ((points[i] - center) * size);
                var hexRect = new Rect(at.x - size, at.y - size, size * 2f, size * 2f);
                if (cell.Flower is FlowerColor flower)
                {
                    HexShape(Grow(hexRect, 0.96f), BoardPalette.Flower(flower));
                    if (cell.Insect is InsectType onFlower)
                    {
                        InsectToken(Grow(hexRect, 0.55f), onFlower);
                    }
                }
                else if (cell.Insect is InsectType insect)
                {
                    // Owad na kwiecie dowolnego koloru ze swoim symbolem (R31): szary kwiat, na nim owad.
                    HexShape(Grow(hexRect, 0.96f), Border);
                    InsectToken(Grow(hexRect, 0.55f), insect);
                }
            }
        }

        public static void Dot(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Circle, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        public static Rect Grow(Rect rect, float factor)
        {
            var size = rect.size * factor;
            return new Rect(rect.center - (size / 2f), size);
        }

        public static string Colored(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        // ---------- tekstury i style ----------

        private static Texture2D _circle;

        private static Texture2D Circle => _circle != null ? _circle : _circle = Rounded(Color.white, Color.white, 15, 0, 32);

        private static void Icon(Rect rect, InsectType insect, float alpha = 1f)
        {
            var icon = HexSprites.InsectIcon(insect);
            if (icon == null)
            {
                return;
            }

            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, icon.texture, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        private static GUIStyle Get(string key, System.Func<GUIStyle> create)
        {
            // Styl z teksturą tworzy się od nowa, gdy tekstura zniknęła (np. przy zmianie sceny).
            if (!Cache.TryGetValue(key, out var style) || style == null || (Textured.Contains(key) && style.normal.background == null))
            {
                style = create();
                Cache[key] = style;
                if (style.normal.background != null)
                {
                    Textured.Add(key);
                }
            }

            return style;
        }

        private static readonly HashSet<string> Textured = new HashSet<string>();

        private static GUIStyle Box(Color fill, Color border, int radius)
        {
            var style = new GUIStyle
            {
                border = new RectOffset(radius + 2, radius + 2, radius + 2, radius + 2),
                padding = new RectOffset(14, 14, 10, 10),
            };
            style.normal.background = Rounded(fill, border, radius);
            ApplyFont(style);
            return style;
        }

        private static GUIStyle Button(Color fill, Color text, Color border, Color hover)
        {
            var style = new GUIStyle
            {
                border = new RectOffset(10, 10, 10, 10),
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(10, 10, 4, 4),
                richText = true,
            };
            style.normal.background = Rounded(fill, border, 8, 2);
            style.hover.background = Rounded(hover, border, 8, 2);
            style.active.background = Rounded(Color.Lerp(hover, Color.black, 0.08f), border, 8, 2);
            style.normal.textColor = text;
            style.hover.textColor = text;
            style.active.textColor = text;
            ApplyFont(style);
            return style;
        }

        private static GUIStyle Label(int size, Color color, FontStyle fontStyle = FontStyle.Normal, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var style = new GUIStyle
            {
                fontSize = size,
                fontStyle = fontStyle,
                alignment = anchor,
                wordWrap = true,
                richText = true,
            };
            style.normal.textColor = color;
            ApplyFont(style);
            return style;
        }

        private static void ApplyFont(GUIStyle style)
        {
            if (_font == null && GUI.skin != null)
            {
                _font = GUI.skin.font;
            }

            style.font = _font;
        }

        private static Texture2D Rounded(Color fill, Color border, int radius, int borderWidth = 1, int size = 0)
        {
            size = size > 0 ? size : (radius * 2) + 8;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color[size * size];
            var half = size / 2f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    // Odległość od krawędzi prostokąta z zaokrąglonymi rogami (ujemna wewnątrz).
                    var px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    var py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    var outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                    var coverage = Mathf.Clamp01(0.5f - outside);
                    var inBorder = Mathf.Clamp01(outside + borderWidth + 0.5f);
                    var color = borderWidth > 0 ? Color.Lerp(fill, border, inBorder) : fill;
                    color.a *= coverage;
                    pixels[(y * size) + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString(html, out var color);
            return color;
        }
    }
}

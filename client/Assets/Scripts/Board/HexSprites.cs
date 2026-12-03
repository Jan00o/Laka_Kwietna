using System.Collections.Generic;
using LakaKwietna.Core.Domain;
using UnityEngine;

namespace LakaKwietna.Client.Board
{
    public static class HexSprites
    {
        private const int TextureSize = 128;
        private const float PixelsPerUnit = TextureSize / 2f;
        private const int Samples = 4;
        private const string IconFolder = "Insects/";

        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        // Porównanie z null przez operator Unity wykrywa też obiekty zniszczone przy zmianie sceny.
        private static Sprite _hex;
        private static Sprite _hexOutline;
        private static Sprite _square;
        private static readonly Dictionary<InsectType, Sprite> _icons = new Dictionary<InsectType, Sprite>();

        public static Sprite Hex => _hex != null ? _hex : _hex = Create("Heks", (x, y) => InsideHex(x, y, 1f));

        public static Sprite HexOutline => _hexOutline != null ? _hexOutline : _hexOutline = Create("Obwódka heksa", (x, y) =>
            InsideHex(x, y, 1f) && !InsideHex(x, y, 0.84f));

        public static Sprite Square => _square != null ? _square : _square = Create("Kwadrat", (x, y) => true);

        public static Sprite InsectIcon(InsectType insect)
        {
            if (_icons.TryGetValue(insect, out var icon) && icon != null)
            {
                return icon;
            }

            icon = LoadIcon(IconFile(insect));
            _icons[insect] = icon;
            return icon;
        }

        private static string IconFile(InsectType insect) => insect switch
        {
            InsectType.Bee => "bee",
            InsectType.Beetle => "beetle",
            _ => "butterfly",
        };

        // Plik jest zwykłą teksturą (bez ustawień Sprite w imporcie), więc sprite powstaje tutaj.
        private static Sprite LoadIcon(string file)
        {
            var texture = Resources.Load<Texture2D>(IconFolder + file);
            if (texture == null)
            {
                Debug.LogError($"Brak ikony owada: Assets/Resources/{IconFolder}{file}.png");
                return null;
            }

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width / 2f);
            sprite.name = file;
            return sprite;
        }

        private static bool InsideHex(float x, float y, float radius) =>
            Mathf.Abs(x) <= Sqrt3 / 2f * radius && (Mathf.Abs(x) / 2f) + (Mathf.Abs(y) * Sqrt3 / 2f) <= Sqrt3 / 2f * radius;

        // Rysuje biały kształt z wygładzonymi krawędziami: każdy piksel jest próbkowany w kilku punktach.
        private static Sprite Create(string name, System.Func<float, float, bool> inside)
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[TextureSize * TextureSize];
            for (var py = 0; py < TextureSize; py++)
            {
                for (var px = 0; px < TextureSize; px++)
                {
                    var hits = 0;
                    for (var sy = 0; sy < Samples; sy++)
                    {
                        for (var sx = 0; sx < Samples; sx++)
                        {
                            var x = ((px + ((sx + 0.5f) / Samples)) / PixelsPerUnit) - 1f;
                            var y = ((py + ((sy + 0.5f) / Samples)) / PixelsPerUnit) - 1f;
                            if (inside(x, y))
                            {
                                hits++;
                            }
                        }
                    }

                    var alpha = (byte)(255 * hits / (Samples * Samples));
                    pixels[(py * TextureSize) + px] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            sprite.name = name;
            return sprite;
        }
    }
}

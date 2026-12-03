using LakaKwietna.Core.Domain;
using UnityEngine;

namespace LakaKwietna.Client.Board
{
    public static class BoardPalette
    {
        public static readonly Color Background = Hex("#F4F1E8");
        public static readonly Color Allowed = Hex("#5A7D4E", 0.28f);
        public static readonly Color AllowedFlower = Hex("#2E7D32");
        public static readonly Color Hover = Hex("#C0392B", 0.85f);
        public static readonly Color Selected = Hex("#2F4A2A");

        public static readonly Color TokenBorder = Hex("#2B2B2B");

        public static readonly Color ShopPanel = Hex("#FFFFFF");

        public static readonly Color EmptySlot = Hex("#9A968C", 0.6f);

        public const float UnaffordableAlpha = 0.3f;

        private const float PaleAmount = 0.7f;

        public static Color Flower(FlowerColor color) => color switch
        {
            FlowerColor.Yellow => Hex("#E8C33A"),
            FlowerColor.Blue => Hex("#7C86C9"),
            _ => Hex("#D99AB6"),
        };

        public static Color Insect(InsectType insect) => insect switch
        {
            InsectType.Bee => Hex("#F5C518"),
            InsectType.Beetle => Hex("#5DAA5A"),
            _ => Hex("#F07FB2"),
        };

        public static Color FlowerPale(FlowerColor color) => Color.Lerp(Flower(color), Color.white, PaleAmount);

        public static string Name(FlowerColor color) => color switch
        {
            FlowerColor.Yellow => "żółty",
            FlowerColor.Blue => "niebieski",
            _ => "różowy",
        };

        public static string Name(InsectType insect) => insect switch
        {
            InsectType.Bee => "pszczoła",
            InsectType.Beetle => "żuk",
            _ => "motyl",
        };

        private static Color Hex(string html, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(html, out var color);
            color.a = alpha;
            return color;
        }
    }
}

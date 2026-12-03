using LakaKwietna.Core.Domain;
using UnityEngine;

namespace LakaKwietna.Client.Board
{
    public static class HexLayout
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        public static Vector2 ToWorld(HexCoord hex, float size) =>
            new Vector2(size * Sqrt3 * (hex.Q + (hex.R / 2f)), -size * 1.5f * hex.R);

        public static HexCoord FromWorld(Vector2 point, float size)
        {
            var q = ((Sqrt3 / 3f * point.x) + (point.y / 3f)) / size;
            var r = (-2f / 3f * point.y) / size;
            return Round(q, r);
        }

        // Zaokrąglenie w układzie sześciennym: poprawia się współrzędną z największym błędem,
        // żeby zachować warunek q + r + s = 0.
        private static HexCoord Round(float q, float r)
        {
            var s = -q - r;
            var rq = Mathf.Round(q);
            var rr = Mathf.Round(r);
            var rs = Mathf.Round(s);

            var dq = Mathf.Abs(rq - q);
            var dr = Mathf.Abs(rr - r);
            var ds = Mathf.Abs(rs - s);

            if (dq > dr && dq > ds)
            {
                rq = -rr - rs;
            }
            else if (dr > ds)
            {
                rr = -rq - rs;
            }

            return new HexCoord((int)rq, (int)rr);
        }
    }
}

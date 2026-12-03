using System;
using System.Collections.Generic;

namespace LakaKwietna.Core.Domain
{
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        // Ta sama kolejność kierunków co HEX_DIRECTIONS w prototypie:
        // wschód, północny wschód, północny zachód, zachód, południowy zachód, południowy wschód.
        private static readonly HexCoord[] DirectionVectors =
        {
            new HexCoord(1, 0), new HexCoord(1, -1), new HexCoord(0, -1),
            new HexCoord(-1, 0), new HexCoord(-1, 1), new HexCoord(0, 1),
        };

        public HexCoord(int q, int r)
        {
            Q = q;
            R = r;
        }

        public static HexCoord Zero => default;

        public static IReadOnlyList<HexCoord> Directions => DirectionVectors;

        public int Q { get; }

        public int R { get; }

        public int S => -Q - R;

        public int Length => Math.Max(Math.Abs(Q), Math.Max(Math.Abs(R), Math.Abs(S)));

        public HexCoord Neighbor(int direction) => this + DirectionVectors[((direction % 6) + 6) % 6];

        public IEnumerable<HexCoord> Neighbors()
        {
            foreach (var direction in DirectionVectors)
            {
                yield return this + direction;
            }
        }

        public int DistanceTo(HexCoord other) => (this - other).Length;

        public bool IsNeighborOf(HexCoord other) => DistanceTo(other) == 1;

        public HexCoord RotateClockwise() => new HexCoord(-R, -S);

        public HexCoord RotateCounterClockwise() => new HexCoord(-S, -Q);

        public bool Equals(HexCoord other) => Q == other.Q && R == other.R;

        public override bool Equals(object? obj) => obj is HexCoord other && Equals(other);

        public override int GetHashCode() => (Q * 397) ^ R;

        public override string ToString() => $"({Q}, {R})";

        public static HexCoord operator +(HexCoord left, HexCoord right) => new HexCoord(left.Q + right.Q, left.R + right.R);

        public static HexCoord operator -(HexCoord left, HexCoord right) => new HexCoord(left.Q - right.Q, left.R - right.R);

        public static HexCoord operator *(HexCoord vector, int factor) => new HexCoord(vector.Q * factor, vector.R * factor);

        public static bool operator ==(HexCoord left, HexCoord right) => left.Equals(right);

        public static bool operator !=(HexCoord left, HexCoord right) => !left.Equals(right);
    }
}

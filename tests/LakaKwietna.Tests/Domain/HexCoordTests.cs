using LakaKwietna.Core.Domain;
using static LakaKwietna.Tests.TestData;

namespace LakaKwietna.Tests.Domain;

public class HexCoordTests
{
    [Fact]
    public void DirectionsHaveTheSameOrderAsThePrototype()
    {
        HexCoord[] expected = [H(1, 0), H(1, -1), H(0, -1), H(-1, 0), H(-1, 1), H(0, 1)];

        Assert.Equal(expected, HexCoord.Directions);
    }

    [Fact]
    public void NeighborsAreSixDistinctFieldsAtDistanceOne()
    {
        var center = H(2, -3);

        var neighbors = center.Neighbors().ToList();

        Assert.Equal(6, neighbors.Distinct().Count());
        Assert.All(neighbors, n => Assert.Equal(1, center.DistanceTo(n)));
        Assert.All(neighbors, n => Assert.True(n.IsNeighborOf(center)));
    }

    [Theory]
    [InlineData(0, 0, 2, -1, 2)]
    [InlineData(-3, 1, 2, -2, 5)]
    [InlineData(1, 1, 1, 1, 0)]
    public void DistanceCountsStepsBetweenFields(int q1, int r1, int q2, int r2, int expected)
    {
        Assert.Equal(expected, H(q1, r1).DistanceTo(H(q2, r2)));
        Assert.Equal(expected, H(q2, r2).DistanceTo(H(q1, r1)));
    }

    [Theory]
    [InlineData(12, 0, 12)]
    [InlineData(7, -12, 12)]
    [InlineData(13, -1, 13)]
    [InlineData(-6, 6, 6)]
    public void LengthIsTheDistanceFromTheCenter(int q, int r, int expected)
    {
        Assert.Equal(expected, H(q, r).Length);
    }

    [Fact]
    public void RotationTurnsEastIntoSouthEast()
    {
        Assert.Equal(H(0, 1), H(1, 0).RotateClockwise());
        Assert.Equal(H(1, -1), H(1, 0).RotateCounterClockwise());
    }

    [Fact]
    public void SixRotationsReturnToTheStartAndPreserveLength()
    {
        var start = H(3, -1);
        var current = start;

        for (var i = 0; i < 6; i++)
        {
            current = current.RotateClockwise();
            Assert.Equal(start.Length, current.Length);
        }

        Assert.Equal(start, current);
        Assert.Equal(start, start.RotateClockwise().RotateCounterClockwise());
    }

    [Fact]
    public void VectorArithmeticWorksOnBothCoordinates()
    {
        Assert.Equal(H(3, -1), H(1, 0) + H(2, -1));
        Assert.Equal(H(-1, 1), H(1, 0) - H(2, -1));
        Assert.Equal(H(3, -3), H(1, -1) * 3);
        Assert.Equal(H(0, 1), H(0, 0).Neighbor(5));
        Assert.Equal(H(1, 0), H(0, 0).Neighbor(-6));
    }
}

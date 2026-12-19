using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Story 034: the routes the rival vans drive follow the city's streets. The grid is the game's: 4 by 4 blocks, one street
/// every 121 m, 16 m wide, so the centre lines stand at 8, 129, 250, 371 and 492 m.
/// </summary>
public class StreetGridTests
{
    private static StreetGrid Grid() => new StreetGrid(4, 4, 121f, 16f);

    private static void AssertFollowsTheStreets(StreetGrid grid, List<Vector2> way)
    {
        for (int i = 1; i < way.Count; i++)
        {
            Vector2 d = way[i] - way[i - 1];
            Assert.Greater(d.magnitude, 0.001f, "no two equal points in a row");
            Assert.IsTrue(Mathf.Abs(d.x) < 0.001f || Mathf.Abs(d.y) < 0.001f, "each stretch runs along a street: " + way[i - 1] + " to " + way[i]);
        }
        for (int i = 1; i < way.Count - 1; i++)
        {
            Vector2 p = way[i];
            Assert.AreEqual(0f, Mathf.Repeat(p.x - 8f, 121f), 0.001f, "a turn is at a crossing");
            Assert.AreEqual(0f, Mathf.Repeat(p.y - 8f, 121f), 0.001f, "a turn is at a crossing");
        }
    }

    [Test]
    public void Route_AlongOneStreet_IsStraight()
    {
        List<Vector2> way = Grid().Route(new Vector2(8f, 50f), new Vector2(8f, 300f));
        CollectionAssert.AreEqual(new[] { new Vector2(8f, 50f), new Vector2(8f, 300f) }, way);
    }

    [Test]
    public void Route_ToACrossStreet_IsAsShortAsTheBlocksAllow()
    {
        StreetGrid grid = Grid();
        List<Vector2> way = grid.Route(new Vector2(8f, 50f), new Vector2(200f, 250f));
        Assert.AreEqual(new Vector2(8f, 50f), way[0]);
        Assert.AreEqual(new Vector2(200f, 250f), way[way.Count - 1]);
        Assert.AreEqual(192f + 200f, StreetGrid.Length(way), 0.01f);
        AssertFollowsTheStreets(grid, way);
    }

    [Test]
    public void Route_BetweenParallelStreets_GoesRoundByTheNearerCrossStreet()
    {
        StreetGrid grid = Grid();
        List<Vector2> way = grid.Route(new Vector2(50f, 8f), new Vector2(60f, 129f));
        // Back to x = 8 (42 m), up a block (121 m), on to x = 60 (52 m); round by x = 129 would be 269 m
        Assert.AreEqual(215f, StreetGrid.Length(way), 0.01f);
        CollectionAssert.AreEqual(new[] { new Vector2(50f, 8f), new Vector2(8f, 8f), new Vector2(8f, 129f), new Vector2(60f, 129f) }, way);
    }

    [Test]
    public void Route_FromOffTheStreet_StartsOnTheNearestCentreLine()
    {
        StreetGrid grid = Grid();
        List<Vector2> way = grid.Route(new Vector2(11f, 70f), new Vector2(250f, 90f));
        Assert.AreEqual(new Vector2(8f, 70f), way[0]);
        Assert.AreEqual(new Vector2(250f, 90f), way[way.Count - 1]);
        AssertFollowsTheStreets(grid, way);
    }

    [Test]
    public void DistancesFrom_CountTheWayAlongTheStreets()
    {
        StreetGrid grid = Grid();
        float[] distance = grid.DistancesFrom(new Vector2(8f, 50f));
        Assert.AreEqual(25, distance.Length);
        Assert.AreEqual(42f, distance[0], 0.01f);                       // the crossing at (8, 8)
        Assert.AreEqual(79f, distance[5], 0.01f);                       // (8, 129)
        Assert.AreEqual(484f + 442f, distance[24], 0.01f);              // the far corner (492, 492)
        Assert.AreEqual(new Vector2(492f, 492f), grid.Node(24));
    }

    [Test]
    public void OffsetRight_MovesTheWayIntoTheRightLane_AndMeetsAtTheCorner()
    {
        List<Vector2> lane = StreetGrid.OffsetRight(new[] { new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(10f, 10f) }, 2f);
        // Up +z the right is +x; along +x the right is -z
        Assert.AreEqual(new Vector2(2f, 0f), lane[0]);
        Assert.AreEqual(new Vector2(2f, 8f), lane[1]);
        Assert.AreEqual(new Vector2(10f, 8f), lane[2]);
    }

    [Test]
    public void OffsetRight_OnAStraightWay_MovesEveryPointTheSame()
    {
        List<Vector2> lane = StreetGrid.OffsetRight(new[] { new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(0f, 30f) }, 4f);
        CollectionAssert.AreEqual(new[] { new Vector2(4f, 0f), new Vector2(4f, 10f), new Vector2(4f, 30f) }, lane);
    }

    [Test]
    public void MoveAlong_StaysOnTheStreet_AndSaysWhenItWasHeldBack()
    {
        StreetGrid grid = Grid();
        Assert.AreEqual(new Vector2(8f, 150f), grid.MoveAlong(new Vector2(8f, 50f), true, 100f, out bool fits));
        Assert.IsTrue(fits);
        Assert.AreEqual(new Vector2(8f, 8f), grid.MoveAlong(new Vector2(8f, 50f), true, -100f, out fits));
        Assert.IsFalse(fits);
        Assert.AreEqual(new Vector2(492f, 250f), grid.MoveAlong(new Vector2(400f, 250f), false, 200f, out fits));
        Assert.IsFalse(fits);
    }

    [Test]
    public void BeyondEnd_GoesOnInTheLastDirection_ButNotOffTheStreets()
    {
        StreetGrid grid = Grid();
        Assert.AreEqual(new Vector2(8f, 330f), grid.BeyondEnd(new[] { new Vector2(8f, 100f), new Vector2(8f, 300f) }, 30f));
        Assert.AreEqual(new Vector2(8f, 492f), grid.BeyondEnd(new[] { new Vector2(8f, 400f), new Vector2(8f, 480f) }, 30f));
    }

    [Test]
    public void CityPath_HoldsItsEnds_AndSkipsRepeatedPoints()
    {
        CityPath path = new CityPath(new[] { new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(10f, 10f) });
        Assert.AreEqual(20f, path.Length, 0.0001f);
        Assert.AreEqual(new Vector2(0f, 0f), path.ToWorld(-5f, 0f));
        Assert.AreEqual(new Vector2(10f, 10f), path.ToWorld(25f, 0f));
        Assert.AreEqual(new Vector2(5f, 10f), path.ToWorld(15f, 0f));
        Assert.AreEqual(new Vector2(1f, 5f), path.ToWorld(5f, 1f), "the offset is to the right of travel");
        Assert.AreEqual(new Vector2(1f, 0f), path.Direction(15f));
        path.ToRail(new Vector2(6f, 12f), out float s, out float offset);
        Assert.AreEqual(16f, s, 0.0001f);
        Assert.AreEqual(-2f, offset, 0.0001f);
    }
}

using System;
using System.Linq;
using NUnit.Framework;
using REPO_Active.Domain;

namespace REPO_Active.Tests
{
    [TestFixture]
    internal sealed class RoutePlannerTests
    {
        private sealed class Costs : IRouteCosts
        {
            internal Func<int, float> Start = i => Math.Abs(i);
            internal Func<int, float> Home = i => Math.Abs(i);
            internal Func<int, int, float> Edge = (a, b) => Math.Abs(a - b);
            internal int Calls;
            public float FromPlayer(int to) { Calls++; return Start(to); }
            public float Between(int from, int to) { Calls++; return Edge(from, to); }
            public float ToSpawn(int from) { Calls++; return Home(from); }
        }

        private static PointStatus Known(int id) => new PointStatus(id, true, false);
        private static PointStatus Done(int id) => new PointStatus(id, true, true);
        private static PointStatus Hidden(int id) => new PointStatus(id, false, false);
        private static int? Next(Costs costs, params PointStatus[] points) =>
            RoutePlanner.Next(points, costs, out _);

        [Test]
        public void NoTargetSingletonAndStableTies()
        {
            var costs = new Costs { Start = _ => 0, Home = _ => 0, Edge = (_, _) => 0 };
            Assert.That(Next(costs), Is.Null);
            Assert.That(Next(costs, Known(0)), Is.EqualTo(0));
            Assert.That(Next(costs, Known(0), Known(-8)), Is.EqualTo(-8));
            Assert.That(Next(costs, Known(-8), Known(0)), Is.EqualTo(-8));
            costs.Start = i => Math.Abs(i);
            Assert.That(Next(costs, Known(-8), Known(0)), Is.EqualTo(0));
            Assert.That(Next(costs, Known(0), Hidden(-8)), Is.EqualTo(0));
        }

        [Test]
        public void EveryCompletionMovesTheReservationAndOnlyDiscoveredPointsCanOpen()
        {
            var c = new Costs();
            Assert.That(Next(c, Known(1), Hidden(2)), Is.Null);
            Assert.That(Next(c, Hidden(1), Known(2)), Is.EqualTo(2));
            Assert.That(Next(c, Done(1), Known(2), Hidden(3)), Is.Null);
            Assert.That(Next(c, Done(1), Known(2), Known(3), Hidden(4)), Is.EqualTo(3));
            Assert.That(Next(c, Done(1), Done(2), Known(3), Known(4)), Is.EqualTo(4));
            Assert.That(Next(c, Done(1), Done(2), Known(3), Done(4)), Is.EqualTo(3));
            Assert.That(Next(c, Done(1), Hidden(2), Done(3)), Is.Null);
        }

        [Test]
        public void ReturnDistanceUsesTheDirectionTowardsHome()
        {
            var c = new Costs { Home = id => id == 2 ? 1 : 100 };
            Assert.That(Next(c, Known(1), Known(2)), Is.EqualTo(1));
        }

        [Test]
        public void MissingPathsCannotSilentlyReleaseTheNearestPoint()
        {
            var c = new Costs { Home = i => i == 3 ? float.NaN : i };
            var points = new[] { Known(1), Known(2), Known(3) };
            Assert.That(RoutePlanner.Next(points, c, out var status), Is.Null);
            Assert.That(status, Is.EqualTo(RouteStatus.NoPath));
            c.Home = i => i == 3 ? float.PositiveInfinity : i;
            c.Start = i => i == 3 ? float.PositiveInfinity : i;
            Assert.That(Next(c, points), Is.Null, "A path from another station still reaches point 3.");
            c.Start = i => i;
            c.Home = i => i;
            c.Edge = (a, b) => b == 1 ? float.PositiveInfinity : 1;
            Assert.That(Next(c, points), Is.Null);
            c.Edge = (a, b) => a == 2 && b == 3 ? float.PositiveInfinity : 1;
            Assert.That(Next(c, points), Is.EqualTo(3));
            c.Start = id => id == 3 ? -1 : id;
            Assert.That(Next(c, points), Is.Null);
        }

        [Test]
        public void TravelQueriesAreQuadraticAtLimitAndLinearAboveIt()
        {
            int n = RoutePlanner.ExactLimit;
            var costs = new Costs();
            Assert.That(Next(costs, Enumerable.Range(1, n).Select(Known).ToArray()), Is.EqualTo(2));
            Assert.That(costs.Calls, Is.LessThanOrEqualTo(n * (n + 1)));
            costs.Calls = 0;
            var points = Enumerable.Range(1, 1000).Select(Known).ToArray();
            Assert.That(Next(costs, points), Is.EqualTo(2));
            Assert.That(costs.Calls, Is.LessThanOrEqualTo(2000));
            points[0] = Done(1);
            Assert.That(Next(costs, points), Is.EqualTo(3));
        }

        [Test]
        public void DirectedDiscoveredAndHiddenRoutesMatchAnIndependentExhaustiveSearch()
        {
            var rng = new Random(793);
            for (int n = 2; n <= 8; n++)
            for (int sample = 0; sample < 24; sample++)
            {
                var w = new int[n + 1, n + 1];
                for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n; j++)
                    w[i, j] = rng.Next(1, j == 0 ? 6 : 101);
                var costs = new Costs { Start = i => w[0, i], Home = i => w[i, 0], Edge = (i, j) => w[i, j] };
                var ids = Enumerable.Range(1, n).ToArray();
                var points = ids.Select(i => rng.Next(4) == 0 ? Hidden(i) : Known(i)).ToArray();
                int nearest = ids.Min(i => w[i, 0]);
                (int, int, int) best = (int.MaxValue, 0, 0);
                void Visit(int index, int pos, int cost)
                {
                    if (index == n)
                    {
                        if (w[pos, 0] != nearest || !points[ids[0] - 1].Discovered) return;
                        var result = (cost + w[pos, 0], w[0, ids[0]], ids[0]);
                        if (result.CompareTo(best) < 0) best = result;
                        return;
                    }
                    for (int i = index; i < n; i++)
                    {
                        (ids[i], ids[index]) = (ids[index], ids[i]);
                        Visit(index + 1, ids[index], cost + w[pos, ids[index]]);
                        (ids[i], ids[index]) = (ids[index], ids[i]);
                    }
                }
                Visit(0, 0, 0);
                int? expected = best.Item1 == int.MaxValue ? null : best.Item3;
                Assert.That(Next(costs, points.OrderBy(_ => rng.Next()).ToArray()), Is.EqualTo(expected),
                    $"n={n}, sample={sample}");
            }
        }
    }
}

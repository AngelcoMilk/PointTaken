using NUnit.Framework;
using REPO_Active.Domain;
using REPO_Active.Domain.Adaptive;

namespace REPO_Active.Tests.Adaptive
{
    [TestFixture]
    internal class PlannerTests
    {
        private static PointStatus Known(int id) => new PointStatus(id, true, false);
        private static readonly PointStatus[] Points = { Known(1), Known(2), Known(3) };
        private sealed class Costs : IRouteCosts
        {
            public float FromPlayer(int to) => 10;
            public float Between(int from, int to) => from == to ? 0 : 20;
            public float ToSpawn(int from) => from == 1 ? 2 : 25;
        }

        private static Location At(float second, float third, float first = 30) =>
            new Location { [1] = first, [2] = second, [3] = third };

        private static DeliveryFrame Frame(double t, Location position, params Load[] items)
        {
            var frame = new DeliveryFrame(7, 10000, t);
            frame.Players.Add(7, position);
            frame.Loads.AddRange(items);
            return frame;
        }

        private static PlanningDecision Step(AdaptivePlanner planner, DeliveryFrame frame, bool manual = false)
        {
            planner.Observe(Points, frame);
            return planner.Plan(new PlanningSnapshot(Points, new Costs()), new PlanningContext(frame.Time, manual));
        }

        private sealed class Prefer(int id) : IScoringModel
        {
            public double Evaluate(in CandidateFeatures c, in WeightProfile w) => c.Point == id ? 500 : 0;
        }

        [Test]
        public void ScoringIsReplaceableAndCannotOverrideHome()
        {
            var frame = Frame(0, At(10, 10));
            Assert.That(Step(new AdaptivePlanner(new Prefer(2)), frame, true).Target, Is.EqualTo(2));
            Assert.That(Step(new AdaptivePlanner(new Prefer(3)), frame, true).Target, Is.EqualTo(3));
            Assert.That(Step(new AdaptivePlanner(new Prefer(1)), frame, true).Target, Is.Not.EqualTo(1));
            Assert.That(Step(new AdaptivePlanner(), Frame(0, At(40, 30, 3)), true).Action, Is.EqualTo(PlanningAction.Wait));
        }

        [Test]
        public void ContinuousWeightsStayNormalizedAndRouteDominant()
        {
            for (int i = 0; i <= 100; i++)
            {
                double x = i / 100d;
                var w = WeightProfile.Blend(x, 1-x, x/2, x, .7, i%2 == 0);
                Assert.That(w.Route + w.Direction, Is.GreaterThanOrEqualTo(65 - 1e-8));
                Assert.That(w.Route + w.Direction + w.Cargo + w.Density + w.Intent + w.Rescue,
                    Is.EqualTo(100).Within(1e-8));
            }
            var early = WeightProfile.Blend(0, 0, 0, 0, 0, false);
            var late = WeightProfile.Blend(1, 1, 1, 1, 1, true);
            Assert.That(early.Density, Is.GreaterThan(late.Density));
            Assert.That(late.Rescue, Is.EqualTo(2));
            Assert.That(early.Rescue, Is.Zero);
        }

        [Test]
        public void ActualItemsAreCountedOnceAndUnpaidSurplusNeverTeleports()
        {
            var t = new DeliveryTracker();
            var a = new Load(4, 6200, At(2, 25), LoadKind.Cart, 7, 88);
            var b = new Load(5, 5200, At(2, 25), LoadKind.SmallCart, 7, 89);
            var other = new Load(6, 9000, At(25, 2), LoadKind.Cart, 7, 91);
            t.Observe(Points, Frame(0, At(2, 26), a, b, a, other));
            Assert.That(t.At(2).Delivered, Is.EqualTo(11400));
            Assert.That(t.At(3).Delivered, Is.EqualTo(9000));
            var bag = new Load(7, 1400, At(25, 2), LoadKind.MoneyBag, 7);
            t.Observe(Points, Frame(.5, At(26, 2), bag, bag, other));
            Assert.That(t.At(2).Delivered, Is.Zero);
            Assert.That(t.At(3).Delivered, Is.EqualTo(10400));
        }

        [Test]
        public void InsufficientNearbyItemDoesNotHideTheDistantCartAndReversalCancelsEta()
        {
            var tracker = new DeliveryTracker();
            for (int i = 0; i <= 2; i++)
            {
                float d = i == 1 ? 14 : 16;
                tracker.Observe(Points, Frame(i, At(2, 30),
                    new Load(1, 7000, At(2, 30), LoadKind.Cart, cart: 32),
                    new Load(2, 100, At(6-i, 40), LoadKind.Carried, 7),
                    new Load(3, 4000, At(d, 40), LoadKind.Cart, 7, 33)));
                if (i == 1) Assert.That(tracker.At(2).GapEta, Is.EqualTo(5.75).Within(.01));
            }
            Assert.That(tracker.At(2).GapEta, Is.EqualTo(double.PositiveInfinity));
        }

        [Test]
        public void AmbiguousCorridorDoesNotFundTwoStations()
        {
            int? dest = IntentAnalyzer.Destination(Points,
                new Load(4, 12000, At(70, 80), LoadKind.Carried, 7), At(72, 82), 1, out double speed);
            Assert.That(dest, Is.Null);
            Assert.That(speed, Is.Zero);
        }

        [Test]
        public void SeparateTeamsDoNotPayForWalkingBetweenEachOther()
        {
            var t = new DeliveryTracker();
            var f = Frame(1, At(2, 35), new Load(1, 11000, At(2, 35), LoadKind.Cart, 7, 21),
                new Load(2, 15000, At(35, 3), LoadKind.Cart, 8, 22));
            f.Players.Add(8, At(35, 3));
            t.Observe(Points, f);
            var costs = new Costs();
            var routes = new TeamRoutes(new RouteOptions(Points, costs), costs, t);
            Assert.That(routes.ByFirst[0], Is.EqualTo(double.PositiveInfinity));
            Assert.That(routes.ByFirst[1], Is.EqualTo(2+3+20+2));
            Assert.That(routes.ByFirst[2], Is.EqualTo(routes.ByFirst[1]));
        }

        [Test]
        public void RequestOnlySpendsBudgetOnCompletionAndExternalChangesRebase()
        {
            var budget = new DetourBudget();
            budget.Requested(PlanningDecision.Open(2, 5), 300);
            budget.Observe(Points);
            Assert.That(budget.Available(250), Is.EqualTo(8));
            var complete = new PointStatus(2, true, true);
            budget.Observe(new[] { Known(1), complete, Known(3) });
            budget.Observe(new[] { Known(1), complete, Known(3) });
            Assert.That(budget.Available(250), Is.EqualTo(3));
            budget.Observe(new[] { Known(1), complete, new PointStatus(3,true,true) });
            Assert.That(budget.Available(100), Is.EqualTo(5));
        }

        [Test]
        public void HeadingTowardLocalDeliveryWinsHotkeyEvenOutsideFiveMetres()
        {
            var plan = new AdaptivePlanner(new Prefer(3));
            Step(plan, Frame(1, At(10, 50), new Load(11, 100, At(10, 50), LoadKind.Carried, 7)));
            var result = Step(plan, Frame(2, At(8, 50), new Load(11, 100, At(8, 50), LoadKind.Carried, 7)), true);
            Assert.That(result.Target, Is.EqualTo(2));
        }

        [Test]
        public void HotkeyImmediatelyAfterAnObservationKeepsCarrierDirection()
        {
            var plan = new AdaptivePlanner(new Prefer(3));
            Step(plan, Frame(1, At(11, 50), new Load(11, 100, At(11, 50), LoadKind.Carried, 7)));
            Step(plan, Frame(2, At(8, 50), new Load(11, 100, At(8, 50), LoadKind.Carried, 7)));
            var result = Step(plan, Frame(2.01, At(8, 50), new Load(11, 100, At(8, 50), LoadKind.Carried, 7)), true);
            Assert.That(result.Target, Is.EqualTo(2));
        }

        [Test]
        public void ExplicitOverrideCannotSpendTheUnconfirmedAutomaticBudget()
        {
            var budget = new DetourBudget();
            budget.Requested(PlanningDecision.Open(2, 7), 300);
            budget.ManualRequest();
            budget.Observe(new[] { Known(1), new PointStatus(2,true,true), Known(3) });
            Assert.That(budget.Available(250), Is.EqualTo(8));
        }

        [Test]
        public void HeadApproachDefersButCannotStallForever()
        {
            var plan = new AdaptivePlanner();
            PlanningDecision result = default;
            for (int t=0; t<=7; t++)
            {
                var pos = At(t == 0 ? 5 : 1, 30);
                var frame = Frame(t, pos, new Load(10, 11000, pos, t == 0 ? LoadKind.Carried : LoadKind.Loose,
                    t == 0 ? 7 : (int?)null), new Load(20, 0, At(t == 0 ? 8 : 6, 30), LoadKind.Head, 7));
                result = Step(plan, frame);
                if (t < 7) Assert.That(result.Action, Is.EqualTo(PlanningAction.Wait));
            }
            Assert.That(result.Target, Is.EqualTo(2));
        }
    }
}

using System.Collections.Generic;

namespace REPO_Active.Domain
{
    internal readonly struct PlanningSnapshot
    {
        public readonly IReadOnlyList<PointStatus> Points;
        public readonly IRouteCosts Costs;

        public PlanningSnapshot(IReadOnlyList<PointStatus> points, IRouteCosts costs)
        {
            Points = points;
            Costs = costs;
        }
    }

    internal readonly struct PlanningContext
    {
        public readonly double Now;
        public readonly bool Manual;

        public PlanningContext(double now, bool manual)
        {
            Now = now;
            Manual = manual;
        }
    }

    internal enum PlanningAction { Wait, Activate, NoCandidate, NoPath, Unavailable }

    internal readonly struct PlanningDecision
    {
        public readonly PlanningAction Action;
        public readonly int Target;
        public readonly double ExtraDistance;

        public PlanningDecision(PlanningAction action)
        {
            Action = action;
            Target = default;
            ExtraDistance = 0;
        }

        public static PlanningDecision Open(int id, double extra = 0) => new PlanningDecision(id, extra);

        private PlanningDecision(int id, double extra)
        {
            Action = PlanningAction.Activate;
            Target = id;
            ExtraDistance = extra;
        }
    }

    internal interface IExtractionPlanner
    {
        PlanningDecision Plan(PlanningSnapshot map, PlanningContext context);
    }

    internal sealed class ClassicPlanner : IExtractionPlanner
    {
        public static readonly ClassicPlanner Instance = new ClassicPlanner();

        public PlanningDecision Plan(PlanningSnapshot map, PlanningContext context)
        {
            int? next = RoutePlanner.Next(map.Points, map.Costs, out RouteStatus status);
            if (next.HasValue) return PlanningDecision.Open(next.Value);
            return new PlanningDecision(status == RouteStatus.NoPath
                ? PlanningAction.NoPath : PlanningAction.NoCandidate);
        }
    }
}

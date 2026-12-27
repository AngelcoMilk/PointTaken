using System;
using System.Collections.Generic;

namespace REPO_Active.Domain.Adaptive
{
    // A recommendation consumes nothing. Debit only once the game actually completes our point.
    internal sealed class DetourBudget
    {
        private readonly HashSet<int> _completed = new HashSet<int>();
        private int? _requested;
        private double _pending;
        private double _remaining = double.PositiveInfinity;

        public double Available(double best) => Math.Min(_remaining, Math.Min(8, .05 * best));

        public void ManualRequest() => _requested = null;

        public void Requested(PlanningDecision plan, double best)
        {
            _requested = plan.Target;
            _pending = Math.Max(0, Available(best) - plan.ExtraDistance);
        }

        public void Observe(IReadOnlyList<PointStatus> points)
        {
            bool own = false, external = false;
            foreach (var point in points)
            {
                if (!point.Completed || !_completed.Add(point.Id)) continue;
                if (point.Id == _requested) own = true;
                else external = true;
            }
            if (!own && !external) return;
            // A teammate has changed the required itinerary. Rebase at the new positions.
            _remaining = external ? double.PositiveInfinity : _pending;
            _requested = null;
        }
    }
}

using System;
using System.Collections.Generic;
using static REPO_Active.Domain.Adaptive.WeightProfile;

namespace REPO_Active.Domain.Adaptive
{
    internal sealed class AdaptivePlanner : IExtractionPlanner
    {
        private readonly DeliveryTracker _delivery = new DeliveryTracker();
        private readonly DetourBudget _budget = new DetourBudget();
        private readonly IScoringModel _model;
        private int? _preferred;
        private double _minimum;

        public AdaptivePlanner(IScoringModel? model = null)
        {
            _model = model ?? new DynamicScoringModel();
        }

        public void Observe(IReadOnlyList<PointStatus> points, DeliveryFrame frame)
        {
            _budget.Observe(points);
            _delivery.Observe(points, frame);
        }

        public void Requested(PlanningDecision plan, bool manual)
        {
            if (manual) _budget.ManualRequest();
            else _budget.Requested(plan, _minimum);
        }

        public PlanningDecision Plan(PlanningSnapshot map, PlanningContext context)
        {
            var frame = _delivery.Frame;
            if (frame == null || frame.Goal <= 0 || frame.Players.Count == 0)
                return new PlanningDecision(PlanningAction.Unavailable);
            var options = new RouteOptions(map.Points, map.Costs);
            if (options.Status != RouteStatus.Ready)
                return new PlanningDecision(options.Status == RouteStatus.NoPath
                    ? PlanningAction.NoPath : PlanningAction.NoCandidate);

            if (context.Manual)
            {
                if (!frame.Players.TryGetValue(frame.LocalPlayer, out var local))
                    return new PlanningDecision(PlanningAction.Wait);
                int? chosen = LocalTarget(options, frame.LocalPlayer, local);
                if (chosen.HasValue)
                {
                    int i = chosen.Value;
                    // Do not silently redirect a local hotkey to a remote point if home is reserved.
                    return options.CanStart(i) ? PlanningDecision.Open(options.Points[i].Id)
                        : new PlanningDecision(PlanningAction.Wait);
                }
            }

            if (options.Points.Count > TeamRoutes.MaxPoints)
            {
                var classic = ClassicPlanner.Instance.Plan(map, context);
                if (classic.Action != PlanningAction.Activate || context.Manual || frame.ConfirmedShortage ||
                    ActivationPolicy.CanActivate(_delivery.At(classic.Target), context.Now)) return classic;
                return new PlanningDecision(PlanningAction.Wait);
            }

            var routes = new TeamRoutes(options, map.Costs, _delivery);
            _minimum = routes.Minimum;
            if (double.IsPositiveInfinity(_minimum)) return new PlanningDecision(PlanningAction.NoPath);
            double budget = _budget.Available(_minimum);
            double oldest = 0, soonestCost = double.PositiveInfinity;
            var choices = new List<Choice>();
            for (int i = 0; i < options.Points.Count; i++)
            {
                double extra = routes.ByFirst[i] - _minimum;
                if (double.IsInfinity(extra) || !context.Manual && extra > budget + .0001) continue;
                int point = options.Points[i].Id;
                var zone = _delivery.At(point);
                bool ready = ActivationPolicy.CanActivate(zone, context.Now);
                if (!context.Manual && !frame.ConfirmedShortage && !ready)
                {
                    if (zone.GapEta > 0 && zone.GapEta <= ActivationPolicy.SupplySeconds)
                        soonestCost = Math.Min(soonestCost, extra);
                    continue;
                }

                double age = ready ? Math.Max(0, context.Now - zone.ReadySince) : 0;
                oldest = Math.Max(oldest, age);
                double score = Evaluate(map, options, i, extra, age, frame, zone);
                if (double.IsNaN(score) || double.IsInfinity(score))
                    throw new InvalidOperationException("The experimental scoring model returned an invalid score.");
                choices.Add(new Choice(point, score, extra, age, zone.Delivered >= frame.Goal));
            }

            var selected = Select(choices, oldest, context.Manual);
            if (!selected.HasValue)
            {
                _preferred = null;
                return new PlanningDecision(PlanningAction.Wait);
            }
            var best = selected.Value;
            _preferred = best.Point;
            if (!context.Manual && best.Extra > soonestCost + .01 && best.Age < ActivationPolicy.SupplySeconds)
                return new PlanningDecision(PlanningAction.Wait);
            return PlanningDecision.Open(best.Point, best.Extra);
        }

        private int? LocalTarget(RouteOptions options, int player, Location position)
        {
            int? nearest = null;
            double distance = ActivationPolicy.ManualRadius + .001;
            for (int i = 0; i < options.Points.Count; i++)
            {
                float d = position[options.Points[i].Id];
                if (d >= distance) continue;
                distance = d;
                nearest = i;
            }
            if (nearest.HasValue) return nearest;
            if (_delivery.Destinations.TryGetValue(player, out int target))
                for (int i = 0; i < options.Points.Count; i++)
                    if (options.Points[i].Id == target && RoutePlanner.Usable(position[target])) return i;
            return null;
        }

        private double Evaluate(PlanningSnapshot map, RouteOptions options, int index, double extra, double age,
            DeliveryFrame frame, PointActivity zone)
        {
            int id = options.Points[index].Id;
            double ratio = _minimum <= .001 ? (extra <= .001 ? 1 : 0) : _minimum / (_minimum + extra);
            double flow = .6 * 20 / (20 + zone.NearestPlayer) + .4 * Unit(zone.Speed / 3);
            double cargo = (zone.Delivered + .55 * zone.IncomingValue) / frame.Goal;
            double intent = zone.Ready ? 1 : Unit(zone.Handlers.Count * .45 + .3 * zone.Speed);
            double head = zone.HeadHere || zone.HeadEta <= ActivationPolicy.RescueSeconds ? 1 : 0;
            double surplus = zone.Delivered - frame.Goal;
            double relay = 0;
            if (surplus > 0)
            {
                foreach (var other in options.Points)
                {
                    if (other.Id == id || !other.Discovered) continue;
                    double missing = frame.Goal - _delivery.At(other.Id).Delivered;
                    if (missing > 0 && surplus >= missing)
                        relay = Math.Max(relay, Unit(1 - map.Costs.Between(id, other.Id) / 100));
                }
            }
            var features = new CandidateFeatures(id, ratio, flow, cargo, zone.Loose / frame.Goal,
                intent, head, relay, age / 12);
            return _model.Evaluate(features, _delivery.Weights);
        }

        private readonly struct Choice
        {
            public readonly int Point;
            public readonly double Score, Extra, Age;
            public readonly bool Funded;
            public Choice(int point, double score, double extra, double age, bool funded)
            {
                Point = point;
                Score = score;
                Extra = extra;
                Age = age;
                Funded = funded;
            }
        }

        private Choice? Select(List<Choice> choices, double oldest, bool manual)
        {
            Choice? best = null, held = null;
            foreach (var c in choices)
            {
                if (!manual && oldest - c.Age >= ActivationPolicy.MaxQueueDifference) continue;
                if (c.Point == _preferred) held = c;
                if (!best.HasValue || (c.Funded && !best.Value.Funded) ||
                    (c.Funded == best.Value.Funded && c.Score > best.Value.Score))
                    best = c;
            }
            if (!manual && held.HasValue && best.HasValue && held.Value.Funded == best.Value.Funded &&
                best.Value.Score - held.Value.Score <= ActivationPolicy.SwitchMargin) return held;
            return best;
        }
    }
}

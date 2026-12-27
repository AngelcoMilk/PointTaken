using System;
using System.Collections.Generic;
using static REPO_Active.Domain.Adaptive.WeightProfile;

namespace REPO_Active.Domain.Adaptive
{
    internal sealed class DeliveryTracker
    {
        private readonly Dictionary<int, PointActivity> _points = new Dictionary<int, PointActivity>();
        private Dictionary<int, Load> _previous = new Dictionary<int, Load>();
        private Dictionary<int, Load> _current = new Dictionary<int, Load>();
        private Dictionary<int, Load> _anchor = new Dictionary<int, Load>();
        private double _anchorTime = double.NegativeInfinity;
        private readonly HashSet<int> _transported = new HashSet<int>();
        private double _time = double.NegativeInfinity;

        public DeliveryFrame? Frame { get; private set; }
        public WeightProfile Weights { get; private set; }
        public readonly Dictionary<int, int> Destinations = new Dictionary<int, int>();
        public PointActivity At(int id) => _points[id];

        public void Observe(IReadOnlyList<PointStatus> points, DeliveryFrame frame)
        {
            double elapsed = frame.Time - _time;
            if (elapsed > 2 || elapsed < 0)
            {
                _previous.Clear();
                _anchor.Clear();
                _points.Clear();
                _transported.Clear();
            }
            Frame = frame;
            _current.Clear();
            Destinations.Clear();
            int completed = 0;
            foreach (var point in points)
            {
                if (point.Completed) { completed++; continue; }
                if (!_points.TryGetValue(point.Id, out var activity))
                    _points.Add(point.Id, activity = new PointActivity());
                activity.Begin(frame.Players, point.Id);
            }

            double total = 0, collected = 0, clustered = 0;
            bool rescue = false;
            foreach (var item in frame.Loads)
            {
                if (_current.ContainsKey(item.Id)) continue;
                _current.Add(item.Id, item);
                bool had = _previous.TryGetValue(item.Id, out var old);
                bool head = item.Kind == LoadKind.Head;
                if (!head && !(item.Value > 0 && item.Value < float.PositiveInfinity)) continue;
                bool held = item.Handler.HasValue && frame.Players.ContainsKey(item.Handler.Value);
                if (held || item.Cart.HasValue) _transported.Add(item.Id);
                bool carried = _transported.Contains(item.Id);
                if (!head)
                {
                    total += item.Value;
                    if (carried) collected += item.Value;
                }

                // A hotkey forces a fresh sample, sometimes only a frame after the scheduled one.
                // Preserve the previous motion interval, but always detect releases from the last frame.
                var origin = had ? old.Position : null;
                double interval = elapsed;
                if (had && elapsed < .1 && frame.Time - _anchorTime <= 2 &&
                    _anchor.TryGetValue(item.Id, out var anchor))
                {
                    origin = anchor.Position;
                    interval = frame.Time - _anchorTime;
                }
                int? dest = IntentAnalyzer.Destination(points, item, origin, interval, out double speed);
                if (!dest.HasValue) continue;
                int id = dest.Value;
                double distance = item.Position[id];
                var zone = At(id);
                bool moving = speed > .4 && held;
                if (head)
                {
                    if (distance <= 2.5) zone.HeadHere = true;
                    else if (moving) zone.HeadEta = Math.Min(zone.HeadEta, (distance - 2) / speed);
                    rescue |= zone.HeadHere || zone.HeadEta <= ActivationPolicy.RescueSeconds;
                    continue;
                }
                if (!carried)
                {
                    zone.Loose += item.Value * Unit(1 - distance / 52);
                    continue;
                }
                if (held && (moving || distance <= 4) && distance <= 26)
                {
                    int player = item.Handler!.Value;
                    Destinations[player] = id;
                    zone.Handlers.Add(player);
                }
                if (moving)
                {
                    zone.Speed = Math.Max(zone.Speed, speed);
                    if (distance <= 10) zone.LastApproach = frame.Time;
                }

                if (distance <= ActivationPolicy.DeliveryRadius)
                {
                    clustered += item.Value;
                    zone.Delivered += item.Value;
                    // Releasing a cart handle alone is not an unload. The item must leave
                    // the cart or a hand, and someone must still be near the station.
                    if (had && !held && !item.Cart.HasValue &&
                        (old.Cart.HasValue || old.Handler.HasValue) && zone.Nearby)
                        zone.LastUnload = frame.Time;
                }
                else if (moving)
                {
                    double eta = (distance - 2.5) / Math.Min(4, speed);
                    zone.Incoming.Add((eta, item.Value));
                }
            }
            if (elapsed >= .1)
            {
                (_anchor, _previous, _current) = (_previous, _current, _anchor);
                _anchorTime = _time;
            }
            else (_previous, _current) = (_current, _previous);
            _time = frame.Time;
            _transported.RemoveWhere(id => !_previous.ContainsKey(id));

            int active = 0;
            foreach (var p in points)
            {
                if (p.Completed) continue;
                var zone = At(p.Id);
                zone.Finish(frame);
                if (zone.Handlers.Count > 0) active++;
            }
            Weights = Blend((double)completed / Math.Max(1, points.Count), collected / Math.Max(1, total),
                clustered / Math.Max(1, collected), active - 1,
                (double)Destinations.Count / Math.Max(1, frame.Players.Count), rescue);
        }
    }

    internal static class IntentAnalyzer
    {
        // Compare reductions in walking distance. A shared corridor may lead to several
        // destinations at the same rate, in which case no incoming credit is assigned.
        internal static int? Destination(IReadOnlyList<PointStatus> points, Load item,
            Location? old, double elapsed, out double speed)
        {
            int? closest = null, target = null;
            double best = 0, second = 0, minimum = double.PositiveInfinity;
            speed = 0;
            foreach (var point in points)
            {
                if (point.Completed) continue;
                double d = item.Position[point.Id];
                if (d < minimum) { closest = point.Id; minimum = d; }
                if (old == null || elapsed < .1 || !RoutePlanner.Usable(old[point.Id])) continue;
                double v = (old[point.Id] - d) / elapsed;
                if (v < .4 || v > 12) continue;
                double score = v * (1 + Math.Min(1, 8 / Math.Max(d, 1)));
                if (score > best) { second = best; best = score; target = point.Id; speed = v; }
                else if (score > second) second = score;
            }
            if (minimum <= 8 || !item.Handler.HasValue)
            {
                if (target != closest) speed = 0;
                return closest;
            }
            if (best < second * 1.16) { speed = 0; return null; }
            return target;
        }
    }
}

using System;
using System.Collections.Generic;

namespace REPO_Active.Domain.Adaptive
{
    // Bound the search on custom maps. Ordinary levels have at most a handful of stations.
    // Crew locations change independently. Switching deliveries never creates an inter-crew walk.
    internal sealed class TeamRoutes
    {
        public const int MaxPoints = 6;
        private const int MaxOrigins = 4;

        private readonly RouteOptions _options;
        private readonly int[] _at;
        private readonly int[] _goingTo;
        private readonly float[,] _first;
        private readonly float[,] _legs;
        public readonly double[] ByFirst;
        public double Minimum { get; private set; } = double.PositiveInfinity;

        public TeamRoutes(RouteOptions options, IRouteCosts costs, DeliveryTracker delivery)
        {
            _options = options;
            var frame = delivery.Frame!;
            var origins = new List<int>(frame.Players.Keys);
            // Keep active transporters first in large lobbies, then prefer the local player.
            origins.Sort((a, b) =>
            {
                int Priority(int id) => (delivery.Destinations.ContainsKey(id) ? 2 : 0) +
                    (id == frame.LocalPlayer ? 1 : 0);
                int c = Priority(b).CompareTo(Priority(a));
                return c != 0 ? c : a.CompareTo(b);
            });
            int n = options.Points.Count, k = Math.Min(MaxOrigins, origins.Count);
            _at = new int[k];
            _goingTo = new int[k];
            _first = new float[k, n];
            _legs = new float[n, n];
            ByFirst = new double[n];
            for (int i = 0; i < n; i++)
            {
                ByFirst[i] = double.PositiveInfinity;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    float d = costs.Between(options.Points[i].Id, options.Points[j].Id);
                    _legs[i, j] = RoutePlanner.Usable(d) ? d : float.PositiveInfinity;
                }
            }
            for (int a = 0; a < k; a++)
            {
                int player = origins[a];
                _at[a] = _goingTo[a] = -1;
                for (int p = 0; p < n; p++)
                {
                    int id = options.Points[p].Id;
                    _first[a, p] = frame.Players[player][id];
                    if (k > 1 && options.CanStart(p) &&
                        delivery.Destinations.TryGetValue(player, out int to) && to == id)
                        _goingTo[a] = p;
                }
            }
            Search((1 << n) - 1, -1, 0);
        }

        private void Search(int remaining, int start, double walked)
        {
            for (int p = 0; p < ByFirst.Length; p++)
            {
                int bit = 1 << p;
                if ((remaining & bit) == 0 || start < 0 && !_options.CanStart(p)) continue;
                int after = remaining ^ bit;
                if (after == 0 && _options.Home[p] != _options.Nearest) continue;
                int first = start < 0 ? p : start;
                if (walked >= ByFirst[first]) continue;

                // If several vehicles converge, account for every committed approach once.
                int bound = 0;
                double incoming = 0;
                for (int a = 0; a < _at.Length; a++)
                {
                    if (_at[a] >= 0 || _goingTo[a] != p) continue;
                    bound |= 1 << a;
                    incoming += _first[a, p];
                    _at[a] = p;
                }
                if (bound != 0)
                {
                    Continue(after, first, walked + incoming);
                    for (int a = 0; a < _at.Length; a++)
                        if ((bound & (1 << a)) != 0) _at[a] = -1;
                    continue;
                }

                for (int a = 0; a < _at.Length; a++)
                {
                    int old = _at[a];
                    if (old < 0 && _goingTo[a] >= 0) continue;
                    float distance = old < 0 ? _first[a, p] : _legs[old, p];
                    if (!RoutePlanner.Usable(distance)) continue;
                    _at[a] = p;
                    Continue(after, first, walked + distance);
                    _at[a] = old;
                }
            }
        }

        private void Continue(int after, int first, double walked)
        {
            if (after != 0) Search(after, first, walked);
            else
            {
                double total = walked + _options.Nearest;
                ByFirst[first] = Math.Min(ByFirst[first], total);
                Minimum = Math.Min(Minimum, total);
            }
        }
    }
}

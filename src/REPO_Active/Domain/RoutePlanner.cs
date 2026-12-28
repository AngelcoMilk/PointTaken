using System.Collections.Generic;

namespace REPO_Active.Domain
{
    internal readonly struct PointStatus
    {
        internal readonly int Id;
        internal readonly bool Discovered;
        internal readonly bool Completed;

        internal PointStatus(int id, bool discovered, bool completed)
        {
            Id = id;
            Discovered = discovered;
            Completed = completed;
        }
    }

    // 距离均有方向。玩家位置随决策变化，出生点在本关内固定。
    internal interface IRouteCosts
    {
        float FromPlayer(int to);
        float Between(int from, int to);
        float ToSpawn(int from);
    }

    internal enum RouteStatus
    {
        Ready,
        WaitingForDiscovery,
        NoPath
    }

    internal sealed class RouteOptions
    {
        internal readonly List<PointStatus> Points = new List<PointStatus>();
        internal readonly float[] Home;
        internal readonly float Nearest = float.PositiveInfinity;
        internal RouteStatus Status { get; private set; } = RouteStatus.WaitingForDiscovery;
        private int _ties;

        internal RouteOptions(IReadOnlyList<PointStatus> points, IRouteCosts costs)
        {
            bool discovered = false;
            foreach (PointStatus p in points)
            {
                if (p.Completed) continue;
                Points.Add(p);
                discovered |= p.Discovered;
            }
            Home = new float[Points.Count];
            if (!discovered) return;

            // 未发现的点仍参与末点选择。已被队友完成的点不再占名次。
            Points.Sort((a, b) => a.Id.CompareTo(b.Id));
            for (int i = 0; i < Points.Count; i++)
            {
                float distance = costs.ToSpawn(Points[i].Id);
                if (!RoutePlanner.Usable(distance))
                {
                    Status = RouteStatus.NoPath;
                    // 若某一站完全脱离导航网格，先规划其他站。下一次决策仍会重测它。
                    if (!float.IsPositiveInfinity(distance) || !IsIsolated(Points[i].Id, costs)) return;
                    Points.RemoveAt(i--);
                    continue;
                }
                Home[i] = distance;
                if (distance < Nearest)
                {
                    Nearest = distance;
                    _ties = 0;
                }
                if (distance == Nearest) _ties++;
            }
            for (int i = 0; i < Points.Count; i++)
                if (CanStart(i)) Status = RouteStatus.Ready;
        }

        private bool IsIsolated(int id, IRouteCosts costs)
        {
            // 剩两站时必须保留返程点。超大地图仍保持线性查询量。
            if (Points.Count <= 2 || Points.Count > RoutePlanner.ExactLimit) return false;
            if (!float.IsPositiveInfinity(costs.FromPlayer(id))) return false;
            foreach (var other in Points)
            {
                if (other.Id == id) continue;
                if (!float.IsPositiveInfinity(costs.Between(id, other.Id)) ||
                    !float.IsPositiveInfinity(costs.Between(other.Id, id))) return false;
            }
            return true;
        }

        internal bool CanStart(int i) => Points[i].Discovered &&
            (Points.Count == 1 || _ties > 1 || Home[i] != Nearest);
    }

    internal static class RoutePlanner
    {
        internal const int ExactLimit = 10;

        internal static int? Next(IReadOnlyList<PointStatus> points, IRouteCosts costs, out RouteStatus status)
        {
            var options = new RouteOptions(points, costs);
            status = options.Status;
            if (status != RouteStatus.Ready) return null;
            var remaining = options.Points;
            int n = remaining.Count;

            var start = new float[n];
            int closest = -1;
            for (int i = 0; i < n; i++)
            {
                // 返程距离并列时，只需留住其中一个。首站必须已经发现。
                if (!options.CanStart(i))
                {
                    start[i] = float.PositiveInfinity;
                    continue;
                }
                float distance = costs.FromPlayer(remaining[i].Id);
                start[i] = Usable(distance) ? distance : float.PositiveInfinity;
                if (Usable(distance) && (closest < 0 || distance < start[closest])) closest = i;
            }
            status = RouteStatus.NoPath;
            if (closest < 0) return null;

            // 超大自定义关卡仍保留最近末点，每次只做线性数量的原生寻路查询。
            int? next = n > ExactLimit || n == 1
                ? remaining[closest].Id
                : ShortestOrder.First(remaining, costs, start, options.Home, options.Nearest);
            if (next.HasValue) status = RouteStatus.Ready;
            return next;
        }

        internal static bool Usable(float cost) => cost >= 0 && cost < float.PositiveInfinity;
    }
}

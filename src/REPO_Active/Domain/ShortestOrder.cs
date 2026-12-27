using System.Collections.Generic;

namespace REPO_Active.Domain
{
    internal static class ShortestOrder
    {
        // 只对开点顺序做子集规划。每条路的长度由关卡的 NavMesh 提供。
        internal static int? First(List<PointStatus> points, IRouteCosts costs, float[] start,
            float[] home, float nearest)
        {
            int n = points.Count;
            int all = (1 << n) - 1;
            var edges = new float[n, n];
            var best = new double[all + 1, n];
            for (int i = 0; i < n; i++)
            {
                // best[mask,i] 表示从已开的 i 出发，开完 mask 中的点再回家的最短距离。
                best[0, i] = home[i] == nearest ? home[i] : double.PositiveInfinity;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    float d = costs.Between(points[i].Id, points[j].Id);
                    edges[i, j] = RoutePlanner.Usable(d) ? d : float.PositiveInfinity;
                }
            }

            for (int mask = 1; mask < all; mask++)
            {
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0) continue;
                    double min = double.PositiveInfinity;
                    for (int j = 0; j < n; j++)
                    {
                        int bit = 1 << j;
                        if ((mask & bit) == 0) continue;
                        double distance = edges[i, j] + best[mask ^ bit, j];
                        if (distance < min) min = distance;
                    }
                    best[mask, i] = min;
                }
            }

            // 只提交下一站。总长相同时优先顺路开近点，仍并列则沿用稳定的 ID 顺序。
            int chosen = -1;
            double minimum = double.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                double length = start[i] + best[all ^ (1 << i), i];
                if (length < minimum || (chosen >= 0 && length == minimum && start[i] < start[chosen]))
                {
                    minimum = length;
                    chosen = i;
                }
            }
            return chosen < 0 ? null : points[chosen].Id;
        }
    }
}

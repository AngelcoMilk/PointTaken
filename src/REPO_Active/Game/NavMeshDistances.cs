using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace REPO_Active.Game
{
    internal sealed class NavMeshDistances
    {
        private readonly Dictionary<Vector3, Vector3> _samples = new Dictionary<Vector3, Vector3>();
        private readonly Dictionary<(Vector3, Vector3), float> _distances =
            new Dictionary<(Vector3, Vector3), float>();
        private readonly Vector3[] _corners = new Vector3[64];
        private NavMeshPath? _path;

        internal void Clear()
        {
            _distances.Clear();
            _samples.Clear();
        }

        internal float Measure(Vector3 from, Vector3 to)
        {
            if (_distances.TryGetValue((from, to), out float distance))
            {
                return distance;
            }

            // 生成期的失败只影响本次规划。不能把暂时不可达的边整局拉黑。
            if (!TrySample(from, out Vector3 start) || !TrySample(to, out Vector3 end))
            {
                return float.PositiveInfinity;
            }

            _path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(start, end, NavMesh.AllAreas, _path) ||
                _path.status != NavMeshPathStatus.PathComplete)
            {
                // 导航网格未就绪时，第一次采样也可能落到其他楼层。
                _samples.Remove(from);
                _samples.Remove(to);
                return float.PositiveInfinity;
            }

            int count = _path.GetCornersNonAlloc(_corners);
            Vector3[] corners = _corners;
            if (count <= 0 || count >= _corners.Length)
            {
                // 某些自定义关卡有很长的走廊，不把截断路径算作捷径。
                corners = _path.corners;
                count = corners.Length;
            }
            if (count == 0)
            {
                return float.PositiveInfinity;
            }

            distance = 0f;
            for (int i = 1; i < count; i++)
            {
                distance += Vector3.Distance(corners[i - 1], corners[i]);
            }
            if (!(distance < float.PositiveInfinity))
            {
                return float.PositiveInfinity;
            }

            _distances[(from, to)] = distance;
            return distance;
        }

        private bool TrySample(Vector3 position, out Vector3 sample)
        {
            if (_samples.TryGetValue(position, out sample))
            {
                return true;
            }

            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas) &&
                !NavMesh.SamplePosition(position, out hit, 10f, NavMesh.AllAreas))
            {
                return false;
            }

            sample = hit.position;
            _samples.Add(position, sample);
            return true;
        }
    }
}

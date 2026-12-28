using System.Collections.Generic;
using REPO_Active.Domain;
using UnityEngine;

namespace REPO_Active.Game
{
    internal sealed class ExtractionMap : IExtractionMap
    {
        private sealed class Entry
        {
            internal readonly ExtractionPoint Point;
            internal Vector3 Position;
            internal bool Discovered;
            internal bool Visible;
            internal bool Completed;
            internal int LastSeen;

            internal Entry(ExtractionPoint point)
            {
                Point = point;
                Position = point.transform.position;
            }
        }

        private readonly Vector3 _spawn;
        private Vector3 _player;
        private readonly Discovery _discovery = new Discovery();
        private readonly NavMeshDistances _paths = new NavMeshDistances();
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _removed = new List<int>();
        private readonly List<PointStatus> _snapshot = new List<PointStatus>();
        private int _scan;

        internal ExtractionMap(Vector3 spawn)
        {
            _spawn = spawn;
        }

        public IReadOnlyList<PointStatus> Points => _snapshot;
        internal bool ExtractionStarted { get; private set; }
        public bool Busy { get; private set; }
        public bool Changed { get; private set; }
        public bool CompletedThisTick { get; private set; }

        internal void Refresh(RoundDirector round, GameDirector game, Vector3 player, bool discoverAll)
        {
            _scan++;
            _player = player;
            // 决策内复用采样结果。玩家移动和关卡通路变化都不能复用上一轮的距离。
            _paths.Clear();
            _snapshot.Clear();
            Changed = false;
            CompletedThisTick = false;
            // 首站交给原版。锁定、初始化和待确认的状态切换都不代表已经开过点。
            ExtractionStarted |= GameAccess.ExtractionStarted(round);
            Busy = GameAccess.Blocked(round);
            // 全图发现只影响当前可选范围，切回探索时仍须保留本关实际走访记录。
            _discovery.SamplePlayers(game);

            // 原版 Start 已把所有提取点登记在 RoundDirector，无需扫描场景或拦截生命周期。
            foreach (GameObject obj in GameAccess.Points(round))
            {
                if (!obj || !obj.activeInHierarchy)
                {
                    continue;
                }

                int id = obj.GetInstanceID();
                if (!_entries.TryGetValue(id, out Entry? entry) || !entry.Point)
                {
                    if (!obj.TryGetComponent(out ExtractionPoint point) || !point.isActiveAndEnabled)
                    {
                        continue;
                    }
                    entry = new Entry(point);
                    _entries[id] = entry;
                    Changed = true;
                }
                if (entry.LastSeen == _scan || !entry.Point.isActiveAndEnabled)
                {
                    continue;
                }

                bool known = entry.LastSeen != 0;
                entry.LastSeen = _scan;
                Vector3 position = entry.Point.transform.position;
                if ((position - entry.Position).sqrMagnitude > 0.01f)
                {
                    entry.Position = position;
                    Changed = true;
                }

                PointPhase phase = GameAccess.Phase(entry.Point);
                Busy |= phase == PointPhase.Busy;
                if (!entry.Discovered && _discovery.InRange(position))
                {
                    entry.Discovered = true;
                }
                bool visible = discoverAll || entry.Discovered;
                bool completed = phase == PointPhase.Complete;
                ExtractionStarted |= completed;
                CompletedThisTick |= known && !entry.Completed && completed;
                Changed |= entry.Completed != completed || (!completed && entry.Visible != visible);
                entry.Visible = visible;
                entry.Completed = completed;
                _snapshot.Add(new PointStatus(id, visible, completed));
            }

            if (_snapshot.Count != _entries.Count)
            {
                RemoveMissing();
                Changed = true;
            }
        }

        public float FromPlayer(int to) => _paths.Measure(_player, _entries[to].Position);
        public float Between(int from, int to) => _paths.Measure(_entries[from].Position, _entries[to].Position);
        public float ToSpawn(int from) => _paths.Measure(_entries[from].Position, _spawn);

        internal float Distance(Vector3 from, int to, float radius)
        {
            Vector3 target = _entries[to].Position;
            if ((from - target).sqrMagnitude > radius * radius) return float.PositiveInfinity;
            return _paths.Measure(from, target);
        }

        internal bool Activate(RoundDirector round, int id)
        {
            if (GameAccess.Blocked(round) || !_entries.TryGetValue(id, out Entry? entry) ||
                !entry.Visible || entry.Completed)
            {
                return false;
            }

            ExtractionPoint point = entry.Point;
            if (point && point.isActiveAndEnabled && GameAccess.Phase(point) == PointPhase.Idle)
            {
                point.OnClick();
                return true;
            }
            return false;
        }

        private void RemoveMissing()
        {
            _removed.Clear();
            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                if (pair.Value.LastSeen != _scan)
                {
                    _removed.Add(pair.Key);
                }
            }
            foreach (int id in _removed)
            {
                _entries.Remove(id);
            }
        }
    }
}

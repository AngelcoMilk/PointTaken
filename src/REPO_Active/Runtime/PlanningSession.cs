using System;
using System.Runtime.CompilerServices;
using REPO_Active.Domain;
using REPO_Active.Domain.Adaptive;
using REPO_Active.Game;

namespace REPO_Active.Runtime
{
    // One experimental session per level. The request gate belongs to the level, not this session.
    internal sealed class PlanningSession : IExtractionPlanner
    {
        private const double Interval = .4;
        private readonly AdaptivePlanner _planner = new AdaptivePlanner();
        private readonly Action<string>? _warn;
        private IDeliverySource? _source;
        private double _next;
        private bool _failed;
        private bool _available;
        private double _sampled;
        private PlanningDecision _decision;

        public PlanningSession(Action<string>? warn, IDeliverySource? source = null)
        {
            _warn = warn;
            _source = source;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private IDeliverySource CreateSource() => new DeliveryCollector(_warn);

        public void Sample(ExtractionMap map, RoundDirector round, GameDirector game, double now, bool manual)
        {
            if (_failed || (!manual && now < _next && !map.Changed)) return;
            _next = now + Interval;
            try
            {
                _source ??= CreateSource();
                var frame = _source.Read(map, round, game, now);
                _available = frame != null;
                if (frame == null) return;
                _planner.Observe(map.Points, frame);
                _sampled = now;
            }
            catch (Exception ex)
            {
                Disable(ex);
            }
        }

        public PlanningDecision Plan(PlanningSnapshot map, PlanningContext context)
        {
            _decision = default;
            if (_available && !_failed)
            {
                // Automatic requests are evaluated only against a fresh observation.
                if (!context.Manual && _sampled != context.Now) return new PlanningDecision(PlanningAction.Wait);
                try
                {
                    _decision = _planner.Plan(map, context);
                    if (_decision.Action != PlanningAction.Unavailable) return _decision;
                }
                catch (Exception ex)
                {
                    Disable(ex);
                }
            }

            return context.Manual ? ClassicPlanner.Instance.Plan(map, context)
                : new PlanningDecision(PlanningAction.Unavailable);
        }

        public void Requested(bool manual)
        {
            if (manual || _decision.Action == PlanningAction.Activate) _planner.Requested(_decision, manual);
        }

        private void Disable(Exception ex)
        {
            _failed = true;
            _source = null;
            _warn?.Invoke($"Adaptive planning paused. The hotkey uses Classic. {ex.GetType().Name}: {ex.Message}");
        }
    }
}

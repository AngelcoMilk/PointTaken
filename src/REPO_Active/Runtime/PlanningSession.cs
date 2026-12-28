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
        private readonly ExtractionMap _map;
        private readonly RoundDirector _round;
        private readonly GameDirector _game;
        private readonly Action<string>? _warn;
        private IDeliverySource? _source;
        private bool _failed;
        private bool _available;
        private double _sampled = double.NegativeInfinity;
        private PlanningDecision _decision;

        public PlanningSession(ExtractionMap map, RoundDirector round, GameDirector game,
            Action<string>? warn, IDeliverySource? source = null)
        {
            _map = map;
            _round = round;
            _game = game;
            _warn = warn;
            _source = source;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private IDeliverySource CreateSource() => new DeliveryCollector(_warn);

        public void Sample(double now, bool force = false)
        {
            if (_failed || (!force && now < _sampled + Interval && !_map.Changed)) return;
            _sampled = now;
            try
            {
                _source ??= CreateSource();
                var frame = _source.Read(_map, _round, _game, now);
                _available = frame != null;
                if (frame == null) return;
                _planner.Observe(_map.Points, frame);
            }
            catch (Exception ex)
            {
                Disable(ex);
            }
        }

        public PlanningDecision Plan(PlanningSnapshot map, PlanningContext context)
        {
            _decision = default;
            // A request between regular samples needs current positions without delaying the click.
            if (_sampled != context.Now) Sample(context.Now, force: true);
            if (_available && !_failed)
            {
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

            return ClassicPlanner.Instance.Plan(map, context);
        }

        public void Requested(bool manual)
        {
            if (manual || _decision.Action == PlanningAction.Activate) _planner.Requested(_decision, manual);
        }

        private void Disable(Exception ex)
        {
            _failed = true;
            _source = null;
            _warn?.Invoke($"Adaptive data unavailable. Using Classic for this level. {ex.GetType().Name}: {ex.Message}");
        }
    }
}

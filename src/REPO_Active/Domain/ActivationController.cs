using System.Collections.Generic;

namespace REPO_Active.Domain
{
    internal interface IExtractionMap : IRouteCosts
    {
        IReadOnlyList<PointStatus> Points { get; }
        bool Busy { get; }
        bool Changed { get; }
        bool CompletedThisTick { get; }
    }

    internal enum ActivationDecision
    {
        None,
        Request,
        Busy,
        Pending,
        WaitingForDiscovery,
        NoPath,
        Unconfirmed,
        Unavailable
    }

    internal sealed class ActivationController
    {
        private const double ReadyDelay = 30;
        private const double UnlockDelay = 0.35;
        private const double ConfirmationTimeout = 2;
        private const double PathRetryDelay = 3;
        private const int MaxAutomaticAttempts = 2;

        private readonly double _readyAt;
        private double _resumeAt;
        private double _waitingUntil;
        private double _retryAt;
        private int _attempts;
        private bool _wasBusy;
        private bool _automatic;
        private IExtractionPlanner? _planner;

        internal ActivationController(double generatedAt)
        {
            _readyAt = generatedAt + ReadyDelay;
        }

        // 原生 OnClick 在客户端可能仅发送请求，等待游戏确认前禁止重复开点。
        internal ActivationDecision Tick(double now, bool manual, bool automatic, IExtractionMap map,
            out int target, IExtractionPlanner? planner = null, bool allowRetry = true)
        {
            planner ??= ClassicPlanner.Instance;
            target = default;
            bool completed = map.CompletedThisTick;
            bool unlocked = _wasBusy && !map.Busy;
            if (map.Changed || unlocked || _automatic != automatic || _planner != planner)
            {
                _planner = planner;
                _attempts = 0;
                _retryAt = 0;
            }

            if (unlocked || completed)
            {
                _resumeAt = now + UnlockDelay;
            }
            if (map.Busy || completed)
            {
                _waitingUntil = 0;
            }

            _wasBusy = map.Busy;
            _automatic = automatic;
            if (map.Busy)
            {
                return ActivationDecision.Busy;
            }
            if (now < _waitingUntil)
            {
                return ActivationDecision.Pending;
            }

            if (!manual)
            {
                if (!automatic || now < _readyAt || now < _resumeAt || now < _retryAt)
                {
                    return ActivationDecision.None;
                }
                if (_attempts >= (allowRetry ? MaxAutomaticAttempts : 1))
                {
                    // 只报告一次，等状态、候选集或设置变化。手动请求仍然可用。
                    _retryAt = double.PositiveInfinity;
                    return ActivationDecision.Unconfirmed;
                }
            }

            var plan = planner.Plan(new PlanningSnapshot(map.Points, map), new PlanningContext(now, manual));
            switch (plan.Action)
            {
                case PlanningAction.NoPath:
                    _retryAt = now + PathRetryDelay;
                    return ActivationDecision.NoPath;
                case PlanningAction.NoCandidate:
                    _retryAt = double.PositiveInfinity;
                    return ActivationDecision.WaitingForDiscovery;
                case PlanningAction.Unavailable:
                    return ActivationDecision.Unavailable;
                case PlanningAction.Activate:
                    break;
                default:
                    // 运输和停留时间会变化，等待时必须继续采样，不能挂起到地图变化。
                    return ActivationDecision.None;
            }

            target = plan.Target;
            _waitingUntil = now + ConfirmationTimeout;
            _attempts++;
            return ActivationDecision.Request;
        }
    }
}

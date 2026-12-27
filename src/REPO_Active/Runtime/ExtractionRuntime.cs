using System;
using REPO_Active.Config;
using REPO_Active.Domain;
using REPO_Active.Game;
using UnityEngine;

namespace REPO_Active.Runtime
{
    internal sealed class ExtractionRuntime
    {
        private const double SampleInterval = 0.2;
        private LevelGenerator? _level;
        private RoundDirector? _round;
        private ActivationController? _controller;
        private ExtractionMap? _map;
        private double _nextSample;
        private readonly Action<string>? _warn;
        private PlanningSession? _adaptive;

        internal ExtractionRuntime(Action<string>? warn = null) => _warn = warn;

        internal ActivationDecision Tick(double now, bool manual, bool automatic, bool discoverAll,
            PlanningMode mode = PlanningMode.Classic)
        {
            if (!manual && now < _nextSample)
            {
                return ActivationDecision.None;
            }

            _nextSample = now + SampleInterval;
            LevelGenerator level = LevelGenerator.Instance;
            RoundDirector round = RoundDirector.instance;
            GameDirector game = GameDirector.instance;
            if (!level || !round || !game || !level.Generated || !RunManager.instance ||
                !level.Level || !SemiFunc.RunIsLevel(level.Level))
            {
                Reset();
                return ActivationDecision.None;
            }

            // 以真正生成完毕的关卡实例为界。加载附加场景不会清空正在进行的路线。
            if (!ReferenceEquals(_level, level) || !ReferenceEquals(_round, round))
            {
                _level = level;
                _round = round;
                _map = null;
                _adaptive = null;
                _controller = new ActivationController(now);
            }

            if (game.currentState != GameDirector.gameState.Main || Time.timeScale <= 0)
            {
                return ActivationDecision.None;
            }

            if (!GameAccess.TryGetPlayer(out Vector3 spawn, out Vector3 player))
            {
                if (mode != PlanningMode.Adaptive || !automatic ||
                    !GameAccess.TryObserveTeam(game, out spawn, out player)) return ActivationDecision.None;
                manual = false;
            }
            _map ??= new ExtractionMap(spawn);

            if (manual && (!SemiFunc.NoTextInputsActive() ||
                (MenuManager.instance && MenuManager.instance.PageCheck(MenuPageIndex.Escape))))
            {
                manual = false;
            }

            _map.Refresh(round, game, player, discoverAll);
            if (mode == PlanningMode.Adaptive)
            {
                _adaptive ??= new PlanningSession(_warn);
                _adaptive.Sample(_map, round, game, now, manual);
                automatic = automatic && SemiFunc.IsMasterClientOrSingleplayer();
            }
            else
            {
                _adaptive = null;
            }

            var decision = _controller!.Tick(now, manual, automatic, _map, out int target,
                _adaptive, allowRetry: _adaptive == null);
            if (decision == ActivationDecision.Request && _map.Activate(round, target))
                _adaptive?.Requested(manual);
            return decision;
        }

        private void Reset()
        {
            _level = null;
            _round = null;
            _controller = null;
            _map = null;
            _adaptive = null;
        }
    }
}

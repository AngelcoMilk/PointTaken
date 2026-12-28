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
                _controller = new ActivationController();
            }

            if (game.currentState != GameDirector.gameState.Main || Time.timeScale <= 0)
            {
                return ActivationDecision.None;
            }

            if (!GameAccess.TryGetPlayer(out Vector3 spawn, out Vector3 player))
            {
                if (mode != PlanningMode.Adaptive || !automatic ||
                    !GameAccess.TryObserveTeam(game, out spawn, out player)) return ActivationDecision.WaitingForPlayer;
                manual = false;
            }
            _map ??= new ExtractionMap(spawn);

            // 联机菜单不暂停队友。继续观察发现、交货和确认，关闭菜单前不发请求。
            bool menuOpen = GameAccess.MenuOpen();
            manual = manual && !menuOpen && GameAccess.CanUseHotkey();

            _map.Refresh(round, game, player, discoverAll);
            // 原版或队友开启第一站前，两种模式都不规划，也不缓存快捷键请求。
            if (!_map.ExtractionStarted) return ActivationDecision.WaitingForFirstExtraction;

            bool clientAuto = automatic && !SemiFunc.IsMasterClientOrSingleplayer();
            bool hostOnly = clientAuto && mode == PlanningMode.Adaptive;
            if (mode == PlanningMode.Adaptive)
            {
                _adaptive ??= new PlanningSession(_map, round, game, _warn);
                _adaptive.Sample(now);
            }
            else
            {
                _adaptive = null;
            }

            var decision = _controller!.Tick(now, manual, automatic && !hostOnly, _map, out int target,
                _adaptive, allowRetry: _adaptive == null, requestsPaused: menuOpen, deferToHost: clientAuto);
            if (hostOnly && !manual) return ActivationDecision.HostOnly;
            if (decision == ActivationDecision.Request)
            {
                if (!_map.Activate(round, target)) return ActivationDecision.Busy;
                _adaptive?.Requested(manual);
            }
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

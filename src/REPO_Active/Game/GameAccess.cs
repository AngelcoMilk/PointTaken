using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace REPO_Active.Game
{
    internal enum PointPhase
    {
        Busy,
        Idle,
        Complete
    }

    // 对游戏非公开字段的读取都留在这里。只读原版状态，不写字段、不发送自定义 RPC。
    internal static partial class GameAccess
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static List<GameObject> Points(RoundDirector director)
        {
            return director.extractionPointList;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Blocked(RoundDirector director)
        {
            return director.extractionPointActive || director.allExtractionPointsCompleted;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static PointPhase Phase(ExtractionPoint point)
        {
            // StateSetRPC 先写 stateSetTo，Update 才提交 currentState。
            // Success 可能还要结算，Cancel 会回到 Active，只有 Complete 真正结束。
            if (point.settingState || point.stateSetTo != ExtractionPoint.State.None)
            {
                return PointPhase.Busy;
            }

            return point.currentState switch
            {
                ExtractionPoint.State.Complete => PointPhase.Complete,
                ExtractionPoint.State.Idle when !point.isLocked => PointPhase.Idle,
                _ => PointPhase.Busy
            };
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool TryGetPlayer(out Vector3 spawn, out Vector3 position)
        {
            PlayerAvatar player = PlayerAvatar.instance;
            if (CanDiscover(player))
            {
                spawn = player.spawnPosition;
                position = player.transform.position;
                return true;
            }

            spawn = default;
            position = default;
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool CanDiscover(PlayerAvatar player)
        {
            return player && player.spawned && !player.isDisabled;
        }

        // A dead host may still observe the surviving team. Never redirect a dead player's hotkey.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool TryObserveTeam(GameDirector game, out Vector3 spawn, out Vector3 position)
        {
            spawn = position = default;
            var local = PlayerAvatar.instance;
            if (!local || !local.spawned || !local.isDisabled || game.PlayerList == null ||
                !SemiFunc.IsMasterClientOrSingleplayer()) return false;
            foreach (var player in game.PlayerList)
            {
                if (!CanDiscover(player)) continue;
                spawn = local.spawnPosition;
                position = player.transform.position;
                return true;
            }
            return false;
        }
    }
}

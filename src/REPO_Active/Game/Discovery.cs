using System.Collections.Generic;
using UnityEngine;

namespace REPO_Active.Game
{
    internal sealed class Discovery
    {
        private const float Radius = 20f;
        private readonly List<Vector3> _players = new List<Vector3>();

        internal void SamplePlayers(GameDirector game)
        {
            _players.Clear();
            var local = PlayerAvatar.instance;
            if (GameAccess.CanDiscover(local))
            {
                _players.Add(local.transform.position);
            }

            if (SemiFunc.IsMasterClientOrSingleplayer() && game.PlayerList != null)
            {
                foreach (PlayerAvatar player in game.PlayerList)
                {
                    if (player != local && GameAccess.CanDiscover(player))
                    {
                        _players.Add(player.transform.position);
                    }
                }
            }
        }

        internal bool InRange(Vector3 point)
        {
            foreach (Vector3 player in _players)
            {
                if ((player - point).sqrMagnitude <= Radius * Radius)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

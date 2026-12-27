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
            if (SemiFunc.IsMasterClientOrSingleplayer() && game.PlayerList != null)
            {
                foreach (PlayerAvatar player in game.PlayerList)
                {
                    if (GameAccess.CanDiscover(player))
                    {
                        _players.Add(player.transform.position);
                    }
                }
            }

            if (_players.Count == 0 && GameAccess.CanDiscover(PlayerAvatar.instance))
            {
                _players.Add(PlayerAvatar.instance.transform.position);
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

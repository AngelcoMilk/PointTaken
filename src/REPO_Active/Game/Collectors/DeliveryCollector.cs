using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using REPO_Active.Domain.Adaptive;
using UnityEngine;

namespace REPO_Active.Game
{
    internal interface IDeliverySource
    {
        DeliveryFrame? Read(ExtractionMap map, RoundDirector round, GameDirector game, double now);
    }

    internal sealed class DeliveryCollector : IDeliverySource
    {
        private readonly Dictionary<int, PhysGrabObject> _carts = new Dictionary<int, PhysGrabObject>();
        private readonly HashSet<int> _smallCarts = new HashSet<int>();
        private readonly Action<string>? _warn;
        private bool _cartSupport = true;
        private bool _headSupport = true;
        private readonly Dictionary<int, (Vector3 Position, Location Paths, double Radius)> _positions =
            new Dictionary<int, (Vector3, Location, double)>();
        private double _expires;
        private double _possibleShortage = double.PositiveInfinity;
        private double _nextCheck;
        private bool _shortage;

        public DeliveryCollector(Action<string>? warn = null) => _warn = warn;

        public DeliveryFrame? Read(ExtractionMap map, RoundDirector round, GameDirector game, double now)
        {
            var director = ValuableDirector.instance;
            int goal = GameAccess.Goal(round);
            if (!director || director.valuableList == null || goal <= 0) return null;
            if (now >= _expires || map.Changed)
            {
                _positions.Clear();
                _expires = now + 2;
            }

            var local = PlayerAvatar.instance;
            var frame = new DeliveryFrame(local.GetInstanceID(), goal, now);
            if (_cartSupport)
            {
                try { IndexCarts(round); }
                catch (MissingMemberException ex)
                {
                    _cartSupport = false;
                    _carts.Clear();
                    _warn?.Invoke($"Cart data unavailable for this level. {ex.Message}");
                }
            }
            AddPlayer(frame, map, local);
            if (game.PlayerList != null)
            {
                foreach (var player in game.PlayerList)
                    if (player && player != local) AddPlayer(frame, map, player);
            }

            foreach (var item in director.valuableList)
            {
                if (!item || !item.isActiveAndEnabled ||
                    !GameAccess.Inspect(item, out var body, out float value, out bool known)) continue;
                var cart = CartFor(body);
                int? handler = Handler(cart ?? body);
                if (!known && !handler.HasValue && cart == null) continue;
                var kind = cart != null ? (_smallCarts.Contains(cart.GetInstanceID()) ? LoadKind.SmallCart : LoadKind.Cart) :
                    handler.HasValue ? LoadKind.Carried : LoadKind.Loose;
                if (item.TryGetComponent<SurplusValuable>(out _)) kind = LoadKind.MoneyBag;
                int id = item.GetInstanceID();
                var position = cart != null
                    ? Locate(map, cart.GetInstanceID(), cart.transform.position, 55)
                    : Locate(map, id, item.transform.position, 55);
                frame.Loads.Add(new Load(id, value, position, kind, handler, cart?.GetInstanceID()));
            }
            frame.ConfirmedShortage = CheckSupply(round, director, map, goal, now);
            return frame;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void IndexCarts(RoundDirector round)
        {
            _carts.Clear();
            _smallCarts.Clear();
            var bodies = GameAccess.Bodies(round);
            if (bodies == null) return;
            foreach (var body in bodies)
            {
                if (!body || body.dead) continue;
                var cart = GameAccess.Cart(body);
                if (!cart || !cart.isActiveAndEnabled) continue;
                if (cart.isSmallCart) _smallCarts.Add(body.GetInstanceID());
                foreach (var member in GameAccess.Contents(cart))
                {
                    if (!member || member.dead) continue;
                    // The original cart list can be a scan behind an unload.
                    if ((member.transform.position - body.transform.position).sqrMagnitude <= 25)
                        _carts[member.GetInstanceID()] = body;
                }
            }
        }

        private PhysGrabObject? CartFor(PhysGrabObject body)
        {
            if (body && body.playerGrabbing.Count == 0 && _carts.TryGetValue(body.GetInstanceID(), out var cart))
                return cart;
            return null;
        }

        private static int? Handler(PhysGrabObject? body)
        {
            if (body == null || !body) return null;
            int? first = null;
            foreach (var grab in body.playerGrabbing)
            {
                if (!grab || !GameAccess.CanDiscover(grab.playerAvatar)) continue;
                if (grab.playerAvatar == PlayerAvatar.instance) return grab.playerAvatar.GetInstanceID();
                first ??= grab.playerAvatar.GetInstanceID();
            }
            return first;
        }

        private void AddPlayer(DeliveryFrame frame, ExtractionMap map, PlayerAvatar player)
        {
            int id = player.GetInstanceID();
            if (GameAccess.CanDiscover(player))
            {
                frame.Players[id] = Locate(map, id, player.transform.position, float.PositiveInfinity);
                return;
            }

            if (!_headSupport) return;
            PhysGrabObject? head;
            try { head = GameAccess.ActiveHead(player); }
            catch (MissingMemberException ex)
            {
                _headSupport = false;
                _warn?.Invoke($"Revival data unavailable for this level. {ex.Message}");
                return;
            }
            if (head == null || !head || head.dead) return;
            var carrier = CartFor(head) ?? head;
            var position = Locate(map, carrier.GetInstanceID(), carrier.transform.position, 55);
            frame.Loads.Add(new Load(head.GetInstanceID(), 0, position, LoadKind.Head, Handler(carrier)));
        }

        private Location Locate(ExtractionMap map, int id, Vector3 position, float radius)
        {
            if (_positions.TryGetValue(id, out var old) && old.Radius == radius &&
                (position - old.Position).sqrMagnitude < .01f) return old.Paths;

            var result = new Location();
            foreach (var p in map.Points)
                if (!p.Completed) result[p.Id] = map.Distance(position, p.Id, radius);
            _positions[id] = (position, result, radius);
            return result;
        }

        private bool CheckSupply(RoundDirector round, ValuableDirector director, ExtractionMap map,
            int goal, double now)
        {
            // Only consider native soft-lock recovery after a sustained, verified global deficit.
            // Unseen loot counts here, but is never exposed to the scoring algorithm.
            if (!SemiFunc.IsMasterClientOrSingleplayer() || map.Busy || GameAccess.PendingSurplus(round) ||
                director.valuableList.Count == 0 || !GameAccess.ConfirmsShortage(director.valuableList, goal))
            {
                _possibleShortage = double.PositiveInfinity;
                _shortage = false;
                return false;
            }
            _possibleShortage = Math.Min(now, _possibleShortage);
            if (now - _possibleShortage >= 6 && now >= _nextCheck)
            {
                _nextCheck = now + 5;
                _shortage = GameAccess.ConfirmsShortage(
                    UnityEngine.Object.FindObjectsByType<ValuableObject>(FindObjectsSortMode.None), goal);
            }
            return _shortage;
        }
    }
}

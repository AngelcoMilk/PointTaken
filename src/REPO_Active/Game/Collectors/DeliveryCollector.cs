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
                var cart = CartFor(body, out int? handler);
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

        private PhysGrabObject? CartFor(PhysGrabObject body, out int? handler)
        {
            // 松手、死亡或掉线时抓取列表可能尚未清理。只有有效的手持者才覆盖推车归属。
            handler = Handler(body);
            if (handler.HasValue || !body || !_carts.TryGetValue(body.GetInstanceID(), out var cart))
                return null;
            handler = Handler(cart);
            return cart;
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
            var carrier = CartFor(head, out int? handler) ?? head;
            var position = Locate(map, carrier.GetInstanceID(), carrier.transform.position, 55);
            frame.Loads.Add(new Load(head.GetInstanceID(), 0, position, LoadKind.Head, handler));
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
    }
}

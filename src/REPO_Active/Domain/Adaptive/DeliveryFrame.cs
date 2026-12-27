using System.Collections.Generic;

namespace REPO_Active.Domain.Adaptive
{
    // Distances are directed NavMesh metres. A missing measurement never means zero.
    internal sealed class Location
    {
        private readonly Dictionary<int, float> _metres = new Dictionary<int, float>();

        public float this[int point]
        {
            get => _metres.TryGetValue(point, out float distance) ? distance : float.PositiveInfinity;
            set => _metres[point] = value;
        }
    }

    internal enum LoadKind { Loose, Carried, Cart, SmallCart, MoneyBag, Head }

    internal readonly struct Load
    {
        public readonly int Id;
        public readonly float Value;
        public readonly Location Position;
        public readonly LoadKind Kind;
        public readonly int? Handler;
        public readonly int? Cart;

        public Load(int id, float value, Location position, LoadKind kind,
            int? handler = null, int? cart = null)
        {
            Id = id;
            Value = value;
            Position = position;
            Kind = kind;
            Handler = handler;
            Cart = cart;
        }
    }

    internal sealed class DeliveryFrame
    {
        public readonly Dictionary<int, Location> Players = new Dictionary<int, Location>();
        public readonly List<Load> Loads = new List<Load>();
        public readonly int LocalPlayer;
        public readonly int Goal;
        public readonly double Time;
        public bool ConfirmedShortage;

        public DeliveryFrame(int localPlayer, int goal, double time)
        {
            LocalPlayer = localPlayer;
            Goal = goal;
            Time = time;
        }
    }
}

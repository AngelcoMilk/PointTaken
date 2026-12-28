using System;
using System.Collections.Generic;

namespace REPO_Active.Domain.Adaptive
{
    internal sealed class PointActivity
    {
        public readonly HashSet<int> Handlers = new HashSet<int>();
        public double Delivered, Loose, Speed, NearestPlayer, HeadEta;
        public bool HeadHere, Ready;
        public bool Nearby => NearestPlayer <= 7;
        public double LastUnload = double.NegativeInfinity;
        public double LastApproach = double.NegativeInfinity;
        public double ReadySince = double.PositiveInfinity;
        public double IncomingValue;

        public void Begin(Dictionary<int, Location> players, int point)
        {
            Handlers.Clear();
            Delivered = Loose = Speed = IncomingValue = 0;
            NearestPlayer = HeadEta = double.PositiveInfinity;
            HeadHere = false;
            foreach (var player in players.Values)
                NearestPlayer = Math.Min(NearestPlayer, player[point]);
        }

        public void Finish(DeliveryFrame frame)
        {
            double now = frame.Time;
            if (!Nearby) LastUnload = LastApproach = double.NegativeInfinity;
            // Give a crew unloading enough cargo priority over an unattended vehicle.
            bool present = Nearby && Delivered >= frame.Goal && frame.Goal > 0;
            bool evidence = now - Math.Max(LastUnload, LastApproach) <= 4;
            Ready = present && (evidence || Ready && NearestPlayer <= 4);
            ReadySince = Ready ? Math.Min(ReadySince, now) : double.PositiveInfinity;
        }
    }

    internal static class ActivationPolicy
    {
        public const double DeliveryRadius = 3.25;
        public const double RescueSeconds = 6;
        public const double ManualRadius = 5;
        public const double MaxQueueDifference = 4;
        public const double SwitchMargin = 3;
    }
}

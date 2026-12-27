using System;
using System.Collections.Generic;

namespace REPO_Active.Domain.Adaptive
{
    internal sealed class PointActivity
    {
        public readonly HashSet<int> Handlers = new HashSet<int>();
        public readonly List<(double Eta, double Value)> Incoming = new List<(double, double)>();
        public double Delivered, Loose, Speed, NearestPlayer, HeadEta, GapEta;
        public bool HeadHere, Ready;
        public bool Nearby => NearestPlayer <= 7;
        public double LastUnload = double.NegativeInfinity;
        public double LastApproach = double.NegativeInfinity;
        public double ReadySince = double.PositiveInfinity;
        public double HeadSince = double.PositiveInfinity;
        public double IncomingValue;

        public void Begin(Dictionary<int, Location> players, int point)
        {
            Handlers.Clear();
            Incoming.Clear();
            Delivered = Loose = Speed = IncomingValue = 0;
            NearestPlayer = HeadEta = GapEta = double.PositiveInfinity;
            HeadHere = false;
            foreach (var player in players.Values)
                NearestPlayer = Math.Min(NearestPlayer, player[point]);
        }

        public void Finish(DeliveryFrame frame)
        {
            double now = frame.Time;
            if (!Nearby) LastUnload = LastApproach = double.NegativeInfinity;
            // Require enough arriving value. A cheap hand-held item must not hold up another team.
            Incoming.Sort((a, b) => a.Eta.CompareTo(b.Eta));
            if (Delivered >= frame.Goal) GapEta = 0;
            foreach (var load in Incoming)
            {
                IncomingValue += load.Value;
                if (double.IsPositiveInfinity(GapEta) && Delivered + IncomingValue >= frame.Goal)
                    GapEta = load.Eta;
            }
            bool present = Nearby && Delivered >= frame.Goal && frame.Goal > 0;
            bool evidence = now - Math.Max(LastUnload, LastApproach) <= 4;
            Ready = present && (evidence || Ready && NearestPlayer <= 4);
            ReadySince = Ready ? Math.Min(ReadySince, now) : double.PositiveInfinity;
            if (!Ready || HeadHere) HeadSince = double.PositiveInfinity;
            else if (HeadEta <= ActivationPolicy.RescueSeconds) HeadSince = Math.Min(HeadSince, now);
        }
    }

    internal static class ActivationPolicy
    {
        public const double DeliveryRadius = 3.25;
        public const double RescueSeconds = 6;
        public const double SupplySeconds = 6;
        public const double ManualRadius = 5;
        public const double GraceSeconds = 2.5;
        public const double MaxQueueDifference = 4;
        public const double SwitchMargin = 3;

        public static bool CanActivate(PointActivity zone, double now)
        {
            if (!zone.Ready) return false;
            if (!double.IsPositiveInfinity(zone.HeadSince) && now - zone.HeadSince < RescueSeconds)
                return false;
            if (zone.LastUnload >= zone.ReadySince && now - zone.LastUnload <= 8) return true;
            // A vehicle parked alone or left behind must not retain an exclusive claim.
            return zone.NearestPlayer <= 4 && now - zone.ReadySince >= GraceSeconds;
        }
    }
}

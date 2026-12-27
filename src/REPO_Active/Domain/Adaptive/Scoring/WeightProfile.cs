using System;

namespace REPO_Active.Domain.Adaptive
{
    internal readonly struct WeightProfile
    {
        public readonly double Route, Direction, Cargo, Density, Intent, Rescue;

        private WeightProfile(double route, double direction, double cargo, double density, double intent, double rescue)
        {
            Route = route;
            Direction = direction;
            Cargo = cargo;
            Density = density;
            Intent = intent;
            Rescue = rescue;
        }

        // Each anchor totals 100. Interpolation keeps at least 65 points for routing.
        private static readonly WeightProfile Exploring = new WeightProfile(50, 20, 6, 17, 5, 2);
        private static readonly WeightProfile Collecting = new WeightProfile(45, 20, 15, 10, 8, 2);
        private static readonly WeightProfile Split = new WeightProfile(45, 20, 18, 5, 10, 2);
        private static readonly WeightProfile Returning = new WeightProfile(52, 20, 15, 3, 8, 2);

        internal static double Unit(double n) => Math.Max(0, Math.Min(1, n));

        internal static WeightProfile Blend(double progress, double collected, double clustered,
            double dispersed, double moving, bool rescue)
        {
            double activity = Unit(.52 * collected + .25 * clustered + .23 * moving);
            double end = Unit((progress - .35) / .65);
            double explore = (1 - end) * (1 - activity);
            double split = (1 - end) * activity * Unit(dispersed);
            double gather = (1 - end) * activity - split;
            var a = Exploring;
            var b = Collecting;
            var c = Split;
            var d = Returning;
            double Mix(double x, double y, double z, double w) => explore * x + gather * y + split * z + end * w;
            double head = Mix(a.Rescue, b.Rescue, c.Rescue, d.Rescue);
            return new WeightProfile(
                Mix(a.Route, b.Route, c.Route, d.Route) + (rescue ? 0 : head),
                Mix(a.Direction, b.Direction, c.Direction, d.Direction),
                Mix(a.Cargo, b.Cargo, c.Cargo, d.Cargo),
                Mix(a.Density, b.Density, c.Density, d.Density),
                Mix(a.Intent, b.Intent, c.Intent, d.Intent), rescue ? head : 0);
        }
    }
}

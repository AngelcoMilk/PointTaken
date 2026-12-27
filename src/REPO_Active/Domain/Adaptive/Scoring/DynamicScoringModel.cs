using static REPO_Active.Domain.Adaptive.WeightProfile;

namespace REPO_Active.Domain.Adaptive
{
    internal readonly struct CandidateFeatures
    {
        public readonly int Point;
        public readonly double Route, Direction, Cargo, Density, Intent, Rescue, Relay, Wait;

        public CandidateFeatures(int point, double route, double direction, double cargo, double density,
            double intent, double rescue, double relay, double wait)
        {
            Point = point;
            Route = Unit(route);
            Direction = Unit(direction);
            Cargo = Unit(cargo);
            Density = Unit(density);
            Intent = Unit(intent);
            Rescue = Unit(rescue);
            Relay = Unit(relay);
            Wait = Unit(wait);
        }
    }

    // Scores only order candidates. They cannot change discovery, timing, detour or last-stop rules.
    internal interface IScoringModel
    {
        double Evaluate(in CandidateFeatures candidate, in WeightProfile weights);
    }

    internal sealed class DynamicScoringModel : IScoringModel
    {
        public double Evaluate(in CandidateFeatures c, in WeightProfile w)
        {
            return w.Route * c.Route + w.Direction * c.Direction + w.Cargo * c.Cargo +
                w.Density * c.Density + w.Intent * c.Intent + w.Rescue * c.Rescue +
                2 * c.Relay + 6 * c.Wait;
        }
    }
}

using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace REPO_Active.Game
{
    // Optional game bindings are never touched by the classic path. Keep access checks at
    // the method boundary so a missing member only disables this observation source.
    internal static partial class GameAccess
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static int Goal(RoundDirector round) =>
            round.extractionPointsFetched && round.extractionPoints > 0 ? round.haulGoal / round.extractionPoints : 0;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool PendingSurplus(RoundDirector round) => round.extractionPointSurplus > 0;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static List<PhysGrabObject> Bodies(RoundDirector round) => round.physGrabObjects;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static PhysGrabCart Cart(PhysGrabObject body) => body.physGrabCart;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static List<PhysGrabObject> Contents(PhysGrabCart cart) => cart.itemsInCart;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static PhysGrabObject? ActiveHead(PlayerAvatar player)
        {
            var head = player.playerDeathHead;
            return player.isDisabled && head && head.triggered ? head.physGrabObject : null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Inspect(ValuableObject item, out PhysGrabObject body, out float value, out bool known)
        {
            body = item.physGrabObject;
            known = item.discovered;
            value = item.dollarValueCurrent;
            return item.dollarValueSet && !item.committedToExtraction && (!body || !body.dead) &&
                value > 0 && value < float.PositiveInfinity;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool ConfirmsShortage(IEnumerable<ValuableObject> items, int goal)
        {
            double sum = 0;
            foreach (var item in items)
            {
                if (!item || item.physGrabObject && item.physGrabObject.dead) continue;
                if (!item.dollarValueSet || item.committedToExtraction || !(item.dollarValueCurrent >= 0)) return false;
                sum += item.dollarValueCurrent;
                if (sum >= goal) return false;
            }
            return true;
        }
    }
}

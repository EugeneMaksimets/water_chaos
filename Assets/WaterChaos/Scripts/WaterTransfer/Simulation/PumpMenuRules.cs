using System.Collections.Generic;

namespace WaterChaos.WaterTransfer
{
    /// <summary>Pure rules for which pump menu actions are valid right now; invalid ones are never offered.</summary>
    public static class PumpMenuRules
    {
        /// <summary>Clears <paramref name="actions"/> and fills it with the valid actions, in menu order.</summary>
        public static void Collect(in PumpMenuContext context, List<PumpMenuAction> actions)
        {
            actions.Clear();

            if (CanTurnOn(context))
                actions.Add(PumpMenuAction.TurnOn);

            if (CanTurnOff(context))
                actions.Add(PumpMenuAction.TurnOff);

            if (CanConnect(context))
                actions.Add(PumpMenuAction.Connect);

            if (CanPickUp(context))
                actions.Add(PumpMenuAction.PickUp);
        }

        /// <summary>
        /// Transfer: hose attached (laid out or its end still carried), water at the intake, pump free and off;
        /// a laid-out hose also needs room at the destination. Started while carried, the pump waits for the hose to be laid.
        /// Nozzle: a pump with the nozzle hose on its regular outlet, off and with water; the nozzle then opens the flow.
        /// </summary>
        public static bool CanTurnOn(in PumpMenuContext context)
        {
            if (context.PumpOn || !context.HasWater)
                return false;

            if (context.RegularOutletBusy)
                return context.IsPump;

            return context.OutletAttached
                && (context.HoseState == TransferHoseState.Carried || context.HoseState == TransferHoseState.Placed)
                && !(context.HoseState == TransferHoseState.Placed && context.DestinationFull);
        }

        /// <summary>A running pump with the transfer hose or the nozzle hose; a hydrant's valve stays with the nozzle.</summary>
        public static bool CanTurnOff(in PumpMenuContext context)
        {
            if (!context.PumpOn)
                return false;

            return context.RegularOutletBusy ? context.IsPump : context.OutletAttached;
        }

        /// <summary>A hose in the hands, a free shared outlet (no transfer hose, no nozzle hose), and no other hose end already in the hands.</summary>
        public static bool CanConnect(in PumpMenuContext context)
        {
            return context.HoldsHose && !context.OutletAttached && !context.RegularOutletBusy && !context.CarriesEnd;
        }

        /// <summary>The hose is not taken off while water moves through it.</summary>
        public static bool CanPickUp(in PumpMenuContext context)
        {
            return context.OutletAttached && !context.PumpOn;
        }
    }
}

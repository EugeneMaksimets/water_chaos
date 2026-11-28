using WaterChaos.Water;

namespace WaterChaos.Pump
{
    /// <summary>
    /// Valve of a nozzle on a pump's regular outlet. The pump motor is started from the pump menu;
    /// the nozzle only opens and closes the flow. Closed, the pump's outlet does not deliver, so it draws no water.
    /// </summary>
    public sealed class NozzleValve : IWaterFlowSource, IWaterSourceControl
    {
        private PumpController _pump;

        public bool IsOpen { get; private set; }

        /// <summary>What the pump delivers; zero from the pump itself while the valve is closed.</summary>
        public WaterFlowData Output => _pump != null ? _pump.Output : default;

        /// <summary>The pump behind the valve is switched on (from its menu).</summary>
        public bool IsSourceOn => _pump != null && _pump.isTurnOn;

        /// <summary>Open and the pump runs with pressure: water should flow.</summary>
        public bool IsActive => IsOpen && _pump != null && _pump.IsActive;

        /// <summary>The nozzle hose attached to <paramref name="pump"/>; the valve starts closed.</summary>
        public void Connect(PumpController pump)
        {
            Disconnect();
            _pump = pump;
            Apply();
        }

        /// <summary>The hose came off: the pump's outlet is free for anything else again.</summary>
        public void Disconnect()
        {
            if (_pump != null)
                _pump.SetRegularOutletOpen(true);

            _pump = null;
            IsOpen = false;
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            Apply();
        }

        /// <summary>Closes the valve; the pump motor keeps its state.</summary>
        public void Stop()
        {
            IsOpen = false;
            Apply();
        }

        public void AdjustPressure(int direction)
        {
            if (_pump != null)
                _pump.AdjustPressure(direction);
        }

        private void Apply()
        {
            if (_pump != null)
                _pump.SetRegularOutletOpen(IsOpen);
        }
    }
}

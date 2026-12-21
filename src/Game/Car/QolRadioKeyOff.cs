using System.Collections;
using System.Runtime.CompilerServices;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Radio stays on with the engine off (key RadioKeyOff). IgnitionLogic.TurnBack, which runs when
    // the engine is turned off by the key, after a failed start, and when the engine, the carburettor,
    // or the fuel tank is removed, switches the radio off (RadioFreqLogic.TurnRadioOff). The hook
    // replaces that call: with the mod on and a usable battery the radio is left alone. The game's
    // battery drain with the engine off (CarLogic.Update) and its ElectricsOff on a flat battery
    // stay as they are (docs/game/radio.md).
    public static class QolRadioKeyOff
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RadioKeyOff);

        // Replaces "callvirt RadioFreqLogic::TurnRadioOff()" in IgnitionLogic.TurnBack; the result goes
        // to StartCoroutine_Auto.
        public static IEnumerator TurnOff(RadioFreqLogic radio)
        {
            if (on.On && Powered(radio))
            {
                Log(Level.Debug, "Radio stays on after the engine was turned off");
                return new object[0].GetEnumerator();
            }
            return radio.TurnRadioOff();
        }

        // Engine calls in their own method, as the tests cannot load a method that calls the engine.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool Powered(RadioFreqLogic radio)
        {
            var performance = (CarPerformance)radio.carLogic.GetComponent(typeof(CarPerformance));
            if (performance == null || performance.installedBattery == null) { return false; }
            var battery = (EngineComponent)performance.installedBattery.GetComponent(typeof(EngineComponent));
            return battery != null && QolRadioKeyOffRules.KeepOn(true, battery.charge, battery.condition);
        }
    }
}

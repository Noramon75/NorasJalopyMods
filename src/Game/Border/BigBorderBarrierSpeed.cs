namespace NorasJalopyMods
{
    // Border barrier faster, a part of Hard mode's border control (docs/game/border.md).
    // BorderLogic.OpenGate and CloseGate move the gate with an iTween of 5 s; the patch passes that
    // time through Seconds, which gives HelperBorderTuning.BarrierSeconds when the mod is on. The
    // homebound closing (closeBorder) and the closing of Barrier closes behind the car call
    // CloseGate, so they are covered.
    public static class BigBorderBarrierSpeed
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderBarrierSpeed);

        public static float Seconds(float seconds)
        {
            return on.On ? HelperBorderTuning.BarrierSeconds : seconds;
        }
    }
}

namespace NorasJalopyMods
{
    // Windows do not crack (QoL > Car), docs/game/car.md. The cracks are six overlay objects
    // (CarLogic.damageTarget) whose alpha CarLogic.CarDamageUp and LowerEngineDamage set to
    // 1 - carCondition / carDurability. With the mod the alpha is set back to 0 right after, so the
    // overlays stay invisible; the car's condition and the parts' damage are not touched.
    public static class QolNoWindowCracks
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.NoWindowCracks);

        // End of CarLogic.CarDamageUp and CarLogic.LowerEngineDamage.
        public static void Clear(CarLogic car)
        {
            if (!on.On || car.damageTarget == null) { return; }
            foreach (UnityEngine.GameObject overlay in car.damageTarget)
            {
                if (overlay == null) { continue; }
                UnityEngine.Color color = overlay.renderer.material.color;
                color.a = 0f;
                overlay.renderer.material.color = color;
            }
        }
    }
}

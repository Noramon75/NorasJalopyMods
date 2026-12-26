using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of BorderLogic.Update: Hard mode's banned signs, the scenery of Border search includes the ground, the closed place of the barrier, Barrier closes behind the car, Border zone, Handbrake released after border control,
    // Passport handed over automatically, Border fines paid automatically, and the display of the boxes (Border boxes shown, debug console build).
    public static class BorderUpdate
    {
        // Start of BorderLogic.Update (every frame, every border).
        public static void Tick(BorderLogic border)
        {
#if DEV_CONSOLE
            try { DevBorderZone.Draw(border); }
            catch (Exception e) { Log(Level.Error, "Border boxes: " + e.Message); }
#endif
            if (BigHardMode.On)
            {
                try { BigHardMode.NewspaperSigns(border); }
                catch (Exception e) { Log(Level.Error, "Hard mode: banned signs: " + e.Message); }
            }
            if (BigBorderGroundSearch.On)
            {
                try { BigBorderGroundSearch.Baseline(border); }
                catch (Exception e) { Log(Level.Error, "Border search includes the ground: " + e.Message); }
            }
            // Before the two mods that close an outbound barrier: the first border's closed place.
            if (BigBorderCloseBehind.On || BigBorderZone.On)
            {
                try { HelperBorderGate.Repair(border); }
                catch (Exception e) { Log(Level.Error, "Border barrier: " + e.Message); }
            }
            if (BigBorderCloseBehind.On)
            {
                try { BigBorderCloseBehind.Watch(border); }
                catch (Exception e) { Log(Level.Error, "Barrier closes behind the car: " + e.Message); }
            }
            // After the closing behind the car, so its watcher sees borderCrossed drop when the
            // zone re-arms the post; before the automation, so it sees the re-armed post at once.
            if (BigBorderZone.On)
            {
                try { BigBorderZone.Watch(border); }
                catch (Exception e) { Log(Level.Error, "Border zone: " + e.Message); }
            }
            if (QolBorderDriveOn.DriveOn)
            {
                try { QolBorderDriveOn.WatchRelease(border); }
                catch (Exception e) { QolBorderDriveOn.releasedBorder = null; Log(Level.Error, "Handbrake released after border control: " + e.Message); }
            }
            if (!QolAutoPassport.Passport && !QolAutoPayFines.Fines) { return; }
            try { HelperBorderWindow.Step(border); }
            catch (Exception e) { Log(Level.Error, "Border automation: " + e.Message); }
        }
    }
}

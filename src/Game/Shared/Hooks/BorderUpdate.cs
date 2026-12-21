using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of BorderLogic.Update: Handbrake released after border control, Passport handed over automatically, and
    // Border fines paid automatically.
    public static class BorderUpdate
    {
        // Start of BorderLogic.Update (every frame, every border).
        public static void Tick(BorderLogic border)
        {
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

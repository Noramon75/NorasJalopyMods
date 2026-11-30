using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Open all doors (cheat): called at the start of EnvironmentDoors.Trigger() (the click on a
    // door). The click coroutine reads isLocked only after Trigger() returns, so clearing it here
    // opens the door without key or locked sound. Doors whose building has no interior can lead
    // into unbuilt parts of the world (warning in the catalog).
    public static class CheatOpenDoors
    {
        static bool? on;

        public static void Trigger(EnvironmentDoors door)
        {
            if (on == null) { on = Settings.On(ModKeys.OpenDoors); }
            if (!on.Value || (object)door == null || !door.isLocked) { return; }
            door.isLocked = false;
            Log(Level.Info, "Open all doors unlocked a door");
        }
    }
}

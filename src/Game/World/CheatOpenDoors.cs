using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Doors open without a key (cheat): called at the start of EnvironmentDoors.Trigger() (the click on a
    // door). The click coroutine reads isLocked only after Trigger() returns, so clearing it here
    // opens the door without key or locked sound. Doors whose building has no interior can lead
    // into unbuilt parts of the world (warning in the catalog).
    public static class CheatOpenDoors
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.OpenDoors);

        public static void Trigger(EnvironmentDoors door)
        {
            if (!on.On || (object)door == null || !door.isLocked) { return; }
            door.isLocked = false;
            Log(Level.Info, "Doors open without a key unlocked a door");
        }
    }
}

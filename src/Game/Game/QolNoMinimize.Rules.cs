namespace NorasJalopyMods
{
    // The decision of Full screen does not minimise (docs/game/game.md), engine-free for the tests.
    internal static class QolNoMinimizeRules
    {
        // What Windows asks a WH_CBT hook about (HCBT_MINMAX, HCBT_SYSCOMMAND).
        internal const int ChangeSize = 1, SystemCommand = 8;
        // The engine minimises with ShowWindow(SW_MINIMIZE); the player's way, the taskbar or
        // Windows+Down, sends the window SC_MINIMIZE first.
        internal const int Minimize = 6, MinimizeCommand = 0xF020;

        // first, second: the hook's parameters. asked: the player has asked for the minimising that
        // comes next, which is let through.
        internal static bool Refuses(int code, long first, long second, ref bool asked)
        {
            // The low four bits of a system command are Windows' own.
            if (code == SystemCommand) { asked = (first & 0xFFF0) == MinimizeCommand; return false; }
            if (code != ChangeSize || (second & 0xFFFF) != Minimize) { return false; }
            bool refuse = !asked;
            asked = false;
            return refuse;
        }

        // The window classes of the desktop: the shell's window, and the one it uses behind the icons.
        internal static bool IsDesktop(string windowClass) => windowClass == "Progman" || windowClass == "WorkerW";
    }
}

namespace NorasJalopyMods
{
    // The rule of Fix: Monitor choice forgotten, engine-free for the tests.
    internal static class FixMonitorChoiceRules
    {
        // The monitor to use (0 is the first): the saved one while it is connected, else the first.
        public static int Index(int saved, int connected)
        {
            return saved > 0 && saved < connected ? saved : 0;
        }
    }
}

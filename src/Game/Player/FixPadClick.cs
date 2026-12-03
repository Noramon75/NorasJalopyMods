namespace NorasJalopyMods
{
    // Fix: Error on a gamepad click with empty hands (key PadClickFix). In gamepad mode
    // (mainMenu.padInput 1) DragRigidbody.Update sends UnAction to the item in hand 1 when the pad's
    // click button goes down, without testing that hand 1 holds anything; the mouse and key branches
    // next to it do test it. A pad click with empty hands therefore throws a NullReferenceException
    // each time (docs/game/player.md). With the fix that branch is taken only when hand 1 holds an
    // item; with empty hands the click goes on to the other branches, which do nothing then. The
    // button read goes through PadInput.ButtonDown.
    public static class FixPadClick
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.PadClickFix);

        // Replaces Input.GetButtonDown(name) of that branch.
        public static bool Down(string name, DragRigidbody hands)
        {
            bool down = PadInput.ButtonDown(name);
            if (!down || !on.On) { return down; }
            return hands != null && hands.isHolding1 != null;
        }
    }
}

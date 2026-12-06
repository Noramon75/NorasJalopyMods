namespace NorasJalopyMods
{
    // Fix: D-pad left with a gamepad (key PadItemSwitchFix). With a gamepad the D-pad cycles the
    // items in the player's hands (DragRigidbody.Update): right calls MoveItemsRight, and left calls
    // MoveItemsRight as well, so both directions cycle the same way; the mouse wheel calls
    // MoveItemsLeft for its other direction (docs/game/player.md). With the fix D-pad left calls
    // MoveItemsLeft. The D-pad reads go through PadInput.Axis.
    public static class FixPadItemSwitch
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.PadItemSwitchFix);

        // Replaces the MoveItemsRight call of the D-pad's left branch.
        public static void Left(DragRigidbody hands)
        {
            if (hands == null) { return; }
            if (on.On) { hands.MoveItemsLeft(); } else { hands.MoveItemsRight(); }
        }
    }
}

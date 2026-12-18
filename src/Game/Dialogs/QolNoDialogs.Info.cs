namespace NorasJalopyMods
{
    // Catalog entries of QolNoDialogs, compiled into the app and the game (game side: Dialogs/QolNoDialogs.cs).
    internal static class QolNoDialogsInfo
    {
        // One switch per speaker; a hidden line still runs, so payments, the border, and the story go on.
        internal static readonly ModInfo[] Infos =
        {
            new ModInfo
            {
                Key = ModKeys.NoDialogsUncle, Name = "No dialogs: uncle", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The uncle's lines are not shown or heard, also in the tutorial and when he complains.",
                Warning = true, WarningText = "No storytelling: the uncle's story and the tutorial's instructions are not shown.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsReception, Name = "No dialogs: motel reception", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The motel receptionist's lines are not shown or heard; checking in works as before.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsGuests, Name = "No dialogs: motel guests", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The motel guests' answers to a knock are not shown; their money still comes under the door.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsBorder, Name = "No dialogs: border guard", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The border guard's lines are not shown or heard; papers, fines, and searches work as before.",
                Help = "The border guard's lines run hidden: the papers, the search, fines, and the gate work as before.\n\nWhen he would ask for something, a short note appears at the top instead:\n- \"Hand over your passport at the guard's window.\"\n- \"Fine to pay: hold your wallet and click the guard's window.\"\n- \"Choose a route in the travel book first.\"",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsShops, Name = "No dialogs: shopkeepers", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The shopkeepers' lines (markets, petrol stations) are not shown or heard; buying and selling work as before.",
                Help = "The shopkeepers' lines run hidden; buying and selling work as before.\n\nWhen a shop cannot pay for what you sell, a short note appears at the top instead: \"The shop does not have enough money for that.\" or \"The shop does not buy that.\"",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsLaikaDealer, Name = "No dialogs: Laika dealer", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The Laika dealer's lines are not shown or heard, nor the Laika fan's offer line.",
                Applies = ModApplies.Now,
            },
        };
    }
}

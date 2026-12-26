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
                Key = ModKeys.NoDialogsUncle, Name = "Dialogs hidden: uncle", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The uncle's lines are not shown, also in the tutorial.",
                Warning = true, WarningText = "No storytelling: the uncle's story and the tutorial's instructions are not shown.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsReception, Name = "Dialogs hidden: motel reception", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The motel receptionist's lines are not shown.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsGuests, Name = "Dialogs hidden: motel guests", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The motel guests' answers to a knock are not shown.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsBorder, Name = "Dialogs hidden: border guard", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The border guard's lines are not shown.",
                Help = "When he would ask for something, a short note appears at the top instead, for example:\n- \"Hand over your passport at the guard's window.\"\n- \"Fine to pay: 50 (4 banned, 1 stolen)\"\n- \"Choose a route in the travel book first.\"\n\nPay fines with the wallet at the guard's window. A fine for goods and a driving fine are paid together when the wallet covers both.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsShops, Name = "Dialogs hidden: shopkeepers", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The shopkeepers' lines (markets, petrol stations) are not shown.",
                Help = "When a shop cannot pay for what you sell, or does not buy it, a short note appears at the top instead.",
                Applies = ModApplies.Now,
            },
            new ModInfo
            {
                Key = ModKeys.NoDialogsLaikaDealer, Name = "Dialogs hidden: Laika dealer", Tab = ModTab.QualityOfLife, Category = "Dialogs",
                Description = "The Laika dealer's and the Laika fan's lines are not shown.",
                Applies = ModApplies.Now,
            },
        };
    }
}

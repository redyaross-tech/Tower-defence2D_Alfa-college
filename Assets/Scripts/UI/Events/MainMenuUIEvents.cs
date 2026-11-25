namespace UIToolkitDemo
{
    // ── Screen navigation ─────────────────────────────────────────────────────
    public struct HomeScreenShownEvent           { }
    public struct CharScreenShownEvent           { }
    public struct InfoScreenShownEvent           { }
    public struct ShopScreenShownEvent           { }
    /// <summary>Shop opened via the OptionsBar currency buttons (not the nav bar tab).</summary>
    public struct OptionsBarShopScreenShownEvent { }
    public struct MailScreenShownEvent           { }
    public struct SettingsScreenShownEvent       { }
    public struct InventoryScreenShownEvent      { }
    public struct SettingsScreenHiddenEvent      { }
    public struct InventoryScreenHiddenEvent     { }
    public struct GameScreenShownEvent           { }

    // ── View tracking ─────────────────────────────────────────────────────────
    public struct CurrentScreenChangedEvent      { public MenuScreen Screen; }
    public struct CurrentViewChangedEvent        { public string ViewName; }

    /// <summary>Tells a TabbedMenu to reset to its first tab.</summary>
    public struct TabbedUIResetEvent             { public string ScreenName; }
}

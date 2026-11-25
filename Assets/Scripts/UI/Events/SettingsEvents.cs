namespace UIToolkitDemo
{
    // ── Settings screen lifecycle ─────────────────────────────────────────────
    public struct SettingsShownEvent       { }

    // ── Reset actions ─────────────────────────────────────────────────────────
    public struct PlayerFundsResetEvent    { }
    public struct PlayerLevelResetEvent    { }

    // ── Data flow: View ↔ Controller ↔ Listeners ─────────────────────────────
    /// <summary>Sync previously saved GameData from the controller into the Settings UI.</summary>
    public struct GameDataLoadedEvent      { public GameData Data; }

    /// <summary>Sent by a view to request the current GameData from GameDataManager.</summary>
    public struct GameDataRequestedEvent   { }

    /// <summary>Sent by GameDataManager in response to GameDataRequestedEvent.</summary>
    public struct GameDataReceivedEvent    { public GameData Data; }

    /// <summary>Pass updated GameData from the Settings UI back to the controller.</summary>
    public struct UIGameDataUpdatedEvent   { public GameData Data; }

    /// <summary>
    /// Broadcast updated settings to all listeners (AudioManager, GameDataManager, GameScreen, etc.).
    /// Merges the former SettingsEvents.SettingsUpdated and GameplayEvents.SettingsUpdated.
    /// </summary>
    public struct SettingsUpdatedEvent     { public GameData Settings; }

    // ── Theme ─────────────────────────────────────────────────────────────────
    public struct ThemeSelectedEvent       { public string ThemeName; }

    // ── FPS / frame-rate ─────────────────────────────────────────────────────
    public struct FpsCounterToggledEvent   { public bool IsEnabled; }
    public struct TargetFrameRateSetEvent  { public int FrameRate; }
}

using UnityEngine.UIElements;

namespace UIToolkitDemo
{
    // ── Win / Lose ───────────────────────────────────────────────────────────
    public struct WinScreenShownEvent        { }
    public struct LoseScreenShownEvent       { }

    /// <summary>Fired when a character dies; hides their card from the GameScreen.</summary>
    public struct CharacterCardHiddenEvent   { public UnitController Unit; }

    // ── Settings bridge (GameScreen ↔ GameScreenController) ──────────────────
    // NOTE: SettingsUpdatedEvent lives in SettingsEvents.cs (merged source).
    public struct SettingsLoadedEvent        { }

    // ── Pause / Resume / Quit ─────────────────────────────────────────────────
    /// <summary>Pause the game; Delay is seconds before the pause takes effect.</summary>
    public struct GamePausedEvent            { public float Delay; }
    public struct GameResumedEvent           { }
    public struct GameQuitEvent              { }
    public struct GameRestartedEvent         { }

    // ── In-game audio sliders ─────────────────────────────────────────────────
    public struct MusicVolumeChangedEvent    { public float Volume; }
    public struct SfxVolumeChangedEvent      { public float Volume; }

    // ── Potion healing ────────────────────────────────────────────────────────
    /// <summary>A healing potion was dropped onto a VisualElement heal slot.</summary>
    public struct SlotHealedEvent            { public VisualElement Slot; }
    public struct HealingPotionUpdatedEvent  { public int Count; }
}

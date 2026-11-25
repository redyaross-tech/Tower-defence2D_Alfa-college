using System.Collections.Generic;

namespace UIToolkitDemo
{
    // ── Character screen navigation ──────────────────────────────────────────
    public struct NextCharacterSelectedEvent { }
    public struct LastCharacterSelectedEvent { }
    public struct CharScreenStartedEvent     { }
    public struct CharScreenEndedEvent       { }

    /// <summary>Open the Inventory at a specific gear slot index.</summary>
    public struct InventoryOpenedEvent       { public int SlotIndex; }

    // ── Gear management ──────────────────────────────────────────────────────
    /// <summary>Auto-equip requested from the CharScreen (no gear list provided).</summary>
    public struct CharGearAutoEquippedEvent  { }
    public struct GearAllUnequippedEvent     { }

    public struct GearItemUnequippedEvent    { public EquipmentSO Gear; }
    public struct GearSlotUpdatedEvent       { public EquipmentSO Gear; public int SlotIndex; }
    public struct CharacterAutoEquippedEvent { public CharacterData Character; }

    /// <summary>Fired once on startup with the full character roster and their starting gear.</summary>
    public struct GearDataInitializedEvent   { public List<CharacterData> Characters; }

    // ── Level-up flow ────────────────────────────────────────────────────────
    public struct LevelUpClickedEvent        { }
    public struct LevelUpButtonEnabledEvent  { public bool IsEnabled; }
    public struct CharacterLeveledUpEvent    { public bool Success; }
    public struct LevelIncrementedEvent      { public CharacterData Character; }
    public struct LevelUpdatedEvent          { public float Level; }
    public struct LevelPotionUsedEvent       { public CharacterData Character; }

    // ── Display ──────────────────────────────────────────────────────────────
    public struct PreviewInitializedEvent    { }
    public struct CharacterShownEvent        { public CharacterData Character; }
}

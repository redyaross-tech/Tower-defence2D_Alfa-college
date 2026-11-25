using System.Collections.Generic;

namespace UIToolkitDemo
{
    public struct GearItemClickedEvent           { public GearItemComponent Item; }
    public struct InventoryScreenEnabledEvent    { }
    public struct GearSelectedEvent              { public EquipmentSO Gear; }
    public struct GearFilteredEvent              { public Rarity GearRarity; public EquipmentType GearType; }
    public struct InventorySetupEvent            { }
    public struct InventoryUpdatedEvent          { public List<EquipmentSO> Items; }

    /// <summary>Auto-equip list supplied by InventoryScreenController to CharScreenController.</summary>
    public struct InventoryGearAutoEquippedEvent { public List<EquipmentSO> GearList; }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UIToolkitDemo
{
    /// <summary>
    /// Non-UI logic for the Inventory Screen.
    /// </summary>
    public class InventoryScreenController : MonoBehaviour
    {
        [Tooltip("Path within the Resources folders for Equipment ScriptableObjects.")]
        [SerializeField] string m_ResourcePath = "GameData/Equipment";

        [SerializeField] List<EquipmentSO> m_AllGear;
        List<EquipmentSO> m_UnequippedGear = new List<EquipmentSO>();
        List<EquipmentSO> m_EquippedGear = new List<EquipmentSO>();

        void OnEnable()
        {
            EventBus<InventoryScreenEnabledEvent>.Register(OnInventoryScreenEnabled);
            EventBus<GearFilteredEvent>.Register(OnGearFiltered);
            EventBus<GearSelectedEvent>.Register(OnGearEquipped);

            EventBus<GearDataInitializedEvent>.Register(OnGearInitialized);
            EventBus<GearItemUnequippedEvent>.Register(OnGearUnequipped);
            EventBus<CharacterAutoEquippedEvent>.Register(OnCharacterAutoEquipped);
        }

        void OnDisable()
        {
            EventBus<InventoryScreenEnabledEvent>.Deregister(OnInventoryScreenEnabled);
            EventBus<GearFilteredEvent>.Deregister(OnGearFiltered);
            EventBus<GearSelectedEvent>.Deregister(OnGearEquipped);

            EventBus<GearDataInitializedEvent>.Deregister(OnGearInitialized);
            EventBus<GearItemUnequippedEvent>.Deregister(OnGearUnequipped);
            EventBus<CharacterAutoEquippedEvent>.Deregister(OnCharacterAutoEquipped);
        }

        void Awake()
        {
            m_AllGear = LoadGearData();
            m_UnequippedGear = SortGearList(m_AllGear);
        }

        // load the Equipment ScriptableObject data from the Resources directory (default = Resources/GameData/Equipment)
        List<EquipmentSO> LoadGearData()
        {
            m_AllGear.AddRange(Resources.LoadAll<EquipmentSO>(m_ResourcePath));
            return SortGearList(m_AllGear);
        }

        // sort and display unequipped gear
        void UpdateInventory(List<EquipmentSO> gearToShow)
        {
            m_UnequippedGear = SortGearList(m_UnequippedGear);
            EventBus<InventoryUpdatedEvent>.Raise(new InventoryUpdatedEvent { Items = gearToShow });
        }

        // returns a new list, filtered by specific Rarity and EquipmentType
        List<EquipmentSO> FilterGearList(List<EquipmentSO> gearList, Rarity rarity, EquipmentType gearType)
        {
            List<EquipmentSO> filteredList = gearList;

            if (rarity != Rarity.All)
            {
                filteredList = filteredList.Where(x => x.rarity == rarity).ToList();
            }

            if (gearType != EquipmentType.All)
            {
                filteredList = filteredList.Where(x => x.equipmentType == gearType).ToList();
            }

            return filteredList;
        }

        // sorts a list of gear by Rarity and then EquipmentType
        List<EquipmentSO> SortGearList(List<EquipmentSO> gearToSort)
        {
            if (gearToSort.Count <= 1)
                return gearToSort;

            return gearToSort.OrderBy(x => x.rarity).ThenBy(x => x.equipmentType).ToList();
        }

        // returns the rarest gear of a specific Equipment Type
        public EquipmentSO GetBestByType(EquipmentType gearType, List<EquipmentSO> gearList)
        {
            EquipmentSO gearToReturn = null;
            foreach (EquipmentSO g in gearList)
            {
                if (g.equipmentType != gearType)
                    continue;

                if (gearToReturn == null || (int)g.rarity > (int)gearToReturn.rarity)
                    gearToReturn = g;
            }
            return gearToReturn;
        }

        // return list of a character's unused Equipment Types
        public List<EquipmentType> GetUnusedTypes(CharacterData charData)
        {
            List<EquipmentType> unusedTypes = new List<EquipmentType>() { EquipmentType.Weapon, EquipmentType.Shield, EquipmentType.Helmet, EquipmentType.Gloves, EquipmentType.Boots };

            for (int i = 0; i < charData.GearData.Length; i++)
            {
                if (charData.GearData[i] != null)
                    unusedTypes.Remove(charData.GearData[i].equipmentType);
            }

            return unusedTypes;
        }

        // returns a list of best available gear to fill in a character's empty gear slots
        public List<EquipmentSO> GetUnusedGear(CharacterData charData)
        {
            List<EquipmentSO> unusedGear = new List<EquipmentSO>();
            List<EquipmentType> unusedTypes = GetUnusedTypes(charData);

            int slotsToFill = charData.GearData.Count(s => s == null);

            for (int i = 0; i < unusedTypes.Count; i++)
            {
                if (slotsToFill <= 0)
                    break;

                EquipmentSO nextGear = GetBestByType(unusedTypes[i], m_UnequippedGear);
                if (nextGear != null)
                {
                    unusedGear.Add(nextGear);
                    slotsToFill--;
                }
            }

            return unusedGear;
        }

        // fill in the next empty GearData slot on the CharacterData
        void EquipGear(CharacterData charData, EquipmentSO gearToEquip)
        {
            if (gearToEquip == null)
                return;

            if (!m_UnequippedGear.Contains(gearToEquip))
                return;

            for (int i = 0; i < charData.GearData.Length; i++)
            {
                if (charData.GearData[i] == null)
                {
                    charData.GearData[i] = gearToEquip;
                    m_UnequippedGear.Remove(gearToEquip);
                    m_EquippedGear.Add(gearToEquip);
                    break;
                }
            }
        }

        // load up a Character's preferred Gear (from base data)
        void SetupDefaultGear(CharacterData charData)
        {
            EquipGear(charData, charData.CharacterBaseData.DefaultWeapon);
            EquipGear(charData, charData.CharacterBaseData.DefaultShieldAndArmor);
            EquipGear(charData, charData.CharacterBaseData.DefaultHelmet);
            EquipGear(charData, charData.CharacterBaseData.DefaultGloves);
            EquipGear(charData, charData.CharacterBaseData.DefaultBoots);
        }

        // event handling methods
        void OnInventoryScreenEnabled(InventoryScreenEnabledEvent _)
        {
            UpdateInventory(m_UnequippedGear);
        }

        void OnGearFiltered(GearFilteredEvent evt)
        {
            List<EquipmentSO> filteredGear = FilterGearList(m_UnequippedGear, evt.GearRarity, evt.GearType);
            UpdateInventory(filteredGear);
        }

        // update the inventory if we equip the gear from the UI
        void OnGearEquipped(GearSelectedEvent evt)
        {
            EquipmentSO gearToEquip = evt.Gear;
            if (gearToEquip == null)
                return;

            m_UnequippedGear.Remove(gearToEquip);
            m_EquippedGear.Add(gearToEquip);

            EventBus<InventoryUpdatedEvent>.Raise(new InventoryUpdatedEvent { Items = m_UnequippedGear });
        }

        // update and sort the inventory after unequipping
        void OnGearUnequipped(GearItemUnequippedEvent evt)
        {
            EquipmentSO gearToUnequip = evt.Gear;
            if (gearToUnequip == null)
                return;

            m_UnequippedGear.Add(gearToUnequip);
            m_EquippedGear.Remove(gearToUnequip);

            m_UnequippedGear = SortGearList(m_UnequippedGear);
        }

        // search unused inventory to fill character's empty gear slots
        void OnCharacterAutoEquipped(CharacterAutoEquippedEvent evt)
        {
            CharacterData charData = evt.Character;
            if (charData == null)
                return;

            List<EquipmentSO> gearToEquip = GetUnusedGear(charData);

            foreach (EquipmentSO gearData in gearToEquip)
            {
                // Reuse the equip logic (pass a synthetic event)
                OnGearEquipped(new GearSelectedEvent { Gear = gearData });
            }

            EventBus<InventoryGearAutoEquippedEvent>.Raise(new InventoryGearAutoEquippedEvent { GearList = gearToEquip });
        }

        // set up default gear data
        void OnGearInitialized(GearDataInitializedEvent evt)
        {
            foreach (CharacterData charData in evt.Characters)
            {
                SetupDefaultGear(charData);
            }

            EventBus<InventorySetupEvent>.Raise(default);
        }
    }
}

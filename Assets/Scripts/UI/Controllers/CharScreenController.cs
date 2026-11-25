using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace UIToolkitDemo
{
    /// <summary>
    /// Controls the logic for managing the character screen, including character previews, gear management, and leveling up.
    /// Handles character selection, inventory interactions, and event-driven updates to the UI.
    /// </summary>

    public class CharScreenController : MonoBehaviour
    {
        [Tooltip("Characters to choose from.")]
        [SerializeField] List<CharacterData> m_Characters;

        [Tooltip("Parent transform for all character previews.")]
        [SerializeField] Transform m_PreviewTransform;

        [Header("Inventory")]
        [Tooltip("Check this option to allow only one type of gear (armor, weapon, etc.) per character.")]
        [SerializeField] bool m_UnequipDuplicateGearType;

        [Header("Level Up")]
        [SerializeField] [Tooltip("Controls playback of level up FX.")] PlayableDirector m_LevelUpPlayable;

        public CharacterData CurrentCharacter { get => m_Characters[m_CurrentIndex]; }

        /// <summary>
        /// Current level-meter data shared with UIManager (replaces the old Func&lt;LevelMeterData&gt; query).
        /// UIManager reads this once during SetupViews; subsequent mutations are visible because
        /// LevelMeterData is a class (reference type).
        /// </summary>
        public static LevelMeterData CurrentLevelMeterData { get; private set; }

        // statics survive a disabled domain reload, so clear them on play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            CurrentLevelMeterData = null;
        }

        int m_CurrentIndex;
        int m_ActiveGearSlot;

        LevelMeterData m_LevelMeterData;

        /// <summary>
        /// Registers event callbacks when the screen is enabled.
        /// </summary>
        void OnEnable()
        {
            EventBus<LevelIncrementedEvent>.Register(OnLevelIncremented);

            EventBus<CharScreenStartedEvent>.Register(OnCharScreenStarted);
            EventBus<CharScreenEndedEvent>.Register(OnCharScreenEnded);
            EventBus<NextCharacterSelectedEvent>.Register(OnNextCharacterSelected);
            EventBus<LastCharacterSelectedEvent>.Register(OnLastCharacterSelected);
            EventBus<InventoryOpenedEvent>.Register(OnInventoryOpened);
            EventBus<CharGearAutoEquippedEvent>.Register(OnCharGearAutoEquipped);
            EventBus<GearAllUnequippedEvent>.Register(OnGearUnequipped);
            EventBus<LevelUpClickedEvent>.Register(OnLevelUpClicked);
            EventBus<CharacterLeveledUpEvent>.Register(OnCharacterLeveledUp);

            EventBus<GearSelectedEvent>.Register(OnGearSelected);
            EventBus<InventoryGearAutoEquippedEvent>.Register(OnInventoryGearAutoEquipped);

            EventBus<PlayerLevelResetEvent>.Register(OnResetPlayerLevel);
        }

        /// <summary>
        /// Unregisters event callbacks when the screen is disabled to prevent memory leaks.
        /// </summary>
        void OnDisable()
        {
            EventBus<LevelIncrementedEvent>.Deregister(OnLevelIncremented);

            EventBus<CharScreenStartedEvent>.Deregister(OnCharScreenStarted);
            EventBus<CharScreenEndedEvent>.Deregister(OnCharScreenEnded);
            EventBus<NextCharacterSelectedEvent>.Deregister(OnNextCharacterSelected);
            EventBus<LastCharacterSelectedEvent>.Deregister(OnLastCharacterSelected);
            EventBus<InventoryOpenedEvent>.Deregister(OnInventoryOpened);
            EventBus<CharGearAutoEquippedEvent>.Deregister(OnCharGearAutoEquipped);
            EventBus<GearAllUnequippedEvent>.Deregister(OnGearUnequipped);
            EventBus<LevelUpClickedEvent>.Deregister(OnLevelUpClicked);
            EventBus<CharacterLeveledUpEvent>.Deregister(OnCharacterLeveledUp);

            EventBus<GearSelectedEvent>.Deregister(OnGearSelected);
            EventBus<InventoryGearAutoEquippedEvent>.Deregister(OnInventoryGearAutoEquipped);

            EventBus<PlayerLevelResetEvent>.Deregister(OnResetPlayerLevel);
        }

        /// <summary>
        /// Initializes character previews by instantiating visual representations for each character.
        /// </summary>
        void Awake()
        {
            InitializeCharPreview();
            SetupLevelMeter();
        }

        void Start()
        {
            // Notify InventoryScreenController
            EventBus<GearDataInitializedEvent>.Raise(new GearDataInitializedEvent { Characters = m_Characters });
        }

        /// <summary>
        /// Sets up the initial gear data for each character and notifies the inventory system.
        /// </summary>
        void UpdateView()
        {
            if (m_Characters.Count == 0)
                return;

            // show the Character Prefab
            EventBus<CharacterShownEvent>.Raise(new CharacterShownEvent { Character = CurrentCharacter });

            // update the four gear slots
            UpdateGearSlots();
        }

        // character preview methods — kept public for any direct callers; EventBus wrappers below.
        public void SelectNextCharacter()
        {
            if (m_Characters.Count == 0)
                return;

            ShowCharacterPreview(false);

            m_CurrentIndex++;
            if (m_CurrentIndex >= m_Characters.Count)
                m_CurrentIndex = 0;

            // select next character from m_Characters and refresh the CharScreen
            UpdateView();
        }

        public void SelectLastCharacter()
        {
            if (m_Characters.Count == 0)
                return;

            ShowCharacterPreview(false);

            m_CurrentIndex--;
            if (m_CurrentIndex < 0)
                m_CurrentIndex = m_Characters.Count - 1;

            // select last character from m_Characters and refresh the CharScreen
            UpdateView();
        }

        /// <summary>
        /// Initializes character previews.
        /// </summary>
        void InitializeCharPreview()
        {
            foreach (CharacterData charData in m_Characters)
            {
                if (charData == null)
                {
                    Debug.LogWarning("[CharScreenController] InitializeCharPreview Warning: Missing character data.");
                    continue;
                }
                GameObject previewInstance = Instantiate(charData.CharacterBaseData.CharacterVisualsPrefab, m_PreviewTransform);

                previewInstance.transform.localPosition = Vector3.zero;
                previewInstance.transform.localRotation = Quaternion.identity;
                previewInstance.transform.localScale = Vector3.one;
                charData.PreviewInstance = previewInstance;
                previewInstance.gameObject.SetActive(false);
            }

            EventBus<PreviewInitializedEvent>.Raise(default);
        }

        /// <summary>
        /// Displays the preview for the currently selected character.
        /// </summary>
        void ShowCharacterPreview(bool state)
        {
            if (m_Characters.Count == 0)
                return;

            CharacterData currentCharacter = m_Characters[m_CurrentIndex];
            currentCharacter.PreviewInstance.gameObject.SetActive(state);
        }

        /// <summary>
        /// Updates the character's gear slots on the screen.
        /// </summary>
        void UpdateGearSlots()
        {
            if (CurrentCharacter == null)
                return;

            for (int i = 0; i < CurrentCharacter.GearData.Length; i++)
            {
                EventBus<GearSlotUpdatedEvent>.Raise(new GearSlotUpdatedEvent { Gear = CurrentCharacter.GearData[i], SlotIndex = i });
            }
        }

        /// <summary>
        /// Removes a specific EquipmentType (helmet, shield/armor, weapon, gloves, boots) from a character;
        /// use this to prevent duplicate gear types from appearing in the inventory.
        /// </summary>
        /// <param name="typeToRemove">EquipmentType to remove.</param>
        public void RemoveGearType(EquipmentType typeToRemove)
        {
            if (CurrentCharacter == null)
                return;

            // Remove type from each character's inventory slot if found and notify the CharView
            for (int i = 0; i < CurrentCharacter.GearData.Length; i++)
            {
                if (CurrentCharacter.GearData[i] != null && CurrentCharacter.GearData[i].equipmentType == typeToRemove)
                {
                    EventBus<GearItemUnequippedEvent>.Raise(new GearItemUnequippedEvent { Gear = CurrentCharacter.GearData[i] });

                    CurrentCharacter.GearData[i] = null;

                    EventBus<GearSlotUpdatedEvent>.Raise(new GearSlotUpdatedEvent { Gear = null, SlotIndex = i });
                }
            }
        }

        // Character level methods

        /// <summary>
        /// Calculates and returns the total levels of all characters.
        /// </summary>
        int GetTotalLevels()
        {
            int totalLevels = 0;
            foreach (CharacterData charData in m_Characters)
            {
                totalLevels += charData.CurrentLevel;
            }
            return totalLevels;
        }

        /// <summary>
        /// Sets up the level meter data, tracking the total levels of all characters.
        /// Exposes the object as a static property so UIManager can read it directly
        /// without a Func query (LevelMeterData is a class; mutations are reflected automatically).
        /// </summary>
        void SetupLevelMeter()
        {
            m_LevelMeterData = new LevelMeterData(GetTotalLevels());
            CurrentLevelMeterData = m_LevelMeterData;
        }

        /// <summary>
        /// Updates the level meter to reflect any changes in the total character levels.
        /// </summary>
        void UpdateLevelMeter()
        {
            m_LevelMeterData.TotalLevels = GetTotalLevels();
        }

        // Event-handling methods

        /// <summary>
        /// Resets the level of all characters and updates the screen to reflect the changes.
        /// </summary>
        void OnResetPlayerLevel(PlayerLevelResetEvent _)
        {
            foreach (CharacterData charData in m_Characters)
            {
                charData.CurrentLevel = 0;
            }
            EventBus<CharacterShownEvent>.Raise(new CharacterShownEvent { Character = CurrentCharacter });
            UpdateLevelMeter();
        }

        // EventBus wrappers for public navigation methods (preserve the public parameterless API)
        void OnNextCharacterSelected(NextCharacterSelectedEvent _) => SelectNextCharacter();
        void OnLastCharacterSelected(LastCharacterSelectedEvent _) => SelectLastCharacter();

        void OnCharScreenStarted(CharScreenStartedEvent _)
        {
            UpdateView();
            ShowCharacterPreview(true);
        }

        void OnCharScreenEnded(CharScreenEndedEvent _)
        {
            ShowCharacterPreview(false);
        }

        // click the level up button
        void OnLevelUpClicked(LevelUpClickedEvent _)
        {
            // notify GameDataManager that we want to spend LevelUpPotion
            EventBus<LevelPotionUsedEvent>.Raise(new LevelPotionUsedEvent { Character = CurrentCharacter });
        }

        // update the character stats UI
        void OnLevelIncremented(LevelIncrementedEvent evt)
        {
            if (evt.Character == CurrentCharacter)
            {
                EventBus<CharacterShownEvent>.Raise(new CharacterShownEvent { Character = CurrentCharacter });
                UpdateLevelMeter();
            }
        }

        /// <summary>
        /// Handles the result of a character leveling up, incrementing their level and playing visual effects.
        /// </summary>
        void OnCharacterLeveledUp(CharacterLeveledUpEvent evt)
        {
            if (evt.Success)
            {
                CurrentCharacter.IncrementLevel();

                // Play back the FX sequence
                m_LevelUpPlayable.Play();
            }
        }

        /// <summary>
        /// Track the gear slot used to open the Inventory
        /// </summary>
        void OnInventoryOpened(InventoryOpenedEvent evt)
        {
            m_ActiveGearSlot = evt.SlotIndex;
        }

        /// <summary>
        /// Equips selected gear to the active gear slot and updates the UI.
        /// </summary>
        void OnGearSelected(GearSelectedEvent evt)
        {
            EquipmentSO gearObject = evt.Gear;

            // If Slot already has an item, notify the InventoryScreenController and return it to the inventory
            if (CurrentCharacter.GearData[m_ActiveGearSlot] != null)
            {
                EventBus<GearItemUnequippedEvent>.Raise(new GearItemUnequippedEvent { Gear = CurrentCharacter.GearData[m_ActiveGearSlot] });
                CurrentCharacter.GearData[m_ActiveGearSlot] = null;
            }

            // Remove any duplicate EquipmentTypes (only permit one type of helmet, shield/armor, weapon, gloves, or boots)
            if (m_UnequipDuplicateGearType)
            {
                RemoveGearType(gearObject.equipmentType);
            }

            // Set the Gear into the active slot
            CurrentCharacter.GearData[m_ActiveGearSlot] = gearObject;

            // Notify CharScreen to update
            EventBus<GearSlotUpdatedEvent>.Raise(new GearSlotUpdatedEvent { Gear = gearObject, SlotIndex = m_ActiveGearSlot });
        }

        /// <summary>
        /// Unequip all gear slots.
        /// </summary>
        void OnGearUnequipped(GearAllUnequippedEvent _)
        {
            for (int i = 0; i < CurrentCharacter.GearData.Length; i++)
            {
                // If we currently have Equipment in one of the four gear slots, remove it
                if (CurrentCharacter.GearData[i] != null)
                {
                    // Notifies the InventoryScreenController to unequip gear and update lists
                    EventBus<GearItemUnequippedEvent>.Raise(new GearItemUnequippedEvent { Gear = CurrentCharacter.GearData[i] });

                    // Clear the Equipment from the character's gear data
                    CurrentCharacter.GearData[i] = null;

                    // Notify the CharScreen UI to update
                    EventBus<GearSlotUpdatedEvent>.Raise(new GearSlotUpdatedEvent { Gear = null, SlotIndex = i });
                }
            }
        }

        /// <summary>
        /// Auto-equips gear for the current character (request came from CharScreen, no gear list).
        /// </summary>
        void OnCharGearAutoEquipped(CharGearAutoEquippedEvent _)
        {
            EventBus<CharacterAutoEquippedEvent>.Raise(new CharacterAutoEquippedEvent { Character = CurrentCharacter });
        }

        /// <summary>
        /// Automatically equips a provided gear list to the character's empty gear slots.
        /// </summary>
        void OnInventoryGearAutoEquipped(InventoryGearAutoEquippedEvent evt)
        {
            if (CurrentCharacter == null)
                return;

            int gearCounter = 0;
            List<EquipmentSO> gearToEquip = evt.GearList;

            for (int i = 0; i < CurrentCharacter.GearData.Length; i++)
            {
                if (CurrentCharacter.GearData[i] == null && gearCounter < gearToEquip.Count)
                {
                    CurrentCharacter.GearData[i] = gearToEquip[gearCounter];

                    // notify the CharView to update
                    EventBus<GearSlotUpdatedEvent>.Raise(new GearSlotUpdatedEvent { Gear = gearToEquip[gearCounter], SlotIndex = i });
                    gearCounter++;
                }
            }
        }
    }
}

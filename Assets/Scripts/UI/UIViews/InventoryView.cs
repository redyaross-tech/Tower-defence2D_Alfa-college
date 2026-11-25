using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace UIToolkitDemo
{
    /// <summary>
    /// Manages inventory UI including filtering and selection state.
    /// Filter dropdowns use localized strings.
    /// </summary>
    public class InventoryView : UIView
    {
        /// <summary>
        /// These arrays define the internal values used for filtering. Using arrays allows us to 
        /// stay in sync with the localization table keys (e.g. "Inventory_Rarity_Common") and maintain
        /// dropdown order.
        /// </summary>
        public static readonly string[] RarityKeys = { "All", "Common", "Rare", "Special" };
        public static readonly string[] SlotTypeKeys = { "All", "Weapon", "Shield", "Helmet", "Boots", "Gloves" };

        ScrollView m_ScrollViewParent;

        VisualElement m_InventoryBackButton;
        VisualElement m_InventoryPanel;

        DropdownField m_InventoryRarityDropdown;
        DropdownField m_InventorySlotTypeDropdown;

        // Template asset for each gear item 
        VisualTreeAsset m_GearItemAsset;

        // Actively checked gear
        GearItemComponent m_SelectedGear;

        public InventoryView(VisualElement topElement): base(topElement)
        {
            EventBus<GearItemClickedEvent>.Register(OnGearItemClicked);
            EventBus<InventoryUpdatedEvent>.Register(OnInventoryUpdated);

            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;

            m_GearItemAsset = Resources.Load("GearItem") as VisualTreeAsset;
        }

        void OnSelectedLocaleChanged(Locale obj)
        {
            UpdateLocalizedText();
        }

        public override void Dispose()
        {
            base.Dispose();
            EventBus<GearItemClickedEvent>.Deregister(OnGearItemClicked);
            EventBus<InventoryUpdatedEvent>.Deregister(OnInventoryUpdated);

            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;

            UnregisterButtonCallbacks();
        }
        
        
        protected override void SetVisualElements()
        {
            base.SetVisualElements();

            m_InventoryBackButton = m_TopElement.Q("inventory__back-button");
            m_InventoryPanel = m_TopElement.Q("inventory__screen");
            m_InventoryRarityDropdown = m_TopElement.Q<DropdownField>("inventory__rarity-dropdown");
            m_InventorySlotTypeDropdown = m_TopElement.Q<DropdownField>("inventory__slot-type-dropdown");

            // define row elements under the scrollview
            m_ScrollViewParent = m_TopElement.Q<ScrollView>("inventory__scrollview");

            UpdateLocalizedText();
        }

        protected override void RegisterButtonCallbacks()
        {
            m_InventoryBackButton.RegisterCallback<ClickEvent>(CloseWindow);

            // register callbacks when value in a dropdown field changes
            m_InventoryRarityDropdown.RegisterValueChangedCallback(UpdateFilters);
            m_InventorySlotTypeDropdown.RegisterValueChangedCallback(UpdateFilters);
        }

        // Optional: Unregistering the button callbacks is not strictly necessary
        // in most cases and depends on your application's lifecycle management.
        // You can choose to unregister them if needed for specific scenarios.
        protected void UnregisterButtonCallbacks()
        {
            m_InventoryBackButton.UnregisterCallback<ClickEvent>(CloseWindow);

            // register callbacks when value in a dropdown field changes
            m_InventoryRarityDropdown.UnregisterValueChangedCallback(UpdateFilters);
            m_InventorySlotTypeDropdown.UnregisterValueChangedCallback(UpdateFilters);
        }

        // convert string to Rarity enum
        Rarity GetRarity(string rarityString)
        {

            Rarity rarity = Rarity.Common;

            if (!Enum.TryParse<Rarity>(rarityString, out rarity))
            {
                Debug.LogWarning("String " + rarityString + " failed to convert");
            }
            return rarity;
        }

        // convert string to EquipmentType enum
        EquipmentType GetGearType(string gearTypeString)
        {

            EquipmentType gearType = EquipmentType.Weapon;

            if (!Enum.TryParse<EquipmentType>(gearTypeString, out gearType))
            {
                Debug.LogWarning("Converted " + gearTypeString + " failed to convert");
            }
            return gearType;
        }

       
        /// <summary>
        /// Callback wired to both dropdowns; delegates to ApplyFilters.
        /// </summary>
        void UpdateFilters(ChangeEvent<string> evt) => ApplyFilters();

        /// <summary>
        /// Reads the current dropdown indices and raises a filter event. Uses array indices rather
        /// than string values to maintain correct mapping to localized display text.
        /// </summary>
        void ApplyFilters()
        {
            string gearTypeKey = SlotTypeKeys[m_InventorySlotTypeDropdown.index];
            string rarityKey = RarityKeys[m_InventoryRarityDropdown.index];

            EquipmentType gearType = GetGearType(gearTypeKey);
            Rarity rarity = GetRarity(rarityKey);

            EventBus<GearFilteredEvent>.Raise(new GearFilteredEvent { GearRarity = rarity, GearType = gearType });
        }

        // loop through the available slots and create a button for each gear item
        void ShowGearItems(List<EquipmentSO> gearToShow)
        {

            // Find the element under the ScrollView to store gear item buttons and clear existing inventory
            VisualElement contentContainer = m_ScrollViewParent.Q<VisualElement>("unity-content-container");
            contentContainer.Clear();

            for (int i = 0; i < gearToShow.Count; i++)
            {
                CreateGearItemButton(gearToShow[i], contentContainer);
            }
        }

        // generate one item for the inventory and add a clickable button to select it
        void CreateGearItemButton(EquipmentSO gearData, VisualElement container)
        {
            if (container == null)
            {
                Debug.LogWarning("InventoryScreen.CreateGearItemButton: missing parent element");
                return;
            }

            TemplateContainer gearUIElement = m_GearItemAsset.Instantiate();
            gearUIElement.AddToClassList("gear-item-spacing");

            GearItemComponent gearItem = new GearItemComponent(gearData);

            // set visual element for gearItemComponent
            gearItem.SetVisualElements(gearUIElement);
            gearItem.SetGameData(gearUIElement);
            gearItem.RegisterButtonCallbacks();

            // add to the parent element
            container.Add(gearUIElement);
        }

        // select or deselect an item
        void SelectGearItem(GearItemComponent gearItem, bool state)
        {
            if (gearItem == null)
                return;

            m_SelectedGear = (state) ? gearItem : null;
            gearItem.CheckItem(state);
        }

        // methods to hide and show the screen
        public override void Show()
        {
            base.Show();

            EventBus<InventoryScreenEnabledEvent>.Raise(default);
            ApplyFilters();

            // add short transition
            m_InventoryPanel.style.scale = new StyleScale(new Scale(new Vector2(0.1f, 0.1f)));
            m_InventoryPanel.experimental.animation.Scale(1f, 200);
        }

        void CloseWindow(ClickEvent evt)
        {
            Hide();
        }

        public override void Hide()
        {
            base.Hide();

            AudioManager.PlayDefaultButtonSound();

            // set the selected Gear, notify the InventoryScreenController
            if (m_SelectedGear != null)
                EventBus<GearSelectedEvent>.Raise(new GearSelectedEvent { Gear = m_SelectedGear.GearData });

            m_SelectedGear = null;

        }

        // event handling methods
        void OnInventoryUpdated(InventoryUpdatedEvent evt)
        {
            ShowGearItems(evt.Items);
        }

        void OnGearItemClicked(GearItemClickedEvent evt)
        {
            AudioManager.PlayAltButtonSound();

            SelectGearItem(m_SelectedGear, false);
            SelectGearItem(evt.Item, true);
        }
        
        void UpdateLocalizedText()
        {
            if (m_InventoryRarityDropdown == null || m_InventorySlotTypeDropdown == null)
                return;

            // Update Rarity dropdown using an extension method
            string[] rarityChoices = new string[]
            {
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_Rarity_All"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_Rarity_Common"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_Rarity_Rare"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_Rarity_Special")
            };
            m_InventoryRarityDropdown.UpdateLocalizedChoices(rarityChoices, RarityKeys[m_InventoryRarityDropdown.index], RarityKeys);

            // Update Slot Type dropdown using an extension method
            string[] slotTypeChoices = new string[]
            {
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_SlotType_All"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_SlotType_Weapon"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_SlotType_Shield"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_SlotType_Helmet"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_SlotType_Boots"),
                LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "Inventory_SlotType_Gloves")
            };
            m_InventorySlotTypeDropdown.UpdateLocalizedChoices( slotTypeChoices, SlotTypeKeys[m_InventorySlotTypeDropdown.index], SlotTypeKeys);
            
        }
        
    }
}
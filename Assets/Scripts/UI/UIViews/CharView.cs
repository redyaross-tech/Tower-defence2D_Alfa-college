using UnityEngine;
using UnityEngine.UIElements;
using Unity.Properties;

namespace UIToolkitDemo
{
    /// <summary>
    /// Manages the character view UI, including leveling up buttons, gear slots, and character stats.
    /// Uses a mix of event-driven updates (inventory) and runtime data binding (potion labels, character name, power).
    /// </summary>
    public class CharView : UIView
    {
        const string k_LevelUpButtonInactiveClass = "footer__level-up-button--inactive";
        const string k_LevelUpButtonClass = "footer__level-up-button";

        readonly Button[] m_GearSlots = new Button[4];
        readonly Sprite m_EmptyGearSlotSprite;

        Button m_LastCharButton;
        Button m_NextCharButton;
        Button m_AutoEquipButton;
        Button m_UnequipButton;
        Button m_LevelUpButton;

        Label m_CharacterLabel;
        Label m_PotionsForNextLevel;
        Label m_PotionCount;
        Label m_PowerLabel;

        VisualElement m_LevelUpButtonVFX;

        CharStatsView m_CharStatsView;

        /// <summary>
        /// Initializes the character view with the specified top-level UI element.
        /// </summary>
        public CharView(VisualElement topElement, GameIconsSO gameIcons) : base(topElement)
        {
            EventBus<LevelUpButtonEnabledEvent>.Register(OnLevelUpButtonEnabled);
            EventBus<CharacterShownEvent>.Register(OnCharacterUpdated);
            EventBus<GearSlotUpdatedEvent>.Register(OnGearSlotUpdated);

            EventBus<GameDataReceivedEvent>.Register(OnGameDataReceived);

            EventBus<GameDataRequestedEvent>.Raise(default);

            m_EmptyGearSlotSprite = gameIcons.emptyGearSlotIcon;

            m_CharStatsView = new CharStatsView(topElement.Q<VisualElement>("CharStatsWindow"), gameIcons);
            m_CharStatsView.Show();
        }

        void OnGameDataReceived(GameDataReceivedEvent evt)
        {
            BindGameDataToUI(evt.Data);
        }

        /// <summary>
        /// Add bindings to labels for potion count, potions for next level, character power, and name.
        /// </summary>
        void BindGameDataToUI(GameData gameData)
        {
            m_PowerLabel.SetBinding("text", new DataBinding()
            {
                dataSourcePath = new PropertyPath(nameof(CharacterData.CurrentPower)),
                bindingMode = BindingMode.ToTarget
            });

            m_CharacterLabel.SetBinding("text", new DataBinding()
            {
                dataSourcePath = new PropertyPath(nameof(CharacterData.CharacterName)),
                bindingMode = BindingMode.ToTarget
            });

            var potionBinding = new DataBinding()
            {
                dataSource = gameData,
                dataSourcePath = new PropertyPath(string.Empty),
                bindingMode = BindingMode.ToTarget
            };

            potionBinding.sourceToUiConverters.AddConverter((ref GameData data) =>
                FormatPotionCountLabel(data.LevelUpPotions));
            m_PotionCount.SetBinding("text", potionBinding);

            m_PotionsForNextLevel.SetBinding("text", new DataBinding()
            {
                dataSourcePath = new PropertyPath(nameof(CharacterData.PotionsForNextLevel)),
                bindingMode = BindingMode.ToTarget
            });
        }

        string FormatPotionCountLabel(uint potionCount)
        {
            if (m_PotionsForNextLevel == null)
            {
                Debug.LogWarning("[CharView] FormatPotionCountLabel: PotionsForNextLevel label is not set.");
                return potionCount.ToString();
            }

            string potionsForNextLevelString = m_PotionsForNextLevel.text.TrimStart('/');

            if (!string.IsNullOrEmpty(potionsForNextLevelString) &&
                int.TryParse(potionsForNextLevelString, out int potionsForNextLevel))
            {
                int potionsCount = (int)potionCount;

                m_PotionCount.style.color = (potionsForNextLevel > potionsCount)
                    ? new Color(0.88f, 0.36f, 0f)   // Orange — insufficient
                    : new Color(0.81f, 0.94f, 0.48f); // Green — sufficient
            }

            return potionCount.ToString();
        }

        /// <summary>
        /// Dispose of event handlers and clean up resources.
        /// </summary>
        public override void Dispose()
        {
            base.Dispose();

            EventBus<LevelUpButtonEnabledEvent>.Deregister(OnLevelUpButtonEnabled);
            EventBus<CharacterShownEvent>.Deregister(OnCharacterUpdated);
            EventBus<GearSlotUpdatedEvent>.Deregister(OnGearSlotUpdated);

            EventBus<GameDataReceivedEvent>.Deregister(OnGameDataReceived);

            UnregisterButtonCallbacks();
        }

        protected override void SetVisualElements()
        {
            base.SetVisualElements();

            m_GearSlots[0] = m_TopElement.Q<Button>("char-inventory__slot1");
            m_GearSlots[1] = m_TopElement.Q<Button>("char-inventory__slot2");
            m_GearSlots[2] = m_TopElement.Q<Button>("char-inventory__slot3");
            m_GearSlots[3] = m_TopElement.Q<Button>("char-inventory__slot4");

            m_NextCharButton  = m_TopElement.Q<Button>("char__next-button");
            m_LastCharButton  = m_TopElement.Q<Button>("char__last-button");
            m_AutoEquipButton = m_TopElement.Q<Button>("char__auto-equip-button");
            m_UnequipButton   = m_TopElement.Q<Button>("char__unequip-button");
            m_LevelUpButton   = m_TopElement.Q<Button>("char__level-up-button");
            m_LevelUpButtonVFX = m_TopElement.Q<VisualElement>("char__level-up-button-vfx");

            m_CharacterLabel      = m_TopElement.Q<Label>("char__label");
            m_PotionCount         = m_TopElement.Q<Label>("char__potion-count");
            m_PotionsForNextLevel = m_TopElement.Q<Label>("char__potion-to-advance");
            m_PowerLabel          = m_TopElement.Q<Label>("char__power-label");
        }

        protected override void RegisterButtonCallbacks()
        {
            m_GearSlots[0].RegisterCallback<ClickEvent>(ShowInventory);
            m_GearSlots[1].RegisterCallback<ClickEvent>(ShowInventory);
            m_GearSlots[2].RegisterCallback<ClickEvent>(ShowInventory);
            m_GearSlots[3].RegisterCallback<ClickEvent>(ShowInventory);

            m_NextCharButton.RegisterCallback<ClickEvent>(GoToNextCharacter);
            m_LastCharButton.RegisterCallback<ClickEvent>(GoToLastCharacter);

            m_AutoEquipButton.RegisterCallback<ClickEvent>(AutoEquipSlots);
            m_UnequipButton.RegisterCallback<ClickEvent>(UnequipSlots);
            m_LevelUpButton.RegisterCallback<ClickEvent>(LevelUpCharacter);
        }

        protected void UnregisterButtonCallbacks()
        {
            m_GearSlots[0].UnregisterCallback<ClickEvent>(ShowInventory);
            m_GearSlots[1].UnregisterCallback<ClickEvent>(ShowInventory);
            m_GearSlots[2].UnregisterCallback<ClickEvent>(ShowInventory);
            m_GearSlots[3].UnregisterCallback<ClickEvent>(ShowInventory);

            m_NextCharButton.UnregisterCallback<ClickEvent>(GoToNextCharacter);
            m_LastCharButton.UnregisterCallback<ClickEvent>(GoToLastCharacter);

            m_AutoEquipButton.UnregisterCallback<ClickEvent>(AutoEquipSlots);
            m_UnequipButton.UnregisterCallback<ClickEvent>(UnequipSlots);
            m_LevelUpButton.UnregisterCallback<ClickEvent>(LevelUpCharacter);
        }

        public override void Show()
        {
            base.Show();

            EventBus<TabbedUIResetEvent>.Raise(new TabbedUIResetEvent { ScreenName = "CharScreen" });
            EventBus<CharScreenStartedEvent>.Raise(default);
        }

        public override void Hide()
        {
            base.Hide();
            EventBus<CharScreenEndedEvent>.Raise(default);
        }

        void LevelUpCharacter(ClickEvent evt)
        {
            EventBus<LevelUpClickedEvent>.Raise(default);
        }

        void UnequipSlots(ClickEvent evt)
        {
            AudioManager.PlayAltButtonSound();
            EventBus<GearAllUnequippedEvent>.Raise(default);
        }

        void AutoEquipSlots(ClickEvent evt)
        {
            AudioManager.PlayAltButtonSound();
            EventBus<CharGearAutoEquippedEvent>.Raise(default);
        }

        void GoToLastCharacter(ClickEvent evt)
        {
            AudioManager.PlayAltButtonSound();
            EventBus<LastCharacterSelectedEvent>.Raise(default);
        }

        void GoToNextCharacter(ClickEvent evt)
        {
            AudioManager.PlayAltButtonSound();
            EventBus<NextCharacterSelectedEvent>.Raise(default);
        }

        void ShowInventory(ClickEvent evt)
        {
            VisualElement clickedElement = evt.target as VisualElement;
            if (clickedElement == null)
                return;

            char slotNumber = clickedElement.name[clickedElement.name.Length - 1];
            int slot = (int)char.GetNumericValue(slotNumber) - 1;

            AudioManager.PlayDefaultButtonSound();

            EventBus<InventoryScreenShownEvent>.Raise(default);
            EventBus<InventoryOpenedEvent>.Raise(new InventoryOpenedEvent { SlotIndex = slot });
        }

        // Event-handling methods

        void OnCharacterUpdated(CharacterShownEvent evt)
        {
            CharacterData characterToShow = evt.Character;
            if (characterToShow == null)
                return;

            m_CharacterLabel.dataSource = characterToShow;
            m_PowerLabel.dataSource = characterToShow;
            m_PotionsForNextLevel.dataSource = characterToShow;

            m_CharStatsView.UpdateCharacterStats(characterToShow);

            characterToShow.PreviewInstance.gameObject.SetActive(true);
        }

        void OnGearSlotUpdated(GearSlotUpdatedEvent evt)
        {
            Button activeSlot = m_GearSlots[evt.SlotIndex];

            VisualElement addSymbol  = activeSlot.ElementAt(0);
            VisualElement gearElement = activeSlot.ElementAt(1);

            if (evt.Gear == null)
            {
                if (gearElement != null)
                    gearElement.style.backgroundImage = new StyleBackground(m_EmptyGearSlotSprite);

                if (addSymbol != null)
                    addSymbol.style.display = DisplayStyle.Flex;
            }
            else
            {
                if (gearElement != null)
                    gearElement.style.backgroundImage = new StyleBackground(evt.Gear.sprite);

                if (addSymbol != null)
                    addSymbol.style.display = DisplayStyle.None;
            }
        }

        void OnLevelUpButtonEnabled(LevelUpButtonEnabledEvent evt)
        {
            if (m_LevelUpButtonVFX == null || m_LevelUpButton == null)
                return;

            m_LevelUpButtonVFX.style.display = (evt.IsEnabled) ? DisplayStyle.Flex : DisplayStyle.None;

            if (evt.IsEnabled)
            {
                m_LevelUpButton.SetEnabled(true);
                m_LevelUpButton.pickingMode = PickingMode.Position;
                m_LevelUpButton.AddToClassList(k_LevelUpButtonClass);
                m_LevelUpButton.RemoveFromClassList(k_LevelUpButtonInactiveClass);
            }
            else
            {
                m_LevelUpButton.SetEnabled(false);
                m_LevelUpButton.pickingMode = PickingMode.Ignore;
                m_LevelUpButton.AddToClassList(k_LevelUpButtonInactiveClass);
                m_LevelUpButton.RemoveFromClassList(k_LevelUpButtonClass);
            }
        }
    }
}

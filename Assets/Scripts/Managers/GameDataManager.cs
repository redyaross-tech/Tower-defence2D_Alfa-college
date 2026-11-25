using UnityEngine;
using UnityEngine.Localization;

namespace UIToolkitDemo
{
    /// <summary>
    /// Holds the player's GameData and applies gameplay transactions to it.
    /// </summary>
    [RequireComponent(typeof(SaveManager))]
    public class GameDataManager : MonoBehaviour
    {

        [SerializeField] GameData m_GameData;
        public GameData GameData { set => m_GameData = value; get => m_GameData; }

        SaveManager m_SaveManager;
        bool m_IsGameDataInitialized;

        LocalizedString m_WelcomeMessageLocalized = new LocalizedString
        {
            TableReference = "SettingsTable",
            TableEntryReference = "PopUp.WelcomeMessage"
        };
        string m_LocalizedWelcomeMessage;

        void OnEnable()
        {
            EventBus<HomeScreenShownEvent>.Register(OnHomeScreenShown);

            EventBus<CharacterShownEvent>.Register(OnCharacterShown);
            EventBus<LevelPotionUsedEvent>.Register(OnLevelPotionUsed);

            EventBus<SettingsUpdatedEvent>.Register(OnSettingsUpdated);
            EventBus<PlayerFundsResetEvent>.Register(OnResetFunds);

            EventBus<ShopItemPurchasingEvent>.Register(OnPurchaseItem);

            EventBus<MailRewardClaimedEvent>.Register(OnRewardClaimed);

            EventBus<GameDataRequestedEvent>.Register(OnGameDataRequested);

            m_WelcomeMessageLocalized.StringChanged += OnWelcomeMessageChanged;
        }

        void OnDisable()
        {
            EventBus<HomeScreenShownEvent>.Deregister(OnHomeScreenShown);

            EventBus<CharacterShownEvent>.Deregister(OnCharacterShown);
            EventBus<LevelPotionUsedEvent>.Deregister(OnLevelPotionUsed);

            EventBus<SettingsUpdatedEvent>.Deregister(OnSettingsUpdated);
            EventBus<PlayerFundsResetEvent>.Deregister(OnResetFunds);

            EventBus<ShopItemPurchasingEvent>.Deregister(OnPurchaseItem);

            EventBus<MailRewardClaimedEvent>.Deregister(OnRewardClaimed);

            EventBus<GameDataRequestedEvent>.Deregister(OnGameDataRequested);

            m_WelcomeMessageLocalized.StringChanged -= OnWelcomeMessageChanged;
        }

        void Awake()
        {
            m_SaveManager = GetComponent<SaveManager>();
        }

        void Start()
        {
            m_SaveManager.LoadGame();

            m_IsGameDataInitialized = true;

            m_LocalizedWelcomeMessage = m_WelcomeMessageLocalized.GetLocalizedString();
            ShowWelcomeMessage();

            UpdateFunds();
            UpdatePotions();
        }

        // transaction methods
        void UpdateFunds()
        {
            if (m_GameData != null)
                EventBus<ShopFundsUpdatedEvent>.Raise(new ShopFundsUpdatedEvent { Data = m_GameData });
        }

        void UpdatePotions()
        {
            if (m_GameData != null)
                EventBus<ShopPotionsUpdatedEvent>.Raise(new ShopPotionsUpdatedEvent { Data = m_GameData });
        }

        bool HasSufficientFunds(ShopItemSO shopItem)
        {
            if (shopItem == null)
                return false;

            CurrencyType currencyType = shopItem.CostInCurrencyType;
            float discountedPrice = (((100 - shopItem.Discount) / 100f) * shopItem.Cost);

            switch (currencyType)
            {
                case CurrencyType.Gold:  return m_GameData.Gold >= discountedPrice;
                case CurrencyType.Gems:  return m_GameData.Gems >= discountedPrice;
                case CurrencyType.USD:   return true;
                default:                 return false;
            }
        }

        // do we have enough potions to level up?
        public bool CanLevelUp(CharacterData character)
        {
            if (m_GameData == null || character == null)
                return false;

            return (character.GetPotionsForNextLevel() <= m_GameData.LevelUpPotions);
        }

        void PayTransaction(ShopItemSO shopItem)
        {
            if (shopItem == null)
                return;

            CurrencyType currencyType = shopItem.CostInCurrencyType;
            float discountedPrice = (((100 - shopItem.Discount) / 100f) * shopItem.Cost);

            switch (currencyType)
            {
                case CurrencyType.Gold:
                    m_GameData.Gold -= (uint)discountedPrice;
                    break;

                case CurrencyType.Gems:
                    m_GameData.Gems -= (uint)discountedPrice;
                    break;

                // non-monetized placeholder
                case CurrencyType.USD:
                    break;
            }
        }

        void PayLevelUpPotions(uint numberPotions)
        {
            if (m_GameData != null)
            {
                m_GameData.LevelUpPotions -= numberPotions;
                EventBus<ShopPotionsUpdatedEvent>.Raise(new ShopPotionsUpdatedEvent { Data = m_GameData });
            }
        }

        void ReceivePurchasedGoods(ShopItemSO shopItem)
        {
            if (shopItem == null)
                return;

            ReceiveContent(shopItem.ContentType, shopItem.ContentAmount);
        }

        // for gifts or purchases
        void ReceiveContent(ShopItemType contentType, uint contentValue)
        {
            switch (contentType)
            {
                case ShopItemType.Gold:
                    m_GameData.Gold += contentValue;
                    UpdateFunds();
                    break;

                case ShopItemType.Gems:
                    m_GameData.Gems += contentValue;
                    UpdateFunds();
                    break;

                case ShopItemType.HealthPotion:
                    m_GameData.HealthPotions += contentValue;
                    UpdatePotions();
                    UpdateFunds();
                    break;

                case ShopItemType.LevelUpPotion:
                    m_GameData.LevelUpPotions += contentValue;
                    UpdatePotions();
                    UpdateFunds();
                    break;
            }
        }

        void ShowWelcomeMessage()
        {
            if (string.IsNullOrEmpty(m_LocalizedWelcomeMessage))
            {
                m_LocalizedWelcomeMessage = m_WelcomeMessageLocalized.GetLocalizedString();
            }

            string message = string.Format(m_LocalizedWelcomeMessage, GameData.UserName);
            EventBus<HomeMessageShownEvent>.Raise(new HomeMessageShownEvent { Message = message });
        }

        // event-handling methods

        void OnWelcomeMessageChanged(string localizedText)
        {
            m_LocalizedWelcomeMessage = localizedText;
        }

        // If a UI component asks for GameData, serve it out for data-binding purposes
        void OnGameDataRequested(GameDataRequestedEvent _)
        {
            EventBus<GameDataReceivedEvent>.Raise(new GameDataReceivedEvent { Data = m_GameData });
        }

        // buying item from ShopScreen, pass button screen position
        void OnPurchaseItem(ShopItemPurchasingEvent evt)
        {
            ShopItemSO shopItem = evt.Item;
            Vector2 screenPos = evt.ScreenPos;

            if (shopItem == null)
                return;

            if (HasSufficientFunds(shopItem))
            {
                PayTransaction(shopItem);
                ReceivePurchasedGoods(shopItem);
                EventBus<ShopTransactionProcessedEvent>.Raise(new ShopTransactionProcessedEvent { Item = shopItem, ScreenPos = screenPos });
                AudioManager.PlayDefaultTransactionSound();
            }
            else
            {
                EventBus<ShopTransactionFailedEvent>.Raise(new ShopTransactionFailedEvent { Item = shopItem });
                AudioManager.PlayDefaultWarningSound();
            }
        }

        // gift from a Mail Message
        void OnRewardClaimed(MailRewardClaimedEvent evt)
        {
            MailMessageSO msg = evt.Message;
            if (msg == null)
                return;

            ShopItemType rewardType = msg.RewardType;
            uint rewardValue = msg.RewardValue;

            ReceiveContent(rewardType, rewardValue);

            EventBus<ShopRewardProcessedEvent>.Raise(new ShopRewardProcessedEvent { ItemType = rewardType, Value = rewardValue, ScreenPos = evt.ScreenPos });
            AudioManager.PlayDefaultTransactionSound();
        }

        // update values from SettingsScreen
        void OnSettingsUpdated(SettingsUpdatedEvent evt)
        {
            GameData gameData = evt.Settings;
            if (gameData == null)
                return;

            m_GameData.SfxVolume = gameData.SfxVolume;
            m_GameData.MusicVolume = gameData.MusicVolume;
            m_GameData.LanguageSelection = gameData.LanguageSelection;
            m_GameData.IsFpsCounterEnabled = gameData.IsFpsCounterEnabled;
            m_GameData.IsToggled = gameData.IsToggled;
            m_GameData.Theme = gameData.Theme;
            m_GameData.UserName = gameData.UserName;
            m_GameData.TargetFrameRateSelection = gameData.TargetFrameRateSelection;
        }

        // Attempt to level up the character using a potion
        void OnLevelPotionUsed(LevelPotionUsedEvent evt)
        {
            CharacterData charData = evt.Character;
            if (charData == null)
                return;

            bool isLeveled = false;
            if (CanLevelUp(charData))
            {
                PayLevelUpPotions(charData.GetPotionsForNextLevel());
                isLeveled = true;
                AudioManager.PlayVictorySound();
            }
            else
            {
                AudioManager.PlayDefaultWarningSound();
            }

            EventBus<CharacterLeveledUpEvent>.Raise(new CharacterLeveledUpEvent { Success = isLeveled });
        }

        void OnResetFunds(PlayerFundsResetEvent _)
        {
            m_GameData.Gold = 0;
            m_GameData.Gems = 0;
            m_GameData.HealthPotions = 0;
            m_GameData.LevelUpPotions = 0;
            UpdateFunds();
            UpdatePotions();
        }

        void OnHomeScreenShown(HomeScreenShownEvent _)
        {
            if (m_IsGameDataInitialized)
            {
                ShowWelcomeMessage();
            }
        }

        void OnCharacterShown(CharacterShownEvent evt)
        {
            // notify the CharScreen to enable or disable the LevelUpButton VFX
            EventBus<LevelUpButtonEnabledEvent>.Raise(new LevelUpButtonEnabledEvent { IsEnabled = CanLevelUp(evt.Character) });
        }
    }
}

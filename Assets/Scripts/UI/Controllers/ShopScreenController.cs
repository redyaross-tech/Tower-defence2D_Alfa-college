using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UIToolkitDemo
{
    /// <summary>
    /// Presenter for the ShopScreen.
    /// </summary>
    public class ShopScreenController : MonoBehaviour
    {
        [Tooltip("Path within the Resources folders for MailMessage ScriptableObjects.")]
        [SerializeField] string m_ResourcePath = "GameData/ShopItems";

        List<ShopItemSO> m_ShopItems = new List<ShopItemSO>();

        List<ShopItemSO> m_GoldShopItems = new List<ShopItemSO>();
        List<ShopItemSO> m_GemShopItems = new List<ShopItemSO>();
        List<ShopItemSO> m_PotionShopItems = new List<ShopItemSO>();

        void OnEnable()
        {
            EventBus<ShopItemClickedEvent>.Register(OnTryBuyItem);

            EventBus<ShopGoldSelectedEvent>.Register(OnGoldSelected);
            EventBus<ShopGemSelectedEvent>.Register(OnGemSelected);
            EventBus<ShopPotionSelectedEvent>.Register(OnPotionSelected);
        }

        void OnDisable()
        {
            EventBus<ShopItemClickedEvent>.Deregister(OnTryBuyItem);

            EventBus<ShopGoldSelectedEvent>.Deregister(OnGoldSelected);
            EventBus<ShopGemSelectedEvent>.Deregister(OnGemSelected);
            EventBus<ShopPotionSelectedEvent>.Deregister(OnPotionSelected);
        }

        void Start()
        {
            LoadShopData();
            EventBus<ShopUpdatedEvent>.Raise(new ShopUpdatedEvent { Items = m_GoldShopItems });
        }

        void LoadShopData()
        {
            m_ShopItems.AddRange(Resources.LoadAll<ShopItemSO>(m_ResourcePath));

            m_GoldShopItems = m_ShopItems.Where(c => c.ContentType == ShopItemType.Gold).ToList();
            m_GemShopItems = m_ShopItems.Where(c => c.ContentType == ShopItemType.Gems).ToList();
            m_PotionShopItems = m_ShopItems.Where(c => c.ContentType == ShopItemType.HealthPotion || c.ContentType == ShopItemType.LevelUpPotion).ToList();

            m_GoldShopItems = SortShopItems(m_GoldShopItems);
            m_GemShopItems = SortShopItems(m_GemShopItems);
            m_PotionShopItems = SortShopItems(m_PotionShopItems);
        }

        List<ShopItemSO> SortShopItems(List<ShopItemSO> originalList)
        {
            return originalList.OrderBy(x => x.Cost).ToList();
        }

        void OnTryBuyItem(ShopItemClickedEvent evt)
        {
            if (evt.Item == null)
                return;

            EventBus<ShopItemPurchasingEvent>.Raise(new ShopItemPurchasingEvent { Item = evt.Item, ScreenPos = evt.ScreenPos });
        }

        void OnPotionSelected(ShopPotionSelectedEvent _)
        {
            EventBus<ShopUpdatedEvent>.Raise(new ShopUpdatedEvent { Items = m_PotionShopItems });
        }

        void OnGemSelected(ShopGemSelectedEvent _)
        {
            EventBus<ShopUpdatedEvent>.Raise(new ShopUpdatedEvent { Items = m_GemShopItems });
        }

        void OnGoldSelected(ShopGoldSelectedEvent _)
        {
            EventBus<ShopUpdatedEvent>.Raise(new ShopUpdatedEvent { Items = m_GoldShopItems });
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace UIToolkitDemo
{
    // ── Tab selection ─────────────────────────────────────────────────────────
    public struct ShopGoldSelectedEvent          { }
    public struct ShopGemSelectedEvent           { }
    public struct ShopPotionSelectedEvent        { }
    public struct ShopTabSelectedEvent           { public string TabName; }

    // ── Purchase flow ─────────────────────────────────────────────────────────
    /// <summary>User clicked Buy on a ShopItemComponent.</summary>
    public struct ShopItemClickedEvent           { public ShopItemSO Item; public Vector2 ScreenPos; }

    /// <summary>ShopScreenController is processing a purchase (forwarded to GameDataManager).</summary>
    public struct ShopItemPurchasingEvent        { public ShopItemSO Item; public Vector2 ScreenPos; }

    public struct ShopTransactionProcessedEvent  { public ShopItemSO Item; public Vector2 ScreenPos; }
    public struct ShopTransactionFailedEvent     { public ShopItemSO Item; }

    // ── Inventory / funds updates ─────────────────────────────────────────────
    public struct ShopUpdatedEvent               { public List<ShopItemSO> Items; }
    public struct ShopPotionsUpdatedEvent        { public GameData Data; }
    public struct ShopFundsUpdatedEvent          { public GameData Data; }

    // ── Mail reward ───────────────────────────────────────────────────────────
    public struct ShopRewardProcessedEvent       { public ShopItemType ItemType; public uint Value; public Vector2 ScreenPos; }
}

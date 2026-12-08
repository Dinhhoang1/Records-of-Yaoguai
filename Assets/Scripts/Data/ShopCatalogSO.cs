using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopCatalog", menuName = "Game Data/Shop Catalog")]
public class ShopCatalogSO : ScriptableObject
{
    [Serializable]
    public class ShopOfferEntry
    {
        public string offerId;
        public string itemId;
        public string displayName;
        public int grantQuantity = 1;
        public ShopCurrencyType currency = ShopCurrencyType.Gold;
        public long price = 50;
        public int dailyLimit = 99;
        public Sprite overrideIcon;

        [Header("Tiered Pricing (optional)")]
        public int tier1Limit = 0;
        public long tier1Price = 0;
        public long tier2Price = 0;

        public long GetCurrentPrice(int purchasedCount)
        {
            if (tier1Limit > 0 && tier1Price > 0 && tier2Price > 0)
            {
                return purchasedCount < tier1Limit ? tier1Price : tier2Price;
            }
            return price;
        }
    }

    [Serializable]
    public class GiftPackEntry
    {
        public string packId;
        public string packTitle;
        public long goldAmount;
        public long bonusGold;
        public string priceLabel;
        public Sprite icon;
        public bool isHot;
    }

    public List<ShopOfferEntry> itemOffers = new List<ShopOfferEntry>();
    public List<GiftPackEntry> kbnPacks = new List<GiftPackEntry>();
}

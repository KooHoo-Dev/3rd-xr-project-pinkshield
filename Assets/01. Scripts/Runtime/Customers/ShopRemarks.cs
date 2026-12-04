using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Cleanup;
using CardShop.Core;
using CardShop.Interaction;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.Customers
{
    /// <summary>
    /// 구경하는 손님의 가게 이야기 (12-04): 팩 선반 · 청소 · 판매대 상태를 읽어 <see cref="ShopRemarkRules"/>로 key를 고르고
    /// customer.tsv shop/&lt;key&gt;에서 한 줄 (바로 앞 문장은 피함). 문장이 없으면 null → CustomerDirector가 평소 Browse 대사.
    /// </summary>
    public sealed class ShopRemarks
    {
        readonly GameContext ctx;
        readonly List<CardElement> displayed = new List<CardElement>();
        ShelfController shelf;
        CleanupDirector cleanup;

        public ShopRemarks(GameContext context) => ctx = context;

        public string Pick()
        {
            if (ctx == null || ctx.Session == null) return null;
            if (shelf == null) shelf = Object.FindAnyObjectByType<ShelfController>();
            if (cleanup == null) cleanup = Object.FindAnyObjectByType<CleanupDirector>();
            displayed.Clear();
            foreach (string id in ctx.Session.SalesDisplay)
            {
                CardData c = ctx.Cards != null ? ctx.Cards.Get(id) : null;
                if (c != null) displayed.Add(c.element);
            }
            string key = ShopRemarkRules.BrowseKey(shelf != null && shelf.Stocked == 0, cleanup != null ? cleanup.PendingCount : 0,
                ShopRemarkRules.PopularOnDisplay(displayed, ctx.MarketToday.Primary));
            return key == null ? null : Dialogue.Pick(CustomerLines.TsvContext, key, null, ctx.Random);
        }
    }
}

using CardShop.Cards;
using UnityEngine;

namespace CardShop.Logic
{
    /// <summary>여유분 정리 결과.</summary>
    public enum SpareResult
    {
        Ok,
        /// <summary>팔 여유분이 없음 (카드마다 1장씩은 남기므로, 1장씩만 가진 상태)</summary>
        NothingToSell,
        /// <summary>여유분은 있지만 합계가 0 (노말 5장 미만) — 아무것도 팔지 않음</summary>
        WorthZero,
    }

    /// <summary>여유분 정리 견적 (아무것도 바꾸지 않은 계산 결과).</summary>
    public readonly struct SpareQuote
    {
        public readonly int Count, Total;
        public SpareQuote(int count, int total) { Count = count; Total = total; }
    }

    /// <summary>
    /// "여유분 정리" — PC 판매 화면의 안전한 일괄 처분 (순수 C#, SpareSalesTests). 예전 [레어 이하 모두 팔기]
    /// (<see cref="SalesRules.SellAllUpTo"/>)는 마지막 1장까지 팔고 노말 합계가 0이어도 카드를 가져갔습니다.
    /// 이 규칙은 그 위험을 막습니다:
    /// - 카드마다 <see cref="KeepPerCard"/>장은 남김 (바인더에 꽂을 한 장, 판매 등록·진열장에 쓸 카드를 잃지 않게).
    /// - 합계(매입가 합 내림)가 0이면 아무것도 팔지 않음 (노말 0.2 × 4장 = 0 → 카드만 사라지는 일 없음).
    /// - 값은 <see cref="SalesRules.InstantValue"/> 그대로라 매입가 표 · 바인더 보너스가 따로 놀지 않음. 도감은 유지.
    /// 판매 등록 칸(SalesDisplay)과 진열장(Showcase)에 올라간 카드는 이미 보유 목록에서 빠져 있어 건드리지 않습니다.
    /// </summary>
    public sealed class SpareSales
    {
        /// <summary>카드마다 남기는 장수</summary>
        public const int KeepPerCard = 1;

        readonly SalesRules sales;
        readonly CardDatabase cards;

        public SpareSales(SalesRules sales, CardDatabase cards)
        {
            this.sales = sales;
            this.cards = cards;
        }

        /// <summary>maxRarity 이하 등급의 여유분(카드마다 1장 남기고)이 몇 장이고 얼마인지. 아무것도 바꾸지 않습니다.</summary>
        public SpareQuote Quote(GameSession s, CardRarity maxRarity)
        {
            int count = 0;
            float sum = 0f;
            foreach (System.Collections.Generic.KeyValuePair<string, int> e in s.Collection.Owned)
            {
                CardData card = cards.Get(e.Key);
                int spare = e.Value - KeepPerCard;
                if (card == null || card.rarity > maxRarity || spare <= 0) continue;
                count += spare;
                sum += sales.InstantValue(card, s) * spare;
            }
            return new SpareQuote(count, Mathf.FloorToInt(sum + 1e-4f)); // 합계를 낸 뒤 내림 (노말 묶음 판매)
        }

        /// <summary>여유분을 팔아 돈을 받습니다. 합계가 0이면 아무것도 팔지 않습니다.</summary>
        public SpareResult TrySell(GameSession s, CardRarity maxRarity, out int count, out int total)
        {
            SpareQuote quote = Quote(s, maxRarity);
            count = 0;
            total = 0;
            if (quote.Count == 0) return SpareResult.NothingToSell;
            if (quote.Total <= 0) return SpareResult.WorthZero;

            var ids = new System.Collections.Generic.List<string>(s.Collection.Owned.Keys); // 파는 동안 목록이 바뀌므로 먼저 복사
            foreach (string id in ids)
            {
                CardData card = cards.Get(id);
                if (card == null || card.rarity > maxRarity) continue;
                while (s.Collection.CountOf(id) > KeepPerCard && s.Collection.Remove(id)) count++;
            }
            total = quote.Total;
            s.Wallet.Add(total);
            return SpareResult.Ok;
        }
    }
}

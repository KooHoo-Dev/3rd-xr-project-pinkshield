using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Logic;
using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편: 화면 가운데 개봉 결과판 — 저절로 닫힘 · 카드 칸 크기 · 상자 한 줄 문구</summary>
    public class PcPackResultViewTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        PackResult Pack(CardRarity[] rarities, bool[] isNew, SpecialPackType special = SpecialPackType.None)
        {
            var cards = new CardData[rarities.Length];
            for (int i = 0; i < rarities.Length; i++)
            {
                var c = ScriptableObject.CreateInstance<CardData>();
                c.rarity = rarities[i];
                created.Add(c);
                cards[i] = c;
            }
            return new PackResult { Cards = cards, IsNew = isNew, Special = special };
        }

        // ---------------------------------------------------------------- 닫기 규칙 (12-03 ①, DEC-049)
        [Test]
        public void CloseRule_GuardTimeIgnoresClicks()
        {
            var rule = new PcResultCloseRule();
            rule.Open(10f, false);
            Assert.IsFalse(rule.CanClose(10f), "뜬 순간은 안 닫힘");
            Assert.IsFalse(rule.CanClose(10f + PcResultCloseRule.GuardSeconds * 0.5f), "가드 시간 안");
            Assert.IsTrue(rule.CanClose(10f + PcResultCloseRule.GuardSeconds + 0.01f), "가드 뒤 좌클릭은 닫음");
        }

        [Test]
        public void CloseRule_HeldAtOpen_NeedsReleaseFirst()
        {
            var rule = new PcResultCloseRule();
            rule.Open(0f, true);              // 마지막 카드를 넘기던 좌클릭을 누른 채 판이 뜸
            rule.Tick(true);
            Assert.IsFalse(rule.CanClose(5f), "한 번도 떼지 않았으면 시간이 지나도 안 닫힘");
            rule.Tick(false);                 // 뗌
            rule.Tick(true);                  // 새로 누름
            Assert.IsTrue(rule.CanClose(5f));
        }

        [Test]
        public void CloseRule_ReopenResets()
        {
            var rule = new PcResultCloseRule();
            rule.Open(0f, false);
            Assert.IsTrue(rule.CanClose(1f));
            rule.Open(1f, true);              // 새 판
            Assert.IsFalse(rule.CanClose(2f), "새로 뜨면 처음부터 (누른 채 떴으면 떼야 함)");
        }

        [Test]
        public void TileWidth_FitsBody()
        {
            Assert.AreEqual(168f, PcPackResultView.TileWidth(984f, 5, 168f), 1e-3f, "넓으면 원하는 너비");
            float w = PcPackResultView.TileWidth(464f, 5, 168f);
            Assert.Less(w, 168f);
            Assert.LessOrEqual(w * 5f + 22f * 4f, 464f + 1e-3f, "좁은 화면에서도 본문 안");
        }

        [Test]
        public void BoxRow_UsesRarityNameNotSymbols()
        {
            PackResult p = Pack(new[] { CardRarity.Normal, CardRarity.Unique, CardRarity.Rare }, new[] { true, false, true },
                SpecialPackType.GodPack);
            string row = PcPackResultView.BoxRow(p, 3, null);
            StringAssert.StartsWith("3팩", row);
            StringAssert.Contains(CardRarity.Unique.ToString(), row);
            StringAssert.Contains("새 2장", row);
            StringAssert.Contains("갓팩", row);
            StringAssert.DoesNotContain("◆", row);
            StringAssert.DoesNotContain("★", row);
        }
    }
}

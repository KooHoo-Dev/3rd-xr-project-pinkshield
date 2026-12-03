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

        [Test]
        public void AutoClose_WhenEnteringStationOrWalkingAway()
        {
            Vector3 at = new Vector3(1f, 1.6f, 1f);
            Assert.IsFalse(PcPackResultView.ShouldAutoClose(false, at, at), "가만히 있으면 그대로");
            Assert.IsFalse(PcPackResultView.ShouldAutoClose(false, at, at + new Vector3(0.3f, 0f, 0.3f)), "조금 움직여도 그대로");
            Assert.IsFalse(PcPackResultView.ShouldAutoClose(false, at, at + Vector3.up * 2f), "높이는 세지 않음");
            Assert.IsTrue(PcPackResultView.ShouldAutoClose(false, at, at + Vector3.forward * (PcPackResultView.WalkAwayMeters + 0.1f)));
            Assert.IsTrue(PcPackResultView.ShouldAutoClose(true, at, at), "작업 자리 · 화면 보기에 새로 들어가면 닫힘");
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

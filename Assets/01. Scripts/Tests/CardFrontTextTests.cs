using CardShop.Cards;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>카드 앞면 글 (카드_앞면_UI_개선_제안 P0, 12-01): 정보 줄 "불 속성 · 노말", 수집 번호 "001 / 050"</summary>
    public class CardFrontTextTests
    {
        static CardData Card(int number, CardKind kind = CardKind.Slime, CardElement element = CardElement.Fire)
        {
            var c = ScriptableObject.CreateInstance<CardData>();
            c.id = "F-N1";
            c.number = number;
            c.kind = kind;
            c.element = element;
            return c;
        }

        [Test]
        public void InfoLine_ElementAndRarity_NoNumber()
        {
            Assert.AreEqual("불 속성 · 노말", CardView.InfoLine(Card(1), "노말"));
            Assert.AreEqual("공기 속성 · 레전더리", CardView.InfoLine(Card(32, element: CardElement.Air), "레전더리"));
        }

        [Test]
        public void InfoLine_FieldAndEgg_UseKindName_AndNoLabelMeansKindOnly()
        {
            Assert.AreEqual("필드 · 유니크", CardView.InfoLine(Card(44, CardKind.Field), "유니크"));
            Assert.AreEqual("슬라임 알", CardView.InfoLine(Card(46, CardKind.Snack)));
        }

        [Test]
        public void NumberLine_IsCollectorNumber_FallsBackToId()
        {
            Assert.AreEqual("001 / 050", CardView.NumberLine(Card(1)));
            Assert.AreEqual("F-N1", CardView.NumberLine(Card(0)));
        }
    }
}

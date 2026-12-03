using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편: 화면 가운데 자리는 판 하나만 (결과판 ↔ 계산 패널이 동시에 뜨지 않음)</summary>
    public class PcCenterSlotTests
    {
        sealed class Fake : IPcCenterContent
        {
            public int Closed;
            public bool ConsumeResult;
            public int Presses;
            public void CloseFromSlot() { Closed++; PcCenterSlot.Release(this); }
            public bool OnPress(Vector2 pointer) { Presses++; return ConsumeResult; }
        }

        [SetUp] public void SetUp() => PcCenterSlot.Reset();
        [TearDown] public void TearDown() => PcCenterSlot.Reset();

        [Test]
        public void Claim_ClosesPrevious()
        {
            var result = new Fake();
            var checkout = new Fake();
            PcCenterSlot.Claim(result);
            PcCenterSlot.Claim(checkout);
            Assert.AreEqual(1, result.Closed);
            Assert.AreEqual(0, checkout.Closed);
            Assert.AreSame(checkout, PcCenterSlot.Current);
        }

        [Test]
        public void Claim_SameTwice_DoesNotClose()
        {
            var a = new Fake();
            PcCenterSlot.Claim(a);
            PcCenterSlot.Claim(a);
            Assert.AreEqual(0, a.Closed);
        }

        [Test]
        public void Release_OnlyByOwner()
        {
            var a = new Fake();
            var b = new Fake();
            PcCenterSlot.Claim(a);
            PcCenterSlot.Release(b);
            Assert.AreSame(a, PcCenterSlot.Current);
            PcCenterSlot.Release(a);
            Assert.IsFalse(PcCenterSlot.Busy);
        }

        [Test]
        public void Press_GoesToCurrent_AndReportsConsume()
        {
            Assert.IsFalse(PcCenterSlot.Press(Vector2.zero), "판이 없으면 입력은 그대로 월드로");
            var a = new Fake { ConsumeResult = true };
            PcCenterSlot.Claim(a);
            Assert.IsTrue(PcCenterSlot.Press(Vector2.zero));
            a.ConsumeResult = false;
            Assert.IsFalse(PcCenterSlot.Press(Vector2.zero));
            Assert.AreEqual(2, a.Presses);
        }
    }
}

using System.Reflection;
using CardShop.Interaction.Pc;
using CardShop.UI;
using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// BUG-071 보탬 (12-04): 카드 뜯기 · 넘기기 · 결과판 중 뒤쪽 3D 물건 호버 이름표가 카드 위에 겹치던 것.
    /// 키 줄 자리만 보던 판정에 넘기기 · 결과판 값을 직접 더하고, 모달에 들어가는 프레임에 이름표를 바로 숨김.
    /// </summary>
    public class PcModalHoverTests
    {
        [Test]
        public void Revealing_BlocksHover_EvenIfDockStillSaysWalk()
        {
            // 키 줄은 LateUpdate 순서에 따라 한 프레임 늦게 Walk · PackTear를 들고 있을 수 있음
            Assert.IsTrue(PcModalRule.BlocksWorldHover(PcKeyContext.Walk, revealing: true, resultShown: false));
            Assert.IsTrue(PcModalRule.BlocksWorldHover(PcKeyContext.PackTear, revealing: true, resultShown: false), "팩 뜯기 자리에서 뜯기 시작");
            Assert.IsTrue(PcModalRule.BlocksWorldHover(PcKeyContext.Holding, revealing: false, resultShown: true), "팩 결과판");
        }

        [Test]
        public void NoModal_KeepsHover_OnWalkHoldRackPackTear()
        {
            foreach (PcKeyContext c in new[] { PcKeyContext.Walk, PcKeyContext.Holding, PcKeyContext.Rack, PcKeyContext.PackTear })
                Assert.IsFalse(PcModalRule.BlocksWorldHover(c, false, false), c.ToString());
            foreach (PcKeyContext c in new[] { PcKeyContext.Reveal, PcKeyContext.Result, PcKeyContext.Binder, PcKeyContext.Monitor, PcKeyContext.Checkout, PcKeyContext.Hidden })
                Assert.IsTrue(PcModalRule.BlocksWorldHover(c, false, false), c.ToString());
        }

        [Test]
        public void WorldTargets_IgnoredDuringRevealAndResult_ButNotAtCheckout()
        {
            Assert.IsTrue(PcModalRule.IgnoresWorldTargets(PcKeyContext.Walk, true, false), "넘기는 중 클릭 = 넘기기");
            Assert.IsTrue(PcModalRule.IgnoresWorldTargets(PcKeyContext.Walk, false, true), "결과판 클릭 = 닫기");
            Assert.IsTrue(PcModalRule.IgnoresWorldTargets(PcKeyContext.Hidden, false, false));
            Assert.IsFalse(PcModalRule.IgnoresWorldTargets(PcKeyContext.Checkout, false, false), "계산 자리는 스캐너 · 상품을 직접 다룸");
            Assert.IsFalse(PcModalRule.IgnoresWorldTargets(PcKeyContext.Walk, false, false));
        }

        [Test]
        public void ClearHover_HidesLabelShownBefore_AndForgetsTarget()
        {
            var root = new GameObject("Root");
            try
            {
                PcCrosshair c = PcCrosshair.Create(root.transform, null);
                var prompt = (HudBox)typeof(PcCrosshair).GetField("prompt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
                FieldInfo shown = typeof(PcCrosshair).GetField("promptShown", BindingFlags.NonPublic | BindingFlags.Instance);
                prompt.Show("손님이 팩을 골라 가는 곳", "판매 진열대", UiTheme.SoftPink, UiTheme.SoftGold);
                shown.SetValue(c, "판매 진열대|손님이 팩을 골라 가는 곳");
                Assert.IsTrue(c.HoverLabelVisible, "넘기기 들어가기 전 이름표가 떠 있음");

                c.ClearHover();

                Assert.IsFalse(c.HoverLabelVisible, "들어가는 프레임에 바로 숨김");
                Assert.IsNull(shown.GetValue(c), "가리킨 대상 기억도 비움 → 모달이 끝나면 다시 읽어 새로 띄움");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}

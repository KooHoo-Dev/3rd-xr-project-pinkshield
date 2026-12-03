using System.Collections.Generic;
using CardShop.Core;
using CardShop.Interaction.Pc;
using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-03 밤 Play 피드백 묶음: 접힌 팩 호버 화면 판정, 3초 멈춤 안내, PC 말풍선 자리 (순수 계산만, 화면은 Play로 확인).
    /// </summary>
    public class PcPlayFixNightTests
    {
        // ---------------------------------------------------------------- 접힌 팩 호버 (화면 사각형 + 여유)
        [Test]
        public void FoldHover_Near_UsesScreenRectWithSlack()
        {
            var flap = new Rect(900f, 600f, 20f, 20f);
            Assert.IsTrue(PcFoldHover.Near(flap, new Vector2(910f, 610f), 28f), "조각 위");
            Assert.IsTrue(PcFoldHover.Near(flap, new Vector2(940f, 610f), 28f), "오른쪽 20px 바깥도 여유 안");
            Assert.IsFalse(PcFoldHover.Near(flap, new Vector2(960f, 610f), 28f), "여유 밖");
            Assert.IsFalse(PcFoldHover.Near(default, new Vector2(0f, 0f), 28f), "조각이 없으면 아님");
        }

        // ---------------------------------------------------------------- 3초 멈춤 안내
        [Test]
        public void IdleHint_ShowsOnlyAfterThreeQuietSeconds_ResetsOnInputOrState()
        {
            var c = new PcIdleHint();
            c.Tick(false, "a", 0f);
            for (int i = 0; i < 29; i++) Assert.IsFalse(c.Tick(false, "a", 0.1f), "3초 전에는 없음");
            Assert.IsTrue(c.Tick(false, "a", 0.11f), "3초 넘게 멈추면 켬");
            Assert.IsFalse(c.Tick(true, "a", 0.1f), "마우스 · 키 입력이면 바로 끔");
            Assert.AreEqual(0f, c.Idle);
            for (int i = 0; i < 31; i++) c.Tick(false, "a", 0.1f);
            Assert.IsTrue(c.Showing);
            Assert.IsFalse(c.Tick(false, "b", 0.1f), "상태가 바뀌면(진전) 끔");
            Assert.AreEqual(0f, c.Idle);
        }

        [Test]
        public void IdleHint_PicksNextTargetByPhase_WalkOnly()
        {
            var s = new PcNextState { Context = PcKeyContext.Walk, Phase = GamePhaseId.Business, CustomerAtCounter = true, CleanupPending = 2 };
            Assert.AreEqual(PcIdleTarget.Counter, PcIdleHint.Pick(s), "손님이 기다리면 계산대가 먼저");
            s.CustomerAtCounter = false;
            Assert.AreEqual(PcIdleTarget.Cleanup, PcIdleHint.Pick(s));
            s.CleanupPending = 0;
            Assert.AreEqual(PcIdleTarget.None, PcIdleHint.Pick(s), "할 일이 없으면 안내 없음");
            Assert.AreEqual(PcIdleTarget.FreePack, PcIdleHint.Pick(new PcNextState { Context = PcKeyContext.Walk, Phase = GamePhaseId.AfterHours, FreePacksLeft = 1 }));
            Assert.AreEqual(PcIdleTarget.Binder, PcIdleHint.Pick(new PcNextState { Context = PcKeyContext.Walk, Phase = GamePhaseId.Home }));
            Assert.AreEqual(PcIdleTarget.None, PcIdleHint.Pick(new PcNextState { Context = PcKeyContext.Binder, Phase = GamePhaseId.Home }), "작업 자리 · 화면에서는 그 판이 안내");

            StringAssert.Contains("계산", PcIdleHint.Cue(PcIdleTarget.Counter));
            StringAssert.Contains("[우클릭]", PcIdleHint.Cue(PcIdleTarget.FreePack));
            StringAssert.Contains("줍기", PcIdleHint.Cue(PcIdleTarget.Cleanup, PcCleanupKind.Trash));
            StringAssert.Contains("대걸레", PcIdleHint.Cue(PcIdleTarget.Cleanup, PcCleanupKind.Stain));
            Assert.IsNull(PcIdleHint.Cue(PcIdleTarget.None));
        }

        // ---------------------------------------------------------------- PC 말풍선 자리
        static readonly Vector2 Screen1080 = new Vector2(1920f, 1080f);

        [Test]
        public void TalkPlacement_SitsRightAboveHead_WithTail()
        {
            Rect r = PcTalkPlacement.Place(new Vector2(960f, 500f), new Vector2(200f, 60f), Screen1080, null, 16f, 64f, out bool tail);
            Assert.AreEqual(960f, r.center.x, 0.01f, "머리 바로 위 가운데");
            Assert.AreEqual(500f + PcTalkPlacement.Gap, r.yMin, 0.01f);
            Assert.IsTrue(tail);
        }

        [Test]
        public void TalkPlacement_StaysOutOfTopBand_AndScreenEdges()
        {
            Rect r = PcTalkPlacement.Place(new Vector2(1910f, 1060f), new Vector2(200f, 60f), Screen1080, null, 16f, 64f, out bool tail);
            Assert.LessOrEqual(r.yMax, 1080f - 64f + 0.01f, "화면 위 띠(시계 · 마감 안내 자리)를 비움");
            Assert.LessOrEqual(r.xMax, 1920f - 16f + 0.01f, "화면 오른쪽 밖으로 안 나감");
            Assert.IsFalse(tail, "머리에서 떨어지면 꼬리 숨김");
        }

        [Test]
        public void TalkPlacement_MovesAwayFromSlimePayCard()
        {
            var card = new Rect(32f, 1080f - 32f - 150f, 360f, 150f); // 왼쪽 위 SLIME PAY 카드
            var avoid = new List<Rect> { card };
            Rect r = PcTalkPlacement.Place(new Vector2(150f, 880f), new Vector2(200f, 60f), Screen1080, avoid, 16f, 64f, out _);
            Assert.IsFalse(r.Overlaps(card), "카드를 가리지 않음");
            Assert.IsTrue(r.xMin >= card.xMax || r.yMax <= card.yMin, "오른쪽이나 아래로 비킴");
        }

        [Test]
        public void TalkStyle_SameLookForEveryone_LabelsDiffer()
        {
            Assert.AreEqual("손님", PcTalkStyle.Label(PcTalker.Customer));
            Assert.AreEqual("사장님", PcTalkStyle.Label(PcTalker.Boss));
            Assert.AreEqual("혼잣말", PcTalkStyle.Label(PcTalker.Self));
            Assert.AreEqual(Color.white, PcTalkStyle.Fill, "흰 바탕 유지");
            Assert.Less(PcTalkStyle.FontSize, 30f * 0.9f, "예전 혼잣말 글자(27px)보다 작게");
        }
    }
}

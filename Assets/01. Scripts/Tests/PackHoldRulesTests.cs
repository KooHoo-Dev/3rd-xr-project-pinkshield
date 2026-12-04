using CardShop.Core;
using CardShop.Interaction;
using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-04 카드팩 포인터 고정 고침: ① 개봉 거절 뒤 해제 ② 퇴근 · 일차 전환 때 쥔 팩 정리.
    /// 규칙은 PackHoldRules, PC 집기 기억은 PcGrabButton, 뜯기 진행은 PcPackTear.
    /// </summary>
    public class PackHoldRulesTests
    {
        // ---------------------------------------------------------------- ① 개봉 거절 · 취소
        [Test]
        public void Denied_Pc_ReleasesPack()
        {
            Assert.IsTrue(PackHoldRules.ReleaseAfterRequest(true, true), "요청 뒤에도 띄워져 있음 = 거절 → PC는 놓음");
        }

        [Test]
        public void Opened_Pc_NothingToRelease()
        {
            Assert.IsFalse(PackHoldRules.ReleaseAfterRequest(true, false), "열렸으면 팩이 손에서 빠져 띄움이 이미 끝남");
        }

        [Test]
        public void Denied_Vr_KeepsPackInHand()
        {
            Assert.IsFalse(PackHoldRules.ReleaseAfterRequest(false, true), "VR은 손으로 들고 있으니 그대로");
        }

        [Test]
        public void ShelfSocket_IsNotHandGrab()
        {
            Assert.IsFalse(PackHoldRules.IsHandGrab(true), "선반 칸에 돌아간 팩은 눈앞에 띄우지 않음 (거절 뒤 내려놓은 팩이 다시 뜨던 원인)");
            Assert.IsTrue(PackHoldRules.IsHandGrab(false), "손 · PC 손 레이로 집으면 띄움");
        }

        [Test]
        public void PresentedButNotSelected_IsStale()
        {
            Assert.IsTrue(PackHoldRules.IsStalePresent(true, false), "손에서 빠졌는데 띄움이 남음 → 끝내야 함");
            Assert.IsFalse(PackHoldRules.IsStalePresent(true, true));
            Assert.IsFalse(PackHoldRules.IsStalePresent(false, false));
        }

        [Test]
        public void PcPresentedWithoutStation_RetriesUnlessPaused()
        {
            Assert.IsTrue(PackHoldRules.RetryStation(true, true, false, false), "작업 자리에 못 들어갔으면 다시");
            Assert.IsFalse(PackHoldRules.RetryStation(true, true, false, true), "일시정지 중에는 기다림");
            Assert.IsFalse(PackHoldRules.RetryStation(true, true, true, false), "이미 작업 자리");
            Assert.IsFalse(PackHoldRules.RetryStation(false, true, false, false), "VR은 작업 자리 없음");
            Assert.IsFalse(PackHoldRules.RetryStation(true, false, false, false), "띄우지 않음");
        }

        [Test]
        public void Grab_AfterGameDrop_DoesNotRegrabWhileButtonStillHeld()
        {
            var b = new PcGrabButton();
            b.Update(true, true, false);
            b.Update(false, true, true);
            Assert.IsTrue(b.Update(false, false, true), "쥐고 있음");

            b.Drop(); // 거절 · 전환으로 게임이 놓게 함
            Assert.IsFalse(b.Update(false, true, false), "버튼을 누르고 있어도 다시 집지 않음");
            Assert.IsFalse(b.Update(false, false, false), "뗌");
            Assert.IsTrue(b.Update(true, true, false), "새로 누르면 다시 집을 수 있음 (조작 복구)");
        }

        [Test]
        public void Grab_TakenAwayByGame_UnlatchesWithoutClick()
        {
            var b = new PcGrabButton();
            b.Update(true, true, false);
            b.Update(false, true, true);
            b.Update(false, false, true);
            Assert.IsFalse(b.Update(false, false, false), "손에서 빠지면(전환 때 해제) 쥔 기억도 풀림");
            Assert.IsFalse(b.Update(false, false, false));
        }

        [Test]
        public void Tear_DeniedThenReset_StartsCleanNextTime()
        {
            var t = new PcPackTear();
            for (int i = 0; i < 4; i++) t.Step(true, false, false, 0f, 0.125f);
            Assert.AreEqual(1f, t.Progress, 1e-4f);
            t.Complete(); // 개봉 요청 → 거절
            Assert.IsTrue(t.NeedRelease);
            t.Reset(); // 손에서 놓여 띄움이 끝남 (EndPresent)
            Assert.IsFalse(t.NeedRelease, "다음에 다시 집었을 때 Space를 한 번 더 떼지 않아도 됨");
            Assert.AreEqual(0f, t.Progress);
        }

        // ---------------------------------------------------------------- ② 퇴근 · 일차 · 공간 전환
        [TestCase(GamePhaseId.AfterHours, GamePhaseId.Home, TestName = "Clear_ClockOut_ToHome")]
        [TestCase(GamePhaseId.Home, GamePhaseId.DayEnd, TestName = "Clear_Home_ToDayEnd")]
        [TestCase(GamePhaseId.DayEnd, GamePhaseId.Business, TestName = "Clear_NextDay_Business")]
        [TestCase(GamePhaseId.Home, GamePhaseId.Business, TestName = "Clear_Home_ToNextDay")]
        [TestCase(GamePhaseId.AfterHours, GamePhaseId.Title, TestName = "Clear_Restart_ToTitle")]
        [TestCase(GamePhaseId.DayEnd, GamePhaseId.Final, TestName = "Clear_ToFinal")]
        public void ClearOnPhase_LeavingShopDay(GamePhaseId from, GamePhaseId to)
        {
            Assert.IsTrue(PackHoldRules.ClearOnPhase(from, to));
        }

        [TestCase(GamePhaseId.Intro, GamePhaseId.Business, TestName = "Keep_Intro_ToBusiness")]
        [TestCase(GamePhaseId.Business, GamePhaseId.Settlement, TestName = "Keep_Business_ToSettlement")]
        [TestCase(GamePhaseId.Settlement, GamePhaseId.AfterHours, TestName = "Keep_Settlement_ToAfterHours")]
        public void ClearOnPhase_SameShopDay_Keeps(GamePhaseId from, GamePhaseId to)
        {
            Assert.IsFalse(PackHoldRules.ClearOnPhase(from, to), "같은 가게 하루 안에서는 들고 있던 팩을 그대로");
        }

        [Test]
        public void Guard_NoPacks_ReleasesNothing_AndSendHomeIgnoresNull()
        {
            Assert.AreEqual(0, HeldPackGuard.ReleaseHeldPacks());
            Assert.DoesNotThrow(() => HeldPackGuard.SendHome(null));
        }

        [Test]
        public void Guard_PackNotHeld_IsLeftAlone()
        {
            var go = new GameObject("Pack");
            try
            {
                go.AddComponent<PackView>(); // 손에 없는 팩 (선반 · 바닥)
                Assert.AreEqual(0, HeldPackGuard.ReleaseHeldPacks(), "쥐지도 띄우지도 않은 팩은 건드리지 않음");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

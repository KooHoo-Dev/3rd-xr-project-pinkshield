using CardShop.Interaction.Pc;
using CardShop.Logic;
using CardShop.Tutorial;
using CardShop.UI;
using CardShop.UI.Hud;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-04 PC UI 중첩 정리: 안내 · 경고를 사장님 말풍선 하나로, 바닥 쓰레기 조건부 경고, 모달 때 호버 이름표 멈춤, 디버그 판 닫힘 (순수 계산만).
    /// </summary>
    public class PcBossChannelTests
    {
        // ---------------------------------------------------------------- 사장님 말풍선 차례 (시나리오 1)
        [Test]
        public void BossQueue_StepStaysUntilCleared_OneTextAtATime()
        {
            var q = new PcBossQueue();
            q.SetStep(true, "손님이 오면 계산대로!");
            q.Tick(10f, 10f);
            Assert.AreEqual("손님이 오면 계산대로!", q.Text, "할 일을 마칠 때까지 남음");
            q.Push("팩이 다 팔렸어요", PcBossPriority.Info, 3f, 10f);
            q.Push("도둑이야!", PcBossPriority.Warning, 5f, 10f);
            q.Tick(0.01f, 10f);
            Assert.AreEqual("도둑이야!", q.Text, "경고가 먼저, 한 번에 하나");
            Assert.AreEqual(1, q.Waiting);
            q.Tick(5f, 15f);
            Assert.AreEqual("손님이 오면 계산대로!", q.Text, "한마디가 끝나면 사이(Gap) 동안 단계가 다시 보임");
            q.Tick(PcBossQueue.Gap + 0.01f, 15.5f);
            q.Tick(0.01f, 15.5f);
            Assert.AreEqual("팩이 다 팔렸어요", q.Text, "그다음 알림");
            q.ClearStep();
            q.Tick(3f, 18.6f);
            Assert.IsNull(q.Text, "다 끝나면 빈 말풍선 없음");
        }

        [Test]
        public void BossQueue_InfoWaitsForFreshStep_WarningDoesNot_StaleInfoDropped()
        {
            var q = new PcBossQueue();
            q.SetStep(true, "새 단계");
            q.Push("좋은 소식", PcBossPriority.Info, 3f, 0f);
            q.Tick(0.5f, 0.5f);
            Assert.AreEqual("새 단계", q.Text, "단계가 막 나왔으면 알림은 읽을 시간만큼 기다림");
            q.Push("경고", PcBossPriority.Warning, 3f, 0.5f);
            q.Tick(0.1f, 0.6f);
            Assert.AreEqual("경고", q.Text, "경고는 바로");

            var stale = new PcBossQueue();
            stale.SetStep(true, "단계");
            stale.Push("옛 소식", PcBossPriority.Info, 3f, 0f);
            for (int i = 0; i < 3; i++) stale.SetStep(true, "단계 " + i); // 단계가 계속 새로 나와 알림이 못 나감
            stale.Tick(0.1f, PcBossQueue.InfoMaxWait + 1f);
            Assert.AreEqual(0, stale.Waiting, "너무 오래 기다린 알림은 버림");
        }

        [Test]
        public void BossQueue_SameTextNotQueuedTwice_SelfTutorialKeepsLabel()
        {
            var q = new PcBossQueue();
            q.Push("같은 말", PcBossPriority.Warning, 3f, 0f);
            q.Push("같은 말", PcBossPriority.Warning, 3f, 0f);
            Assert.AreEqual(1, q.Waiting);
            q.Tick(0.01f, 0f);
            q.Push("같은 말", PcBossPriority.Warning, 3f, 0.1f);
            Assert.AreEqual(0, q.Waiting, "떠 있는 말과 같으면 시간만 늘림");

            var home = new PcBossQueue();
            home.SetStep(false, "바인더를 펼쳐 볼까");
            Assert.IsFalse(home.IsBoss, "집 혼잣말 튜토리얼은 혼잣말 이름표");
            Assert.AreEqual("혼잣말", PcTalkStyle.Label(home.IsBoss ? PcTalker.Boss : PcTalker.Self));
        }

        [Test]
        public void TutorialCompose_PutsTaskAndStateInOneBubble()
        {
            string s = PcTutorialCaption.Compose("알바야, 계산하자", "[좌클릭]으로 계산대 들어가기", false, false, false);
            StringAssert.Contains("알바야, 계산하자", s);
            StringAssert.Contains("▶ [좌클릭]으로 계산대 들어가기", s, "할 일이 같은 말풍선에");
            StringAssert.Contains("✓ 완료!", PcTutorialCaption.Compose("a", "b", true, false, false));
            StringAssert.DoesNotContain("▶ b", PcTutorialCaption.Compose("a", "b", true, false, false));
            StringAssert.Contains("[시간 멈춤]", PcTutorialCaption.Compose("a", "b", false, true, false));
        }

        [Test]
        public void Options_NoCleanupMemo_NoticeRouteSkipsTrashSpawn()
        {
            CollectionAssert.DoesNotContain(PcHudOptions.All, PcHudOption.CleanupMemo, "치울 곳 배지는 그리지 않으니 옵션도 없음");
            Assert.AreEqual(NoticeKind.Hidden, PcNoticeBar.Route(CardShop.Cleanup.CleanupDirector.TrashSpawnedNotice),
                "쓰레기 생김 알림은 위 띠 · 말풍선 어디에도 안 나옴");
        }

        // ---------------------------------------------------------------- 바닥 쓰레기 조건부 경고 (시나리오 2)
        [Test]
        public void TrashNag_OnlyWithTrash_CooldownPerTrigger()
        {
            var r = new TrashNagRule();
            Assert.IsFalse(r.TryUse(TrashNagTrigger.Checkout, 0, 0f), "쓰레기가 없으면 경고 없음");
            Assert.IsTrue(r.TryUse(TrashNagTrigger.Checkout, 1, 0f), "계산 시작 + 쓰레기");
            Assert.IsFalse(r.TryUse(TrashNagTrigger.Checkout, 1, 5f), "쿨타임 안에는 다시 안 함 (물건마다 도배 방지)");
            Assert.IsTrue(r.TryUse(TrashNagTrigger.ClockOut, 1, 5f), "때가 다르면 따로 셈");
            Assert.IsTrue(r.TryUse(TrashNagTrigger.Checkout, 1, TrashNagRule.CooldownSeconds + 0.1f));
        }

        [Test]
        public void TrashNag_LeftAlone_After20Seconds_OncePerNewTrash()
        {
            var r = new TrashNagRule();
            float now = 0f;
            bool fired = false;
            for (int i = 0; i < 190 && !fired; i++) { now += 0.1f; fired = r.Tick(1, 0.1f, now); }
            Assert.IsFalse(fired, "19초까지는 조용");
            for (int i = 0; i < 20 && !fired; i++) { now += 0.1f; fired = r.Tick(1, 0.1f, now); }
            Assert.IsTrue(fired, "20초 방치면 한 번");
            bool again = false;
            for (int i = 0; i < 600; i++) { now += 0.1f; again |= r.Tick(1, 0.1f, now); }
            Assert.IsFalse(again, "같은 쓰레기로는 다시 안 함");
            Assert.IsFalse(r.Tick(0, 0.1f, now), "다 치우면 처음부터");
            again = false;
            for (int i = 0; i < 210; i++) { now += 0.1f; again |= r.Tick(1, 0.1f, now); }
            Assert.IsTrue(again, "새 쓰레기가 또 20초 방치되면 다시 (쿨타임 지남)");
            StringAssert.Contains("쓰레기", TrashNagRule.Line(TrashNagTrigger.LeftAlone));
        }

        // ---------------------------------------------------------------- 모달 때 호버 이름표 (시나리오 3)
        [Test]
        public void Modal_BlocksWorldHover_AndLabelLayerSitsBelowModals()
        {
            foreach (PcKeyContext c in new[] { PcKeyContext.Hidden, PcKeyContext.Result, PcKeyContext.Reveal, PcKeyContext.Binder, PcKeyContext.Monitor, PcKeyContext.Checkout })
                Assert.IsTrue(PcModalRule.BlocksWorldHover(c), c.ToString());
            foreach (PcKeyContext c in new[] { PcKeyContext.Walk, PcKeyContext.Holding, PcKeyContext.Rack, PcKeyContext.PackTear })
                Assert.IsFalse(PcModalRule.BlocksWorldHover(c), c.ToString());
            Assert.Less(PcUiLayers.HoverLabel, PcUiLayers.Subtitle);
            Assert.Less(PcUiLayers.HoverLabel, PcUiLayers.Screen, "결과판 · 가운데 판(PcCenterPanel = Screen) 아래");
            Assert.Less(PcUiLayers.HoverLabel, PcUiLayers.Modal, "일시정지 · 설정 아래");
        }

        // ---------------------------------------------------------------- 디버그 판 (시나리오 4)
        [Test]
        public void DebugPanel_ClosedAtStartOnPc()
        {
            Assert.IsFalse(PcDebugPanelToggle.OpenAtStart(true, true), "PC 에디터도 닫힘");
            Assert.IsFalse(PcDebugPanelToggle.OpenAtStart(true, false), "PC 빌드도 닫힘");
            Assert.IsTrue(PcDebugPanelToggle.OpenAtStart(false, true), "VR 에디터는 예전처럼 열림");
        }

        // ---------------------------------------------------------------- 사장님 말풍선 모양 (12-04 보라 판 · 글자 약 1.2배)
        [Test]
        public void BossLineStyle_PurplePanel_BiggerText_LightEmphasis()
        {
            Assert.AreEqual(UiTheme.CardBack, PcBossLineStyle.Fill, "짙은 보라 바탕");
            Assert.AreEqual(UiTheme.SoftGold, PcBossLineStyle.Edge, "금 테");
            float ratio = PcBossLineStyle.FontSize / 24f;
            Assert.That(ratio, Is.InRange(1.15f, 1.25f), "예전 24px보다 1.15~1.25배");
            Assert.That(PcBossLineStyle.MaxWidth / 900f, Is.EqualTo(ratio).Within(0.05f), "최대 폭도 같은 비율 (줄바꿈 자리 그대로)");
            Assert.That(PcBossLineStyle.Padding.y / 18f, Is.GreaterThanOrEqualTo(ratio - 0.05f), "위아래 여백이 좁아지지 않음");

            string s = PcBossLineStyle.ForDarkPanel("<b>계산대</b>로 <color=#C23A47>빨리</color>");
            StringAssert.DoesNotContain("<b>", s, "강조는 색으로만");
            StringAssert.DoesNotContain(PaperBubble.Emphasis, s, "진한 분홍은 어두운 판에서 밝게");
            StringAssert.DoesNotContain("#C23A47", s);
            Assert.IsNull(PcBossLineStyle.ForDarkPanel(null));
        }
    }
}

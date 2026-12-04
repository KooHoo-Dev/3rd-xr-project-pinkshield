using System.Collections.Generic;
using CardShop.Interaction.Pc;
using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>PC 공용 대상 하이라이트 (12-04): 목록(튜토리얼 · 경고) · 모달 가림 · 쓰레기 경고 연동 · 모양 규칙</summary>
    public class PcTargetHighlightTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        Transform New(string name = "Target")
        {
            var go = new GameObject(name);
            made.Add(go);
            return go.transform;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made) if (go != null) Object.DestroyImmediate(go);
            made.Clear();
        }

        // ---------------------------------------------------------------- 튜토리얼

        [Test]
        public void Tutorial_KeepsSingleTarget_AndReplaces()
        {
            var r = new TargetHighlightRegistry();
            Transform a = New("A"), b = New("B");
            r.SetTutorialTarget(a);
            r.SetTutorialTarget(a);
            Assert.AreEqual(1, r.Items.Count);
            r.SetTutorialTarget(b);
            Assert.AreEqual(1, r.Items.Count);
            Assert.AreSame(b, r.Tutorial.Target);
            Assert.AreEqual(HighlightKind.Tutorial, r.Tutorial.Kind);
        }

        [Test]
        public void Tutorial_ClearsWhenBossStepEnds_NotBeforeItStarts()
        {
            var r = new TargetHighlightRegistry();
            var boss = new PcBossQueue();
            r.SetTutorialTarget(New());
            r.SyncStep(boss.Step != null);   // 단계 글이 한 프레임 늦게 와도 지우지 않음
            Assert.IsNotNull(r.Tutorial);
            boss.SetStep(true, "선물 팩을 집어 보세요");
            r.SyncStep(boss.Step != null);
            Assert.IsNotNull(r.Tutorial);
            boss.ClearStep();                // 단계 끝 → 바로 지움 (흐려짐 없이)
            r.SyncStep(boss.Step != null);
            Assert.IsNull(r.Tutorial);
            Assert.AreEqual(0, r.Items.Count);
        }

        [Test]
        public void Tutorial_NeverExpires_AndSurvivesBriefDeactivation()
        {
            var r = new TargetHighlightRegistry();
            Transform t = New();
            r.SetTutorialTarget(t);
            r.Tick(999f, true);
            Assert.IsNotNull(r.Tutorial);
            t.gameObject.SetActive(false);   // 잠깐 꺼짐: 그리지만 않고 남김
            r.Tick(0.1f, true);
            Assert.IsNotNull(r.Tutorial);
            Assert.IsFalse(r.Tutorial.TryGetBounds(out _));
            Object.DestroyImmediate(t.gameObject);
            r.Tick(0.1f, true);
            Assert.IsNull(r.Tutorial);
        }

        // ---------------------------------------------------------------- 경고

        [Test]
        public void Warning_ShowsSeveral_UpToMax_TutorialStaysFirst()
        {
            var r = new TargetHighlightRegistry();
            r.SetTutorialTarget(New("Tut"));
            var list = new List<Transform>();
            for (int i = 0; i < TargetHighlightRegistry.MaxWarnings + 2; i++) list.Add(New("Trash" + i));
            int shown = r.ShowWarningTargets(list, 5f);
            Assert.AreEqual(TargetHighlightRegistry.MaxWarnings, shown);
            Assert.AreEqual(TargetHighlightRegistry.MaxWarnings, r.WarningCount);
            Assert.AreEqual(HighlightKind.Tutorial, r.Items[0].Kind);
        }

        [Test]
        public void Warning_SameTargetAgain_RefreshesInsteadOfDoubling()
        {
            var r = new TargetHighlightRegistry();
            var list = new List<Transform> { New() };
            r.ShowWarningTargets(list, 5f);
            r.Tick(4f, true);
            r.ShowWarningTargets(list, 5f);
            Assert.AreEqual(1, r.WarningCount);
            Assert.AreEqual(5f, r.Items[0].Left, 1e-4f);
        }

        [Test]
        public void Warning_PickedUpTarget_DisappearsAlone_Immediately()
        {
            var r = new TargetHighlightRegistry();
            Transform a = New("A"), b = New("B");
            var picked = new HashSet<Transform>();
            r.ShowWarningTargets(new List<Transform> { a, b }, 10f, t => picked.Contains(t));
            picked.Add(a);                   // 쓰레기 A를 주움
            r.Tick(0f, false);               // 시간이 멈춰 있어도 처리된 것은 바로 빠짐
            Assert.AreEqual(1, r.WarningCount);
            Assert.AreSame(b, r.Items[0].Target);
        }

        [Test]
        public void Warning_AlreadyResolved_IsNotShown()
        {
            var r = new TargetHighlightRegistry();
            int shown = r.ShowWarningTargets(new List<Transform> { New() }, 10f, t => true);
            Assert.AreEqual(0, shown);
            Assert.AreEqual(0, r.Items.Count);
        }

        [Test]
        public void Warning_PooledTrashDeactivated_Disappears()
        {
            var r = new TargetHighlightRegistry();
            Transform t = New();
            r.ShowWarningTargets(new List<Transform> { t }, 10f);
            t.gameObject.SetActive(false);   // 버려서 풀로 돌아감
            r.Tick(0.1f, true);
            Assert.AreEqual(0, r.Items.Count);
        }

        [Test]
        public void Warning_Expires_ThenFadesOut()
        {
            var r = new TargetHighlightRegistry();
            r.ShowWarningTargets(new List<Transform> { New() }, 2f);
            r.Tick(2f, true);
            Assert.AreEqual(1f, r.Items[0].Fade, 1e-4f);
            r.Tick(TargetHighlightMarker.FadeSeconds * 0.5f, true);
            Assert.AreEqual(0.5f, r.Items[0].Fade, 1e-3f);
            r.Tick(TargetHighlightMarker.FadeSeconds, true);
            Assert.AreEqual(0, r.Items.Count);
        }

        [Test]
        public void Warning_TimerStops_WhileTimeStoppedOrHidden()
        {
            var r = new TargetHighlightRegistry();
            r.ShowWarningTargets(new List<Transform> { New() }, 2f);
            r.Tick(100f, false);
            Assert.AreEqual(2f, r.Items[0].Left, 1e-4f);
            Assert.AreEqual(1f, r.Items[0].Fade, 1e-4f);
        }

        [Test]
        public void ClearWarnings_KeepsTutorial_ClearAll_RemovesEverything()
        {
            var r = new TargetHighlightRegistry();
            r.SetTutorialTarget(New());
            r.ShowWarningTargets(new List<Transform> { New(), New() }, 5f);
            r.ClearWarnings();
            Assert.AreEqual(1, r.Items.Count);
            Assert.IsNotNull(r.Tutorial);
            r.ClearAll();
            Assert.AreEqual(0, r.Items.Count);
            Assert.IsNull(r.Tutorial);
        }

        [Test]
        public void TrashNag_PickedUpRule_DestroyedOrPlainObject()
        {
            Assert.IsTrue(PcTrashNag.IsPickedUp(null));
            Assert.IsFalse(PcTrashNag.IsPickedUp(New()));  // 쓰레기 부품이 없는 물건은 들린 것으로 보지 않음
        }

        // ---------------------------------------------------------------- 모달 가림

        [Test]
        public void Modal_HidesHighlight_SameAsHoverLabel()
        {
            foreach (PcKeyContext c in new[] { PcKeyContext.Result, PcKeyContext.Reveal, PcKeyContext.Binder,
                         PcKeyContext.Monitor, PcKeyContext.Checkout, PcKeyContext.Hidden })
                Assert.IsTrue(PcTargetHighlightSystem.ShouldHide(false, c), c.ToString());
            foreach (PcKeyContext c in new[] { PcKeyContext.Walk, PcKeyContext.Holding, PcKeyContext.Rack, PcKeyContext.PackTear })
            {
                Assert.IsFalse(PcTargetHighlightSystem.ShouldHide(false, c), c.ToString());
                Assert.IsTrue(PcTargetHighlightSystem.ShouldHide(true, c), "일시정지 " + c);
                Assert.AreEqual(PcModalRule.BlocksWorldHover(c), PcModalRule.HidesTargetHighlight(c));
            }
            // 키 줄 자리가 한 프레임 늦어도 카드 넘기기 · 결과판이면 바로 숨김 (BUG-071과 같은 규칙)
            Assert.IsTrue(PcTargetHighlightSystem.ShouldHide(false, PcKeyContext.Walk, revealing: true));
            Assert.IsTrue(PcTargetHighlightSystem.ShouldHide(false, PcKeyContext.Walk, resultShown: true));
        }

        [Test]
        public void Layer_SitsBelowHoverLabelAndSubtitle_AboveHud()
        {
            Assert.Greater(PcUiLayers.TargetHighlight, PcUiLayers.Hud);
            Assert.Less(PcUiLayers.TargetHighlight, PcUiLayers.HoverLabel);
            Assert.Less(PcUiLayers.TargetHighlight, PcUiLayers.Subtitle);
        }

        // ---------------------------------------------------------------- 모양 규칙

        [Test]
        public void Theme_TutorialSlowBreath_WarningFaster_DifferentColors()
        {
            Assert.AreEqual(1.2f, PcTargetHighlightVisual.PeriodOf(HighlightKind.Tutorial), 1e-4f);
            Assert.Less(PcTargetHighlightVisual.PeriodOf(HighlightKind.Warning), PcTargetHighlightVisual.PeriodOf(HighlightKind.Tutorial));
            Assert.AreNotEqual(PcTargetHighlightVisual.ColorOf(HighlightKind.Tutorial), PcTargetHighlightVisual.ColorOf(HighlightKind.Warning));
            for (float t = 0f; t < 3f; t += 0.13f)
            {
                float b = PcTargetHighlightVisual.Breath(t, HighlightKind.Tutorial);
                Assert.That(b, Is.InRange(0f, 1f));
                Assert.That(PcTargetHighlightVisual.Ripple(t, HighlightKind.Warning), Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Proximity_FadesWhenClose_AndUnderHoverLabel()
        {
            Assert.AreEqual(1f, PcTargetHighlightVisual.Proximity(10f, false), 1e-4f);
            Assert.AreEqual(PcTargetHighlightVisual.MinFade, PcTargetHighlightVisual.Proximity(0.2f, false), 1e-4f);
            Assert.Less(PcTargetHighlightVisual.Proximity(1.2f, false), PcTargetHighlightVisual.Proximity(2f, false));
            Assert.LessOrEqual(PcTargetHighlightVisual.Proximity(10f, true), PcTargetHighlightVisual.HoverFade);
        }

        [Test]
        public void OnScreen_FalseBehindOrOutside()
        {
            Assert.IsTrue(PcTargetHighlightVisual.IsOnScreen(new Vector3(0.5f, 0.5f, 3f)));
            Assert.IsFalse(PcTargetHighlightVisual.IsOnScreen(new Vector3(0.5f, 0.5f, -3f)));
            Assert.IsFalse(PcTargetHighlightVisual.IsOnScreen(new Vector3(1.4f, 0.5f, 3f)));
        }

        [Test]
        public void EdgePoint_PointsTowardTarget_InsideSafeMargin()
        {
            const float aspect = 16f / 9f;
            Vector2 right = PcTargetHighlightVisual.EdgePoint(new Vector3(2f, 0.5f, 3f), aspect, out float a);
            Assert.AreEqual(0f, a, 0.5f);
            Assert.Less(right.x, 1f);
            Assert.Greater(right.x, 0.9f);
            Assert.AreEqual(0.5f, right.y, 1e-4f);

            // 등 뒤 왼쪽 대상: 뷰포트가 뒤집혀 오른쪽으로 나오지만 화살표는 왼쪽
            PcTargetHighlightVisual.EdgePoint(new Vector3(0.8f, 0.5f, -2f), aspect, out float back);
            Assert.AreEqual(180f, Mathf.Abs(back), 0.5f);

            // 바로 뒤: 아래쪽
            Vector2 behind = PcTargetHighlightVisual.EdgePoint(new Vector3(0.5f, 0.5f, -2f), aspect, out float down);
            Assert.AreEqual(-90f, down, 0.5f);
            Assert.AreEqual(PcTargetHighlightVisual.EdgeMargin, behind.y, 1e-4f);

            for (float deg = 0f; deg < 360f; deg += 17f)
            {
                var vp = new Vector3(0.5f + 3f * Mathf.Cos(deg * Mathf.Deg2Rad), 0.5f + 3f * Mathf.Sin(deg * Mathf.Deg2Rad), 1f);
                Vector2 p = PcTargetHighlightVisual.EdgePoint(vp, aspect, out _);
                Assert.That(p.x, Is.InRange(0f, 1f));
                Assert.That(p.y, Is.InRange(PcTargetHighlightVisual.EdgeMargin - 1e-4f, 1f - PcTargetHighlightVisual.EdgeMargin + 1e-4f));
            }
        }

        [Test]
        public void Bounds_FallbackBox_AndTopAboveTarget()
        {
            Transform t = New();
            t.position = new Vector3(1f, 2f, 3f);
            Assert.IsTrue(TargetHighlightMarker.TryGetBounds(t, out Bounds b));
            Assert.AreEqual(t.position, b.center);
            Assert.AreEqual(TargetHighlightMarker.FallbackSize, b.size.x, 1e-4f);
            Vector3 top = TargetHighlightMarker.Top(b, 0.1f);
            Assert.AreEqual(b.max.y + 0.1f, top.y, 1e-4f);
            Assert.IsFalse(TargetHighlightMarker.TryGetBounds(null, out _));
        }
    }
}

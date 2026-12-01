using CardShop.Core;
using CardShop.Interaction.Pc;
using CardShop.Tutorial;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>PC판 (PC_포팅_설계): 플레이 방식 고르기 · 왼쪽 클릭 집기/놓기 · 안내 문구 바꾸기</summary>
    public class PcPortTests
    {
        // ---------------------------------------------------------------- PlayerPlatform.Decide
        [Test]
        public void Platform_Quest_IsAlwaysVr_EvenWithPcArgument()
        {
            Assert.IsFalse(PlayerPlatform.Decide(true, new[] { "-pc" }, PlayerPlatform.Mode.Pc, false));
        }

        [Test]
        public void Platform_Arguments_WinOverHeadset()
        {
            Assert.IsTrue(PlayerPlatform.Decide(false, new[] { "game.exe", "-PC" }, PlayerPlatform.Mode.Auto, true));
            Assert.IsFalse(PlayerPlatform.Decide(false, new[] { "-vr" }, PlayerPlatform.Mode.Pc, false));
        }

        [Test]
        public void Platform_EditorChoice_WinsOverHeadset()
        {
            Assert.IsTrue(PlayerPlatform.Decide(false, null, PlayerPlatform.Mode.Pc, true));
            Assert.IsFalse(PlayerPlatform.Decide(false, null, PlayerPlatform.Mode.Vr, false));
        }

        [Test]
        public void Platform_Auto_FollowsHeadset()
        {
            Assert.IsFalse(PlayerPlatform.Decide(false, new string[0], PlayerPlatform.Mode.Auto, true));
            Assert.IsTrue(PlayerPlatform.Decide(false, new string[0], PlayerPlatform.Mode.Auto, false));
        }

        // ---------------------------------------------------------------- PcGrabButton
        [Test]
        public void Grab_ClickToPick_StaysHeldAfterRelease_ClickAgainToDrop()
        {
            var b = new PcGrabButton();
            Assert.IsTrue(b.Update(true, true, false));   // 누름 → 선택 요청
            Assert.IsTrue(b.Update(false, true, true));   // 집힘
            Assert.IsTrue(b.Update(false, false, true));  // 떼도 계속 쥠
            Assert.IsTrue(b.Update(false, false, true));
            Assert.IsFalse(b.Update(true, true, true));   // 다시 클릭 = 놓기
            Assert.IsFalse(b.Update(false, true, true));  // 아직 놓이는 중 · 버튼 누른 채 → 다시 집지 않음
            Assert.IsFalse(b.Update(false, true, false));
            Assert.IsFalse(b.Update(false, false, false));
        }

        [Test]
        public void Grab_PickReportedLate_StillLatches() // XRI가 한 프레임 늦게 "집음"을 알려도
        {
            var b = new PcGrabButton();
            b.Update(true, true, false);
            Assert.IsTrue(b.Update(false, false, true));  // 뗀 프레임에 집힘이 도착 → 직전이 선택 중이었으므로 쥠
            Assert.IsTrue(b.Update(false, false, true));
        }

        [Test]
        public void Grab_Button_OnlyWhileHeld() // 꾹 누르기 버튼 (집는 물건이 아님)
        {
            var b = new PcGrabButton();
            Assert.IsTrue(b.Update(true, true, false));
            Assert.IsTrue(b.Update(false, true, false));
            Assert.IsFalse(b.Update(false, false, false));
        }

        [Test]
        public void Grab_GameTakesItem_HandIsFree() // 팩 개봉 · 소켓에 꽂힘
        {
            var b = new PcGrabButton();
            b.Update(true, true, false);
            b.Update(false, true, true);
            b.Update(false, false, true);
            Assert.IsFalse(b.Update(false, false, false));
            Assert.IsTrue(b.Update(true, true, false)); // 다음 클릭은 새로 집기
        }

        // ---------------------------------------------------------------- PcLookSettings
        [Test]
        public void Sensitivity_Next_WrapsAround()
        {
            Assert.AreEqual(PcLookSettings.DefaultLevel + 1, PcLookSettings.NextLevel(PcLookSettings.DefaultLevel));
            Assert.AreEqual(0, PcLookSettings.NextLevel(PcLookSettings.LevelCount - 1));
            Assert.AreEqual("마우스 감도: 보통", PcLookSettings.LabelFor(PcLookSettings.DefaultLevel));
        }

        // ---------------------------------------------------------------- PcWording
        static readonly string[] VrWords = { "트리거", "그립", "손목", "왼손", "오른손", "스틱", "레이저", "가운뎃손가락", "검지" };

        [Test]
        public void Wording_TutorialHasNoVrWords_OnPc()
        {
            foreach (TutorialStep s in TutorialPcText.ToPc(TutorialDefaults.Steps()))
                foreach (string text in new[] { s.line, s.idleHint })
                {
                    if (string.IsNullOrEmpty(text)) continue;
                    foreach (string w in VrWords)
                        Assert.IsFalse(text.Contains(w), $"{s.key}: \"{text}\"에 VR 말 \"{w}\"이 남음");
                }
        }

        [Test]
        public void PcTutorial_LinesFit_AndNoHandWords()
        {
            foreach (TutorialStep s in TutorialPcText.ToPc(TutorialDefaults.Steps()))
            {
                if (string.IsNullOrEmpty(s.line)) continue;
                Assert.IsTrue(TutorialLineFormatter.Fits(System.Text.RegularExpressions.Regex.Replace(s.line, @"\{[^}]*\}", "000")), $"{s.key}: 말풍선을 넘음 — {s.line}");
                foreach (string w in new[] { "손끝", "손으로", "손목" })
                    Assert.IsFalse(s.line.Contains(w), $"{s.key}: \"{s.line}\"에 \"{w}\"이 남음");
            }
        }

        [Test]
        public void PcTutorial_IntroMove_ComesAfterMenu_AndIntroStillFinishes()
        {
            var p = new TutorialProgress(TutorialPcText.ToPc(TutorialDefaults.Steps()));
            p.SetContext(CardShop.Core.GamePhaseId.Intro, 1);
            p.Notify(TutorialSignal.PhaseEntered);
            var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 60 && p.Active != null && p.Active.kind == TutorialStepKind.Say; i++)
            {
                if (seen.Count == 0 || seen[seen.Count - 1] != p.Active.key) seen.Add(p.Active.key);
                p.Tick(0.5f);
            }
            CollectionAssert.AreEqual(new[] { "intro-hello", "intro-menu", TutorialPcText.MoveKey }, seen);
            Assert.AreEqual("intro-grab", p.Active?.key);
            p.Notify(TutorialSignal.GiftPackGrabbed); p.Tick(2f);
            p.Notify(TutorialSignal.GiftPackOpened); p.Tick(2f);
            p.Notify(TutorialSignal.RevealFinished); p.Tick(2f);
            Assert.AreEqual("intro-done", p.Active?.key);
        }

        [Test]
        public void Wording_DoesNotChangeSourceSteps()
        {
            var steps = TutorialDefaults.Steps();
            string before = steps.Find(s => s.key == "intro-grab").line;
            TutorialPcText.ToPc(steps);
            Assert.AreEqual(before, steps.Find(s => s.key == "intro-grab").line);
        }

        [Test]
        public void Wording_RevealHint()
        {
            Assert.AreEqual("왼쪽 클릭 · 스페이스로 한 장씩 넘기세요 · 1초 꾹: 건너뛰기",
                PcWording.Convert("오른손 트리거로 한 장씩 넘기세요 · 1초 꾹: 건너뛰기"));
        }

        // ---------------------------------------------------------------- 슬라임 커서 하나 (12-01)
        [Test]
        public void Pointer_Locked_IsScreenCenter_FreeFollowsMouseInsideWindow()
        {
            var screen = new UnityEngine.Vector2(1920f, 1080f);
            Assert.AreEqual(new UnityEngine.Vector2(960f, 540f), PcPointer.ScreenPosition(false, new UnityEngine.Vector2(10f, 10f), screen));
            Assert.AreEqual(new UnityEngine.Vector2(300f, 200f), PcPointer.ScreenPosition(true, new UnityEngine.Vector2(300f, 200f), screen));
            Assert.AreEqual(new UnityEngine.Vector2(1920f, 0f), PcPointer.ScreenPosition(true, new UnityEngine.Vector2(5000f, -40f), screen));
        }

        [Test]
        public void Pointer_ToCanvas_SameSpotAtAnyResolution() // 1080p 기준 캔버스: 4K에서는 배율 2
        {
            Assert.AreEqual(new UnityEngine.Vector2(100f, -50f), PcPointer.ToCanvas(new UnityEngine.Vector2(1060f, 490f), new UnityEngine.Vector2(1920f, 1080f), 1f));
            Assert.AreEqual(new UnityEngine.Vector2(100f, -50f), PcPointer.ToCanvas(new UnityEngine.Vector2(2120f, 980f), new UnityEngine.Vector2(3840f, 2160f), 2f));
        }

        [Test]
        public void Volume_OneClickFromDefault_DoesNotMute() // 크게 → 보통 → 작게 → 끔 → 크게
        {
            Assert.AreEqual(2, CardShop.Presentation.AudioVolume.Next(3));
            Assert.AreEqual(0, CardShop.Presentation.AudioVolume.Next(1));
            Assert.AreEqual(3, CardShop.Presentation.AudioVolume.Next(0));
        }

        // ---------------------------------------------------------------- UiBack (Esc: 열린 화면 먼저, 없으면 일시정지)
        [Test]
        public void Back_ClosesLatestOpenView_ThenNothing()
        {
            bool aOpen = true, bOpen = true;
            System.Func<bool> a = () => { if (!aOpen) return false; aOpen = false; return true; };
            System.Func<bool> b = () => { if (!bOpen) return false; bOpen = false; return true; };
            UiBack.Register(a);
            UiBack.Register(b);
            try
            {
                Assert.IsTrue(UiBack.TryBack());
                Assert.IsFalse(bOpen, "나중에 등록한 화면부터 닫힘");
                Assert.IsTrue(aOpen);
                Assert.IsTrue(UiBack.TryBack());
                Assert.IsFalse(UiBack.TryBack(), "닫을 것이 없으면 false → 일시정지 메뉴가 뜸");
            }
            finally
            {
                UiBack.Unregister(a);
                UiBack.Unregister(b);
            }
        }
    }
}

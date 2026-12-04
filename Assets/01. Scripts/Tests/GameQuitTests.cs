using CardShop.Tutorial;
using CardShop.UI;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-04 최종: PC 휴식 메뉴 [게임 종료] — 두 번 눌러 확인 · 끄기 호출 · 메뉴 버튼 줄이 판 안에 듦</summary>
    public class GameQuitTests
    {
        [TearDown]
        public void Clear() => GameQuit.Override = null;

        [Test]
        public void Quit_CallsOverride_InsteadOfClosingEditor()
        {
            int called = 0;
            GameQuit.Override = () => called++;
            GameQuit.Quit();
            Assert.AreEqual(1, called);
        }

        [Test]
        public void PressTwice_FirstArms_SecondWithinTimeFires()
        {
            var c = new PressTwiceConfirm(3f);
            Assert.IsFalse(c.Press(10f), "첫 누름은 확인 대기");
            Assert.IsTrue(c.Armed(11f));
            Assert.IsTrue(c.Press(12.5f), "3초 안 두 번째 = 실행");
            Assert.IsFalse(c.Armed(12.6f), "실행 뒤엔 다시 처음부터");
        }

        [Test]
        public void PressTwice_TooLate_OrDisarmed_StartsOver()
        {
            var c = new PressTwiceConfirm(3f);
            c.Press(0f);
            Assert.IsFalse(c.Press(3.5f), "3초가 지나면 다시 확인 대기");
            c.Disarm();
            Assert.IsFalse(c.Press(4f), "메뉴를 닫아 풀면 다시 확인 대기");
        }

        [Test]
        public void RowStep_FewButtons_KeepsDefault_ManyButtons_FitInsidePanel()
        {
            const float top = 0.72f, height = 0.07f, step = 0.105f, bottom = 0.03f;
            Assert.AreEqual(step, PauseMenuTutorialButtons.RowStep(5, top, height, step, bottom), 1e-5f, "5줄은 원래 간격");
            for (int rows = 6; rows <= 9; rows++)
            {
                float s = PauseMenuTutorialButtons.RowStep(rows, top, height, step, bottom);
                Assert.GreaterOrEqual(top - (rows - 1) * s - height, bottom - 1e-5f, $"{rows}줄: 맨 아래 버튼이 판 안");
                Assert.GreaterOrEqual(s, height, $"{rows}줄: 버튼끼리 겹치지 않음");
            }
        }
    }
}

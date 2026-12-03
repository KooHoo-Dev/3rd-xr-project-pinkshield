using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편: 화면 가운데 판이 상태 카드 · 할 일 · 키 줄 · [돌아가기]와 겹치지 않음 (화면 비율별)</summary>
    public class PcCenterPanelLayoutTests
    {
        // 캔버스 단위(세로 1080), 왼아래 원점. 다른 화면 UI가 쓰는 자리
        static Rect StatusCards(Vector2 c) => new Rect(32f, c.y - 24f - 420f, 340f, 420f);          // 상태 카드 + 할 일 카드 (왼쪽 위)
        static Rect KeyDock(Vector2 c) => new Rect(c.x * 0.5f - 750f, 14f, 1500f, 48f);               // 키 줄 (아래 가운데, 최대 폭)
        static Rect BackButton(Vector2 c) => new Rect(c.x - 28f - 300f, c.y - 28f - 64f, 300f, 64f); // [돌아가기] (오른쪽 위)

        [TestCase(1920f, 1080f)]
        [TestCase(1920f, 1200f)]
        [TestCase(1600f, 1200f)]
        [TestCase(2560f, 1080f)]
        [TestCase(1280f, 720f)]
        public void Panel_DoesNotOverlapHud(float sw, float sh)
        {
            Vector2 canvas = PcCenterPanelLayout.CanvasSize(sw, sh);
            Vector2 size = PcCenterPanelLayout.Size(canvas, 2000f);
            Rect area = PcCenterPanelLayout.Area(canvas, size);
            Assert.IsFalse(area.Overlaps(StatusCards(canvas)), "상태 카드");
            Assert.IsFalse(area.Overlaps(KeyDock(canvas)), "키 줄");
            Assert.IsFalse(area.Overlaps(BackButton(canvas)), "돌아가기");
            Assert.AreEqual(canvas.x * 0.5f, area.center.x, 1e-3f, "가운데");
            Assert.AreEqual(canvas.y * 0.5f, area.center.y, 1e-3f, "가운데");
        }

        [Test]
        public void Size_RespectsMaximums()
        {
            Vector2 canvas = PcCenterPanelLayout.CanvasSize(3840f, 1080f);
            Vector2 size = PcCenterPanelLayout.Size(canvas, 5000f);
            Assert.AreEqual(PcCenterPanelLayout.MaxWidth, size.x, 1e-3f);
            Assert.AreEqual(PcCenterPanelLayout.MaxHeight, size.y, 1e-3f);
        }

        [Test]
        public void Size_SmallContent_KeepsItsHeight()
        {
            Vector2 size = PcCenterPanelLayout.Size(PcCenterPanelLayout.CanvasSize(1920f, 1080f), 400f);
            Assert.AreEqual(400f, size.y, 1e-3f);
            Assert.AreEqual(1040f, size.x, 1e-3f);
        }

        [Test]
        public void CanvasSize_IsHeightMatched()
        {
            Assert.AreEqual(new Vector2(1920f, 1080f), PcCenterPanelLayout.CanvasSize(3840f, 2160f));
            Assert.AreEqual(1440f, PcCenterPanelLayout.CanvasSize(1600f, 1200f).x, 1e-3f);
        }
    }
}

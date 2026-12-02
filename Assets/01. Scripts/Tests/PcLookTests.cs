using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-040: PC 마우스 둘러보기 계산 (감도 · 위아래 배수 · 각도 제한 · 다시 잠근 뒤 튐 막기 · 한 프레임 최대)</summary>
    public class PcLookTests
    {
        [Test]
        public void Sensitivity_ScalesTurn()
        {
            Assert.AreEqual(10f * PcLook.DegPerCount, PcLook.Step(new Vector2(10f, 0f), 1f).x, 1e-5f);
            Assert.AreEqual(10f * PcLook.DegPerCount * 1.7f, PcLook.Step(new Vector2(10f, 0f), 1.7f).x, 1e-5f);
            float slow = PcLook.Step(new Vector2(10f, 0f), 0.6f).x;
            Assert.That(slow, Is.LessThan(PcLook.Step(new Vector2(10f, 0f), 1f).x), "느린 단계는 덜 돎");
            Assert.That(PcLook.DegPerCount * 1.7f, Is.LessThanOrEqualTo(0.12f), "가장 빠른 단계도 예전 기본(0.12°)을 넘지 않음");
        }

        [Test]
        public void Vertical_IsSlowerThanHorizontal()
        {
            Vector2 d = PcLook.Step(new Vector2(10f, 10f), 1f);
            Assert.AreEqual(d.x * PcLook.VerticalScale, d.y, 1e-5f);
        }

        [Test]
        public void Pitch_ClampsUpAndDownSeparately()
        {
            var look = new PcLook();
            for (int i = 0; i < 100; i++) look.Tick(new Vector2(0f, 200f), 1f); // 마우스 위로 = 올려다보기
            Assert.AreEqual(-PcLook.MaxUp, look.Pitch, 1e-4f);
            for (int i = 0; i < 100; i++) look.Tick(new Vector2(0f, -200f), 1f);
            Assert.AreEqual(PcLook.MaxDown, look.Pitch, 1e-4f);
            look.ResetPitch();
            Assert.AreEqual(0f, look.Pitch);
        }

        [Test]
        public void Relock_DropsNextFrames()
        {
            var look = new PcLook();
            look.Relocked();
            for (int i = 0; i < PcLook.SkipFramesAfterLock; i++)
                Assert.AreEqual(0f, look.Tick(new Vector2(500f, 500f), 1f), "다시 잠근 직후 큰 이동량은 버림");
            Assert.AreEqual(0f, look.Pitch);
            Assert.That(look.Tick(new Vector2(10f, 0f), 1f), Is.GreaterThan(0f), "그 뒤에는 그대로");
        }

        [Test]
        public void Spike_IsCappedPerFrame()
        {
            Vector2 d = PcLook.Step(new Vector2(-100000f, 100000f), 1.7f);
            Assert.AreEqual(-PcLook.MaxStepDeg, d.x, 1e-5f);
            Assert.AreEqual(PcLook.MaxStepDeg, d.y, 1e-5f);
        }
    }
}

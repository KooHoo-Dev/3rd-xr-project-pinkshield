using System.Collections.Generic;
using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편: 계산대 시점이 물건에 너무 붙지 않게 (판 가로 · 카메라 거리 아래한도, 렌더러 크기 포함)</summary>
    public class PcCheckoutFramingTests
    {
        static Bounds Box(Vector3 center, Vector3 size) => new Bounds(center, size);

        [Test]
        public void FrameSize_TinyCluster_UsesMinimumWidth()
        {
            Vector2 size = PcCheckoutFraming.FrameSize(Box(Vector3.zero, new Vector3(0.2f, 0.05f, 0.2f)));
            Assert.AreEqual(PcCheckoutFraming.MinWidth, size.x, 1e-4f);
            Assert.GreaterOrEqual(size.y, size.x * 0.6f);
        }

        [Test]
        public void FrameSize_WideCounter_KeepsWidthPlusPadding()
        {
            Vector2 size = PcCheckoutFraming.FrameSize(Box(Vector3.zero, new Vector3(2f, 0.3f, 0.6f)));
            Assert.AreEqual(2f + PcCheckoutFraming.PadMeters * 2f, size.x, 1e-4f);
        }

        [Test]
        public void Place_NeverCloserThanMinimumDistance()
        {
            Vector3 facing = PcCheckoutFraming.Facing(new Vector3(0f, 0f, -1f), Vector3.back);
            // 넓은 시야각 · 넓은 화면이면 맞춤 거리가 짧아짐 → 아래한도
            PcCheckoutFraming.Place(Box(Vector3.zero, Vector3.one * 0.1f), facing, 120f, 3f, out Vector3 pos, out _, out float d);
            Assert.GreaterOrEqual(d, PcCheckoutFraming.MinDistance - 1e-4f);
            Assert.AreEqual(d, pos.magnitude, 1e-3f);
        }

        [Test]
        public void Place_NeverFartherThanMaximumDistance()
        {
            // 넓은 계산대 (BUG-065: 멀리 물러나 손님 얼굴이 잘림) → 위한도에서 멈춤
            Vector3 facing = PcCheckoutFraming.Facing(new Vector3(0f, 0f, -1f), Vector3.back);
            PcCheckoutFraming.Place(Box(Vector3.zero, new Vector3(3f, 0.3f, 0.8f)), facing, 60f, 16f / 9f, out Vector3 pos, out _, out float d);
            Assert.AreEqual(PcCheckoutFraming.MaxDistance, d, 1e-4f);
            Assert.AreEqual(d, pos.magnitude, 1e-3f);
        }

        [Test]
        public void Facing_IsNearEyeLevel()
        {
            Assert.LessOrEqual(PcCheckoutFraming.PitchDeg, 30f, "위에서 내려다보지 않음 (손님 얼굴까지 보이게)");
        }

        [Test]
        public void Place_PartsFitInsideView()
        {
            var parts = Box(new Vector3(0f, 1f, 0f), new Vector3(1.2f, 0.3f, 0.5f));
            Vector3 facing = PcCheckoutFraming.Facing(new Vector3(0f, 0f, -2f), Vector3.back);
            PcCheckoutFraming.Place(parts, facing, 60f, 16f / 9f, out Vector3 pos, out Quaternion rot, out _);
            float tanV = Mathf.Tan(30f * Mathf.Deg2Rad), tanH = tanV * 16f / 9f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = parts.center + Vector3.Scale(parts.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = Quaternion.Inverse(rot) * (corner - pos);
                Assert.Greater(local.z, 0f, "카메라 앞");
                Assert.LessOrEqual(Mathf.Abs(local.x / local.z), tanH, "가로 화면 안");
                Assert.LessOrEqual(Mathf.Abs(local.y / local.z), tanV, "세로 화면 안");
            }
        }

        [Test]
        public void Facing_LooksDownAtPitch()
        {
            Vector3 f = PcCheckoutFraming.Facing(new Vector3(3f, 5f, 0f), Vector3.back);
            Assert.AreEqual(Mathf.Sin(PcCheckoutFraming.PitchDeg * Mathf.Deg2Rad), f.y, 1e-4f);
            Assert.Greater(f.x, 0f);
            Vector3 fallback = PcCheckoutFraming.Facing(Vector3.zero, Vector3.back);
            Assert.Less(fallback.z, 0f, "플레이어 방향을 모르면 계산대 앞쪽");
        }

        [Test]
        public void Gather_NoRenderers_IsPointBox()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(0.5f, 0f, 0.2f) };
            Bounds b = PcCheckoutFraming.Gather(points, null);
            Assert.AreEqual(0.5f, b.size.x, 1e-4f);
            StringAssert.Contains("거리", PcCheckoutFraming.Describe(b, 1.2f, 60f, 1.78f));
        }
    }
}

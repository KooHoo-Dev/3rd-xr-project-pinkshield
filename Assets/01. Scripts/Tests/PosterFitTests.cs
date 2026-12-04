using CardShop.Logic;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-060: 액자 배경은 늘이지 않고 중앙을 채우고, 캐릭터는 자르지 않고 여백을 두고 앉는지</summary>
    public class PosterFitTests
    {
        const float Quad = 0.54f / 0.74f; // 액자 배경판

        [Test]
        public void Cover_Landscape_CropsSidesAndCenters()
        {
            Vector4 st = PosterFit.Cover(1200f / 896f, Quad);
            Assert.AreEqual(Quad / (1200f / 896f), st.x, 1e-4f);
            Assert.AreEqual(1f, st.y, 1e-4f);
            Assert.AreEqual((1f - st.x) * 0.5f, st.z, 1e-4f);
            Assert.AreEqual(0f, st.w, 1e-4f);
        }

        [Test]
        public void Cover_NarrowPortrait_CropsTopAndBottom()
        {
            Vector4 st = PosterFit.Cover(848f / 1264f, Quad);
            Assert.AreEqual(1f, st.x, 1e-4f);
            Assert.Less(st.y, 1f);
            Assert.AreEqual((1f - st.y) * 0.5f, st.w, 1e-4f);
        }

        [Test]
        public void Cover_SameAspect_IsIdentity()
        {
            Assert.AreEqual(new Vector4(1f, 1f, 0f, 0f), PosterFit.Cover(Quad, Quad));
        }

        [Test]
        public void Cover_NeverZoomsOut_SoImageAlwaysFillsQuad()
        {
            foreach (float t in new[] { 0.5f, 0.67f, 0.73f, 1f, 1.34f, 2f })
            {
                Vector4 st = PosterFit.Cover(t, Quad);
                Assert.LessOrEqual(st.x, 1f + 1e-4f);
                Assert.LessOrEqual(st.y, 1f + 1e-4f);
            }
        }

        [Test]
        public void Contain_Square_ShowsWholeImageSmallerThanQuad()
        {
            Vector4 st = PosterFit.Contain(1f, 0.5f / 0.66f, 0.85f, 0f);
            Assert.Greater(st.x, 1f, "그림 전체가 보이도록 UV를 넓힘 (자르지 않음)");
            Assert.Greater(st.y, 1f);
            Assert.AreEqual(0.5f - st.y * 0.5f, st.w, 1e-4f, "offsetY 0 = 세로 가운데");
            // 판 안에서 그림이 차지하는 폭 · 높이 (판 높이 = 1)
            float quad = 0.5f / 0.66f;
            Assert.AreEqual(0.85f * quad, quad / st.x, 1e-3f, "폭 = 판 폭의 85%");
            Assert.AreEqual(1f, st.x / st.y * (1f / quad), 1e-3f, "정사각 유지");
        }

        [Test]
        public void Contain_Square_IsCenteredHorizontally()
        {
            Vector4 st = PosterFit.Cover(1f, 1f);
            Assert.AreEqual(0f, st.z, 1e-4f);
            Vector4 c = PosterFit.Contain(1f, 0.757f, 0.85f, 0f);
            Assert.AreEqual((1f - c.x) * 0.5f, c.z, 1e-4f);
        }

        [Test]
        public void Contain_OffsetY_MovesImageDown()
        {
            Vector4 mid = PosterFit.Contain(1f, 0.757f, 0.85f, 0f);
            Vector4 down = PosterFit.Contain(1f, 0.757f, 0.85f, 0.06f);
            // 판 위쪽 가장자리(v 쪽 y=1)가 가리키는 그림 위치: 아래로 내리면 더 위쪽(그림 바깥 쪽 값이 커짐)
            Assert.Greater(down.w + down.y, mid.w + mid.y);
            // 그림 중심(v=0.5)이 가리키는 판 위치 y = (0.5 - w)/ty : 0.5 - offsetY
            Assert.AreEqual(0.5f - 0.06f, (0.5f - down.w) / down.y, 1e-4f);
            Assert.AreEqual(0.5f, (0.5f - mid.w) / mid.y, 1e-4f);
        }

        [Test]
        public void Contain_SmallerScale_ShrinksImage()
        {
            Vector4 big = PosterFit.Contain(1f, 0.757f, 1f, 0f);
            Vector4 small = PosterFit.Contain(1f, 0.757f, 0.7f, 0f);
            Assert.Greater(small.x, big.x);
            Assert.Greater(small.y, big.y);
        }

        [Test]
        public void Degenerate_Inputs_DoNotThrowOrReturnNaN()
        {
            Vector4 a = PosterFit.Cover(0f, 0f), b = PosterFit.Contain(0f, 0f, 0f, 0f);
            Assert.IsFalse(float.IsNaN(a.x) || float.IsNaN(b.x) || float.IsInfinity(b.y));
        }
    }
}

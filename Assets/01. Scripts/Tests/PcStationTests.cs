using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-03 PC 작업 자리: 판이 화면에 꽉 차는 카메라 자리 계산</summary>
    public class PcStationTests
    {
        [Test]
        public void Fit_PlacesCameraInFrontLookingAtCenter()
        {
            PcStation.Fit(new Vector3(1f, 2f, 3f), Vector3.back, Vector3.up, new Vector2(0.4f, 0.3f), 60f, 16f / 9f, 1.1f,
                out Vector3 pos, out Quaternion rot);
            Assert.AreEqual(1f, pos.x, 1e-4f);
            Assert.AreEqual(2f, pos.y, 1e-4f);
            Assert.That(pos.z, Is.LessThan(3f), "facing이 -Z면 카메라는 판보다 -Z 쪽");
            Assert.AreEqual(1f, Vector3.Dot(rot * Vector3.forward, Vector3.forward), 1e-4f, "판을 바라봄 (+Z)");
        }

        [Test]
        public void Fit_TallerBoardMovesCameraBack()
        {
            PcStation.Fit(Vector3.zero, Vector3.back, Vector3.up, new Vector2(0.4f, 0.2f), 60f, 1.78f, 1f, out Vector3 near, out _);
            PcStation.Fit(Vector3.zero, Vector3.back, Vector3.up, new Vector2(0.4f, 0.8f), 60f, 1.78f, 1f, out Vector3 far, out _);
            Assert.That(far.z, Is.LessThan(near.z), "큰 판은 더 멀리서");
        }

        [Test]
        public void Fit_WideBoardIsLimitedByWidth()
        {
            // 가로가 훨씬 넓으면 세로가 아니라 가로가 거리를 정함
            PcStation.Fit(Vector3.zero, Vector3.back, Vector3.up, new Vector2(2f, 0.1f), 60f, 1f, 1f, out Vector3 pos, out _);
            float expect = 1f / Mathf.Tan(30f * Mathf.Deg2Rad);
            Assert.AreEqual(expect, -pos.z, 1e-3f);
        }
    }
}

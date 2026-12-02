using CardShop.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-02 피드백 A · BUG-042 · 045: PC 개봉 연출은 어디를 보든 화면 가운데 · 화면 비율 크기</summary>
    public class PcRevealLayoutTests
    {
        const float Fov = 60f;

        // 카메라 기준으로 본 점의 화면 세로 · 가로 위치 (-0.5 ~ 0.5가 화면 안)
        static Vector2 Screen01(Vector3 camPos, Quaternion camRot, Vector3 point, float aspect)
        {
            Vector3 local = Quaternion.Inverse(camRot) * (point - camPos);
            float h = PcRevealLayout.ViewHeight(Fov, local.z);
            return new Vector2(local.x / (h * aspect), local.y / h);
        }

        [Test]
        public void CardScale_MakesCardTheTargetShareOfScreenHeight()
        {
            float scale = PcRevealLayout.CardScale(Fov, PcRevealLayout.Distance);
            float share = PcRevealLayout.CardHeight * scale / PcRevealLayout.ViewHeight(Fov, PcRevealLayout.Distance);
            Assert.AreEqual(PcRevealLayout.CardScreen, share, 1e-4f);
        }

        [Test]
        public void ScaleFor_BiggerWhenFieldOfViewIsWider()
        {
            Assert.Greater(PcRevealLayout.ScaleFor(80f, 0.35f, 0.1f, 0.5f), PcRevealLayout.ScaleFor(50f, 0.35f, 0.1f, 0.5f));
        }

        [TestCase(0f, 16f / 9f)]
        [TestCase(30f, 16f / 9f)]
        [TestCase(50f, 16f / 9f)]
        [TestCase(50f, 4f / 3f)]
        public void Row_StaysInsideScreen_WhereverYouLook(float pitchDown, float aspect)
        {
            Vector3 cam = new Vector3(0f, 1.6f, 0f);
            Quaternion rot = Quaternion.Euler(pitchDown, 35f, 0f);
            float step = PcRevealLayout.RowStep(Fov, aspect, 10);
            for (int i = 0; i < 10; i++)
            {
                Pose p = PcRevealLayout.RowPose(cam, rot, i, 10, step);
                Vector2 s = Screen01(cam, rot, p.position, aspect);
                Assert.AreEqual(0f, s.y, 1e-4f, "줄은 화면 세로 가운데");
                Assert.Less(Mathf.Abs(s.x) + step * 0.5f / (PcRevealLayout.ViewHeight(Fov, PcRevealLayout.RowDistance) * aspect), 0.5f, "줄 양끝이 화면 안");
            }
        }

        [TestCase(0f)]
        [TestCase(50f)]
        public void InView_ZeroRaise_IsScreenCentre_AndFacesCamera(float pitchDown)
        {
            Vector3 cam = new Vector3(1f, 1.6f, -2f);
            Quaternion rot = Quaternion.Euler(pitchDown, -20f, 0f);
            Pose p = PcRevealLayout.InView(cam, rot, Fov, PcRevealLayout.Distance, 0f);
            Vector2 s = Screen01(cam, rot, p.position, 16f / 9f);
            Assert.AreEqual(0f, s.x, 1e-4f);
            Assert.AreEqual(0f, s.y, 1e-4f);
            Assert.Greater(Vector3.Dot(p.rotation * Vector3.forward, rot * Vector3.forward), 0.99f, "앞면(-Z)이 카메라 쪽");
        }
    }
}

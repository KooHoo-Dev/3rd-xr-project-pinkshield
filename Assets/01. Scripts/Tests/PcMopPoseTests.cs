using CardShop.Cleanup;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-037: PC 대걸레 자세 · 휘두르기 · 문지르기 (순수 계산)</summary>
    public class PcMopPoseTests
    {
        const float Eps = 1e-3f;
        static readonly Vector3 HeadOffset = new Vector3(0f, 0.07f, 0f);          // ThiefBuilder의 HeadPoint
        static readonly Vector3 AttachPos = new Vector3(0.01f, 0.85f, 0.02f);     // 막대 위쪽을 집은 점
        static readonly Quaternion AttachRot = Quaternion.Euler(12f, -35f, 70f);  // 집은 순간의 임의 방향

        [TearDown]
        public void TearDown() => StainSpot.ResetLive(); // 얼룩 목록(정적)을 다음 테스트에 남기지 않음

        // 손 자세에서 대걸레 자세를 되짚어 머리 자리를 구함 (XRI가 집은 점을 손에 맞추는 것과 같은 계산)
        static Vector3 HeadFromHold(Pose hold, out Quaternion mopRot)
        {
            mopRot = hold.rotation * Quaternion.Inverse(AttachRot);
            Vector3 mopPos = hold.position - mopRot * AttachPos;
            return mopPos + mopRot * HeadOffset;
        }

        [Test]
        public void Solve_PutsHeadOnTarget_ForAnyGrabPoint()
        {
            var target = new Vector3(1.2f, 0.02f, 2.5f);
            var shoulder = new Vector3(0.9f, 1.25f, 1.0f);
            Pose hold = PcMopPose.Solve(target, shoulder, new Vector3(0.3f, -0.6f, 1f), Quaternion.identity,
                HeadOffset, AttachPos, AttachRot, out Pose mop);
            Vector3 head = HeadFromHold(hold, out Quaternion mopRot);
            Assert.Less((head - target).magnitude, Eps, "머리가 조준 목표에 옴");
            Assert.Less(Quaternion.Angle(mopRot, mop.rotation), 0.1f, "손 자세에서 되짚은 대걸레 방향 = 계산한 방향");
        }

        [Test]
        public void Solve_StickPointsToShoulder_BrushFacesScreenSideways()
        {
            var target = new Vector3(0f, 0.02f, 1.8f);
            var shoulder = new Vector3(0.15f, 1.3f, 0f);
            Vector3 view = new Vector3(0f, -0.5f, 1f);
            PcMopPose.Solve(target, shoulder, view, Quaternion.identity, HeadOffset, AttachPos, AttachRot, out Pose mop);
            Vector3 stick = mop.rotation * Vector3.up;
            Assert.Greater(Vector3.Dot(stick, (shoulder - target).normalized), 0.999f, "막대(로컬 +Y)가 어깨 쪽");
            Vector3 brush = mop.rotation * Vector3.right;
            Assert.Less(Mathf.Abs(Vector3.Dot(brush, Vector3.ProjectOnPlane(view, stick).normalized)), Eps, "솔 넓은 면(로컬 X)은 시선과 직각 = 화면 좌우");
        }

        [Test]
        public void Solve_IsPure_TiltDoesNotAccumulate()
        {
            var target = new Vector3(0.5f, 0.02f, 1.5f);
            var shoulder = new Vector3(0.2f, 1.3f, 0f);
            Quaternion tilt = Quaternion.AngleAxis(PcMopSwing.TiltDeg, Vector3.forward);
            Pose first = PcMopPose.Solve(target, shoulder, Vector3.forward, tilt, HeadOffset, AttachPos, AttachRot, out Pose mopA);
            Pose again = first;
            for (int i = 0; i < 30; i++) // 휘두르기 0.3초 ≈ 18 ~ 30프레임
                again = PcMopPose.Solve(target, shoulder, Vector3.forward, tilt, HeadOffset, AttachPos, AttachRot, out _);
            Assert.Less(Quaternion.Angle(first.rotation, again.rotation), 0.01f, "같은 입력이면 같은 자세 (예전엔 매 프레임 곱해져 수백 도)");
            PcMopPose.Solve(target, shoulder, Vector3.forward, Quaternion.identity, HeadOffset, AttachPos, AttachRot, out Pose mopFlat);
            Assert.AreEqual(PcMopSwing.TiltDeg, Quaternion.Angle(mopFlat.rotation, mopA.rotation), 0.1f, "기울기는 그 순간 각도만큼만");
            Assert.Less((HeadFromHold(first, out _) - target).magnitude, Eps, "기울여도 머리는 목표에");
        }

        [Test]
        public void Solve_DegenerateInputs_StayFinite()
        {
            var p = new Vector3(0f, 1f, 0f);
            Pose hold = PcMopPose.Solve(p, p, Vector3.up, Quaternion.identity, HeadOffset, AttachPos, AttachRot, out _);
            Assert.IsFalse(float.IsNaN(hold.position.x) || float.IsNaN(hold.rotation.w), "어깨 = 목표 · 시선이 막대와 나란해도 NaN 없음");
        }

        [Test]
        public void Swing_TiltStaysWithinLimit_AndEndsCentered()
        {
            for (float k = 0f; k <= 1f; k += 0.05f)
            {
                PcMopSwing.SwingOffset(k, Vector3.right, Vector3.up, out float deg);
                Assert.LessOrEqual(Mathf.Abs(deg), PcMopSwing.TiltDeg + Eps);
            }
            Vector3 start = PcMopSwing.SwingOffset(0f, Vector3.right, Vector3.up, out _);
            Vector3 end = PcMopSwing.SwingOffset(1f, Vector3.right, Vector3.up, out _);
            Assert.Greater(start.x, 0f, "오른쪽에서 시작");
            Assert.Less(end.x, 0f, "왼쪽에서 끝");
        }

        [Test]
        public void Scrub_GoesBackAndForthAlongFloor_WithinAmplitude()
        {
            Vector3 view = new Vector3(1f, -0.8f, 1f); // 바닥을 비스듬히 내려다봄
            float max = 0f;
            for (float t = 0f; t < 1f; t += 0.01f)
            {
                Vector3 o = PcMopSwing.ScrubOffset(t, view);
                Assert.AreEqual(0f, o.y, Eps, "높이는 그대로 (바닥을 따라)");
                Assert.LessOrEqual(o.magnitude, PcMopSwing.ScrubAmp + Eps);
                Assert.Less(Vector3.Cross(o, new Vector3(1f, 0f, 1f)).magnitude, Eps, "앞뒤(눕힌 시선 방향)로만");
                max = Mathf.Max(max, o.magnitude);
            }
            Assert.AreEqual(PcMopSwing.ScrubAmp, max, 0.01f);
            Vector3 quarter = PcMopSwing.ScrubOffset(0.25f / PcMopSwing.ScrubHz, Vector3.forward);
            Assert.AreEqual(PcMopSwing.ScrubAmp, quarter.z, Eps, "1/4 주기에 가장 앞");
        }

        [Test]
        public void Scrub_EasesOutWhenReleased()
        {
            var swing = new PcMopSwing();
            var aim = new GameObject("Aim").transform;
            try
            {
                for (int i = 0; i < 60; i++) swing.Scrub(aim, true, 1f / 60f);
                Vector3 last = Vector3.zero;
                for (int i = 0; i < 60; i++) last = swing.Scrub(aim, false, 1f / 60f);
                Assert.AreEqual(Vector3.zero, last, "떼면 0으로 돌아옴");
                Assert.IsFalse(swing.Active, "문지르기는 휘두르기(도둑 판정)를 켜지 않음");
            }
            finally { Object.DestroyImmediate(aim.gameObject); }
        }

        [Test]
        public void StainNear_UsesHorizontalDistancePlusMargin()
        {
            var center = new Vector3(1f, 0.004f, 1f);
            Assert.IsTrue(StainRules.IsNear(new Vector3(1.2f, 0.02f, 1f), center, 0.2f, 0.05f));
            Assert.IsTrue(StainRules.IsNear(new Vector3(1.24f, 0.5f, 1f), center, 0.2f, 0.05f), "높이는 보지 않음");
            Assert.IsFalse(StainRules.IsNear(new Vector3(1.26f, 0.02f, 1f), center, 0.2f, 0.05f));
        }

        [Test]
        public void StainList_EmptyAfterReset()
        {
            StainSpot.ResetLive();
            Assert.AreEqual(0, StainSpot.LiveCount);
            Assert.IsFalse(StainSpot.AnyNear(Vector3.zero, 10f), "얼룩이 없으면 문지르기 조준 없음");
        }
    }
}

using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-040: 오른쪽 아래에 든 스캐너의 끝(tip)이 조준점 목표를 한 번에 겨눔 (되먹임 없음)</summary>
    public class PcScannerAimTests
    {
        // 손 자리: 눈 오른쪽 아래 (카메라 정면), 끝은 손에서 앞 0.12m · 위 0.03m, 끝 방향은 앞에서 조금 아래로 기움
        static readonly Vector3 Hold = new Vector3(0.17f, 1.45f, 0.45f);
        static readonly Vector3 TipPos = new Vector3(0f, 0.03f, 0.12f);
        static readonly Vector3 TipForward = Quaternion.Euler(15f, 0f, 0f) * Vector3.forward;

        static float AimError(Quaternion rot, Vector3 target)
        {
            Vector3 tip = Hold + rot * TipPos;
            return Vector3.Angle(rot * TipForward, target - tip);
        }

        [Test]
        public void Tip_PointsAtTarget()
        {
            foreach (Vector3 target in new[] { new Vector3(0f, 1.6f, 2f), new Vector3(-0.4f, 0.9f, 1.2f), new Vector3(0.3f, 0f, 1.5f) })
            {
                Quaternion rot = PcScannerAim.Solve(Hold, Quaternion.identity, TipPos, TipForward, target);
                Assert.That(AimError(rot, target), Is.LessThan(0.5f), "목표 " + target);
            }
        }

        [Test]
        public void SameInput_SameAnswer_NoFeedback()
        {
            var target = new Vector3(-0.2f, 1.1f, 1.5f);
            Quaternion cam = Quaternion.Euler(20f, 30f, 0f);
            Quaternion a = PcScannerAim.Solve(Hold, cam, TipPos, TipForward, target);
            Quaternion b = PcScannerAim.Solve(Hold, cam, TipPos, TipForward, target);
            Assert.That(Quaternion.Angle(a, b), Is.LessThan(1e-3f), "지난 결과에 쌓이지 않음");
            // 예전 방식(지난 손 방향에서 시작)과 달리, 이미 맞은 방향에서 다시 계산해도 그대로
            Quaternion again = PcScannerAim.Solve(Hold, a, TipPos, TipForward, target);
            Assert.That(Quaternion.Angle(a, again), Is.LessThan(0.5f));
        }
    }
}

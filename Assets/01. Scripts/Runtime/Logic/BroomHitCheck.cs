using UnityEngine;

namespace CardShop.Logic
{
    /// <summary>
    /// 빗자루 맞음 판정 (순수 C#, Step3_AiCleaningTests). 판정 사양(높이 · 반경 · 속도 문턱)은 <see cref="ThiefRules.IsHit"/> 그대로이고,
    /// 여기서는 그 앞에 거르기와 쿨다운만 붙입니다:
    /// ① 맞을 수 없는 대상(걸어 들어오는 중 · 이미 맞음) · 쥐지 않은 빗자루 · PC에서 휘두르지 않을 때는 계산 전에 거름
    /// ② 맞은 뒤 Cooldown초 동안은 다시 맞지 않음 (한 번 휘두르기가 여러 프레임에 걸쳐 여러 번 맞던 일 방지)
    /// ③ 반경 + 1m 밖이면 높이 계산 없이 바로 거름
    /// </summary>
    public sealed class BroomHitCheck
    {
        /// <summary>맞은 뒤 다시 맞을 수 있기까지 (초)</summary>
        public const float DefaultCooldown = 0.5f;
        const float FarMargin = 1f;

        readonly float cooldown;
        float coolLeft;

        public BroomHitCheck(float cooldownSeconds = DefaultCooldown) => cooldown = Mathf.Max(0f, cooldownSeconds);

        public bool CoolingDown => coolLeft > 0f;

        /// <summary>쿨다운을 흘림 (일시정지 중에는 부르지 않음)</summary>
        public void Tick(float deltaTime)
        {
            if (coolLeft > 0f) coolLeft = Mathf.Max(0f, coolLeft - deltaTime);
        }

        public void Reset() => coolLeft = 0f;

        /// <param name="targetHittable">대상이 맞을 수 있는 상태인가 (ThiefFsm.CanBeHit)</param>
        /// <param name="held">빗자루를 쥐었나</param>
        /// <param name="swingAllowed">VR은 늘 true, PC는 휘두르는 중일 때만 (BUG-034)</param>
        /// <returns>맞음 (맞으면 쿨다운 시작)</returns>
        public bool Check(bool targetHittable, bool held, bool swingAllowed,
            Vector3 head, float headSpeed, Vector3 targetFeet, float targetHeight, float radius, float minSpeed)
        {
            if (!targetHittable || !held || !swingAllowed || coolLeft > 0f) return false;
            float dx = head.x - targetFeet.x, dz = head.z - targetFeet.z;
            float far = radius + FarMargin;
            if (dx * dx + dz * dz > far * far) return false;
            if (!ThiefRules.IsHit(head, headSpeed, targetFeet, targetHeight, radius, minSpeed)) return false;
            coolLeft = cooldown;
            return true;
        }
    }
}

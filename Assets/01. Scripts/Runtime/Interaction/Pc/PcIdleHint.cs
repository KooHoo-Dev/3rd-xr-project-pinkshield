using CardShop.Core;

namespace CardShop.Interaction.Pc
{
    /// <summary>3초 멈춤 안내가 가리킬 대상 종류</summary>
    public enum PcIdleTarget { None, Counter, Cleanup, FreePack, Binder }

    /// <summary>치울 것 종류 (가장 가까운 하나를 가리킴)</summary>
    public enum PcCleanupKind { Trash, MessyPack, Stain }

    /// <summary>
    /// PC 3초 멈춤 안내 (12-03 밤, 사용자 요청): 입력도 상태 변화도 없이 <see cref="Seconds"/>초 넘게 멈춰 있을 때만
    /// 지금 단계의 다음 행동 대상에 외곽선 + 짧은 행동 단서. 마우스 이동 · 키 · 버튼 · 휠 · 상태 변화(다음 할 일 · 자리 바뀜)가 있으면 바로 0으로, 안내도 끔.
    /// 대상은 걸어 다니는 중(<see cref="PcKeyContext.Walk"/>)에만 — 계산 · 팩 뜯기 · 바인더 같은 자리는 그 판이 이미 다음 일을 보여 줌.
    /// 순수 계산 (PcIdleHintTests). 그리기는 PcIdleHintView.
    /// </summary>
    public sealed class PcIdleHint
    {
        public const float Seconds = 3f;

        float idle;
        string lastState;

        public float Idle => idle;
        public bool Showing => idle >= Seconds;

        /// <param name="input">이번 프레임에 마우스를 움직였거나 키 · 버튼 · 휠 입력이 있었음</param>
        /// <param name="state">지금 상태 요약 (바뀌면 "진전"으로 봄)</param>
        /// <returns>안내를 보일지</returns>
        public bool Tick(bool input, string state, float dt)
        {
            if (input || state != lastState) { idle = 0f; lastState = state; return false; }
            idle += dt;
            return idle >= Seconds;
        }

        public void Reset() => idle = 0f;

        public static PcIdleTarget Pick(PcNextState s)
        {
            if (s.Context != PcKeyContext.Walk) return PcIdleTarget.None;
            switch (s.Phase)
            {
                case GamePhaseId.Business:
                    if (s.CustomerAtCounter) return PcIdleTarget.Counter;
                    return s.CleanupPending > 0 ? PcIdleTarget.Cleanup : PcIdleTarget.None;
                case GamePhaseId.AfterHours: return s.FreePacksLeft > 0 ? PcIdleTarget.FreePack : PcIdleTarget.None;
                case GamePhaseId.Home: return PcIdleTarget.Binder;
                default: return PcIdleTarget.None;
            }
        }

        static string K(string key) => PcAim.Key(key);

        /// <summary>대상 옆에 띄울 짧은 행동 단서 (키는 키 줄 · 호버 카드와 같은 금색 뱃지)</summary>
        public static string Cue(PcIdleTarget t, PcCleanupKind cleanup = PcCleanupKind.Trash)
        {
            switch (t)
            {
                case PcIdleTarget.Counter: return $"{K("좌클릭")} 계산하기";
                case PcIdleTarget.FreePack: return $"{K("우클릭")} 집어서 열기";
                case PcIdleTarget.Binder: return $"{K("좌클릭")} 카드 정리";
                case PcIdleTarget.Cleanup:
                    return cleanup == PcCleanupKind.Trash ? $"{K("좌클릭")} 줍기"
                        : cleanup == PcCleanupKind.MessyPack ? $"{K("우클릭")} 집어서 꽂이에"
                        : $"대걸레로 {K("좌클릭")} 닦기";
                default: return null;
            }
        }
    }
}

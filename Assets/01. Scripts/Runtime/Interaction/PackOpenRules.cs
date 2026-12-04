using CardShop.Core;

namespace CardShop.Interaction
{
    /// <summary>
    /// 팩을 열 수 있는 시점 규칙 (BUG-075). 순수 계산이라 EditMode 테스트로 확인합니다.
    /// PackOpener(개봉 판정)와 TearGestureOpen(PC 눈앞 띄우기)이 같은 규칙을 쓰도록 한곳에 둡니다.
    /// - 영업이 끝난 뒤 ~ 퇴근 전(정산 · 퇴근 전)은 열 수 있음. 예전에는 퇴근 전(AfterHours)만 허용해서,
    ///   정산 중에 집은 팩은 눈앞에 뜨지도 않고 열리지도 않았음
    /// - 사장님 선물 팩은 1일차 인트로에서도 열 수 있음
    /// - 영업 중에는 진열하러 들고 다니므로 열지 않음
    /// </summary>
    public static class PackOpenRules
    {
        public static bool CanOpen(GamePhaseId phase, bool isGift) =>
            phase == GamePhaseId.Settlement
            || phase == GamePhaseId.AfterHours
            || (isGift && phase == GamePhaseId.Intro);

        /// <summary>PC: 손에 쥔 채 열 수 있는 시점이 되었는데 아직 눈앞에 안 띄웠음 → 띄워야 함 (영업 중 집은 팩을 들고 정산 · 퇴근 전으로 넘어온 경우)</summary>
        public static bool ShouldPresentHeld(bool isPc, bool heldByHand, bool presented, bool canOpen) =>
            isPc && heldByHand && !presented && canOpen;
    }
}

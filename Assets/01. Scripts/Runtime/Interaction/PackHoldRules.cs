using CardShop.Core;

namespace CardShop.Interaction
{
    /// <summary>
    /// 손에 쥔 카드팩을 언제 놓고 정리할지 정하는 규칙 (12-04 카드팩 포인터 고정 고침). 순수 계산이라 EditMode 테스트로 확인합니다.
    /// - 선반 칸(소켓)에 꽂히는 것은 손으로 잡은 것이 아님 → 눈앞에 띄우지 않음 (돌아간 팩이 다시 눈앞에 뜨던 원인)
    /// - 개봉이 거절되면(돈 부족 · 무료 팩 다 씀 · 아직 여는 중) PC는 팩을 손에서 놓고 선반으로 돌려보냄 → 시점 고정 · 커서 풀림이 남지 않음
    /// - 눈앞에 띄운 팩인데 손이 더 이상 쥐고 있지 않으면 띄움을 끝냄 (화면을 계속 따라오지 않게)
    /// - PC에서 띄웠는데 작업 자리(시점 고정 · 커서 풀림)에 못 들어갔으면 다시 들어감 (조준점에 붙은 채 Esc로도 못 나오는 상태 방지)
    /// - 퇴근 · 집 · 다음 날처럼 가게 하루를 벗어나는 페이즈 전환이면 쥔 팩을 모두 놓고 정리 (<see cref="HeldPackGuard"/>)
    /// </summary>
    public static class PackHoldRules
    {
        /// <summary>개봉 요청을 보낸 뒤에도 팩이 눈앞에 떠 있으면 거절된 것: PC는 손에서 놓음 (VR은 손으로 들고 있으니 그대로)</summary>
        public static bool ReleaseAfterRequest(bool isPc, bool stillPresented) => isPc && stillPresented;

        /// <summary>선택한 쪽이 손인지 (선반 칸 · 꽂이 같은 소켓은 손이 아님 → 눈앞에 띄우지 않음)</summary>
        public static bool IsHandGrab(bool bySocket) => !bySocket;

        /// <summary>띄운 상태인데 손이 쥐고 있지 않음 → 띄움을 끝내야 함</summary>
        public static bool IsStalePresent(bool presented, bool selected) => presented && !selected;

        /// <summary>PC: 띄웠는데 작업 자리에 없음 → 다시 들어가야 함 (일시정지 중에는 작업 자리를 열 수 없어 기다림)</summary>
        public static bool RetryStation(bool isPc, bool presented, bool hasStation, bool paused) =>
            isPc && presented && !hasStation && !paused;

        /// <summary>페이즈가 바뀔 때 쥔 팩을 정리할지. 같은 가게 하루 안(인트로 → 영업 → 정산 → 퇴근 후)만 그대로 둠</summary>
        public static bool ClearOnPhase(GamePhaseId from, GamePhaseId to) => !SameShopDay(from, to);

        static bool SameShopDay(GamePhaseId from, GamePhaseId to) =>
            from == to
            || (from == GamePhaseId.Intro && to == GamePhaseId.Business)
            || (from == GamePhaseId.Business && to == GamePhaseId.Settlement)
            || (from == GamePhaseId.Settlement && to == GamePhaseId.AfterHours);
    }
}

namespace CardShop.Interaction
{
    /// <summary>
    /// 개봉한 자리에 다음 팩을 언제 올리고, 뜯긴 팩을 언제까지 지울지 정하는 규칙 (BUG-064, PackReplaceRulesTests). 순수 계산.
    /// - 무료 팩이 더 남았어도 개봉 연출(뜯기 · 넘기기 · 상자 결과)이 도는 동안에는 새 팩을 올리지 않음 (연출 화면 위에 팩이 새로 생기던 현상)
    /// - 뜯긴 팩은 연출이 끝나면 스스로 지우지만, 연출이 시작되지 않거나 중간에 멈춰도 남지 않게 안전 시간 뒤에 지움
    /// </summary>
    public static class PackReplaceRules
    {
        /// <summary>안전 파괴 여유 (초): 뜯김 연출 시간에 더함</summary>
        public const float SafetyMargin = 1.5f;

        /// <param name="phaseAllows">팩을 올릴 수 있는 페이즈 (퇴근 후)</param>
        /// <param name="packsLeft">남은 무료 팩 몫</param>
        /// <param name="revealBusy">개봉 연출 중 (CardRevealer.IsBusy)</param>
        public static bool ShouldOfferNext(bool phaseAllows, int packsLeft, bool revealBusy) =>
            phaseAllows && packsLeft > 0 && !revealBusy;

        /// <summary>개봉된 팩을 늦어도 지워야 하는 시각까지의 초</summary>
        public static float SafetySeconds(float effectSeconds) => (effectSeconds > 0f ? effectSeconds : 0f) + SafetyMargin;
    }
}

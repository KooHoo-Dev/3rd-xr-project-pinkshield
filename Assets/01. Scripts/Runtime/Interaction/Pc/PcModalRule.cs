namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 모달(가운데 판 · 작업 화면)이 열려 있을 때 뒤쪽 3D 물건의 호버 이름표를 멈출지 (12-04, 순수 · PcModalRuleTests).
    /// 개봉 결과판 · 카드 넘기기 · 바인더 · 컴퓨터 화면 · 계산 자리 · 일시정지 / 설정(Hidden)이면 멈추고 이미 뜬 이름표도 바로 숨김.
    /// 걸어 다니기 · 들고 있기 · 꽂이 · 팩 뜯기 자리는 가리킨 팩 · 물건 안내가 필요해서 그대로.
    /// </summary>
    public static class PcModalRule
    {
        public static bool BlocksWorldHover(PcKeyContext context) => context switch
        {
            PcKeyContext.Hidden or PcKeyContext.Result or PcKeyContext.Reveal or PcKeyContext.Binder
                or PcKeyContext.Monitor or PcKeyContext.Checkout => true,
            _ => false,
        };
    }
}

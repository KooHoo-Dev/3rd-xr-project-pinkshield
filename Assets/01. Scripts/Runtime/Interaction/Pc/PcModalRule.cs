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

        /// <summary>
        /// 이름표를 멈출지 — 키 줄 자리(<paramref name="dockContext"/>)에 더해 카드 뜯기 · 넘기기(<paramref name="revealing"/>,
        /// CardRevealer.IsBusy) · 팩 결과판(<paramref name="resultShown"/>)을 그 프레임 값으로 직접 봄 (BUG-071 보탬).
        /// 키 줄 자리는 키 줄의 LateUpdate가 갱신해서 한 프레임 늦거나, HUD가 없으면 비어 있을 수 있음.
        /// </summary>
        public static bool BlocksWorldHover(PcKeyContext dockContext, bool revealing, bool resultShown) =>
            revealing || resultShown || BlocksWorldHover(dockContext);

        /// <summary>
        /// 슬라임 커서가 뒤쪽 3D 물건에 "잡을 수 있음" 반응을 할지. 넘기기 · 결과판 · 일시정지는 클릭이 그 판 몫이라 반응하지 않음.
        /// 계산 자리는 3D 물건(스캐너 · 상품)을 직접 다루므로 이름표는 멈춰도 커서 반응은 그대로.
        /// </summary>
        public static bool IgnoresWorldTargets(PcKeyContext dockContext, bool revealing, bool resultShown) =>
            revealing || resultShown || dockContext == PcKeyContext.Hidden
            || dockContext == PcKeyContext.Reveal || dockContext == PcKeyContext.Result;

        /// <summary>공용 대상 하이라이트(PcTargetHighlightSystem)를 숨길지 — 호버 이름표와 같은 모달 목록 (12-04)</summary>
        public static bool HidesTargetHighlight(PcKeyContext context) => BlocksWorldHover(context);

        /// <summary>키 줄 자리가 한 프레임 늦어도 넘기기 · 결과판을 그 프레임 값으로 직접 봄 (이름표와 같은 규칙)</summary>
        public static bool HidesTargetHighlight(PcKeyContext dockContext, bool revealing, bool resultShown) =>
            BlocksWorldHover(dockContext, revealing, resultShown);
    }
}

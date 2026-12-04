namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 고정 캔버스의 층 (PC_UI_전면개편_설계 3-1). 화면 캔버스끼리는 이 정렬 순서만으로 위아래가 정해지므로
    /// 월드 판처럼 "맨 위 재질 · 정렬 띠"로 땜질할 필요가 없습니다. 새 화면 UI는 여기서 층을 골라 씁니다.
    /// </summary>
    public static class PcUiLayers
    {
        /// <summary>L1: 할 일 · 키 안내 · 지갑 · 게이지 (클릭을 막지 않음)</summary>
        public const int Hud = 100;
        /// <summary>대상 하이라이트 ▼ · 가장자리 화살표 (12-04, PcTargetHighlightSystem): 상태 카드 위, 호버 이름표 · 자막 아래</summary>
        public const int TargetHighlight = 120;
        /// <summary>월드 물건 호버 이름표 (조준점 아래 카드, 12-04): 자막 · 컴퓨터 화면 · 결과판 · 모달보다 늘 아래 — 결과판 위로 뚫고 나오지 않게</summary>
        public const int HoverLabel = 150;
        /// <summary>L2: 튜토리얼 자막 · 혼잣말 (아래 가운데)</summary>
        public const int Subtitle = 200;
        /// <summary>L3: 알림 쪽지 (위 가운데)</summary>
        public const int Notice = 300;
        /// <summary>L4: 컴퓨터 화면 · [돌아가기]</summary>
        public const int Screen = 400;
        /// <summary>L5: 일시정지 · 설정 · 확인 창 (아래 층을 모두 막음)</summary>
        public const int Modal = 500;
        /// <summary>화면 보기 [돌아가기] 안내 (커서 아래)</summary>
        public const int FocusHint = short.MaxValue - 2;
        /// <summary>L7: 슬라임 커서 (전환 막 바로 아래 — 전환 중에는 가려짐)</summary>
        public const int Cursor = short.MaxValue - 1;
        /// <summary>L6: 하루 전환 검은 막 (맨 위)</summary>
        public const int Transition = short.MaxValue;
    }
}

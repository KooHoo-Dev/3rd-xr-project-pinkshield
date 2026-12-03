using CardShop.Core;

namespace CardShop.Interaction.Pc
{
    /// <summary>"다음 할 일"을 정하는 데 쓰는 지금 상태 (PcNextStepBar가 매 프레임 모음)</summary>
    public struct PcNextState
    {
        public PcKeyContext Context;     // 아래 키 줄과 같은 자리 판정 (PcKeyGuide.Resolve)
        public GamePhaseId Phase;
        public bool CustomerAtCounter;   // 손님이 계산대에 물건을 올려 둠 (CheckoutCounter.CurrentBasket)
        public int CleanupPending;       // 치울 곳 수
        public bool BinderCardPicked;    // 바인더에서 카드를 골라 둠
        public int FreePacksLeft;        // 퇴근 후 남은 무료 팩
    }

    /// <summary>
    /// PC "다음 할 일" 한 줄 (12-03 저녁 보완): 조준하지 않을 때도 지금 자리 · 상황에서 다음에 할 행동을 끊기지 않게 알려 줌.
    /// 키는 호버 카드 · 키 줄과 같은 금색 뱃지(<see cref="PcAim.Key"/>). 다른 판이 이미 다음 일을 보여 주는 자리는 null:
    /// 계산 자리(오른쪽 위 주문 쪽지) · 개봉 결과판([좌클릭] 닫기) · 쥐고 있을 때(조준 안내) · 모니터(화면 자체) · 일시정지.
    /// 순수 계산 (PcNextStepTests). 튜토리얼 할 일 카드가 떠 있으면 그리는 쪽(PcNextStepBar)이 양보함.
    /// </summary>
    public static class PcNextStep
    {
        static string K(string key) => PcAim.Key(key);

        public static string Resolve(PcNextState s)
        {
            switch (s.Context)
            {
                case PcKeyContext.Reveal: return $"카드를 한 장씩 넘겨 봐요  {K("좌클릭")} 또는 {K("Space")}";
                case PcKeyContext.PackTear: return $"팩 윗부분을 잘라 열어요  {K("Space 꾹")} 또는 {K("좌클릭 드래그")}";
                case PcKeyContext.Rack: return $"떨어진 팩을 빈 칸에 꽂아요 · 다 했으면 {K("Esc")}";
                case PcKeyContext.Binder:
                    return s.BinderCardPicked ? "옆 판에서 판매 등록 · 바로 팔기 · 진열장에 세우기"
                        : $"카드를 {K("좌클릭")}해 고르면 옆에서 바로 판매 · 진열";
                case PcKeyContext.Walk: return Walking(s);
                default: return null; // Hidden · Holding · Checkout · Monitor · Result
            }
        }

        static string Walking(PcNextState s)
        {
            switch (s.Phase)
            {
                case GamePhaseId.Business:
                    if (s.CustomerAtCounter) return $"손님이 계산을 기다려요 · 계산대를 {K("좌클릭")}";
                    if (s.CleanupPending > 0) return $"치울 곳 {s.CleanupPending}군데 · 쓰레기 {K("좌클릭")} 줍기, 떨어진 팩 {K("우클릭")} 집기";
                    return $"손님이 오면 계산대를 {K("좌클릭")}해 계산 자리로";
                case GamePhaseId.AfterHours:
                    return s.FreePacksLeft > 0 ? $"계산대 위 오늘 무료 팩을 {K("우클릭")}으로 집어 열어 봐요" : null;
                case GamePhaseId.Home:
                    return $"바인더를 {K("좌클릭")}해 카드 정리 · 판매 · 진열";
                default: return null;
            }
        }
    }
}

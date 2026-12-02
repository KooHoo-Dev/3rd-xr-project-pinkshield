using Core.Pure.Events;

namespace CardShop.Logic
{
    /// <summary>
    /// 돈이 바뀜 (이벤트 버스, GameContext.Bus). 지갑 HUD · 컴퓨터 작업 표시줄이 매 프레임 지갑을 읽는 대신 구독합니다.
    /// 새 게임으로 세션이 바뀌면 SessionReset = true (숫자를 굴리지 않고 바로 맞춤).
    /// </summary>
    public readonly struct MoneyChanged : IEvent
    {
        public readonly int Before, After;
        public readonly bool SessionReset;

        public MoneyChanged(int before, int after, bool sessionReset)
        {
            Before = before;
            After = after;
            SessionReset = sessionReset;
        }

        public int Delta => After - Before;
    }

    /// <summary>ShopEconomy가 받는 명령의 종류.</summary>
    public enum EconomyAction
    {
        /// <summary>일일 정산 지급</summary>
        Settlement = 0,
        /// <summary>업그레이드 한 분야 주문 (상점 화면)</summary>
        UpgradeOrder = 1,
        /// <summary>발주 장바구니 일괄 주문</summary>
        CartCheckout = 2,
        /// <summary>여유분 정리 (카드마다 1장 남김)</summary>
        SpareSale = 3,
        /// <summary>등급 이하 모두 팔기</summary>
        BulkSale = 4,
        /// <summary>팩 하나 사서 열기 (선물 · 무료 팩은 돈이 안 들어 보내지 않음)</summary>
        PackPurchase = 5,
        /// <summary>상자 사서 열기</summary>
        BoxPurchase = 6,
    }

    /// <summary>
    /// 경제 명령 하나의 결과 (이벤트 버스). 성공 · 실패 모두 보냅니다 — 실패하면 돈 · 재고 · 단계는 하나도 바뀌지 않았다는 뜻.
    /// Amount = 이 명령으로 바뀐 돈 (들어오면 +, 나가면 −, 실패면 0). 실패 이유는 명령의 반환값(BuyResult 등)에 있습니다.
    /// </summary>
    public readonly struct EconomyTransaction : IEvent
    {
        public readonly EconomyAction Action;
        public readonly bool Succeeded;
        public readonly int Amount;

        public EconomyTransaction(EconomyAction action, bool succeeded, int amount)
        {
            Action = action;
            Succeeded = succeeded;
            Amount = amount;
        }
    }
}

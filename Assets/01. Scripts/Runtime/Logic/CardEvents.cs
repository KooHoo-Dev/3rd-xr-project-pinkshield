using Core.Pure.Events;

namespace CardShop.Logic
{
    /// <summary>
    /// 가진 카드 장수가 바뀜 (이벤트 버스, GameContext.Bus). 바인더 · 집 패널이 세션마다 Collection.Changed를 다시 구독하는 대신 받습니다.
    /// CardId가 null이면 여러 장이 한꺼번에 바뀜 (저장본 복원).
    /// </summary>
    public readonly struct CollectionChanged : IEvent
    {
        public readonly string CardId;

        public CollectionChanged(string cardId) => CardId = cardId;
    }

    /// <summary>팩을 어디서 열었나.</summary>
    public enum PackSource
    {
        /// <summary>선반에서 산 팩</summary>
        Paid = 0,
        /// <summary>사장님이 준 팩 (1일차)</summary>
        Gift = 1,
        /// <summary>계산대 위 오늘의 무료 팩</summary>
        Free = 2,
        /// <summary>상자 속 팩 (상자 하나에 여러 번)</summary>
        Box = 3,
    }

    /// <summary>
    /// 팩 하나가 열려 카드가 보유 목록 · 도감에 들어감 (이벤트 버스). 결과 화면 · 통계 · 튜토리얼이 서비스를 직접 보지 않고 받을 수 있습니다.
    /// Result.IsNew로 이번에 처음 얻은(도감이 새로 채워진) 카드를 알 수 있습니다.
    /// </summary>
    public readonly struct PackOpened : IEvent
    {
        public readonly PackResult Result;
        public readonly PackSource Source;
        public readonly int NewCards;

        public PackOpened(PackResult result, PackSource source, int newCards)
        {
            Result = result;
            Source = source;
            NewCards = newCards;
        }
    }
}

using CardShop.Cards;
using Core.Pure.Events;

namespace CardShop.Logic
{
    // Step 3: 매장 바닥(손님 · 도둑 · 청소)에서 일어난 일을 이벤트 버스(GameContext.Bus)로 알림.
    // 장부 · 알림 글은 지금처럼 그 자리에서 적고, 통계 · 튜토리얼 · 연출은 서비스를 직접 보지 않고 이 이벤트를 받습니다.

    /// <summary>손님이 계산을 마침. CardId = 판매 등록 카드를 샀으면 그 카드, 가게 재고만 샀으면 null</summary>
    public readonly struct CustomerPurchased : IEvent
    {
        public readonly int ItemCount;
        public readonly int Net;
        public readonly string CardId;

        public CustomerPurchased(int itemCount, int net, string cardId)
        {
            ItemCount = itemCount;
            Net = net;
            CardId = cardId;
        }
    }

    /// <summary>손님이 기다리다 화내고 나감 (판매 없음). WasAtCheckout = 계산대에 물건을 올린 채였나</summary>
    public readonly struct CustomerLeftAngry : IEvent
    {
        public readonly float WaitedSeconds;
        public readonly bool WasAtCheckout;

        public CustomerLeftAngry(float waitedSeconds, bool wasAtCheckout)
        {
            WaitedSeconds = waitedSeconds;
            WasAtCheckout = wasAtCheckout;
        }
    }

    /// <summary>도둑 흐름의 결과</summary>
    public enum ThiefOutcome
    {
        /// <summary>무료 팩을 집음</summary>
        Stole = 0,
        /// <summary>빗자루에 맞음 (HadPack = 팩을 떨어뜨림)</summary>
        Caught = 1,
        /// <summary>인도 끝까지 달아남 → 오늘 무료 팩 없음</summary>
        Escaped = 2,
    }

    public readonly struct ThiefEvent : IEvent
    {
        public readonly ThiefOutcome Outcome;
        public readonly bool HadPack;

        public ThiefEvent(ThiefOutcome outcome, bool hadPack)
        {
            Outcome = outcome;
            HadPack = hadPack;
        }
    }

    /// <summary>청소 구역 하나를 치움 (Kind = 바닥 쓰레기 · 흐트러진 팩 · 바닥 얼룩)</summary>
    public readonly struct CleanupCompleted : IEvent
    {
        public readonly CleanupKinds Kind;

        public CleanupCompleted(CleanupKinds kind) => Kind = kind;
    }
}

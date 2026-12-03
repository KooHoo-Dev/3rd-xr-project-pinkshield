namespace CardShop.Core
{
    /// <summary>
    /// 게임 곳곳에서 알리는 "일어난 일" (GameEvents.Happened). 튜토리얼이 처음 생긴 상황을 알아채는 데 씁니다 (튜토리얼_설계 8-4).
    /// 이벤트를 하나씩 늘리지 않고 이름만 늘려, 알리는 쪽은 한 줄(RaiseHappened)만 씁니다. 값은 저장하지 않으므로 순서를 바꿔도 됩니다.
    /// </summary>
    public enum GameMoment
    {
        // 계산
        CheckoutStarted,
        ItemScanned,
        AllScanned,
        AllBagged,
        CheckoutPaid,
        // 청소
        TrashSpawned,
        TrashBinned,
        MessyPackSpawned,
        MessyPackFixed,
        StainSpawned,   // 바닥 얼룩 (FIX F5)
        StainCleaned,
        ClosingCleanupStarted, // 손님이 다 가고 마감 청소 시간이 시작됨 (남은 청소가 있을 때만, FIX C1)
        // 영업 · 도둑
        BusinessClosing,
        ListedCardCheckout,    // 판매 등록 카드를 산 손님이 계산대에 올림 (FIX C1)
        ThiefAppeared,
        ThiefCaught,
        ThiefEscaped,
        // 개봉
        GiftPackOpened,
        PackOpenedFree,
        PackOpenedPaid,
        PackDeniedMoney,
        BoxOpened,
        RevealFinished,
        // 집
        SalesRegistered,
        InstantSold,
        BinderBrowsed,
        WalletViewed,   // 손목 지갑이 보이게 손목을 돌림 (FIX C4)
        InstantSoldZero, // 노멀 낱장 즉시 판매 → 매입가 0이라 안 팔림 (DEC-041)
        DeliveryArrived, // 가구 택배 초인종 (DEC-040 U5)
        ClockOutTried,   // 퇴근 버튼을 누름 (12-04: PC 쓰레기 경고 PcTrashNag가 들음, 퇴근 흐름은 그대로)
    }
}

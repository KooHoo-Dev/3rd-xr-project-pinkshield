namespace CardShop.Interaction.Pc
{
    /// <summary>계산 자리에서 좌클릭을 뗐을 때 할 일</summary>
    public enum PcCheckoutAction
    {
        None = 0,
        ToBag = 1,           // 봉투로 옮김 (담기 판정은 CheckoutCounter)
        SnapHome = 2,        // 끌던 물건을 제자리로
        NoticeScanFirst = 3, // 안 찍은 물건을 클릭함 → "먼저 바코드를 찍어 주세요"
    }

    /// <summary>
    /// PC 계산 작업 자리의 물건 다루기 상태 (12-03 UI 개편 ③, 순수 계산 · PcCheckoutFlowTests).
    /// 밖 → (좌클릭 진입) 준비 → 물건 누름 → (커서가 움직이면) 끄는 중 → 뗌 = 할 일 하나.
    /// 스캔 자체는 XRI(스캐너를 든 손의 쓰기)가 하므로, 여기서는 <b>스캐너를 실제로 들었는가</b> 하나로
    /// "안 찍은 물건 클릭 = 스캔(건드리지 않음)" / "찍은 물건 클릭 = 봉투로"를 가릅니다 (예전에는 E를 누르고 있는지로 따로 봐서 어긋날 수 있었음).
    /// 실행(물건 옮기기 · 안내 · 결제)은 <see cref="PcCheckoutInput"/>가 함.
    /// </summary>
    public sealed class PcCheckoutFlow
    {
        public enum State { Outside, Ready, Pressing, Dragging }

        public State Now { get; private set; } = State.Outside;
        public bool Inside => Now != State.Outside;

        public void Enter() => Now = State.Ready;

        public void Exit() => Now = State.Outside;

        /// <summary>좌클릭을 누름. 물건을 잡아 둘지(true) — 봉투에 안 담긴 물건이고, 스캐너를 든 채면 이미 찍은 물건만</summary>
        public bool Press(bool itemHit, bool itemScanned, bool itemBagged, bool scannerInHand)
        {
            if (!Inside) return false;
            bool take = itemHit && !itemBagged && (!scannerInHand || itemScanned);
            Now = take ? State.Pressing : State.Ready;
            return take;
        }

        /// <summary>누른 채 커서가 움직임. 끄는 거리를 넘으면 끄는 중. 끄는 중이면 true (물건이 커서를 따라감)</summary>
        public bool Move(bool beyondDragDistance)
        {
            if (Now == State.Pressing && beyondDragDistance) Now = State.Dragging;
            return Now == State.Dragging;
        }

        /// <summary>좌클릭을 뗌: 끌었으면 봉투 위인지로, 그냥 클릭이면 찍었는지로 할 일을 정함</summary>
        public PcCheckoutAction Release(bool overBag, bool itemScanned)
        {
            State was = Now;
            if (!Inside) return PcCheckoutAction.None;
            Now = State.Ready;
            if (was == State.Dragging) return overBag ? PcCheckoutAction.ToBag : PcCheckoutAction.SnapHome;
            if (was == State.Pressing) return itemScanned ? PcCheckoutAction.ToBag : PcCheckoutAction.NoticeScanFirst;
            return PcCheckoutAction.None;
        }

        /// <summary>잡아 둔 물건이 사라짐 (손님이 떠남 · 결제)</summary>
        public void Drop()
        {
            if (Inside) Now = State.Ready;
        }

        /// <summary>Space = 결제 시도 (자리 안에서만, 스캐너를 든 채여도 됨)</summary>
        public bool WantsPay(bool spaceDown) => Inside && spaceDown;
    }
}

namespace CardShop.Tutorial
{
    /// <summary>
    /// 튜토리얼 자막을 "보여 주는 쪽" (PC_UI_전면개편_설계 1단계). TutorialView는 이것만 알고,
    /// VR = 공중 종이 판(<see cref="TutorialCaption"/>), PC = 화면 고정 자막 + 할 일 카드(<see cref="PcTutorialCaption"/>).
    /// </summary>
    public interface ITutorialCaption
    {
        /// <param name="taskLine">할 일 한 줄. 비우면 할 일 없음</param>
        void Show(TutorialSpeaker who, string message, string taskLine);
        /// <summary>같은 안내의 대사만 바꿈</summary>
        void SetBody(string message);
        /// <summary>할 일을 마침: ✓를 잠깐 보여 주고, 그동안 온 Show · Hide는 끝난 뒤 처리</summary>
        void Complete();
        /// <summary>가만히 있을 때 눈길 끌기</summary>
        void Nudge();
        /// <param name="now">✓를 보여 주는 중이어도 바로 숨김</param>
        void Hide(bool now = false);
        /// <summary>자막을 다시 눈앞으로 (공중 판만 해당)</summary>
        void Reposition();
    }
}

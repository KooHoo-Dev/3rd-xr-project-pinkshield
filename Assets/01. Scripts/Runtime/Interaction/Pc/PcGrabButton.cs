namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 오른쪽 클릭 · E → XRI "선택(그립)" 상태 (PC_포팅_설계 3-1). 순수 계산이라 EditMode 테스트로 확인합니다.
    /// - 물건(XRGrabInteractable)을 집으면 버튼을 떼도 계속 쥠. 다시 클릭하면 놓음 (오래 들고 다녀도 손가락이 안 아프게).
    /// - 버튼 · 화면처럼 집는 물건이 아니면 누르는 동안만 선택 (꾹 누르기 버튼이 VR과 같게 동작).
    /// - 놓으려고 누른 클릭으로 바로 다시 집지 않게, 버튼을 뗄 때까지 기다림.
    /// XRI는 넘긴 값을 다음 프레임에 읽으므로, "집었다"는 소식이 한두 프레임 늦게 와도 직전에 선택 중이었으면 쥔 것으로 봅니다.
    /// </summary>
    public sealed class PcGrabButton
    {
        bool latched, waitRelease, last;

        /// <summary>게임이 손에서 물건을 놓게 했을 때(Esc로 작업 자리를 나옴 등): 쥐고 있다는 기억을 지워 곧바로 다시 집지 않게</summary>
        public void Drop()
        {
            latched = false;
            last = false;
            waitRelease = true;
        }

        /// <param name="pressedThisFrame">이번 프레임에 새로 눌림</param>
        /// <param name="held">지금 눌려 있음</param>
        /// <param name="holdingGrab">손이 지금 집는 물건을 쥐고 있음 (게임이 빼앗으면 false — 팩 개봉 · 소켓에 꽂힘 등)</param>
        /// <returns>XRI에 넘길 "선택 중" 값</returns>
        public bool Update(bool pressedThisFrame, bool held, bool holdingGrab)
        {
            if (!held) waitRelease = false;
            if (latched && !holdingGrab) latched = false; // 게임이 손에서 가져감
            if (latched && pressedThisFrame)
            {
                latched = false; // 다시 클릭 = 놓기
                waitRelease = true;
                return last = false;
            }
            if (!latched && !waitRelease && holdingGrab && (held || last)) latched = true; // 방금 집음
            return last = latched || (held && !waitRelease);
        }
    }
}

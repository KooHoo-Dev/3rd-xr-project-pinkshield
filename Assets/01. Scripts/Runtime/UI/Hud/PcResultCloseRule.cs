namespace CardShop.UI.Hud
{
    /// <summary>
    /// 개봉 결과판을 닫아도 되는지 (12-03 UI 개편 ①, DEC-049 · 순수 계산, PcResultCloseRuleTests).
    /// 닫는 입력은 마우스 좌클릭 하나. 다른 키(Space · F · E · 우클릭 · Esc)는 판과 상관없음.
    /// 튕김 방지: 판이 뜬 뒤 <see cref="GuardSeconds"/> 동안은 안 닫히고,
    /// 뜰 때 좌클릭을 누르고 있었다면(카드를 연타로 넘기던 중) 한 번 뗀 뒤 새로 눌러야 닫힘.
    /// </summary>
    public sealed class PcResultCloseRule
    {
        /// <summary>판이 뜬 뒤 이 시간(초) 동안의 좌클릭은 닫지 않음 (마지막 카드를 넘기던 연타 방지)</summary>
        public const float GuardSeconds = 0.3f;

        float openedAt;
        bool released; // 판이 뜬 뒤 좌클릭을 한 번이라도 뗀 상태였는가

        /// <param name="now">지금 시각 (초)</param>
        /// <param name="leftHeld">판이 뜨는 순간 좌클릭을 누르고 있는가</param>
        public void Open(float now, bool leftHeld)
        {
            openedAt = now;
            released = !leftHeld;
        }

        /// <summary>매 프레임: 좌클릭을 뗀 것을 기억</summary>
        public void Tick(bool leftHeld)
        {
            if (!leftHeld) released = true;
        }

        /// <summary>지금 누른 좌클릭으로 판을 닫아도 되는가</summary>
        public bool CanClose(float now) => released && now - openedAt >= GuardSeconds;
    }
}

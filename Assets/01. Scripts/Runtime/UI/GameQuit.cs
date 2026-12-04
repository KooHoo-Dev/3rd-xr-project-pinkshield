using System;
using UnityEngine;

namespace CardShop.UI
{
    /// <summary>
    /// 게임 끄기 한 곳 (12-04 최종, PC 휴식 메뉴 [게임 종료]). 빌드는 Application.Quit, 에디터 Play 모드는 Play만 멈춤.
    /// 테스트는 <see cref="Override"/>에 대신할 일을 넣어 진짜로 끄지 않고 불렸는지만 봄 (GameQuitTests).
    /// </summary>
    public static class GameQuit
    {
        /// <summary>테스트용: 넣으면 진짜로 끄지 않고 이것만 부름. 끝나면 null로</summary>
        public static Action Override;

        public static void Quit()
        {
            if (Override != null) { Override(); return; }
            Debug.Log("[GameQuit] 게임을 끕니다.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>
    /// 되돌릴 수 없는 버튼의 "한 번 더 누르면" 확인 (순수 계산, GameQuitTests). 첫 누름 = 확인 대기, 시간 안에 두 번째 = 실행.
    /// </summary>
    public sealed class PressTwiceConfirm
    {
        readonly float seconds;
        float armedUntil = -1f;

        public PressTwiceConfirm(float seconds) { this.seconds = seconds; }

        /// <summary>확인을 기다리는 중 (버튼 글자를 "한 번 더 누르면 …"으로)</summary>
        public bool Armed(float now) => armedUntil > 0f && now <= armedUntil;

        /// <summary>누름. true = 실행할 때 (두 번째 누름)</summary>
        public bool Press(float now)
        {
            if (!Armed(now)) { armedUntil = now + seconds; return false; }
            armedUntil = -1f;
            return true;
        }

        public void Disarm() => armedUntil = -1f;
    }
}

using System;
using System.Collections.Generic;

namespace CardShop.Core
{
    /// <summary>
    /// "뒤로" 키(Esc · Quest 메뉴 버튼) 순서 (12-01 PC UI). 열린 화면(PC 모니터 · 바인더 보기 등)이 먼저 닫히고,
    /// 닫을 것이 없을 때만 일시정지 메뉴가 뜹니다. 화면 쪽이 처리기를 등록하고, 일시정지 메뉴가 Esc를 받을 때 먼저 물어봅니다.
    /// 순수 C#이라 EditMode 테스트로 확인합니다.
    /// </summary>
    public static class UiBack
    {
        static readonly List<Func<bool>> handlers = new List<Func<bool>>();

        /// <param name="tryClose">닫을 것이 있으면 닫고 true</param>
        public static void Register(Func<bool> tryClose)
        {
            if (tryClose != null && !handlers.Contains(tryClose)) handlers.Add(tryClose);
        }

        public static void Unregister(Func<bool> tryClose) => handlers.Remove(tryClose);

        /// <summary>나중에 등록한 것부터 물어보고, 하나가 닫으면 멈춤</summary>
        public static bool TryBack()
        {
            for (int i = handlers.Count - 1; i >= 0; i--)
                if (handlers[i]()) return true;
            return false;
        }
    }
}

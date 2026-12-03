using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>PC 화면 정보 표시 중 끄고 켤 수 있는 것 (12-03 ②, 기본은 모두 켜짐)</summary>
    public enum PcHudOption
    {
        KeyDock = 0,      // 화면 아래 키 줄 (PcKeyDock)
        CleanupMemo = 1,  // 왼쪽 위 "치울 곳 N군데" 메모 (PcStatusBar)
        Notices = 2,      // 위 알림 쪽지 (PcNoticeBar) — 꺼도 경고는 보임
        SelfTalk = 3,     // 혼잣말 자막 (PcSubtitle) — 튜토리얼 대사 · 할 일 카드는 그대로
        WorldHints = 4,   // 조준점 아래 키 안내 · 계산대 이름표 · "여기에 놓으세요" (PC만)
        Clock = 5,        // 왼쪽 위 시계 · 마감 막대 (월드 전광판 시계는 그대로)
        NextStep = 6,     // 왼쪽 위 "다음 할 일" 한 줄 (PcNextStepBar, 12-03 저녁) — 튜토리얼 할 일 카드는 그대로
    }

    /// <summary>설정 저장소 (테스트는 메모리 저장소로 바꿔 끼움)</summary>
    public interface IPcHudOptionStore
    {
        bool TryGet(string key, out bool value);
        void Set(string key, bool value);
    }

    /// <summary>
    /// PC 정보 UI 표시 옵션 (12-03 UI 개편 ②). <b>그리기만</b> 끔 — 신호 구독 · 개수 세기 · 알림 차례 · 게임 조작은 그대로라
    /// 다시 켜면 지금 상태가 바로 보입니다. 껐다 켜도 남음(PlayerPrefs, <see cref="CardShop.Interaction.Pc.PcLookSettings"/>와 같은 방식).
    /// 순수 계산 + 저장, PcHudOptionsTests. 메뉴 버튼은 <see cref="PcHudOptionsPage"/>.
    /// </summary>
    public static class PcHudOptions
    {
        const string KeyPrefix = "pc.hud.";

        sealed class PrefsStore : IPcHudOptionStore
        {
            public bool TryGet(string key, out bool value)
            {
                value = true;
                try
                {
                    if (!PlayerPrefs.HasKey(key)) return false;
                    value = PlayerPrefs.GetInt(key, 1) != 0;
                    return true;
                }
                catch { return false; } // 저장소를 못 읽으면 기본값(켜짐)
            }

            public void Set(string key, bool value)
            {
                try { PlayerPrefs.SetInt(key, value ? 1 : 0); PlayerPrefs.Save(); } catch { /* 저장 못 해도 이번 실행에는 적용 */ }
            }
        }

        static IPcHudOptionStore store = new PrefsStore();
        static readonly Dictionary<PcHudOption, bool> cache = new Dictionary<PcHudOption, bool>();

        /// <summary>옵션 하나가 바뀌면 (보이던 판이 바로 숨거나 다시 보이게)</summary>
        public static event Action<PcHudOption, bool> Changed;

        /// <summary>메뉴에 보일 차례</summary>
        public static readonly PcHudOption[] All =
        {
            PcHudOption.KeyDock, PcHudOption.CleanupMemo, PcHudOption.Notices,
            PcHudOption.SelfTalk, PcHudOption.WorldHints, PcHudOption.Clock, PcHudOption.NextStep,
        };

        /// <summary>테스트용: 저장소를 바꾸고 기억을 비움 (null = PlayerPrefs로 되돌림)</summary>
        public static void UseStore(IPcHudOptionStore s)
        {
            store = s ?? new PrefsStore();
            cache.Clear();
        }

        public static bool IsOn(PcHudOption option)
        {
            if (cache.TryGetValue(option, out bool on)) return on;
            if (!store.TryGet(Key(option), out on)) on = true; // 기본은 켜짐
            cache[option] = on;
            return on;
        }

        public static void Set(PcHudOption option, bool on)
        {
            if (IsOn(option) == on) return;
            cache[option] = on;
            store.Set(Key(option), on);
            Changed?.Invoke(option, on);
        }

        public static void Toggle(PcHudOption option) => Set(option, !IsOn(option));

        /// <summary>알림을 보일지: 알림 옵션을 꺼도 경고는 보임 (확정 4번)</summary>
        public static bool ShowNotice(bool isWarning) => isWarning || IsOn(PcHudOption.Notices);

        public static string Name(PcHudOption option)
        {
            switch (option)
            {
                case PcHudOption.KeyDock: return "아래 키 줄";
                case PcHudOption.CleanupMemo: return "청소 메모";
                case PcHudOption.Notices: return "알림 (경고는 늘 보임)";
                case PcHudOption.SelfTalk: return "혼잣말 자막";
                case PcHudOption.WorldHints: return "가리킨 물건 안내";
                case PcHudOption.Clock: return "시계 · 마감 막대";
                case PcHudOption.NextStep: return "다음 할 일 안내";
                default: return option.ToString();
            }
        }

        /// <summary>메뉴 버튼 글: "아래 키 줄: 켬"</summary>
        public static string Label(PcHudOption option) => $"{Name(option)}: {(IsOn(option) ? "켬" : "끔")}";

        static string Key(PcHudOption option) => KeyPrefix + option;
    }
}

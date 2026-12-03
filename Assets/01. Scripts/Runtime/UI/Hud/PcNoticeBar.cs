using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Presentation;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 알림 길잡이 (12-04, 안내 · 경고 채널 하나로). 예전에는 화면 위 가운데 알림 띠(빨강 ! · 초록 ✓)를 그렸지만,
    /// 이제 띠는 없고 같은 신호(GameEvents.Notice) · 같은 고르기(NoticeRules)로 고른 알림을 **사장님 말풍선 차례**(<see cref="PcSubtitle.Say"/>)에 넣기만 합니다.
    /// - 경고: 먼저, 5초 이상. 알림 옵션을 꺼도 나옴 / 좋은 소식: 알림 옵션이 켜져 있을 때만, 차례를 기다림
    /// - 같은 말은 20초에 한 번(급한 것 빼고), 같은 문구 연타는 1초 안에 한 번
    /// - 쓰레기 생김 알림은 PC에서 넣지 않음 — 쓰레기는 상시 안내 대신 조건부 사장님 경고(<see cref="PcTrashNag"/>)
    /// 사운드는 경고를 넣을 때 한 번. VR 쪽지(NoticeToast)는 그대로.
    /// </summary>
    public sealed class PcNoticeBar : MonoBehaviour
    {
        const float InfoSeconds = 3f;
        const float WarningSeconds = 5f;
        const float RepeatGuardSeconds = 1f;

        readonly RepeatMemory memory = new RepeatMemory();
        GameContext context;
        string lastMessage;
        float lastAt = -99f;

        /// <summary>사장님 말풍선 (PcHud가 넣음)</summary>
        public PcSubtitle Subtitle { get; set; }

        /// <summary>일시정지 (말풍선 차례가 직접 멈추므로 여기서는 기록만)</summary>
        public bool Paused { get; set; }

        public static PcNoticeBar Create(Transform canvas) => canvas.gameObject.AddComponent<PcNoticeBar>();

        void Start()
        {
            context = GameContext.Instance;
            if (context != null) context.Events.Notice += OnNotice;
        }

        void OnDestroy()
        {
            if (context != null) context.Events.Notice -= OnNotice;
        }

        /// <summary>PC 사장님 말풍선에 넣을 알림인가 (순수, PcBossQueueTests). 넣지 않으면 Hidden</summary>
        public static NoticeKind Route(string message)
        {
            if (message == CardShop.Cleanup.CleanupDirector.TrashSpawnedNotice) return NoticeKind.Hidden;
            return NoticeRules.Classify(message);
        }

        void OnNotice(string message)
        {
            NoticeKind kind = Route(message);
            if (kind == NoticeKind.Hidden || Subtitle == null) return;
            float now = Time.unscaledTime;
            if (message == lastMessage && now - lastAt < RepeatGuardSeconds) return; // 같은 문구 연타
            lastMessage = message;
            lastAt = now;
            bool warning = kind == NoticeKind.Warning;
            if (!PcHudOptions.ShowNotice(warning)) return; // 좋은 소식은 옵션으로 끔 (경고는 늘)
            if (!MessageGate.IsUrgent(message, kind) && !memory.TryUse(message, now)) return; // 같은 경고는 20초에 한 번 (12-02 피드백 C)
            float seconds = Mathf.Max(warning ? WarningSeconds : InfoSeconds, WorldToast.SecondsFor(message));
            Subtitle.Say(message, warning ? PcBossPriority.Warning : PcBossPriority.Info, seconds);
            if (warning) Sfx.Play(SoundId.TutorialDing);
        }
    }
}

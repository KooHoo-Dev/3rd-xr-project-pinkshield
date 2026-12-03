using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 알림 쪽지 (L3, 화면 위 가운데). 공중 알림 쪽지(NoticeToast)의 PC판 — 같은 신호(GameEvents.Notice) · 같은 고르기(NoticeRules).
    /// 자막과 자리가 달라 **자막이 떠 있어도 바로 보여 줌**(VR은 한 곳 규칙이라 기다렸음). 여러 개가 오면 NoticeQueue 차례(경고 먼저).
    /// 경고 = 빨강 원 "!", 좋은 소식 = 초록 원 ✓. 일시정지 동안은 시간이 멈추고 다음 알림도 기다림.
    /// </summary>
    public sealed class PcNoticeBar : MonoBehaviour
    {
        const float FontSize = 26f;
        const float MaxWidth = 900f;
        const float Top = -28f;
        const float IconSize = 34f;
        const float MinSeconds = 3f;             // 설계 3-5: 3초 (경고는 5초)
        const float WarningSeconds = 5f;
        const float FadeSeconds = 0.3f;
        const float RepeatGuardSeconds = 1f;
        static readonly Vector2 Padding = new Vector2(22f, 16f);

        readonly NoticeQueue queue = new NoticeQueue();
        readonly RepeatMemory memory = new RepeatMemory();
        CardShop.Presentation.CardRevealer revealer;

        /// <summary>자막 (PcHud가 넣음). 대사가 막 나왔으면 알림이 기다림 — "한 번에 한 마디" (12-02 피드백 C, MessageGate)</summary>
        public PcSubtitle Subtitle { get; set; }
        HudBox box;
        Image icon;
        GameObject mark, check;
        GameContext context;
        float left;
        string lastMessage;
        bool shownWarning;
        float lastAt = -99f;

        public bool Paused { get; set; }

        public static PcNoticeBar Create(Transform canvas)
        {
            var n = canvas.gameObject.AddComponent<PcNoticeBar>();
            var top = new Vector2(0.5f, 1f);
            n.box = new HudBox(canvas, "Notice", top, top, FontSize, MaxWidth, Padding, false, IconSize + 12f);
            n.box.Root.anchoredPosition = new Vector2(0f, Top);
            n.BuildIcon();
            return n;
        }

        void BuildIcon()
        {
            RectTransform r = HudKit.Rect(box.Root, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            r.anchoredPosition = new Vector2(Padding.x, 0f);
            r.sizeDelta = new Vector2(IconSize, IconSize);
            icon = r.gameObject.AddComponent<Image>();
            icon.sprite = UiSprites.Circle();
            icon.raycastTarget = false;

            var t = HudKit.Text(r, "Mark", FontSize, UiTheme.Text, TMPro.TextAlignmentOptions.Center);
            t.text = "!";
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            mark = t.gameObject;

            RectTransform c = HudKit.Fill(r, "Check");
            var ci = c.gameObject.AddComponent<Image>(); // 글꼴에 ✓가 없을 수 있어 그림 (NoticeToast와 같음)
            ci.sprite = UiSprites.Check();
            ci.raycastTarget = false;
            c.offsetMin = new Vector2(6f, 6f);
            c.offsetMax = new Vector2(-6f, -6f);
            check = c.gameObject;
        }

        void Start()
        {
            context = GameContext.Instance;
            if (context != null) context.Events.Notice += OnNotice;
        }

        void OnDestroy()
        {
            if (context != null) context.Events.Notice -= OnNotice;
        }

        void OnNotice(string message)
        {
            NoticeKind kind = NoticeRules.Classify(message);
            if (kind == NoticeKind.Hidden) return;
            float now = Time.unscaledTime;
            if (message == lastMessage && now - lastAt < RepeatGuardSeconds) return; // 같은 문구 연타
            lastMessage = message;
            lastAt = now;
            if (box.Visible && box.Body.text == message) { left = Mathf.Max(left, SecondsFor(message, kind)); return; } // 지금 떠 있는 것과 같으면 늘리기만
            if (!MessageGate.IsUrgent(message, kind) && !memory.TryUse(message, now)) return; // 같은 경고는 20초에 한 번 (12-02 피드백 C)
            queue.Push(message, kind, now);
        }

        void LateUpdate()
        {
            float dt = Paused ? 0f : Time.unscaledDeltaTime;
            if (box.Visible && !PcHudOptions.ShowNotice(shownWarning)) box.Hide(); // 옵션으로 끔 (경고는 늘 보임, 12-03 ②)
            if (box.Visible)
            {
                left -= dt;
                if (left <= 0f) box.Hide();
                else { box.Tick(left / FadeSeconds); return; }
            }
            if (Paused || !queue.TryPeek(Time.unscaledTime, out NoticeQueue.Item next)) return;
            float now = Time.unscaledTime;
            if (!PcHudOptions.ShowNotice(next.Kind == NoticeKind.Warning)) { queue.TryPop(now, out _); return; } // 꺼진 알림은 쌓지 않고 지나감
            bool lineVisible = Subtitle != null && Subtitle.LineVisible;
            if (!MessageGate.CanShow(MessageGate.IsUrgent(next.Message, next.Kind), now, Subtitle != null ? Subtitle.LastTextAt : -99f,
                    lineVisible, Subtitle != null ? Subtitle.LineShownAt : -99f, Revealing())) return;
            queue.TryPop(now, out next);
            if (Subtitle != null) Subtitle.MarkText();
            Show(next.Message, next.Kind);
        }

        void Show(string message, NoticeKind kind)
        {
            bool good = kind == NoticeKind.Good;
            shownWarning = kind == NoticeKind.Warning;
            icon.color = good ? UiTheme.MoneyPlus : UiTheme.Danger;
            mark.SetActive(!good);
            check.SetActive(good);
            box.Show(message, null, default, good ? UiTheme.SoftGreen : UiTheme.SoftGold);
            left = SecondsFor(message, kind);
            Sfx.Play(SoundId.TutorialDing);
        }

        // 카드 개봉 연출 중 (뜯기 · 넘기기 · 상자 결과판): 급한 경고만
        bool Revealing()
        {
            if (revealer == null && Time.frameCount % 30 == 0) revealer = FindAnyObjectByType<CardShop.Presentation.CardRevealer>();
            return revealer != null && revealer.IsBusy;
        }

        static float SecondsFor(string message, NoticeKind kind) =>
            Mathf.Max(kind == NoticeKind.Warning ? WarningSeconds : MinSeconds, WorldToast.SecondsFor(message));
    }
}

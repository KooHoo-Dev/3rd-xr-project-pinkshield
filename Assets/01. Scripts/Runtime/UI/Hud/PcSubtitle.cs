using CardShop.Interaction.Pc;
using CardShop.Presentation;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 아래 가운데 말풍선 두 줄 (L2). VR은 공중 판(TutorialCaption · WorldToast) 그대로이고, 이 클래스는 PC에서만 만들어집니다.
    /// - 사장님 말풍선 (12-04, 안내 · 경고 채널 하나로): 튜토리얼 대사 + 할 일, 경고 · 알림, 사장님 한마디가 모두 이 한 줄에
    ///   <see cref="PcBossQueue"/> 차례대로 하나씩. 왼쪽 위 할 일 카드 · 위 알림 띠는 쓰지 않음.
    ///   혼잣말 튜토리얼(집)은 같은 줄에 "혼잣말" 이름표로.
    /// - 혼잣말 줄: 퇴근 · 아침 · 가게 밖 혼잣말. 사장님 말풍선과 따로(<see cref="PcTalkChannel"/>), 떠 있으면 그 위에. 글자 수만큼 떠 있다 흐려짐.
    /// 사장님 말풍선은 보라 판 · 금 테(<see cref="PcBossLineStyle"/>, 12-04), 혼잣말 줄도 같은 보라 판(BUG-077). SLIME PAY 카드 · 시계와 떨어진 화면 아래.
    /// 계산 자리에서는 두 줄 다 왼쪽 위 SLIME PAY 카드 아래로 조금 작게 — 화면 아래 포스기 · 바코드 · 봉투를 가리지 않게 (BUG-076, 자리는 <see cref="PcSubtitleLayout"/>).
    /// </summary>
    public sealed class PcSubtitle : MonoBehaviour
    {
        const float FadeSeconds = 0.3f;

        HudBox line;                     // 사장님 말풍선 (튜토리얼 · 경고 · 알림)
        HudBox talk;                     // 혼잣말 줄 (늘 "혼잣말")
        readonly PcBossQueue boss = new PcBossQueue();
        readonly PcTalkChannel selfChan = new PcTalkChannel(PcTalker.Self);
        readonly CardShop.Logic.RepeatMemory talkMemory = new CardShop.Logic.RepeatMemory();
        string lineShown;
        bool lineWasTimed;
        bool atCheckout;
        RectTransform[] above;           // 계산 자리에서 말풍선이 그 아래로 가는 판들

        /// <summary>사장님 말풍선 판 (손님 말풍선이 비켜 갈 자리)</summary>
        public RectTransform LineBox => line.Root;

        /// <summary>사장님 말풍선이 떠 있는가 · 지금 글이 나온 때 · 무엇이든 마지막으로 새로 나온 때</summary>
        public bool LineVisible => line.Visible;
        public float LineShownAt { get; private set; } = -99f;
        public float LastTextAt { get; private set; } = -99f;
        /// <summary>튜토리얼 단계가 진행 중인가 (3초 멈춤 안내가 튜토리얼과 겹치지 않게)</summary>
        public bool StepActive => boss.Step != null;
        /// <summary>점검용: 사장님 말풍선 차례</summary>
        public PcBossQueue Boss => boss;

        /// <summary>일시정지 동안 시간을 멈춤 (PcHud가 넣음)</summary>
        public bool Paused { get; set; }

        public static PcSubtitle Create(Transform canvas)
        {
            var s = canvas.gameObject.AddComponent<PcSubtitle>();
            var bottom = new Vector2(0.5f, 0f);
            s.line = new HudBox(canvas, "BossLine", bottom, bottom,
                PcBossLineStyle.FontSize, PcBossLineStyle.MaxWidth, PcBossLineStyle.Padding, true);
            s.line.Paint(PcBossLineStyle.Fill, PcBossLineStyle.Text);
            s.line.Root.anchoredPosition = PcSubtitleLayout.LinePosition(false, 0f);
            s.talk = PcBossLineStyle.NewBox(canvas, "SelfTalk", bottom, bottom);
            return s;
        }

        /// <summary>계산 자리에서 말풍선을 이 판들(왼쪽 위 기준 · 피벗: SLIME PAY 카드 · 다음 할 일 줄) 아래에 둠 (BUG-076)</summary>
        public void StackBelow(params RectTransform[] panels) => above = panels;

        static bool AtCheckout()
        {
            PcStation st = PcFocusView.Current != null ? PcFocusView.Current.Station : null;
            return st != null && st.Kind == PcStationKind.Checkout;
        }

        /// <summary>계산 자리에 들고 날 때 두 줄의 기준점 · 크기를 바꿈 (BUG-076)</summary>
        void PlaceFor(bool checkout)
        {
            atCheckout = checkout;
            Vector2 a = PcSubtitleLayout.Anchor(checkout);
            foreach (HudBox b in new[] { line, talk })
            {
                b.Root.anchorMin = b.Root.anchorMax = b.Root.pivot = a;
                b.Restyle(PcSubtitleLayout.FontSize(checkout), PcSubtitleLayout.MaxWidth(checkout));
            }
        }

        /// <summary>위 판들 중 켜진 것의 가장 아래 가장자리 (위에서, px)</summary>
        float AboveBottom()
        {
            float lowest = 0f;
            if (above == null) return lowest;
            foreach (RectTransform r in above)
                if (r != null && r.gameObject.activeInHierarchy)
                    lowest = Mathf.Max(lowest, PcSubtitleLayout.BottomFromTop(r.anchoredPosition, r.sizeDelta));
            return lowest;
        }

        // ---------------------------------------------------------------- 튜토리얼 단계 (PcTutorialCaption)

        /// <param name="isBoss">사장님이면 true, 혼잣말 튜토리얼이면 false</param>
        public void ShowLine(bool isBoss, string text, bool pop = true)
        {
            boss.SetStep(isBoss, text);
            if (pop) lineShown = null; // 같은 글이어도 다시 톡
        }

        public void SetLineText(string text) => boss.UpdateStep(text);

        public void HideLine() => boss.ClearStep();

        public void NudgeLine() => line.Nudge();

        // ---------------------------------------------------------------- 한마디 (경고 · 알림 · 사장님 한마디)

        /// <summary>사장님 말풍선에 한마디를 seconds 동안 (차례를 기다림, 경고가 먼저)</summary>
        public void Say(string text, PcBossPriority priority, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            boss.Push(text, priority, seconds > 0f ? seconds : WorldToast.SecondsFor(text), Time.unscaledTime);
        }

        /// <summary>몸이 없는 한마디. 사장님은 사장님 말풍선 차례로, 혼잣말은 혼잣말 줄로</summary>
        public void ShowAside(bool fromBoss, string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (fromBoss) Say(text, PcBossPriority.Info, seconds);
            else selfChan.Queue(text, seconds);
        }

        /// <summary>
        /// 혼잣말 (12-02 피드백 C): 같은 말은 20초 동안 한 번만(가게 끝에 닿을 때마다 같은 말 방지),
        /// 사장님 말이 막 나왔으면 읽을 시간이 지난 뒤에.
        /// </summary>
        public void ShowSelfTalk(string text)
        {
            if (!talkMemory.TryUse(text, Time.unscaledTime)) return;
            selfChan.Queue(text);
        }

        /// <summary>다른 곳에서 글이 새로 나왔을 때 (다음 혼잣말이 바로 겹쳐 나오지 않게)</summary>
        public void MarkText() => LastTextAt = Time.unscaledTime;

        void LateUpdate()
        {
            float now = Time.unscaledTime;
            bool checkout = AtCheckout();
            if (checkout != atCheckout) PlaceFor(checkout);
            float aboveBottom = checkout ? AboveBottom() : 0f;
            line.Root.anchoredPosition = PcSubtitleLayout.LinePosition(checkout, aboveBottom);
            if (!Paused) boss.Tick(Time.unscaledDeltaTime, now);
            DrawBossLine(now);
            ShowPendingSelf(now);
            if (talk.Visible && !PcHudOptions.IsOn(PcHudOption.SelfTalk)) { selfChan.End(); talk.Hide(); }
            if (!talk.Visible) return;
            if (!selfChan.Tick(Paused ? 0f : Time.unscaledDeltaTime)) { talk.Hide(); return; }
            talk.Root.anchoredPosition = PcSubtitleLayout.TalkPosition(checkout, line.Visible, line.Size.y, aboveBottom);
            talk.Tick(selfChan.Left / FadeSeconds);
        }

        void DrawBossLine(float now)
        {
            string text = boss.Text;
            if (text == null) { if (line.Visible) line.Hide(); lineShown = null; return; }
            bool timed = boss.ShowingTimed;
            if (text != lineShown || timed != lineWasTimed || !line.Visible)
            {
                bool fresh = text != lineShown;
                PcTalker who = boss.IsBoss ? PcTalker.Boss : PcTalker.Self;
                Color edge = timed && boss.CurrentPriority == PcBossPriority.Warning ? UiTheme.Danger : PcBossLineStyle.Edge;
                line.Show(PcBossLineStyle.ForDarkPanel(text), PcTalkStyle.Label(who), PcTalkStyle.Tag(who), edge, fresh);
                if (fresh) LineShownAt = LastTextAt = now;
                lineShown = text;
                lineWasTimed = timed;
            }
            line.Tick(timed ? boss.Left / FadeSeconds : 1f);
        }

        void ShowPendingSelf(float now)
        {
            if (!PcHudOptions.IsOn(PcHudOption.SelfTalk)) selfChan.Drop(); // 옵션으로 끔: 기다리던 혼잣말도 버림 (12-03 ②)
            if (!selfChan.HasPending || Paused || !CardShop.Logic.MessageGate.CanShow(false, now, LastTextAt, line.Visible, LineShownAt, false)) return;
            string text = selfChan.Take(WorldToast.SecondsFor(selfChan.Pending));
            PcBossLineStyle.Show(talk, PcTalker.Self, text);
            LastTextAt = now;
        }
    }
}

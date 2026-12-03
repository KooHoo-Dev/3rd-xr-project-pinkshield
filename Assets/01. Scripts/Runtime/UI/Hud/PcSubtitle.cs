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
    /// 두 줄 다 같은 흰 말풍선 모양(<see cref="PcTalkStyle"/>), SLIME PAY 카드 · 시계와 떨어진 화면 아래.
    /// </summary>
    public sealed class PcSubtitle : MonoBehaviour
    {
        const float FontSize = 24f;
        const float MaxWidth = 900f;
        const float Bottom = 84f;        // 화면 아래에서 (px)
        const float Gap = 22f;           // 두 줄 사이 (이름표 칩 높이 반 포함)
        const float FadeSeconds = 0.3f;
        static readonly Vector2 Padding = new Vector2(26f, 18f);

        HudBox line;                     // 사장님 말풍선 (튜토리얼 · 경고 · 알림)
        HudBox talk;                     // 혼잣말 줄 (늘 "혼잣말")
        readonly PcBossQueue boss = new PcBossQueue();
        readonly PcTalkChannel selfChan = new PcTalkChannel(PcTalker.Self);
        readonly CardShop.Logic.RepeatMemory talkMemory = new CardShop.Logic.RepeatMemory();
        string lineShown;
        bool lineWasTimed;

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
            s.line = new HudBox(canvas, "BossLine", bottom, bottom, FontSize, MaxWidth, Padding, true);
            s.line.Paint(PcTalkStyle.Fill, PcTalkStyle.Text);
            s.line.Root.anchoredPosition = new Vector2(0f, Bottom);
            s.talk = PcTalkStyle.NewBox(canvas, "SelfTalk", bottom, bottom);
            return s;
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
            if (!Paused) boss.Tick(Time.unscaledDeltaTime, now);
            DrawBossLine(now);
            ShowPendingSelf(now);
            if (talk.Visible && !PcHudOptions.IsOn(PcHudOption.SelfTalk)) { selfChan.End(); talk.Hide(); }
            if (!talk.Visible) return;
            if (!selfChan.Tick(Paused ? 0f : Time.unscaledDeltaTime)) { talk.Hide(); return; }
            float y = line.Visible ? Bottom + line.Size.y + Gap : Bottom;
            talk.Root.anchoredPosition = new Vector2(0f, y);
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
                Color edge = timed && boss.CurrentPriority == PcBossPriority.Warning ? UiTheme.Danger : PcTalkStyle.Line;
                line.Show(CardShop.UI.PaperBubble.EmphasisByColor(text), PcTalkStyle.Label(who), PcTalkStyle.Tag(who), edge, fresh);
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
            PcTalkStyle.Show(talk, PcTalker.Self, CardShop.UI.PaperBubble.EmphasisByColor(text));
            LastTextAt = now;
        }
    }
}

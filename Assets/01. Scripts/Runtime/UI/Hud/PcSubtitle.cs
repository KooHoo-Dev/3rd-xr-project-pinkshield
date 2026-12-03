using CardShop.Presentation;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 자막 (L2, 화면 아래 가운데 — 영화 · 게임 자막 자리). PC_UI_전면개편_설계 3-1 · 3-5.
    /// - 대사 줄: 튜토리얼 대사. 다음 대사 · 단계 끝까지 남음. 이름표 = 사장님(금) / 혼잣말(하늘)
    /// - 혼잣말 줄: 퇴근 · 아침 · 가게 밖 혼잣말. 글자 수만큼 떠 있다 흐려짐(WorldToast와 같은 시간). 대사 줄이 있으면 그 위에
    /// VR은 공중 판(TutorialCaption · WorldToast) 그대로이고, 이 클래스는 PC에서만 만들어집니다.
    /// 12-03 밤: 혼잣말 줄은 손님 말풍선과 같은 작은 흰 말풍선(<see cref="PcTalkStyle"/>).
    /// 12-04: 몸이 없는 사장님 한마디(접힌 팩 시크릿 대사)는 혼잣말 줄을 빌리지 않고 자기 줄(같은 흰 모양, 혼잣말 위)에 —
    /// 혼잣말 줄은 늘 "혼잣말"만, 서로 덮거나 이름표가 바뀌지 않음 (<see cref="PcTalkChannel"/>, 혼잣말 끄기 옵션과 상관없이 나옴).
    /// </summary>
    public sealed class PcSubtitle : MonoBehaviour
    {
        const float FontSize = 30f;
        const float MaxWidth = 1100f;
        const float Bottom = 84f;        // 화면 아래에서 (px)
        const float Gap = 22f;           // 혼잣말 줄과 대사 줄 사이 (이름표 칩 높이 반 포함)
        const float FadeSeconds = 0.3f;
        static readonly Vector2 Padding = new Vector2(30f, 22f);

        HudBox line;
        HudBox talk;                     // 혼잣말 줄 (늘 "혼잣말")
        HudBox aside;                    // 사장님 한마디 줄 (늘 "사장님")
        readonly PcTalkChannel selfChan = new PcTalkChannel(PcTalker.Self);
        readonly PcTalkChannel bossChan = new PcTalkChannel(PcTalker.Boss);
        readonly CardShop.Logic.RepeatMemory talkMemory = new CardShop.Logic.RepeatMemory();

        /// <summary>대사 줄이 떠 있는가 · 지금 대사가 나온 때 · 대사 · 혼잣말이 마지막으로 새로 나온 때 (PcNoticeBar가 "한 번에 한 마디"에 씀)</summary>
        public bool LineVisible => line.Visible;
        public float LineShownAt { get; private set; } = -99f;
        public float LastTextAt { get; private set; } = -99f;

        /// <summary>일시정지 동안 혼잣말 시간을 멈춤 (PcHud가 넣음)</summary>
        public bool Paused { get; set; }

        public static PcSubtitle Create(Transform canvas)
        {
            var s = canvas.gameObject.AddComponent<PcSubtitle>();
            var bottom = new Vector2(0.5f, 0f);
            s.line = new HudBox(canvas, "Line", bottom, bottom, FontSize, MaxWidth, Padding, true);
            s.talk = PcTalkStyle.NewBox(canvas, "SelfTalk", bottom, bottom);
            s.aside = PcTalkStyle.NewBox(canvas, "BossAside", bottom, bottom);
            s.line.Root.anchoredPosition = new Vector2(0f, Bottom);
            return s;
        }

        /// <param name="boss">사장님이면 true, 혼잣말이면 false</param>
        public void ShowLine(bool boss, string text, bool pop = true)
        {
            line.Show(ForDarkPanel(text), Label(boss), TagColor(boss), LineColor(boss), pop);
            if (pop) LineShownAt = LastTextAt = Time.unscaledTime;
        }

        public void SetLineText(string text) { if (line.Visible) line.SetText(ForDarkPanel(text)); }

        public void HideLine() => line.Hide();

        public void NudgeLine() => line.Nudge();

        /// <summary>
        /// 혼잣말 (12-02 피드백 C): 같은 말은 20초 동안 한 번만(가게 끝에 닿을 때마다 같은 말 방지),
        /// 대사가 막 나왔으면 읽을 시간이 지난 뒤에.
        /// </summary>
        public void ShowSelfTalk(string text)
        {
            if (!talkMemory.TryUse(text, Time.unscaledTime)) return;
            selfChan.Queue(text);
        }

        /// <summary>몸이 없는 한마디를 seconds 동안. 사장님은 사장님 줄, 혼잣말은 혼잣말 줄 (화자끼리 섞이지 않음)</summary>
        public void ShowAside(bool fromBoss, string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            (fromBoss ? bossChan : selfChan).Queue(text, seconds);
        }

        void ShowPending(PcTalkChannel c, HudBox box)
        {
            float now = Time.unscaledTime;
            bool urgent = c.Who == PcTalker.Boss; // 사장님 말은 혼잣말 끄기 옵션 · 간격과 상관없이
            if (!urgent && !PcHudOptions.IsOn(PcHudOption.SelfTalk)) c.Drop(); // 옵션으로 끔: 기다리던 혼잣말도 버림 (쌓지 않음, 12-03 ②)
            if (!c.HasPending || Paused || !CardShop.Logic.MessageGate.CanShow(urgent, now, LastTextAt, line.Visible, LineShownAt, false)) return;
            string text = c.Take(WorldToast.SecondsFor(c.Pending));
            PcTalkStyle.Show(box, c.Who, CardShop.UI.PaperBubble.EmphasisByColor(text));
            LastTextAt = now;
        }

        /// <summary>알림 쪽지가 새로 나왔을 때 (다음 혼잣말이 바로 겹쳐 나오지 않게)</summary>
        public void MarkText() => LastTextAt = Time.unscaledTime;

        void LateUpdate()
        {
            if (line.Visible) line.Tick(1f);
            ShowPending(bossChan, aside);
            ShowPending(selfChan, talk);
            if (talk.Visible && !PcHudOptions.IsOn(PcHudOption.SelfTalk)) { selfChan.End(); talk.Hide(); }
            float y = line.Visible ? Bottom + line.Size.y + Gap : Bottom;
            y = Place(selfChan, talk, y);
            Place(bossChan, aside, y);
        }

        /// <summary>줄 하나를 y에 놓고 시간을 흘림. 다음 줄이 놓일 y를 돌려줌 (혼잣말 → 그 위 사장님 한마디)</summary>
        float Place(PcTalkChannel c, HudBox box, float y)
        {
            if (!box.Visible) return y;
            if (!c.Tick(Paused ? 0f : Time.unscaledDeltaTime)) { box.Hide(); return y; }
            box.Root.anchoredPosition = new Vector2(0f, y);
            box.Tick(c.Left / FadeSeconds);
            return y + box.Size.y + Gap;
        }

        static string Label(bool boss) => boss ? "사장님" : "혼잣말";
        static Color TagColor(bool boss) => boss ? UiTheme.SoftGold : UiTheme.SelfLine;
        static Color LineColor(bool boss) => boss ? UiTheme.SoftGold : UiTheme.SelfLine;

        // 종이 판(밝은 바탕)용 진한 글자색을 어두운 판에서 읽히는 밝은 색으로 (TutorialDirector의 빨강 강조 등)
        static string ForDarkPanel(string text) =>
            string.IsNullOrEmpty(text) ? text : text.Replace("#C23A47", "#FF8A94").Replace("#ED5C99", "#FF9CC6");
    }
}

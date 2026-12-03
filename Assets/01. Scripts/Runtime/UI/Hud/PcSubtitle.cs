using CardShop.Presentation;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 자막 (L2, 화면 아래 가운데 — 영화 · 게임 자막 자리). PC_UI_전면개편_설계 3-1 · 3-5.
    /// - 대사 줄: 튜토리얼 대사. 다음 대사 · 단계 끝까지 남음. 이름표 = 사장님(금) / 혼잣말(하늘)
    /// - 혼잣말 줄: 퇴근 · 아침 · 가게 밖 혼잣말. 글자 수만큼 떠 있다 흐려짐(WorldToast와 같은 시간). 대사 줄이 있으면 그 위에
    /// VR은 공중 판(TutorialCaption · WorldToast) 그대로이고, 이 클래스는 PC에서만 만들어집니다.
    /// 12-03 밤: 혼잣말 줄은 손님 말풍선과 같은 작은 흰 말풍선(<see cref="PcTalkStyle"/>). 몸이 없는 사장님 한마디(접힌 팩 시크릿 대사)도
    /// 같은 줄에 "사장님" 이름표로 (<see cref="ShowAside"/>, 혼잣말 끄기 옵션과 상관없이 나옴).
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
        HudBox talk;
        PcTalker talkWho = PcTalker.Self;
        float talkLeft;                  // 혼잣말 남은 시간 (초, 일시정지 동안 멈춤)
        string pendingTalk;              // 대사가 막 나와 기다리는 혼잣말 (하나만, 새 것이 오면 바꿈)
        PcTalker pendingWho = PcTalker.Self;
        float pendingSeconds = -1f;      // 0보다 크면 이 시간만큼 (사장님 한마디)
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
            pendingTalk = text;
            pendingWho = PcTalker.Self;
            pendingSeconds = -1f;
        }

        /// <summary>몸이 없는 한마디 (사장님 · 혼잣말)를 혼잣말 줄에 seconds 동안. 사장님 말은 혼잣말 끄기 옵션과 상관없이 나옴</summary>
        public void ShowAside(bool boss, string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            pendingTalk = text;
            pendingWho = boss ? PcTalker.Boss : PcTalker.Self;
            pendingSeconds = seconds;
        }

        void ShowPendingTalk()
        {
            float now = Time.unscaledTime;
            bool boss = pendingWho == PcTalker.Boss;
            if (!boss && !PcHudOptions.IsOn(PcHudOption.SelfTalk)) pendingTalk = null; // 옵션으로 끔: 기다리던 혼잣말도 버림 (쌓지 않음, 12-03 ②)
            if (pendingTalk == null || Paused || !CardShop.Logic.MessageGate.CanShow(boss, now, LastTextAt, line.Visible, LineShownAt, false)) return;
            talkWho = pendingWho;
            PcTalkStyle.Show(talk, talkWho, CardShop.UI.PaperBubble.EmphasisByColor(pendingTalk));
            talkLeft = pendingSeconds > 0f ? pendingSeconds : WorldToast.SecondsFor(pendingTalk);
            pendingTalk = null;
            LastTextAt = now;
        }

        /// <summary>알림 쪽지가 새로 나왔을 때 (다음 혼잣말이 바로 겹쳐 나오지 않게)</summary>
        public void MarkText() => LastTextAt = Time.unscaledTime;

        void LateUpdate()
        {
            if (line.Visible) line.Tick(1f);
            ShowPendingTalk();
            if (!talk.Visible) return;
            if (talkWho == PcTalker.Self && !PcHudOptions.IsOn(PcHudOption.SelfTalk)) { talk.Hide(); return; }
            if (!Paused) talkLeft -= Time.unscaledDeltaTime;
            if (talkLeft <= 0f) { talk.Hide(); return; }
            float y = line.Visible ? Bottom + line.Size.y + Gap : Bottom;
            talk.Root.anchoredPosition = new Vector2(0f, y);
            talk.Tick(talkLeft / FadeSeconds);
        }

        static string Label(bool boss) => boss ? "사장님" : "혼잣말";
        static Color TagColor(bool boss) => boss ? UiTheme.SoftGold : UiTheme.SelfLine;
        static Color LineColor(bool boss) => boss ? UiTheme.SoftGold : UiTheme.SelfLine;

        // 종이 판(밝은 바탕)용 진한 글자색을 어두운 판에서 읽히는 밝은 색으로 (TutorialDirector의 빨강 강조 등)
        static string ForDarkPanel(string text) =>
            string.IsNullOrEmpty(text) ? text : text.Replace("#C23A47", "#FF8A94").Replace("#ED5C99", "#FF9CC6");
    }
}

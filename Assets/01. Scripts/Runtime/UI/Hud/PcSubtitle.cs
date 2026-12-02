using CardShop.Presentation;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 자막 (L2, 화면 아래 가운데 — 영화 · 게임 자막 자리). PC_UI_전면개편_설계 3-1 · 3-5.
    /// - 대사 줄: 튜토리얼 대사. 다음 대사 · 단계 끝까지 남음. 이름표 = 사장님(금) / 혼잣말(하늘)
    /// - 혼잣말 줄: 퇴근 · 아침 · 가게 밖 혼잣말. 글자 수만큼 떠 있다 흐려짐(WorldToast와 같은 시간). 대사 줄이 있으면 그 위에
    /// VR은 공중 판(TutorialCaption · WorldToast) 그대로이고, 이 클래스는 PC에서만 만들어집니다.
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
        float talkLeft;                  // 혼잣말 남은 시간 (초, 일시정지 동안 멈춤)

        /// <summary>일시정지 동안 혼잣말 시간을 멈춤 (PcHud가 넣음)</summary>
        public bool Paused { get; set; }

        public static PcSubtitle Create(Transform canvas)
        {
            var s = canvas.gameObject.AddComponent<PcSubtitle>();
            var bottom = new Vector2(0.5f, 0f);
            s.line = new HudBox(canvas, "Line", bottom, bottom, FontSize, MaxWidth, Padding, true);
            s.talk = new HudBox(canvas, "SelfTalk", bottom, bottom, FontSize * 0.9f, MaxWidth, Padding, true);
            s.line.Root.anchoredPosition = new Vector2(0f, Bottom);
            return s;
        }

        /// <param name="boss">사장님이면 true, 혼잣말이면 false</param>
        public void ShowLine(bool boss, string text, bool pop = true) =>
            line.Show(ForDarkPanel(text), Label(boss), TagColor(boss), LineColor(boss), pop);

        public void SetLineText(string text) { if (line.Visible) line.SetText(ForDarkPanel(text)); }

        public void HideLine() => line.Hide();

        public void NudgeLine() => line.Nudge();

        public void ShowSelfTalk(string text)
        {
            talk.Show(ForDarkPanel(text), Label(false), TagColor(false), LineColor(false));
            talkLeft = WorldToast.SecondsFor(text);
        }

        void LateUpdate()
        {
            if (line.Visible) line.Tick(1f);
            if (!talk.Visible) return;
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

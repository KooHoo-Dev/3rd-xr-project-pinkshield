using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 할 일 카드 (L1, 화면 왼쪽 위 상태 카드 아래 — PC 게임 퀘스트 표시 자리). PC_UI_전면개편_설계 3-5.
    /// 튜토리얼 할 일 한 줄을 대사가 사라져도 마칠 때까지 남겨 둠. 마치면 초록 ✓, 튜토리얼 정지 중이면 "[시간 멈춤]" 줄.
    /// </summary>
    public sealed class PcObjective : MonoBehaviour
    {
        const float FontSize = 26f;
        const float MaxWidth = 560f;
        /// <summary>상태 카드가 없을 때 위에서 (이름표 칩이 위로 걸치는 만큼 더 내림)</summary>
        public const float DefaultTop = -44f;
        const float Left = 32f;
        static readonly Vector2 Padding = new Vector2(24f, 20f);
        const string TaskColor = "#FFD98A";   // 금빛 (조작 칠판 키 칩과 같은 계열)
        const string DoneColor = "#7FCFA8";   // UiTheme.SoftGreen
        const string HoldColor = "#FF8A94";

        HudBox box;
        string task;
        bool done, held, resumed;

        public static PcObjective Create(Transform canvas)
        {
            var o = canvas.gameObject.AddComponent<PcObjective>();
            var topLeft = new Vector2(0f, 1f);
            o.box = new HudBox(canvas, "Objective", topLeft, topLeft, FontSize, MaxWidth, Padding, true);
            o.box.Root.anchoredPosition = new Vector2(Left, DefaultTop);
            return o;
        }

        public bool Visible => box.Visible;
        /// <summary>판 자리 (PC 말풍선이 피해 감, PcTalkLayer)</summary>
        public RectTransform Box => box.Root;

        /// <summary>지금 위에서의 자리 (상태 카드 아래). "다음 할 일"(PcNextStepBar)이 같은 자리를 씀</summary>
        public float Top => box.Root.anchoredPosition.y;

        /// <summary>위에서 얼마나 내려 둘지 (12-03 UI 개편: 왼쪽 위 상태 카드 PcStatusBar 바로 아래로)</summary>
        public void SetTop(float y) => box.Root.anchoredPosition = new Vector2(Left, y);

        public void Show(string taskLine)
        {
            task = taskLine;
            done = false;
            Redraw(true);
        }

        public void Complete()
        {
            if (!box.Visible) return;
            done = true;
            Redraw(true);
        }

        /// <summary>튜토리얼 정지 · 다시 시작 표시 (TutorialCaption과 같은 문구)</summary>
        public void SetHold(bool isHeld, bool justResumed)
        {
            if (held == isHeld && resumed == justResumed) return;
            held = isHeld;
            resumed = justResumed;
            if (box.Visible) Redraw(false);
        }

        public void Hide() => box.Hide();

        /// <summary>가만히 있을 때 눈길 끌기</summary>
        public void Nudge() => box.Nudge();

        void Redraw(bool pop)
        {
            if (string.IsNullOrEmpty(task)) { box.Hide(); return; }
            string state = held ? $"\n<size=80%><color={HoldColor}>[시간 멈춤] 따라 해 보세요</color></size>"
                         : resumed ? $"\n<size=80%><color={DoneColor}>▶ 다시 시작!</color></size>" : "";
            string s = done ? $"<color={DoneColor}>✓ 완료!</color>" : $"<color={TaskColor}>▶</color> {task}{state}";
            box.Show(s, "할 일", UiTheme.SoftGold, done ? UiTheme.SoftGreen : UiTheme.SoftGold, pop);
        }

        void LateUpdate()
        {
            if (box.Visible) box.Tick(1f);
        }
    }
}

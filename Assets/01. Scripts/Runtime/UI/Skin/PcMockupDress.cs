using CardShop.Core;
using CardShop.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// PC에서만 바인더 · SlimeOS · 휴식 메뉴를 12-03 시안(UIUX 개선안.html) 톤으로 한 번 더 입힘 (12-03 밤, DEC-051).
    /// 왜 따로 있나: 셋은 VR과 같이 쓰는 월드 UI(씬에 구운 판)이고, 11-20 VR 눈 편한 색 기준으로 어둡게 칠해 둔 스킨
    /// (BinderSkin · SlimeOsWindow · UiSkin 클립보드)을 그대로 쓰고 있었음. 12-03 PC 개편은 화면 HUD(PcHud)만 바꿨기 때문에 이 판들은 옛 톤에 남음.
    /// VR은 그대로 두고 PC일 때만 각 스킨의 끝에서 이 클래스를 부름. 씬 · 프리팹은 고치지 않음 (실행 중에만 입힘).
    /// 시안 공통 말: 진한 잉크 테(#130E1D) · 남색 바인더 표지(#1E3A8A) + 밝은 속지 · 하늘색 바탕화면 · 크림 종이 버튼 · 분홍 주 버튼 하나.
    /// 눈 편한 색 기준(흰 판 금지)에 맞춰 시안의 흰색은 조금 눌러 씀 (속지 #DCE0EA, 바탕화면 #8EC3E3).
    /// </summary>
    public static class PcMockupDress
    {
        /// <summary>시안 테두리 잉크 #130E1D</summary>
        public static readonly Color InkLine = new Color(0.075f, 0.055f, 0.114f);
        /// <summary>시안 바인더 표지 #1E3A8A</summary>
        public static readonly Color BinderBlue = new Color(0.118f, 0.227f, 0.541f);
        /// <summary>시안 속지 #F4F6FB를 눈 편하게 누름 #DCE0EA</summary>
        public static readonly Color BinderSheet = new Color(0.863f, 0.878f, 0.918f);
        /// <summary>시안 바탕화면 하늘색 #A7D8F5를 한 단계 눌러 #8EC3E3</summary>
        public static readonly Color Wallpaper = new Color(0.557f, 0.765f, 0.89f);
        /// <summary>밝은 판 위 보조 글자 #64748B (시안 회색 글자)</summary>
        public const string SubOnLight = "#64748B";

        const string Marker = "PcMockup_Applied";

        public static bool On => PlayerPlatform.IsPc && Application.isPlaying;

        /// <summary>바인더 판 (BinderSkin.Apply 끝에서): 남색 표지 + 밝은 속지 + 잉크 테, 쪽 글자는 잉크색</summary>
        public static void Binder(Transform page)
        {
            if (!On || page == null || !Mark(page)) return;
            Transform bg = page.Find("Background");
            if (bg != null && bg.TryGetComponent(out Image cover))
            {
                cover.color = BinderBlue;
                InkFrame(cover.rectTransform, 5f, 16f);
            }
            Transform sheet = page.Find("Sheet");
            if (sheet != null && sheet.TryGetComponent(out Image s))
            {
                s.color = BinderSheet;
                InkFrame(s.rectTransform, 4f, 8f);
            }
            foreach (TMP_Text t in page.GetComponentsInChildren<TMP_Text>(true))
                if (t.GetComponentInParent<BinderSlotView>(true) == null && t.GetComponentInParent<Button>(true) == null)
                    t.color = UiTheme.Ink;
        }

        /// <summary>SlimeOS 창 (SlimeOsWindow.Apply 끝에서): 시안처럼 창 둘레에 진한 잉크 테. 몸통은 눈 편한 어두운 창 그대로</summary>
        public static void OsWindow(Transform panelRoot)
        {
            if (!On || panelRoot == null || !Mark(panelRoot)) return;
            Transform body = panelRoot.Find("Background");
            if (body != null) InkFrame((RectTransform)body, 4f, 12f);
        }

        /// <summary>
        /// 휴식 메뉴 (PcPauseScreen이 띄울 때마다): 클립보드 · 종이에 잉크 테(한 번), 제목 옆 "N일차",
        /// 보라 보통 버튼은 크림 종이 버튼으로 → 분홍 [이어서 하기] 하나만 눈에 띄게 (시안 c-btn-cream). 되돌릴 수 없는 버튼(빨간 글자)은 그대로.
        /// </summary>
        public static void Pause(RectTransform root)
        {
            if (!On || root == null) return;
            if (Mark(root))
            {
                Transform bg = root.Find("Background");
                if (bg != null) InkFrame((RectTransform)bg, 5f, 18f);
                Transform sheet = root.Find("Sheet");
                if (sheet != null) InkFrame((RectTransform)sheet, 3f, 6f);
            }
            Transform title = root.Find("Title");
            GameContext ctx = GameContext.Instance;
            if (title != null && title.TryGetComponent(out TMP_Text t) && ctx != null && ctx.Session != null)
                t.text = $"잠깐 쉬는 중  <size=62%><color={SubOnLight}>{PauseStamp(ctx)}</color></size>";
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (Near(b.colors.normalColor, UiTheme.ButtonNormal)) UiSkin.StyleButton(b, UiButtonKind.Paper);
                PcUiTone.AddRim(b); // 시안 c-btn: 굵은 잉크 테 + 색 두께 (DEC-052)
            }
        }

        static string PauseStamp(GameContext ctx)
        {
            GameFlow flow = ctx.GetComponent<GameFlow>();
            GamePhaseId phase = flow != null ? flow.CurrentPhase : GamePhaseId.None;
            string clock = flow != null && flow.Current is CardShop.Core.Phases.BusinessPhase bp ? CardShop.Logic.ShopClockFace.Read(bp.Clock).TimeText : null;
            return StampText(ctx.Session.Day, phase, clock);
        }

        /// <summary>휴식 메뉴 제목 옆 글자 (순수 계산, PcPortUiLayerTests): 영업 중이면 시안처럼 "N일차 HH:MM", 집이면 "N일차 · 집" (DEC-052)</summary>
        public static string StampText(int day, GamePhaseId phase, string clock)
        {
            switch (phase)
            {
                case GamePhaseId.Business: return string.IsNullOrEmpty(clock) ? $"{day}일차 영업 중" : $"{day}일차 {clock}";
                case GamePhaseId.Home: return $"{day}일차 · 집";
                case GamePhaseId.Final: return "마지막 정산";
                default: return $"{day}일차";
            }
        }

        /// <summary>판 둘레에 잉크 테 (판 바로 위 형제, 글자 · 버튼 아래). 테는 판과 같은 모서리</summary>
        public static Image InkFrame(RectTransform target, float px, float cornerMm)
        {
            Transform parent = target.parent;
            Image frame = WorldUiKit.AddImage(parent, target.name + "_Ink", target.anchorMin, target.anchorMax, InkLine);
            var rt = frame.rectTransform;
            rt.pivot = target.pivot;
            rt.offsetMin = target.offsetMin;
            rt.offsetMax = target.offsetMax;
            frame.sprite = UiSprites.Frame(Mathf.RoundToInt(px));
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = UiSprites.Radius / Mathf.Max(1f, cornerMm);
            frame.raycastTarget = false;
            frame.transform.SetSiblingIndex(target.GetSiblingIndex() + 1);
            return frame;
        }

        // 한 번만 입히는 표시 (있으면 false)
        static bool Mark(Transform t)
        {
            if (t.Find(Marker) != null) return false;
            new GameObject(Marker).transform.SetParent(t, false);
            return true;
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.06f;
    }
}

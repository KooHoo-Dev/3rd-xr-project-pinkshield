using CardShop.Interaction.Pc;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 일시정지 메뉴를 화면 고정(L5 Modal)으로 (12-02). VR은 그대로 눈앞 1m 월드 판(PauseMenu.Place).
    /// - 메뉴 판(PauseMenu.Root)을 이 화면 캔버스 아래로 옮겨 가운데에 둠. 판 · 버튼 · 문구는 그대로 다시 씀 (두 벌 만들지 않음)
    /// - 판 크기는 화면 높이의 <see cref="FitHeight"/>에 맞춤 (튜토리얼 버튼이 붙어 판이 길어져도 매번 다시 맞춤)
    /// - 뒤를 어둡게 덮어 메뉴만 눈에 들어오게, 덮개가 클릭도 받아 세상으로 새지 않게
    /// - 입력은 <see cref="PcScreenInput"/>: 마우스 클릭(GraphicRaycaster) + ↑↓←→ · WASD 이동 + Enter · Space 누르기, 고른 버튼에 금 테. Esc = 닫기(PauseMenu)
    /// </summary>
    public sealed class PcPauseScreen : MonoBehaviour
    {
        const float FitHeight = 0.62f;   // 화면 높이 대비 판 높이
        const float FitWidth = 0.5f;     // 화면 너비 대비 판 너비 한도
        static readonly Color Dim = new Color(0.03f, 0.02f, 0.05f, 0.55f);

        static PcPauseScreen instance;
        RectTransform holder;
        RectTransform menu;
        PcScreenInput input;

        /// <summary>메뉴가 화면에 떠 있음 (이때 손 레이의 UI 누르기는 끔 — PcHand, 한 번 클릭이 두 번 눌리지 않게)</summary>
        public static bool Active => instance != null && instance.menu != null && instance.menu.gameObject.activeInHierarchy;

        /// <summary>메뉴 판을 화면 가운데에 띄우고 키보드 · 마우스 입력을 켭니다 (PauseMenu.Show가 부름)</summary>
        public static void Show(RectTransform menuRoot)
        {
            if (menuRoot == null) return;
            if (instance == null) instance = Create();
            instance.Mount(menuRoot);
        }

        /// <summary>메뉴가 닫힐 때 (판 자체는 PauseMenu가 끔)</summary>
        public static void Hide()
        {
            if (instance != null && instance.input != null) instance.input.End();
            if (instance != null) instance.gameObject.SetActive(false);
        }

        static PcPauseScreen Create()
        {
            Canvas canvas = HudKit.NewCanvas(null, "PcPauseScreen", PcUiLayers.Modal);
            canvas.gameObject.AddComponent<GraphicRaycaster>(); // 덮개가 클릭을 받음
            var s = canvas.gameObject.AddComponent<PcPauseScreen>();

            Image dim = HudKit.Fill(canvas.transform, "Dim").gameObject.AddComponent<Image>();
            dim.color = Dim;
            dim.raycastTarget = true;
            s.holder = HudKit.Rect(canvas.transform, "Menu", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Camera cam = Camera.main;
            s.input = PcScreenInput.Create(canvas.transform, cam, canvas, () => false); // 금 테가 판보다 뒤에 만들어져 위에 그려짐
            return s;
        }

        void Mount(RectTransform root)
        {
            gameObject.SetActive(true);
            menu = root;
            if (root.parent != holder) root.SetParent(holder, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition3D = Vector3.zero;
            root.localRotation = Quaternion.identity;
            PcMockupDress.Pause(root); // 시안 톤: 잉크 테 · 제목 옆 N일차 · 보라 버튼 → 크림 종이 버튼
            Vector2 size = root.rect.size;
            float scale = Mathf.Min(HudKit.Reference.y * FitHeight / Mathf.Max(1f, size.y), HudKit.Reference.x * FitWidth / Mathf.Max(1f, size.x));
            root.localScale = Vector3.one * scale;
            input.Begin(root);
        }
    }
}

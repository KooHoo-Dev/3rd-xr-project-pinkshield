using CardShop.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// PC판 휴식(Esc) 메뉴 맨 아래 [게임 종료] (12-04 최종). 어느 페이즈(타이틀 · 가게 · 집)에서나 Esc 메뉴에 보입니다.
    /// 실수로 누르지 않게 3초 안에 한 번 더 눌러야 꺼지고(<see cref="PressTwiceConfirm"/>), 끄기는 <see cref="GameQuit"/>.
    /// 씬 수정 없이 실행 중 [이어서 하기]를 복제해 메뉴가 처음 보일 때 만들고, 줄 세우기는
    /// <see cref="CardShop.Tutorial.PauseMenuTutorialButtons"/>가 맡음(이 버튼은 늘 맨 아래, 버튼이 많으면 간격을 좁혀 판 안에).
    /// VR은 헤드셋 메뉴로 끄므로 붙이지 않음.
    /// </summary>
    public sealed class PauseMenuQuitButton : MonoBehaviour
    {
        /// <summary>줄 세우기가 이 이름의 버튼을 맨 아래에 둠</summary>
        public const string ObjectName = "Button_QuitGame";
        const string Label = "게임 종료";
        const string ConfirmLabel = "한 번 더 누르면 게임을 꺼요";

        readonly PressTwiceConfirm confirm = new PressTwiceConfirm(3f);
        PauseMenu menu;
        TMP_Text text;
        bool created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc || FindAnyObjectByType<PauseMenuQuitButton>() != null) return;
            new GameObject("PauseMenuQuitButton").AddComponent<PauseMenuQuitButton>();
        }

        void LateUpdate()
        {
            if (menu == null) menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (menu == null || menu.Root == null || menu.ResumeButton == null || menu.MainPanel == null) return;
            bool shown = menu.Root.gameObject.activeInHierarchy;
            if (!created)
            {
                if (!shown) return;
                Create();
            }
            if (!shown || !confirm.Armed(Time.unscaledTime)) Refresh(false); // 메뉴를 닫거나 3초가 지나면 확인을 풂
        }

        void Create()
        {
            created = true;
            GameObject go = Instantiate(menu.ResumeButton.gameObject, menu.MainPanel.transform, false);
            go.name = ObjectName;
            PlaceBelowLowest((RectTransform)go.transform); // 줄 세우는 코드가 없어도 다른 버튼과 겹치지 않게
            text = go.GetComponentInChildren<TMP_Text>(true);
            var button = go.GetComponent<Button>();
            UiSkin.StyleButton(button, UiButtonKind.Danger); // 되돌릴 수 없는 버튼 (종이 + 빨간 글자, [처음부터 다시 시작]과 같은 톤)
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClick);
            Refresh(false);
        }

        void PlaceBelowLowest(RectTransform rt)
        {
            float lowest = float.MaxValue;
            foreach (Button b in menu.MainPanel.GetComponentsInChildren<Button>(true))
                if (b.transform != rt) lowest = Mathf.Min(lowest, ((RectTransform)b.transform).anchorMin.y);
            float h = rt.anchorMax.y - rt.anchorMin.y;
            float top = Mathf.Max(h, lowest - h * 0.4f);
            rt.anchorMin = new Vector2(rt.anchorMin.x, top - h);
            rt.anchorMax = new Vector2(rt.anchorMax.x, top);
            rt.SetAsLastSibling();
        }

        void OnClick()
        {
            if (!confirm.Press(Time.unscaledTime)) { Refresh(true); return; }
            Refresh(false);
            GameQuit.Quit();
        }

        void Refresh(bool armed)
        {
            if (!armed) confirm.Disarm();
            string want = armed ? ConfirmLabel : Label;
            if (text != null && text.text != want) text.text = want;
        }
    }
}

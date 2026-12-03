using System.Collections.Generic;
using CardShop.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 휴식 메뉴의 [화면 표시 설정] 버튼과 그 쪽 (12-03 UI 개편 ②). 누르면 메뉴 버튼들 대신 옵션 6개 + [돌아가기]가 보이고,
    /// 버튼을 누를 때마다 켬 ↔ 끔(<see cref="PcHudOptions"/>). 버튼은 [이어서 하기]를 복제(씬 수정 없음, <see cref="CardShop.Interaction.Pc.PcSensitivityButton"/>와 같은 방식).
    /// 메뉴 버튼 줄 세우기는 PauseMenuTutorialButtons가 맡고(이 버튼도 자동으로 끼움), 이 쪽의 버튼은 여기서 세움.
    /// 메뉴가 닫히면(Esc · 이어서 하기) 쪽도 닫혀, 다음에 열 때는 처음 메뉴로.
    /// </summary>
    public sealed class PcHudOptionsPage : MonoBehaviour
    {
        const float RowTop = 0.74f;     // 판 높이 비율 (메뉴 버튼 줄과 비슷하게)
        const float RowStep = 0.085f;   // 8줄(옵션 7 + 돌아가기)이 판 안에 들어가게 메뉴(0.105)보다 촘촘히

        PauseMenu menu;
        GameObject page;
        readonly List<(PcHudOption option, TMP_Text text)> rows = new List<(PcHudOption, TMP_Text)>();
        bool created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc || FindAnyObjectByType<PcHudOptionsPage>() != null) return;
            new GameObject("PcHudOptionsPage").AddComponent<PcHudOptionsPage>();
        }

        void LateUpdate()
        {
            if (menu == null) menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (menu == null || menu.Root == null || menu.ResumeButton == null || menu.MainPanel == null) return;
            if (!created)
            {
                if (!menu.Root.gameObject.activeInHierarchy) return;
                Create();
            }
            // 메뉴가 닫히면 쪽도 닫음 (다음에 열면 처음 메뉴부터)
            if (page.activeSelf && !menu.Root.gameObject.activeInHierarchy) page.SetActive(false);
        }

        void Create()
        {
            created = true;
            Button open = Clone(menu.MainPanel.transform, "Button_PcHudOptions", out _);
            open.GetComponentInChildren<TMP_Text>(true).text = "화면 표시 설정";
            open.onClick.AddListener(Open);
            PlaceBelowLowest(open); // 줄 세우는 코드가 없어도 [이어서 하기]와 겹치지 않게 맨 아래 버튼 밑에

            page = new GameObject("Page_PcHudOptions", typeof(RectTransform));
            var from = (RectTransform)menu.MainPanel.transform;
            var to = (RectTransform)page.transform;
            to.SetParent(from.parent, false);
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.offsetMin = from.offsetMin;
            to.offsetMax = from.offsetMax;
            to.SetSiblingIndex(from.GetSiblingIndex() + 1);

            float height = ((RectTransform)menu.ResumeButton.transform).anchorMax.y - ((RectTransform)menu.ResumeButton.transform).anchorMin.y;
            int row = 0;
            foreach (PcHudOption option in PcHudOptions.All)
            {
                PcHudOption o = option;
                Button b = Clone(page.transform, "Button_" + o, out TMP_Text text);
                b.onClick.AddListener(() => { PcHudOptions.Toggle(o); Refresh(); });
                rows.Add((o, text));
                Place(b, row++, height);
            }
            Button back = Clone(page.transform, "Button_Back", out TMP_Text backText);
            backText.text = "돌아가기";
            back.onClick.AddListener(Close);
            Place(back, row, height);
            page.SetActive(false);
        }

        Button Clone(Transform parent, string name, out TMP_Text text)
        {
            GameObject go = Instantiate(menu.ResumeButton.gameObject, parent, false);
            go.name = name;
            text = go.GetComponentInChildren<TMP_Text>(true);
            var button = go.GetComponent<Button>();
            UiSkin.StyleButton(button, UiButtonKind.Normal); // 원본 [이어서 하기]는 분홍(Primary)이라 다시 칠함
            button.onClick.RemoveAllListeners();
            return button;
        }

        static void Place(Button b, int row, float height)
        {
            var rt = (RectTransform)b.transform;
            float max = RowTop - row * RowStep;
            rt.anchorMin = new Vector2(rt.anchorMin.x, max - height);
            rt.anchorMax = new Vector2(rt.anchorMax.x, max);
        }

        void PlaceBelowLowest(Button b)
        {
            var rt = (RectTransform)b.transform;
            float height = rt.anchorMax.y - rt.anchorMin.y;
            float lowest = 1f;
            foreach (Button other in menu.MainPanel.GetComponentsInChildren<Button>(false))
                if (other != b) lowest = Mathf.Min(lowest, ((RectTransform)other.transform).anchorMin.y);
            float max = lowest - (RowStep - height);
            rt.anchorMin = new Vector2(rt.anchorMin.x, max - height);
            rt.anchorMax = new Vector2(rt.anchorMax.x, max);
        }

        void Open()
        {
            Refresh();
            menu.MainPanel.SetActive(false);
            page.SetActive(true);
        }

        void Close()
        {
            page.SetActive(false);
            menu.MainPanel.SetActive(true);
        }

        void Refresh()
        {
            foreach ((PcHudOption option, TMP_Text text) in rows)
                if (text != null) text.text = PcHudOptions.Label(option);
        }
    }
}

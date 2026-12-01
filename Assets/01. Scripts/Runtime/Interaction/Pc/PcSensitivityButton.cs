using CardShop.Core;
using CardShop.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC판 일시정지 메뉴에 [마우스 감도: 보통] 버튼을 붙입니다 (12-01 키 조율). 누를 때마다 다음 단계(<see cref="PcLookSettings"/>).
    /// PC에서는 쓸 일이 없는 [눈높이 다시 맞추기]를 숨기고 그 자리를 씁니다. 버튼은 [이어서 하기]를 복제하고(씬 수정 없음),
    /// 줄 세우기는 <see cref="CardShop.Tutorial.PauseMenuTutorialButtons"/>가 맡습니다. 메뉴가 처음 보일 때 만듭니다.
    /// </summary>
    public sealed class PcSensitivityButton : MonoBehaviour
    {
        PauseMenu menu;
        TMP_Text text;
        bool created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc || FindAnyObjectByType<PcSensitivityButton>() != null) return;
            new GameObject("PcSensitivityButton").AddComponent<PcSensitivityButton>();
        }

        void LateUpdate()
        {
            if (created) return;
            if (menu == null) menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (menu == null || menu.Root == null || menu.ResumeButton == null || !menu.Root.gameObject.activeInHierarchy) return;
            Create();
        }

        void Create()
        {
            created = true;
            if (menu.RecalibrateButton != null) menu.RecalibrateButton.gameObject.SetActive(false);

            GameObject go = Instantiate(menu.ResumeButton.gameObject, menu.MainPanel.transform, false);
            go.name = "Button_PcSensitivity";
            if (menu.RecalibrateButton != null) // 줄 세우는 코드가 없어도 숨긴 버튼 자리에 오게
            {
                var from = (RectTransform)menu.RecalibrateButton.transform;
                var to = (RectTransform)go.transform;
                to.anchorMin = from.anchorMin;
                to.anchorMax = from.anchorMax;
                to.anchoredPosition = from.anchoredPosition;
                to.SetSiblingIndex(from.GetSiblingIndex());
            }
            text = go.GetComponentInChildren<TMP_Text>(true);
            var button = go.GetComponent<Button>();
            UiSkin.StyleButton(button, UiButtonKind.Normal); // 원본 [이어서 하기]는 분홍(Primary)이라 다시 칠함
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClick);
            Refresh();
        }

        void OnClick()
        {
            PcLookSettings.Next();
            Refresh();
        }

        void Refresh()
        {
            if (text != null) text.text = PcLookSettings.Label;
        }
    }
}

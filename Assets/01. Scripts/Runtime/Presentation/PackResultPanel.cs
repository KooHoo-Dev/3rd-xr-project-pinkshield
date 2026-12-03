using CardShop.UI;
using System.Collections;
using CardShop.Cards;
using CardShop.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace CardShop.Presentation
{
    /// <summary>
    /// 결과함 UI (시연 피드백 B1·B2): 마지막 장을 넘기면 카드 더미 위에 뜨는 판. 월드 고정(머리에 붙이지 않음, 두 눈 겹침 방지).
    /// 두 가지로 씀: 팩 결과 = 실제 카드 5장 카드판(<see cref="PackResultCards"/>, UI 개편 샘플 ⑤),
    /// 더미 정보(PileInfoPopup) = 글자 + 카드 재질 판(<see cref="ShowText"/>). 위치 · 크기는 CardRevealer가 정해 줍니다.
    /// </summary>
    public sealed class PackResultPanel : MonoBehaviour
    {
        TextMeshPro text;
        TextPlate plate;
        PackResultCards cards;
        Coroutine popRoutine;
        PackResultConfirm confirm;

        public bool IsShown => gameObject.activeSelf;

        public static PackResultPanel Create(Transform parent, TMP_FontAsset font)
        {
            var go = new GameObject("PackResultPanel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var panel = go.AddComponent<PackResultPanel>();
            panel.text = go.AddComponent<TextMeshPro>();
            if (font != null) panel.text.font = font;
            panel.text.alignment = TextAlignmentOptions.Bottom; // 아래(더미 쪽)를 기준으로 위로 쌓임
            panel.text.color = Color.white;
            panel.text.textWrappingMode = TextWrappingModes.NoWrap;
            panel.text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0.32f, 0.2f);
            // 보상은 "카드" 재질 (UI_개편_설계 C안): 진보라 판 + 금박 테두리. 예전 검은 띠(<mark>) 대신
            panel.plate = TextPlate.Attach(panel.text, UiTheme.CardBack, new Vector2(0.022f, 0.016f), 0.014f, UiTheme.Gold, 0.003f);
            panel.confirm = PackResultConfirm.Attach(panel); // PC: 팩 결과판은 Space · 클릭으로 확인해야 닫힘
            go.SetActive(false);
            return panel;
        }

        /// <param name="fontSize">TMP 3D 글자 크기 (1 ≈ 10cm)</param>
        /// <param name="popSeconds">작게 시작해 커지며 나타나는 시간 (초)</param>
        public void Show(PackResult pack, CardRarityStyles styles, Vector3 position, Quaternion rotation, float fontSize, float popSeconds)
        {
            if (cards == null) cards = PackResultCards.Create(transform);
            text.text = ""; // 글자 판은 비워 숨김 (TextPlate.Fit)
            // 카드판은 글자 크기 0.2를 기준 크기로 (인스펙터 resultFontSize가 판 전체 크기 손잡이)
            cards.transform.localScale = Vector3.one * (fontSize / 0.2f);
            // 판을 먼저 켬: 처음 열 때 판(부모)이 꺼진 채 cards.Show가 카드 "톡" 코루틴을 시작해
            // "Coroutine couldn't be started … 'PackResultCards' is inactive" 오류가 났음 (12-02)
            Place(position, rotation, popSeconds);
            cards.Show(pack, styles);
            if (confirm != null) confirm.Arm();
        }

        /// <summary>미리 만든 글(마크업 가능)을 어두운 띠 위에 띄웁니다. 카드 더미 정보에도 씁니다.</summary>
        public void ShowText(string markup, Vector3 position, Quaternion rotation, float fontSize, float popSeconds)
        {
            if (cards != null) cards.Hide();
            if (confirm != null) confirm.Disarm();
            text.fontSize = fontSize;
            text.text = markup;
            Place(position, rotation, popSeconds);
        }

        void Place(Vector3 position, Quaternion rotation, float popSeconds)
        {
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
            transform.localScale = Vector3.one; // 판 크기는 원래 크기 기준으로 잼 (팝 중간에 다시 불려도)
            if (plate != null) plate.Fit();
            if (popRoutine != null) { StopCoroutine(popRoutine); popRoutine = null; }
            // 부모(CardRevealer)가 꺼져 있으면 코루틴을 시작할 수 없음 → 톡 튀는 연출 없이 바로 다 보인 상태로
            if (isActiveAndEnabled) popRoutine = StartCoroutine(Pop(popSeconds));
            else FinishPop();
        }

        void FinishPop()
        {
            transform.localScale = Vector3.one;
            text.alpha = 1f;
            if (plate != null) plate.SetAlpha(1f);
        }

        public void Hide()
        {
            if (popRoutine != null) { StopCoroutine(popRoutine); popRoutine = null; }
            if (cards != null) cards.Hide(); // 카드판의 톡 코루틴도 같이 멈춤 (꺼진 채로 남은 코루틴이 다음에 이어 붙지 않게)
            if (confirm != null) confirm.Disarm();
            gameObject.SetActive(false);
        }

        IEnumerator Pop(float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, seconds))
            {
                // 살짝 넘쳤다가 돌아오는 느낌 (1.08배까지)
                float e = Mathf.SmoothStep(0f, 1f, t);
                float s = Mathf.Lerp(0.6f, 1f, e) + Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.localScale = Vector3.one * s;
                text.alpha = e;
                if (plate != null) plate.SetAlpha(e);
                yield return null;
            }
            FinishPop();
            popRoutine = null;
        }
    }
}

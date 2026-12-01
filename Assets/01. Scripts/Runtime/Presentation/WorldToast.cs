using CardShop.UI;
using TMPro;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 월드 공간 말풍선 하나. 지정한 자리에 짧은 안내를 띄우고 잠시 뒤 사라집니다.
    /// 디버그 패널 글자만으로는 "반응 없음"과 구분되지 않아서 만들었습니다 (개봉연출 설계 5장 #1).
    /// 위치는 월드 고정이고, 글자 방향만 머리 쪽으로 돌립니다.
    /// 떠 있는 시간은 글자 수에 맞춥니다 (11-19 플레이 피드백: 긴 혼잣말을 다 읽기 전에 사라짐).
    /// </summary>
    public sealed class WorldToast : MonoBehaviour
    {
        const float MinSeconds = 2.2f;
        const float MaxSeconds = 7f;
        const float SecondsPerChar = 0.12f; // VR에서 한글 읽는 속도를 넉넉히 (초당 약 8자)
        const float FadeSeconds = 0.3f;

        TextMeshPro text;
        TextPlate plate;
        float hideAt;

        public static WorldToast Create(Transform parent, TMP_FontAsset font)
        {
            var go = new GameObject("WorldToast", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var toast = go.AddComponent<WorldToast>();
            toast.text = go.AddComponent<TextMeshPro>();
            if (font != null) toast.text.font = font;
            toast.text.fontSize = 0.25f;
            toast.text.alignment = TextAlignmentOptions.Center;
            toast.text.textWrappingMode = TextWrappingModes.NoWrap;
            ((RectTransform)go.transform).sizeDelta = new Vector2(0.4f, 0.06f);
            // 알림 쪽지 (UI_개편_설계 C안): 검은 띠 대신 종이 + 잉크 글자
            toast.text.color = UiTheme.Ink;
            toast.plate = TextPlate.Attach(toast.text, UiTheme.Paper, new Vector2(0.018f, 0.012f), 0.01f, UiTheme.Kraft, 0.002f);
            go.SetActive(false);
            return toast;
        }

        public void Show(string message, Vector3 position)
        {
            transform.position = position;
            // 불투명 종이 판이라 밝은 배경 앞에서도 읽힘 (11-19 피드백: 예전 검은 띠는 밝은 배경 앞에서 잘 안 보였음)
            text.text = message;
            text.alpha = 1f;
            hideAt = Time.time + SecondsFor(message);
            gameObject.SetActive(true);
            if (plate != null)
            {
                plate.Fit();
                plate.SetAlpha(1f);
                // 가구 · 모니터에 가려지지 않게 맨 위에 (12-01 Play: 집에 들어오면 퇴근 혼잣말이 모니터 화면 뒤로 숨음).
                // 자막(TutorialCaption)처럼 보일 때마다 다시 — 글꼴이 바뀌면 글자 재질이 새로 붙어 풀리므로
                plate.DrawOnTop();
            }
            FaceCamera();
        }

        /// <summary>글자 수(태그 · 공백 제외)에 맞춘 표시 시간.</summary>
        public static float SecondsFor(string message)
        {
            if (string.IsNullOrEmpty(message)) return MinSeconds;
            int chars = 0;
            bool inTag = false;
            foreach (char c in message)
            {
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                else if (!inTag && !char.IsWhiteSpace(c)) chars++;
            }
            return Mathf.Clamp(1f + chars * SecondsPerChar, MinSeconds, MaxSeconds);
        }

        void LateUpdate()
        {
            float left = hideAt - Time.time;
            if (left <= 0f) { gameObject.SetActive(false); return; }
            text.alpha = Mathf.Clamp01(left / FadeSeconds);
            if (plate != null) plate.SetAlpha(text.alpha);
            FaceCamera();
        }

        // TMP 글자는 -Z 쪽에서 읽히므로 forward = 카메라 → 글자 방향
        void FaceCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 dir = transform.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }
}

using System.Collections;
using CardShop.Core;
using CardShop.Decor;
using UnityEngine;

namespace CardShop.UI
{
    /// <summary>
    /// 타이틀 첫 등장 연출 (DEC-027 첫 등장 A, 플레이어는 움직이지 않음 → 멀미 없음).
    /// 12-03 PC 타이틀 다듬기: 메인 메뉴(타이틀 판)가 먼저 떠오르고 → 잠깐 뒤 간판 네온이 테두리 → 글자 순서로 켜집니다.
    /// 판은 반쯤 떠오르면 바로 누를 수 있고, 간판 점등은 간판 쪽 코루틴이라 [출근하기]를 막거나 늦추지 않습니다.
    /// 타이틀 판 캔버스에 붙입니다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TitleIntro : PhaseListener
    {
        /// <summary>판이 이만큼 떠오르면 버튼을 누를 수 있음 (0~1)</summary>
        public const float InteractableFrom = 0.5f;

        [Tooltip("비우면 씬에서 찾음")]
        [SerializeField] ShopFrontSign sign;
        [Tooltip("타이틀이 된 뒤(장면 전환이 끝난 뒤) 판이 떠오르기까지 기다리는 시간 (초)")]
        [SerializeField] float startDelay = 0.25f;
        [SerializeField] float riseSeconds = 0.6f;
        [Tooltip("판이 떠오르기 시작하는 깊이 (m, 제자리 아래)")]
        [SerializeField] float riseFrom = 0.25f;
        [Tooltip("판이 다 떠오른 뒤 간판 점등까지 (초)")]
        [SerializeField] float signDelay = 0.45f;
        [SerializeField] float letterSeconds = NeonIgnition.DefaultLetterGap;

        CanvasGroup group;
        Vector3 home;
        Coroutine routine;
        bool played; // 이번 타이틀에서 이미 시작했는지 (새로 그릴 때마다 다시 하지 않게)

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            home = transform.position;
        }

        ShopFrontSign Sign => sign != null ? sign : sign = FindAnyObjectByType<ShopFrontSign>();

        protected override void Refresh()
        {
            if (CurrentPhase == GamePhaseId.Title)
            {
                if (!played) { played = true; routine = StartCoroutine(Play()); }
                return;
            }
            played = false;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            Show(1f);
            if (Sign != null) Sign.LightAll(); // 점등 도중 출근하기를 눌러도 바로 다 켜진 간판
        }

        IEnumerator Play()
        {
            Show(0f);
            if (Sign != null) Sign.SetLit(0);
            while (Flow != null && Flow.IsTransitioning) yield return null;
            yield return new WaitForSecondsRealtime(startDelay);

            // ① 메인 메뉴 먼저
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / riseSeconds)
            {
                Show(Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            Show(1f);

            // ② 그다음 간판 (기다리지 않음 — 메뉴는 이미 누를 수 있음)
            yield return new WaitForSecondsRealtime(signDelay);
            if (Sign != null) Sign.PlayIgnition(letterSeconds);
            routine = null;
        }

        /// <summary>떠오른 정도 k에서 버튼을 누를 수 있는지</summary>
        public static bool CanPress(float k) => k >= InteractableFrom;

        // 0 = 아래에 숨음, 1 = 제자리
        void Show(float k)
        {
            transform.position = home - Vector3.up * (riseFrom * (1f - k));
            group.alpha = k;
            group.interactable = group.blocksRaycasts = CanPress(k);
        }
    }
}

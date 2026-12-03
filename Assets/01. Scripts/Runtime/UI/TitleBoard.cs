using CardShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// 타이틀 판 (타이틀연출_손님_설계 0-2): 가게 앞 인도에 선 플레이어 앞에 게임 이름 · 크레딧 · [영업 시작] · [눈높이 맞추기] · [크레딧](CreditsButton).
    /// 세이브가 없으므로(설계서 "하지 않는 것") 이어하기는 없습니다. 글자(이름 · 크레딧)는 빌더가 고정으로 넣습니다.
    /// </summary>
    public sealed class TitleBoard : PhaseBoard
    {
        [SerializeField] Button recalibrateButton;
        [Tooltip("비우면 누를 때 씬에서 찾음 (플레이어 리그에 붙어 있음)")]
        [SerializeField] CardShop.Interaction.PlayerHeightCalibrator heightCalibrator;

        /// <summary>시작 버튼 글자: 알바생 시점의 말 (예전 "영업 시작")</summary>
        public const string StartLabel = "출근하기";

        /// <summary>메인 타이틀 (12-03: VR 표기 없음, PC · VR 공통)</summary>
        public const string GameTitle = "슬라임 카드샵";
        /// <summary>제목 바로 아래 작은 부제</summary>
        public const string SubTitle = "시뮬레이터";
        /// <summary>한 줄 소개 (예전 "7일 동안 카드샵을 지키고, 퇴근 후엔 카드팩을 뜯자!")</summary>
        public const string Tagline = "7일간의 알바, 퇴근 후엔 한 팩";

        /// <summary>제목 칸 글자: 큰 금색 제목 + 작은 연분홍 부제 (자간을 벌려 위계 차이)</summary>
        public static string HeadingText =>
            GameTitle + "\n<size=38%><color=#F3A7C9><cspace=0.5em>" + SubTitle + "</cspace></color></size>";

        protected override GamePhaseId Phase => GamePhaseId.Title;

        /// <summary>버튼 모양을 복제할 원본 (튜토리얼 켬/끔 버튼)</summary>
        public Button RecalibrateButton => recalibrateButton;

        // [크레딧] 버튼은 씬을 다시 빌드하지 않도록 실행 중에 붙임 (음악 출처 표기)
        void Awake()
        {
            // 가게 앞 칠판 입간판 (UI_개편_설계 C안 2번 판). 버튼을 복제하는 아래 컴포넌트보다 먼저 칠해야 복제본도 같은 모양
            if (content != null) UiSkin.ApplyPanel(content.transform, UiSurface.Chalkboard);
            ApplyTitleText(); // 씬에 남은 옛 글자("슬라임 카드샵 VR")를 실행 중에 바꿈 — 씬 파일은 그대로
            if (AdvanceButton != null)
            {
                UiSkin.StyleButton(AdvanceButton, UiButtonKind.Primary);
                var label = AdvanceButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null) label.text = StartLabel;
            }
            gameObject.AddComponent<AudioVolumeButtons>().Configure(this); // 크레딧 판보다 먼저 붙여 크레딧이 덮게 (11-20 H3)
            gameObject.AddComponent<CreditsButton>().Configure(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (recalibrateButton != null) recalibrateButton.onClick.AddListener(OnRecalibrate);
        }

        protected override void OnDisable()
        {
            if (recalibrateButton != null) recalibrateButton.onClick.RemoveListener(OnRecalibrate);
            base.OnDisable();
        }

        protected override void Redraw() { } // 고정 글자

        void ApplyTitleText()
        {
            if (heading != null)
            {
                heading.richText = true;
                heading.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                heading.lineSpacing = -18f; // 제목과 부제를 붙여 한 덩어리로
                heading.text = HeadingText;
            }
            if (body != null)
            {
                body.text = Tagline;
                body.color = UiTheme.SubText;
                body.fontSize = Mathf.Min(body.fontSize, 28f);
            }
        }

        void OnRecalibrate()
        {
            if (heightCalibrator == null) heightCalibrator = FindAnyObjectByType<CardShop.Interaction.PlayerHeightCalibrator>();
            if (heightCalibrator == null) return;
            heightCalibrator.Calibrate();
            Context?.Events.RaiseNotice($"눈높이를 {heightCalibrator.TargetEyeHeight:0.0#}m로 맞췄어요.");
        }
    }
}

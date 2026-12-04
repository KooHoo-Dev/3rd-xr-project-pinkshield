using CardShop.Core;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 고정 안내의 뿌리 (PC_UI_전면개편_설계 3-1, 1단계). PC일 때만 만들어집니다 — VR은 공중 판 그대로.
    /// 층마다 화면 캔버스 하나: L1 상태 카드(<see cref="PcStatusBar"/>) · 키 줄(<see cref="PcKeyDock"/>) · L2 사장님 말풍선 · 혼잣말(<see cref="PcSubtitle"/>).
    /// 12-04: 안내 · 경고는 아래 사장님 말풍선 하나로 — 왼쪽 위 할 일 카드(PcObjective) · 다음 할 일(PcNextStepBar) · 위 알림 띠는 그리지 않고,
    /// 알림은 <see cref="PcNoticeBar"/>가 말풍선 차례에 넣고, 바닥 쓰레기는 <see cref="PcTrashNag"/>가 조건부로 경고.
    /// 화면 캔버스끼리는 정렬 순서(<see cref="PcUiLayers"/>)만으로 위아래가 확실해서, 월드 판처럼 "맨 위 재질 · 500 띠"가 필요 없음.
    /// 일시정지(메뉴) 동안은 세 층을 숨기고 시간을 멈춤 → 일시정지 판 위로 아무것도 비치지 않음. 닫으면 남은 알림이 이어서 나옴.
    /// 진행 로직은 그대로: 튜토리얼은 PcTutorialCaption이, 알림은 GameEvents.Notice가, 혼잣말은 <see cref="TrySelfTalk"/>로 들어옴.
    /// 씬 파일을 고치지 않고 스스로 붙습니다.
    /// </summary>
    public sealed class PcHud : MonoBehaviour
    {
        Canvas hud, subtitle, notice;
        GameContext context;

        public static PcHud Instance { get; private set; }
        public PcSubtitle Subtitle { get; private set; }
        public PcObjective Objective { get; private set; }
        public PcNoticeBar Notices { get; private set; }
        public PcStatusBar Status { get; private set; }
        public PcKeyDock KeyDock { get; private set; }
        public PcPackResultView PackResult { get; private set; }
        public PcNextStepBar NextStep { get; private set; }
        /// <summary>튜토리얼 · 경고 대상 ▼ · 가장자리 화살표 (12-04)</summary>
        public PcTargetHighlightSystem Highlight { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (PlayerPlatform.IsPc && GameContext.Instance != null) Ensure();
        }

        /// <summary>PC면 하나 만들어 돌려줌 (먼저 부르는 쪽이 만듦 — 튜토리얼이 씬 시작보다 먼저 부를 수 있음). VR이면 null</summary>
        public static PcHud Ensure()
        {
            if (Instance != null) return Instance;
            if (!PlayerPlatform.IsPc) return null;
            return new GameObject("PcHud").AddComponent<PcHud>();
        }

        /// <summary>정면 혼잣말(퇴근 · 아침 · 가게 밖)을 PC 자막 줄로. VR이면 false (부르는 쪽이 공중 쪽지를 띄움)</summary>
        public static bool TrySelfTalk(string message)
        {
            PcHud h = Ensure();
            if (h == null || string.IsNullOrEmpty(message)) return false;
            h.Subtitle.ShowSelfTalk(message);
            return true;
        }

        /// <summary>몸이 없는 한마디(사장님 · 혼잣말)를 PC 흰 말풍선 줄로 seconds 동안. VR이면 false (부르는 쪽이 공중 말풍선을 띄움)</summary>
        public static bool TryAside(bool boss, string message, float seconds)
        {
            PcHud h = Ensure();
            if (h == null || string.IsNullOrEmpty(message)) return false;
            h.Subtitle.ShowAside(boss, message, seconds);
            return true;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            hud = HudKit.NewCanvas(transform, "L1 Hud", PcUiLayers.Hud);
            subtitle = HudKit.NewCanvas(transform, "L2 Subtitle", PcUiLayers.Subtitle);
            notice = HudKit.NewCanvas(transform, "L3 Notice", PcUiLayers.Notice);
            Objective = PcObjective.Create(hud.transform);
            Status = PcStatusBar.Create(hud.transform, Objective);   // 12-03 UI 개편: 왼쪽 위 돈 · 날짜 · 시계 (할 일 카드를 그 아래로)
            PcMoneyPop.Create(hud.transform, Status);                // 돈이 바뀌면 카드 옆에 +$12 · -$5 (12-03 ④ 시안)
            KeyDock = PcKeyDock.Create(hud.transform);               // 화면 맨 아래 "지금 쓸 수 있는 키"
            NextStep = PcNextStepBar.Create(hud.transform, Objective, KeyDock); // 할 일 카드 자리에 "다음 할 일" 한 줄 (12-03 저녁)
            Subtitle = PcSubtitle.Create(subtitle.transform);
            PcIdleHintView.Create(hud.transform, NextStep, Subtitle);          // 3초 멈추면 다음 행동 대상 외곽선 + 단서 (12-03 밤, 튜토리얼 중에는 안 나옴)
            // 손님 말풍선: 머리 위 작은 흰 말풍선, 왼쪽 위 카드 · 할 일 판은 비켜 감 (12-03 밤)
            Subtitle.StackBelow(Status.Card, NextStep.Box); // 계산 자리: 사장님 말풍선을 이 판들 아래로 (BUG-076)
            PcTalkLayer.Create(subtitle.transform, Status.Card, Objective.Box, NextStep.Box, Subtitle.LineBox); // 사장님 말풍선도 비켜 감 (BUG-076)
            Notices = PcNoticeBar.Create(notice.transform);
            Notices.Subtitle = Subtitle;
            Highlight = PcTargetHighlightSystem.Create(transform, this); // 튜토리얼 · 경고 대상 위 ▼ + 화면 밖이면 가장자리 화살표 (12-04, 자기 캔버스)
            PcTrashNag.Create(notice.transform, Subtitle, Highlight); // 바닥 쓰레기: 계산 · 20초 방치 · 퇴근 때만 사장님 경고 + 쓰레기 하이라이트 (12-04)
            PackResult = PcPackResultView.Create(transform);         // 화면 가운데 개봉 결과판 (12-03 UI 개편, 자기 캔버스 L4)
        }

        void Start()
        {
            context = GameContext.Instance;
            if (context == null) return;
            context.Events.PausedChanged += SetPaused;
            var flow = context.GetComponent<GameFlow>();
            SetPaused(flow != null && flow.IsPaused);
        }

        void SetPaused(bool on)
        {
            hud.enabled = subtitle.enabled = notice.enabled = !on;
            Subtitle.Paused = on;
            Notices.Paused = on;
        }

        void OnDestroy()
        {
            if (context != null) context.Events.PausedChanged -= SetPaused;
            if (Instance == this) Instance = null;
        }
    }
}

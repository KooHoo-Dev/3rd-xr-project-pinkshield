using CardShop.Core;
using CardShop.Core.Phases;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using TMPro;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 왼쪽 위 상태 카드 (L1, 12-03 UI 개편 1단계 — 시안 HUD의 SLIME PAY 카드 + 영업 시계).
    /// - 돈 · 며칠째: 늘 보임 (타이틀 · 모니터/바인더 화면 보기 빼고). 돈은 MoneyChanged를 구독해 받음.
    ///   PC는 손목 지갑(WristWallet)이 없고 이 카드가 지갑 (12-03 밤). 튜토리얼 "지갑 보기"는 <see cref="Highlight"/>로 이 카드를 강조
    /// - 영업 중에만: "치울 곳 N군데" 스티커. 시계 · 마감 막대는 12-03 밤에 뺌 — 벽 시계(ShopTimerBoard)와 겹쳐서 (사용자 요청)
    /// 카드 높이가 바뀌면 할 일 카드(<see cref="PcObjective"/>)를 바로 아래로 옮김.
    /// 위 가운데 알림 줄(PcNoticeBar, 최대 900px)과 겹치지 않게 폭 340px 안에 둡니다.
    /// 12-03 ④ 시안 톤: 돈 줄은 분홍 띠(SLIME PAY 카드), "치울 곳" 메모는 살짝 기운 노란 스티커. 판 바탕은 어두운 중간톤 그대로.
    /// 12-03 저녁 비율 정리: 한 줄에 브랜드 · 돈이 붙어 있던 것을 "SLIME PAY · N일차"(작은 줄) 위, 돈(큰 줄) 아래로 나눠 위계를 세우고,
    /// 폭 360 · 안쪽 여백 18, 시계 칸은 분홍 띠 아래 8px 띄움. 높이는 <see cref="CardHeight"/>(순수 계산, PcHudSkinTests).
    /// </summary>
    public sealed class PcStatusBar : MonoBehaviour
    {
        public const float Width = 360f;
        const float Left = 32f, Top = -24f;
        const float Pad = 18f;
        const float BrandRow = 24f, MoneyRow = 46f, ClockTop = 8f, MemoRow = 34f;
        /// <summary>분홍 띠(브랜드 + 돈) 칸 높이</summary>
        public const float Header = Pad + BrandRow + MoneyRow + 10f;
        const float GapBelow = 26f;   // 할 일 카드까지 (이름표 칩이 위로 걸치는 만큼)

        RectTransform root, clockGroup, sticky;
        TextMeshProUGUI brand, money, memo;
        PcCardHighlight highlight;
        PcObjective objective;
        GameContext context;
        GameFlow flow;
        System.IDisposable moneySub;
        int moneyNow = int.MinValue, dayShown = -1, pendingShown = -1;
        float heightShown = -1f;

        /// <summary>상태 카드가 보이는가 (돈 증감 표시 PcMoneyPop이 따라 숨음)</summary>
        public bool Visible => root != null && root.gameObject.activeSelf;
        public RectTransform Card => root;
        /// <summary>마지막으로 만든 상태 카드 (튜토리얼이 강조할 때 찾음)</summary>
        public static PcStatusBar Current { get; private set; }

        /// <summary>카드 둘레에 깜빡이는 금 테 (튜토리얼 "지갑 보기"). 그리기만</summary>
        public void Highlight(bool on) => highlight.Set(on);

        public static PcStatusBar Create(Transform canvas, PcObjective objective)
        {
            var s = canvas.gameObject.AddComponent<PcStatusBar>();
            s.objective = objective;
            s.Build(canvas);
            Current = s;
            return s;
        }

        void Build(Transform canvas)
        {
            var topLeft = new Vector2(0f, 1f);
            root = HudKit.Rect(canvas, "StatusCard", topLeft, topLeft);
            root.anchoredPosition = new Vector2(Left, Top);
            HudKit.Panel(root, UiTheme.CardBack, UiTheme.SoftGold, out _);
            RectTransform band = HudKit.Rect(root, "PayBand", topLeft, topLeft); // 시안 SLIME PAY 카드: 돈 줄만 분홍 띠 (테두리 안쪽)
            band.anchoredPosition = new Vector2(5f, -5f);
            band.sizeDelta = new Vector2(Width - 10f, Header - 10f);
            HudKit.Panel(band, UiTheme.SoftPink, new Color(0f, 0f, 0f, 0f), out _);

            brand = Label(root, "Brand", 18f, UiTheme.Text, TextAlignmentOptions.MidlineLeft, -Pad, BrandRow);
            money = Label(root, "Money", 40f, UiTheme.Text, TextAlignmentOptions.MidlineLeft, -(Pad + BrandRow), MoneyRow);
            money.fontStyle = FontStyles.Bold;

            clockGroup = HudKit.Rect(root, "Clock", topLeft, topLeft);
            clockGroup.anchoredPosition = new Vector2(0f, -(Header + ClockTop));
            clockGroup.sizeDelta = new Vector2(Width, MemoRow);

            sticky = HudKit.Rect(clockGroup, "Sticky", topLeft, topLeft); // 노란 스티커 (메모 글 뒤)
            sticky.sizeDelta = new Vector2(220f, MemoRow - 2f);
            sticky.localRotation = Quaternion.Euler(0f, 0f, 2f);
            HudKit.Panel(sticky, UiTheme.Sticky, UiTheme.Ink, out _);
            memo = Label(clockGroup, "Memo", 22f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 0f, MemoRow);
            memo.margin = new Vector4(10f, 0f, 0f, 0f);
            sticky.anchoredPosition = memo.rectTransform.anchoredPosition - new Vector2(0f, 1f);
            highlight = PcCardHighlight.Create(root);
        }

        // 카드 폭 꽉 찬 한 줄 칸 (y = 부모 위에서, 아래로 음수)
        static TextMeshProUGUI Label(RectTransform parent, string name, float size, Color color, TextAlignmentOptions align, float y, float height)
        {
            TextMeshProUGUI t = HudKit.Text(parent, name, size, color, align);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(Pad, y);
            r.sizeDelta = new Vector2(Width - Pad * 2f, height);
            return t;
        }

        void Update()
        {
            if (context == null) Connect();
            GamePhaseId phase = flow != null ? flow.CurrentPhase : GamePhaseId.None;
            PcFocusView focus = PcFocusView.Current;
            bool onScreen = focus != null && focus.Active && !focus.InStation; // 모니터 · 바인더 화면 보기: 화면을 가리지 않게 숨김 (돈은 작업 표시줄에 있음)
            bool show = context != null && flow != null && !onScreen && phase != GamePhaseId.Title && phase != GamePhaseId.None;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) { Layout(0f, false); return; }

            int day = context.Session != null ? context.Session.Day : 1;
            if (day != dayShown)
            {
                dayShown = day;
                brand.text = $"SLIME PAY  <color=#CCC2EB>·</color>  {day}일차";
            }

            bool business = flow.Current is BusinessPhase;
            float extra = 0f;
            if (business)
            {
                bool memoOn = PcHudOptions.IsOn(PcHudOption.CleanupMemo); // 옵션 (12-03 ②): 그리기만 끔
                int pending = flow.Cleanup?.PendingCount ?? 0;
                if (pending != pendingShown)
                {
                    pendingShown = pending;
                    memo.text = pending > 0 ? $"치울 곳 <b>{pending}군데!</b>" : "";
                }
                bool memoShown = memoOn && pending > 0;
                SetActive(memo.gameObject, memoShown);
                SetActive(sticky.gameObject, memoShown);
                extra = memoShown ? MemoRow : 0f;
            }
            SetActive(clockGroup.gameObject, business && extra > 0f);
            Layout(CardHeight(extra), true);
        }

        /// <summary>카드 높이 (순수 계산): 분홍 띠 + (메모 칸이 있으면 띄움 + 그 높이 + 아래 여백)</summary>
        public static float CardHeight(float extra) => Header + (extra > 0f ? ClockTop + extra + 10f : 0f);

        static void SetActive(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        // 카드 높이 맞추고, 할 일 카드를 그 아래로
        void Layout(float height, bool visible)
        {
            float h = visible ? height : 0f;
            if (Mathf.Approximately(h, heightShown)) return;
            heightShown = h;
            root.sizeDelta = new Vector2(Width, h);
            if (objective != null) objective.SetTop(visible ? Top - h - GapBelow : PcObjective.DefaultTop);
        }

        void Connect()
        {
            context = GameContext.Instance;
            if (context == null) return;
            flow = context.GetComponent<GameFlow>();
            moneySub = context.Bus.Subscribe<MoneyChanged>(OnMoney);
            int now = context.Session != null ? context.Session.Wallet.Money : 0;
            OnMoney(new MoneyChanged(now, now, true)); // 구독 전에 바뀐 돈도 맞춤
        }

        void OnMoney(MoneyChanged e)
        {
            if (e.After == moneyNow) return;
            moneyNow = e.After;
            money.text = MoneyText.Format(e.After);
        }

        void OnDestroy()
        {
            moneySub?.Dispose();
            moneySub = null;
        }
    }
}

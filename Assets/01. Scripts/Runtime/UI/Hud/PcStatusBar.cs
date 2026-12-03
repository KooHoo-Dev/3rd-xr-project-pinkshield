using CardShop.Core;
using CardShop.Core.Phases;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 왼쪽 위 상태 카드 (L1, 12-03 UI 개편 1단계 — 시안 HUD의 SLIME PAY 카드 + 영업 시계).
    /// - 돈 · 며칠째: 늘 보임 (타이틀 · 모니터/바인더 화면 보기 빼고). 돈은 MoneyChanged를 구독해 받음. Tab 꾹 = 전체 지갑(WristWallet)은 그대로
    /// - 영업 중에만: 시계 · 마감 막대 (월드 시계판 ShopTimerBoard와 같은 값, <see cref="ShopClockFace"/>) · "치울 곳 N군데"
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
        const float BrandRow = 24f, MoneyRow = 46f, ClockTop = 8f, ClockRow = 40f, BarRow = 16f, MemoRow = 34f;
        /// <summary>분홍 띠(브랜드 + 돈) 칸 높이</summary>
        public const float Header = Pad + BrandRow + MoneyRow + 10f;
        const float GapBelow = 26f;   // 할 일 카드까지 (이름표 칩이 위로 걸치는 만큼)
        const string WarnColor = "#FF8A94";

        RectTransform root, clockGroup, barFill, track, sticky;
        TextMeshProUGUI brand, money, clock, caption, memo;
        Image barImage;
        PcObjective objective;
        GameContext context;
        GameFlow flow;
        System.IDisposable moneySub;
        int moneyNow = int.MinValue, dayShown = -1, pendingShown = -1;
        string clockShown, captionShown;
        float heightShown = -1f;

        /// <summary>상태 카드가 보이는가 (돈 증감 표시 PcMoneyPop이 따라 숨음)</summary>
        public bool Visible => root != null && root.gameObject.activeSelf;
        public RectTransform Card => root;

        public static PcStatusBar Create(Transform canvas, PcObjective objective)
        {
            var s = canvas.gameObject.AddComponent<PcStatusBar>();
            s.objective = objective;
            s.Build(canvas);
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
            clockGroup.sizeDelta = new Vector2(Width, ClockRow + BarRow + MemoRow);
            clock = Label(clockGroup, "Time", 32f, UiTheme.Gold, TextAlignmentOptions.MidlineLeft, 0f, ClockRow);
            caption = Label(clockGroup, "Caption", 18f, UiTheme.SoftSub, TextAlignmentOptions.MidlineRight, 0f, ClockRow);

            track = HudKit.Rect(clockGroup, "BarTrack", topLeft, topLeft);
            track.anchoredPosition = new Vector2(Pad, -ClockRow);
            track.sizeDelta = new Vector2(Width - Pad * 2f, 8f);
            Image t = track.gameObject.AddComponent<Image>();
            t.color = UiTheme.Ink;
            t.raycastTarget = false;
            barFill = HudKit.Fill(track, "BarFill");
            barImage = barFill.gameObject.AddComponent<Image>();
            barImage.color = UiTheme.Accent;
            barImage.raycastTarget = false;

            sticky = HudKit.Rect(clockGroup, "Sticky", topLeft, topLeft); // 노란 스티커 (메모 글 뒤)
            sticky.sizeDelta = new Vector2(220f, MemoRow - 2f);
            sticky.localRotation = Quaternion.Euler(0f, 0f, 2f);
            HudKit.Panel(sticky, UiTheme.Sticky, UiTheme.Ink, out _);
            memo = Label(clockGroup, "Memo", 22f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, -(ClockRow + BarRow), MemoRow);
            memo.margin = new Vector4(10f, 0f, 0f, 0f);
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
                // 옵션 (12-03 ②): 시계 · 마감 막대 / 청소 메모를 따로 끔. 값 계산은 그대로, 그리기만
                bool clockOn = PcHudOptions.IsOn(PcHudOption.Clock);
                bool memoOn = PcHudOptions.IsOn(PcHudOption.CleanupMemo);
                SetActive(clock.gameObject, clockOn);
                SetActive(caption.gameObject, clockOn);
                SetActive(track.gameObject, clockOn);
                var bp = (BusinessPhase)flow.Current;
                ShopClockFace face = ShopClockFace.Read(bp.Clock);
                bool blink = face.Warn && Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f;
                string c = blink ? $"<color={WarnColor}>{face.TimeText}</color>" : face.TimeText;
                if (c != clockShown) { clockShown = c; clock.text = c; }
                if (face.Caption != captionShown) { captionShown = face.Caption; caption.text = face.Caption; }
                barFill.anchorMax = new Vector2(face.BarRatio, 1f);
                barImage.color = face.Warn ? UiTheme.Danger : UiTheme.Accent;

                int pending = flow.Cleanup?.PendingCount ?? 0;
                if (pending != pendingShown)
                {
                    pendingShown = pending;
                    memo.text = pending > 0 ? $"치울 곳 <b>{pending}군데!</b>" : "";
                }
                bool memoShown = memoOn && pending > 0;
                SetActive(memo.gameObject, memoShown);
                SetActive(sticky.gameObject, memoShown);
                memo.rectTransform.anchoredPosition = new Vector2(Pad, clockOn ? -(ClockRow + BarRow) : 0f);
                sticky.anchoredPosition = memo.rectTransform.anchoredPosition - new Vector2(0f, 1f);
                extra = (clockOn ? ClockRow + BarRow : 0f) + (memoShown ? MemoRow : 0f);
            }
            SetActive(clockGroup.gameObject, business && extra > 0f);
            Layout(CardHeight(extra), true);
        }

        /// <summary>카드 높이 (순수 계산): 분홍 띠 + (시계 · 메모 칸이 있으면 띄움 + 그 높이 + 아래 여백)</summary>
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

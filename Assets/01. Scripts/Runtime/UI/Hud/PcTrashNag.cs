using CardShop.Core;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 바닥 쓰레기 사장님 경고 (12-04). 규칙은 <see cref="TrashNagRule"/>(순수), 말은 사장님 말풍선 차례(<see cref="PcSubtitle.Say"/>)에 경고로.
    /// 듣는 신호: 첫 물건 찍기(ItemScanned = 계산 시작) · 퇴근 버튼(ClockOutTried) · 매 프레임 남은 쓰레기 수(방치 시간).
    /// 일시정지 · 튜토리얼 시간 멈춤(IsTimeStopped) 동안은 세지도 말하지도 않음 — 튜토리얼이 직접 쓰레기를 가르치는 단계와 겹치지 않게 (BUG-072).
    /// VR은 만들지 않음 (공중 쪽지 그대로).
    /// </summary>
    public sealed class PcTrashNag : MonoBehaviour
    {
        const float WarningSeconds = 5f;

        readonly TrashNagRule rule = new TrashNagRule();
        PcSubtitle subtitle;
        GameContext context;
        GameFlow flow;

        public static PcTrashNag Create(Transform parent, PcSubtitle subtitle)
        {
            var n = parent.gameObject.AddComponent<PcTrashNag>();
            n.subtitle = subtitle;
            return n;
        }

        void Start()
        {
            context = GameContext.Instance;
            if (context == null) return;
            flow = context.GetComponent<GameFlow>();
            context.Events.Happened += OnHappened;
        }

        void OnDestroy()
        {
            if (context != null) context.Events.Happened -= OnHappened;
        }

        int Pending => flow != null && flow.Cleanup is CardShop.Cleanup.CleanupDirector c ? c.PendingTrash : 0;

        void OnHappened(GameMoment moment)
        {
            if (moment == GameMoment.ItemScanned) Try(TrashNagTrigger.Checkout);
            else if (moment == GameMoment.ClockOutTried) Try(TrashNagTrigger.ClockOut);
        }

        void Try(TrashNagTrigger trigger)
        {
            if (flow == null || flow.IsTimeStopped) return;
            if (rule.TryUse(trigger, Pending, Time.unscaledTime)) Say(trigger);
        }

        void Say(TrashNagTrigger trigger)
        {
            if (subtitle != null) subtitle.Say(TrashNagRule.Line(trigger), PcBossPriority.Warning, WarningSeconds);
        }

        void Update()
        {
            if (flow == null || flow.IsTimeStopped) return;
            if (rule.Tick(Pending, Time.deltaTime, Time.unscaledTime)) Say(TrashNagTrigger.LeftAlone);
        }
    }
}

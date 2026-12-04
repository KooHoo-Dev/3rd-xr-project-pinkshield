using System.Collections.Generic;
using CardShop.Cleanup;
using CardShop.Core;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 바닥 쓰레기 사장님 경고 (12-04). 규칙은 <see cref="TrashNagRule"/>(순수), 말은 사장님 말풍선 차례(<see cref="PcSubtitle.Say"/>)에 경고로.
    /// 듣는 신호: 첫 물건 찍기(ItemScanned = 계산 시작) · 퇴근 버튼(ClockOutTried) · 매 프레임 남은 쓰레기 수(방치 시간).
    /// 일시정지 · 튜토리얼 시간 멈춤(IsTimeStopped) 동안은 세지도 말하지도 않음 — 튜토리얼이 직접 쓰레기를 가르치는 단계와 겹치지 않게 (BUG-072).
    /// 경고가 나갈 때 안 치운 쓰레기들에 경고 하이라이트(<see cref="PcTargetHighlightSystem.ShowWarningTargets"/>)를 붙이고, 주우면(잡거나 버리면) 그 쓰레기만 바로 지움.
    /// 상시 표시는 없음 — 경고가 날 때만.
    /// VR은 만들지 않음 (공중 쪽지 그대로).
    /// </summary>
    public sealed class PcTrashNag : MonoBehaviour
    {
        const float WarningSeconds = 5f;
        /// <summary>쓰레기 하이라이트가 남는 시간 (말풍선이 차례를 기다리는 시간까지 넉넉히, 가려진 동안은 세지 않음)</summary>
        const float HighlightSeconds = 10f;

        readonly TrashNagRule rule = new TrashNagRule();
        readonly List<Transform> trash = new List<Transform>();
        PcSubtitle subtitle;
        PcTargetHighlightSystem highlight;
        GameContext context;
        GameFlow flow;

        public static PcTrashNag Create(Transform parent, PcSubtitle subtitle, PcTargetHighlightSystem highlight = null)
        {
            var n = parent.gameObject.AddComponent<PcTrashNag>();
            n.subtitle = subtitle;
            n.highlight = highlight;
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

        int Pending => flow != null && flow.Cleanup is CleanupDirector c ? c.PendingTrash : 0;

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
            if (subtitle != null) subtitle.Say(Dialogue.Pick("trash-nag", trigger.ToString(), new[] { TrashNagRule.Line(trigger) }), // 대사 TSV (12-04)
                 PcBossPriority.Warning, WarningSeconds);
            MarkTrash();
        }

        void MarkTrash()
        {
            if (highlight == null || flow == null || !(flow.Cleanup is CleanupDirector c)) return;
            c.CollectPendingTrash(trash);
            highlight.ShowWarningTargets(trash, HighlightSeconds, IsPickedUp);
        }

        /// <summary>쓰레기를 주웠는가: 손에 들었거나 이미 치움 (하이라이트를 바로 지움)</summary>
        public static bool IsPickedUp(Transform t)
        {
            if (t == null) return true;
            if (t.TryGetComponent(out CleanupSpot spot) && spot.IsDone) return true;
            return t.TryGetComponent(out HeldItem held) && held.IsHeld;
        }

        void Update()
        {
            if (flow == null || flow.IsTimeStopped) return;
            if (rule.Tick(Pending, Time.deltaTime, Time.unscaledTime)) Say(TrashNagTrigger.LeftAlone);
        }
    }
}

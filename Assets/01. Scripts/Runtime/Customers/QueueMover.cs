using System;
using System.Collections.Generic;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.Customers
{
    /// <summary>
    /// 줄 하나를 실제로 걷게 합니다: 줄 끝으로 걸어가기 · 칸 도착 · 앞사람이 빠지면 한 칸씩 당기기.
    /// 칸 순서 규칙은 <see cref="CustomerLine{T}"/>(순수, 테스트), 걷는 길은 부르는 쪽이 넘깁니다.
    /// CustomerDirector에서 떼어 냄 (큰_클래스_나누기_제안 2장). 계산대 줄과 구매 자리 대기 줄(11-19 손님 동선)이 같이 씁니다.
    ///
    /// 규칙 (11-18 기기 테스트: 손님이 겹쳐 섬):
    /// - 떠나는 손님은 <see cref="Leave"/>로 걸어 나가기 시작할 때까지 자기 칸을 차지합니다.
    /// - 줄로 걸어오는 중(InLine = false)인 손님은 줄이 당겨져도 길을 바꾸지 않고, 도착한 뒤 줄을 따라 지금 칸으로 갑니다.
    /// - 선착순 (12-03 저녁): 칸은 Join 순서대로 바로 잡되, 앞 칸 손님이 모두 줄에 닿을 때까지 그 자리에서 기다렸다 걸어 들어갑니다.
    ///   기다리는 동안 beforeWalk(예: 구매 자리 비우기)도 미룹니다.
    /// </summary>
    public sealed class QueueMover
    {
        readonly CustomerLine<CustomerAgent> line = new CustomerLine<CustomerAgent>();
        readonly CustomerState state;
        readonly Func<int, Pose> slotPose;
        readonly Action<CustomerAgent> arrivedAtFront;
        // 칸은 잡았지만 앞사람이 아직 걸어오는 중이라 출발을 미룬 손님 → (길, 출발 직전에 할 일)
        readonly Dictionary<CustomerAgent, (Func<Vector3, Vector3[]> path, Action before)> held =
            new Dictionary<CustomerAgent, (Func<Vector3, Vector3[]>, Action)>();

        /// <param name="state">이 줄에 선 손님의 상태 (다른 상태가 되면 도착 처리를 하지 않음)</param>
        /// <param name="slotPose">칸 번호 → 서는 자리 · 방향</param>
        /// <param name="arrivedAtFront">맨 앞 칸에 도착했을 때</param>
        public QueueMover(CustomerState state, Func<int, Pose> slotPose, Action<CustomerAgent> arrivedAtFront)
        {
            this.state = state;
            this.slotPose = slotPose;
            this.arrivedAtFront = arrivedAtFront;
        }

        public int Count => line.Count;
        public IReadOnlyList<CustomerAgent> Members => line.Members;
        public bool IsFront(CustomerAgent agent) => line.IsFront(agent);
        public CustomerAgent Front => line.Count > 0 ? line.Members[0] : null;

        /// <summary>줄 끝 칸을 잡습니다. pathTo(칸 자리) = 지금 자리에서 그곳까지의 길 (마지막 점이 칸).
        /// 앞 칸 손님이 모두 줄에 닿았으면 바로, 아니면 닿은 뒤에 beforeWalk를 부르고 걸어 들어갑니다.</summary>
        public void Join(CustomerAgent agent, Func<Vector3, Vector3[]> pathTo, Action beforeWalk = null)
        {
            agent.State = state;
            agent.InLine = false;
            line.Join(agent);
            held[agent] = (pathTo, beforeWalk);
            ReleaseHeld();
        }

        /// <summary>칸은 잡았지만 아직 출발하지 않았는가 (앞사람이 줄에 닿기를 기다림)</summary>
        public bool IsHeld(CustomerAgent agent) => held.ContainsKey(agent);

        // 앞 칸이 모두 찬 손님부터 출발 (앞에서부터 순서대로)
        void ReleaseHeld()
        {
            for (int i = 0; i < line.Count; i++)
            {
                CustomerAgent a = line.Members[i];
                if (!held.TryGetValue(a, out var h)) continue;
                if (!line.AheadArrived(a, Settled)) return;
                held.Remove(a);
                h.before?.Invoke();
                Pose p = slotPose(i);
                a.WalkPath(h.path(p.position), p.rotation, () => Arrive(a));
            }
        }

        // 줄에 닿았거나, 이 줄을 기다리는 상태가 아니면(도둑 쫓기 등) 뒷사람을 막지 않음
        bool Settled(CustomerAgent a) => a == null || a.State != state || (a.InLine && !held.ContainsKey(a));

        /// <summary>줄에서 빠져 걸어 나가기 시작: 칸이 비므로 뒤 손님을 당깁니다. 빠지기 전 칸 번호(없었으면 -1).</summary>
        public int Leave(CustomerAgent agent)
        {
            held.Remove(agent);
            int index = line.Leave(agent);
            if (index >= 0) Shift();
            ReleaseHeld();
            return index;
        }

        /// <summary>당기지 않고 장부에서만 지움 (이미 떠난 손님 정리).</summary>
        public void Forget(CustomerAgent agent)
        {
            held.Remove(agent);
            line.Leave(agent);
            ReleaseHeld();
        }

        public void Clear()
        {
            held.Clear();
            line.Clear();
        }

        // 칸에 도착: 그새 줄이 당겨졌으면 줄을 따라 지금 칸으로, 맨 앞이면 알림
        void Arrive(CustomerAgent agent)
        {
            if (agent.State != state) return;
            agent.InLine = true;
            int index = line.SlotOf(agent);
            if (index < 0) return;
            ReleaseHeld();
            Pose p = slotPose(index);
            Vector3 flat = agent.transform.position - p.position;
            flat.y = 0f;
            if (flat.magnitude > 0.05f) { agent.WalkTo(p.position, p.rotation, () => Arrive(agent)); return; }
            if (index == 0) arrivedAtFront?.Invoke(agent);
        }

        // 이미 줄에 선 손님은 한 칸씩 앞으로. 걸어오는 중인 손님은 도착한 뒤 Arrive가 맞춤
        void Shift()
        {
            for (int i = 0; i < line.Count; i++)
            {
                CustomerAgent a = line.Members[i];
                if (a.State != state || !a.InLine || held.ContainsKey(a)) continue;
                Pose p = slotPose(i);
                a.WalkTo(p.position, p.rotation, () => Arrive(a));
            }
        }
    }
}

using System;
using CardShop.Cards;
using Core.Pure.Events;
using UnityEngine;

namespace CardShop.Logic
{
    /// <summary>도둑 상태 (카드도둑_설계). 침입 → 절도 → 빗자루 피격 / 도주</summary>
    public enum ThiefState
    {
        None,     // 매장에 없음 (풀에서 쉬는 중)
        Approach, // 침입: 훔칠 자리로 걸어감
        Linger,   // 훔칠 자리에서 머뭇
        Taunt,    // 팩을 집고 약 올림 (절도)
        Flee,     // 통로 · 문 · 인도로 달아남
        Hit,      // 빗자루에 맞아 휘청
        RunOff,   // 맞았거나 놓쳐서 화면 밖으로 사라지는 중 (더 맞지 않음)
    }

    /// <summary>
    /// 도둑 한 명의 흐름 (순수 C#, Step3_AiCleaningTests). 상태 · 타이머는 <see cref="UnitFsm{TState}"/>(프레임워크 StateMachine),
    /// 결과(절도 · 잡힘 · 도주)는 이벤트 버스로 <see cref="ThiefEvent"/>를, 맞은 소리는 <see cref="SoundRequested"/>를 올립니다.
    /// 걷기 · 말풍선 · 팩 옮기기 같은 보이는 일은 ThiefDirector가 상태 알림(Machine.Entered)과 콜백으로 합니다.
    /// </summary>
    public sealed class ThiefFsm
    {
        readonly UnitFsm<ThiefState> fsm = new UnitFsm<ThiefState>(ThiefState.None, CanChange);
        readonly EventBus bus;

        public ThiefFsm(EventBus bus) => this.bus = bus;

        public ThiefState State => fsm.State;
        public UnitFsm<ThiefState> Machine => fsm;
        /// <summary>빗자루에 맞을 수 있는 상태 (걸어 들어오는 중 · 이미 맞음 · 사라지는 중은 아님)</summary>
        public bool CanBeHit => State == ThiefState.Linger || State == ThiefState.Taunt || State == ThiefState.Flee;
        public bool IsActive => State != ThiefState.None;

        /// <summary>전이표</summary>
        public static bool CanChange(ThiefState from, ThiefState to) => from switch
        {
            ThiefState.None => to == ThiefState.Approach,
            ThiefState.Approach => to == ThiefState.Linger,
            ThiefState.Linger => to == ThiefState.Taunt || to == ThiefState.Hit,
            ThiefState.Taunt => to == ThiefState.Flee || to == ThiefState.Hit,
            ThiefState.Flee => to == ThiefState.RunOff || to == ThiefState.Hit,
            ThiefState.Hit => to == ThiefState.RunOff,
            _ => false, // RunOff → None만 (Despawn)
        };

        /// <summary>등장 (없음 → 침입)</summary>
        public bool Spawn() => fsm.TryChange(ThiefState.Approach);

        /// <summary>훔칠 자리에 도착: lingerSeconds 머뭇 뒤 trySteal (그 사이 맞으면 취소)</summary>
        public bool Arrive(float lingerSeconds, Action trySteal)
        {
            if (!fsm.TryChange(ThiefState.Linger)) return false;
            fsm.Wait(lingerSeconds, trySteal);
            return true;
        }

        /// <summary>팩을 집음: 절도 이벤트, tauntSeconds 약 올린 뒤 flee (그 사이 맞으면 취소)</summary>
        public bool Steal(float tauntSeconds, Action flee)
        {
            if (!fsm.TryChange(ThiefState.Taunt)) return false;
            bus?.Publish(new ThiefEvent(ThiefOutcome.Stole, true));
            fsm.Wait(tauntSeconds, flee);
            return true;
        }

        public bool Flee() => fsm.TryChange(ThiefState.Flee);

        /// <summary>인도 끝까지 달아남: 도주 이벤트</summary>
        public bool Escape()
        {
            if (State != ThiefState.Flee || !fsm.TryChange(ThiefState.RunOff)) return false;
            bus?.Publish(new ThiefEvent(ThiefOutcome.Escaped, true));
            return true;
        }

        /// <summary>
        /// 빗자루에 맞음: 잡힘 이벤트 + 맞은 소리 요청(빗자루 · 잡힘 · 아야), stunSeconds 휘청한 뒤 runOff.
        /// 맞을 수 없는 상태면 아무것도 안 하고 false (같은 휘두르기로 두 번 맞지 않음).
        /// </summary>
        /// <param name="at">도둑 발 자리</param>
        public bool Hit(bool hadPack, Vector3 at, bool female, float stunSeconds, Action runOff)
        {
            if (!CanBeHit || !fsm.TryChange(ThiefState.Hit)) return false;
            bus?.Publish(new ThiefEvent(ThiefOutcome.Caught, hadPack));
            if (bus != null)
            {
                bus.Publish(new SoundRequested(SoundId.BroomHit, at + Vector3.up));
                bus.Publish(new SoundRequested(SoundId.ThiefCaught, at));
                bus.Publish(new SoundRequested(female ? SoundId.ThiefHurtFemale : SoundId.ThiefHurtMale, at + Vector3.up * 1.5f)); // 도둑은 "아야" (환호는 손님 쪽, 11-20 G6)
            }
            fsm.Wait(stunSeconds, () =>
            {
                if (fsm.TryChange(ThiefState.RunOff)) runOff?.Invoke();
            });
            return true;
        }

        /// <summary>화면 밖으로 사라짐 · 영업 끝: 어느 상태에서든 없음으로 (타이머도 지움)</summary>
        public void Despawn() => fsm.Despawn();

        /// <summary>타이머 (일시정지 중에는 부르지 않음)</summary>
        public void Tick(float deltaTime) => fsm.Tick(deltaTime);
    }
}

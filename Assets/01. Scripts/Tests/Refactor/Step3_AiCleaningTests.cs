using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Customers;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using CardShop.Presentation;
using Core.Pure.Events;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CardShop.Tests.Refactor
{
    /// <summary>
    /// 리팩토링 Step 3: 손님 · 도둑 FSM(전이표 · 들어감/나옴 한 번 · 상태 타이머), 재질별 쓰레기 풀(KeyedPool),
    /// 얼룩 문지르기 문턱(ScrubProgress + PC 문지르기 동작), 빗자루 쿨다운 · 대상 거르기(BroomHitCheck),
    /// 중앙 오디오(SoundRequested · SoundRelay). 시간은 손으로 넣는 dt(1/32 단위), 랜덤은 쓰지 않습니다.
    /// </summary>
    public class Step3_AiCleaningTests
    {
        const float Dt = 1f / 32f;
        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        static UnitFsm<CustomerState> CustomerMachine() => new UnitFsm<CustomerState>(CustomerState.Gone, CustomerFsm.CanChange);

        static void Run(System.Action<float> tick, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) tick(Dt);
        }

        // ------------------------------------------------------------------ 손님 FSM

        [Test]
        public void Customer_PurchaseFlow_FollowsTransitionTable()
        {
            var fsm = CustomerMachine();
            Assert.IsTrue(fsm.IsGone);
            foreach (CustomerState s in new[]
                     {
                         CustomerState.Enter, CustomerState.BrowseWait, CustomerState.Enter, CustomerState.Browse,
                         CustomerState.Queue, CustomerState.Paid, CustomerState.Leave, CustomerState.Gone,
                     })
            {
                Assert.IsTrue(fsm.TryChange(s), $"→ {s}");
                Assert.AreEqual(s, fsm.State);
            }
        }

        [Test]
        public void Customer_AngryFlow_LeavesThroughAngry()
        {
            var fsm = CustomerMachine();
            fsm.TryChange(CustomerState.Enter);
            fsm.TryChange(CustomerState.Browse);
            fsm.TryChange(CustomerState.Queue);
            Assert.IsTrue(fsm.TryChange(CustomerState.Angry));
            Assert.IsTrue(fsm.State.IsLeaving());
            Assert.IsFalse(fsm.TryChange(CustomerState.Paid), "화낸 손님은 결제하지 않음");
            Assert.IsTrue(fsm.TryChange(CustomerState.Leave));
        }

        [TestCase(CustomerState.Gone, CustomerState.Queue)]
        [TestCase(CustomerState.Enter, CustomerState.Queue)]
        [TestCase(CustomerState.Browse, CustomerState.Paid)]
        [TestCase(CustomerState.Paid, CustomerState.Queue)]
        [TestCase(CustomerState.Leave, CustomerState.Enter)]
        public void Customer_IllegalTransition_IsRefusedAndStateKept(CustomerState from, CustomerState to)
        {
            Assert.IsFalse(CustomerFsm.CanChange(from, to));
        }

        [Test]
        public void Customer_IllegalTryChange_KeepsStateAndTimer()
        {
            var fsm = CustomerMachine();
            fsm.TryChange(CustomerState.Enter);
            fsm.TryChange(CustomerState.Browse);
            int fired = 0;
            fsm.Wait(1f, () => fired++);
            Assert.IsFalse(fsm.TryChange(CustomerState.Paid));
            Assert.AreEqual(CustomerState.Browse, fsm.State);
            Run(fsm.Tick, 1.1f);
            Assert.AreEqual(1, fired, "거절된 전이는 타이머를 지우지 않음");
        }

        [Test]
        public void Fsm_EnterExit_CalledExactlyOncePerChange()
        {
            var fsm = CustomerMachine();
            var entered = new Dictionary<CustomerState, int>();
            var exited = new Dictionary<CustomerState, int>();
            fsm.Entered += s => entered[s] = entered.TryGetValue(s, out int n) ? n + 1 : 1;
            fsm.Exited += s => exited[s] = exited.TryGetValue(s, out int n) ? n + 1 : 1;

            fsm.TryChange(CustomerState.Enter);
            fsm.TryChange(CustomerState.Enter); // 같은 상태: 아무 일 없음
            fsm.TryChange(CustomerState.Browse);
            fsm.TryChange(CustomerState.Queue);
            fsm.TryChange(CustomerState.Paid);
            fsm.Despawn();

            foreach (CustomerState s in new[] { CustomerState.Enter, CustomerState.Browse, CustomerState.Queue, CustomerState.Paid })
            {
                Assert.AreEqual(1, entered[s], $"{s} 들어감");
                Assert.AreEqual(1, exited[s], $"{s} 나옴");
            }
            Assert.AreEqual(1, entered[CustomerState.Gone]);
        }

        [Test]
        public void Fsm_Timer_FiresOnceAfterSeconds()
        {
            var fsm = CustomerMachine();
            fsm.TryChange(CustomerState.Enter);
            fsm.TryChange(CustomerState.Browse);
            int fired = 0;
            fsm.Wait(1f, () => fired++);
            Run(fsm.Tick, 0.5f);
            Assert.AreEqual(0, fired);
            Run(fsm.Tick, 0.75f);
            Assert.AreEqual(1, fired);
            Run(fsm.Tick, 2f);
            Assert.AreEqual(1, fired, "끝난 타이머는 한 번만");
            Assert.IsFalse(fsm.IsWaiting);
        }

        [Test]
        public void Fsm_Timer_IsCancelledByStateChange()
        {
            var fsm = CustomerMachine();
            fsm.TryChange(CustomerState.Enter);
            fsm.TryChange(CustomerState.Browse);
            int fired = 0;
            fsm.Wait(1f, () => fired++);
            fsm.TryChange(CustomerState.Queue);
            Run(fsm.Tick, 3f);
            Assert.AreEqual(0, fired);
        }

        [Test]
        public void Fsm_LeftoverTimer_DoesNotFireOnReusedBody()
        {
            var fsm = CustomerMachine();
            fsm.TryChange(CustomerState.Enter);
            fsm.TryChange(CustomerState.Browse);
            fsm.Wait(1f, () => fsm.TryChange(CustomerState.Queue)); // 지난 손님의 "구경 끝 → 줄 서기"
            fsm.Despawn();                                          // 풀로 돌아감
            fsm.TryChange(CustomerState.Enter);                    // 다음 손님으로 다시 꺼냄
            Run(fsm.Tick, 3f);
            Assert.AreEqual(CustomerState.Enter, fsm.State, "남은 타이머로 잘못 전이되지 않음");
        }

        [Test]
        public void CustomerAgent_ResetForPool_ClearsStateTimerAndQueueRecord()
        {
            var go = new GameObject("Customer");
            made.Add(go);
            var agent = go.AddComponent<CustomerAgent>();
            agent.State = CustomerState.Enter;
            agent.State = CustomerState.Browse;
            agent.State = CustomerState.Queue;
            agent.QueueSeconds = 12f;
            agent.InLine = agent.SaidWaiting = true;
            int fired = 0;
            agent.Wait(0.5f, () => fired++);

            agent.ResetForPool();
            agent.Fsm.Tick(1f);

            Assert.AreEqual(CustomerState.Gone, agent.State);
            Assert.AreEqual(0, fired);
            Assert.AreEqual(0f, agent.QueueSeconds);
            Assert.IsFalse(agent.InLine || agent.SaidWaiting || agent.SaidImpatient);
            Assert.AreEqual(-1, agent.BrowseSlot);
        }

        // ------------------------------------------------------------------ 도둑 FSM

        sealed class BusLog
        {
            public readonly List<ThiefEvent> Thief = new List<ThiefEvent>();
            public readonly List<SoundRequested> Sounds = new List<SoundRequested>();
            public readonly List<CleanupCompleted> Cleanups = new List<CleanupCompleted>();

            public BusLog(EventBus bus)
            {
                bus.Subscribe<ThiefEvent>(Thief.Add);
                bus.Subscribe<SoundRequested>(Sounds.Add);
                bus.Subscribe<CleanupCompleted>(Cleanups.Add);
            }
        }

        [Test]
        public void Thief_StealThenEscape_PublishesStoleAndEscaped()
        {
            var bus = new EventBus();
            var log = new BusLog(bus);
            var thief = new ThiefFsm(bus);

            Assert.IsTrue(thief.Spawn());
            Assert.IsFalse(thief.CanBeHit, "걸어 들어오는 중에는 맞지 않음");
            Assert.IsTrue(thief.Arrive(1f, () => thief.Steal(2f, () => thief.Flee())));
            Run(thief.Tick, 1.1f);
            Assert.AreEqual(ThiefState.Taunt, thief.State);
            Run(thief.Tick, 2.1f);
            Assert.AreEqual(ThiefState.Flee, thief.State);
            Assert.IsTrue(thief.Escape());
            Assert.AreEqual(ThiefState.RunOff, thief.State);
            Assert.IsFalse(thief.CanBeHit);
            thief.Despawn();
            Assert.AreEqual(ThiefState.None, thief.State);

            CollectionAssert.AreEqual(new[] { ThiefOutcome.Stole, ThiefOutcome.Escaped }, log.Thief.ConvertAll(e => e.Outcome));
        }

        [Test]
        public void Thief_HitWhileLingering_CancelsStealAndRunsOffAfterStun()
        {
            var bus = new EventBus();
            var log = new BusLog(bus);
            var thief = new ThiefFsm(bus);
            bool stole = false;
            int ranOff = 0;
            thief.Spawn();
            thief.Arrive(1f, () => stole = true);

            Assert.IsTrue(thief.Hit(false, Vector3.zero, false, 0.5f, () => ranOff++));
            Assert.AreEqual(ThiefState.Hit, thief.State);
            Run(thief.Tick, 2f);

            Assert.IsFalse(stole, "맞으면 머뭇 타이머(훔치기)는 취소");
            Assert.AreEqual(1, ranOff);
            Assert.AreEqual(ThiefState.RunOff, thief.State);
            Assert.AreEqual(1, log.Thief.Count);
            Assert.AreEqual(ThiefOutcome.Caught, log.Thief[0].Outcome);
            Assert.IsFalse(log.Thief[0].HadPack);
        }

        [Test]
        public void Thief_CannotBeHitTwice_OrAfterRunningOff()
        {
            var bus = new EventBus();
            var log = new BusLog(bus);
            var thief = new ThiefFsm(bus);
            thief.Spawn();
            Assert.IsFalse(thief.Hit(true, Vector3.zero, false, 0.5f, null), "침입 중");
            thief.Arrive(5f, () => { });
            Assert.IsTrue(thief.Hit(true, Vector3.zero, false, 0.5f, null));
            Assert.IsFalse(thief.Hit(true, Vector3.zero, false, 0.5f, null), "이미 맞음");
            Run(thief.Tick, 1f);
            Assert.IsFalse(thief.Hit(true, Vector3.zero, false, 0.5f, null), "사라지는 중");
            Assert.AreEqual(1, log.Thief.Count);
        }

        [Test]
        public void Thief_DespawnDuringTaunt_LeftoverFleeTimerDoesNothing()
        {
            var thief = new ThiefFsm(new EventBus());
            int fled = 0;
            thief.Spawn();
            thief.Arrive(0f, () => { });
            Run(thief.Tick, Dt);
            thief.Steal(1f, () => fled++);
            thief.Despawn();
            thief.Spawn(); // 다음 도둑
            Run(thief.Tick, 3f);
            Assert.AreEqual(0, fled);
            Assert.AreEqual(ThiefState.Approach, thief.State);
        }

        [Test]
        public void Thief_Hit_RequestsHitSoundsThroughBus()
        {
            var bus = new EventBus();
            var log = new BusLog(bus);
            var thief = new ThiefFsm(bus);
            thief.Spawn();
            thief.Arrive(5f, () => { });
            thief.Hit(true, new Vector3(1f, 0f, 2f), true, 0.5f, null);

            CollectionAssert.AreEqual(new[] { SoundId.BroomHit, SoundId.ThiefCaught, SoundId.ThiefHurtFemale },
                log.Sounds.ConvertAll(s => s.Id));
            Assert.AreEqual(new Vector3(1f, 1f, 2f), log.Sounds[0].Position, "빗자루 소리는 몸 가운데");
        }

        [Test]
        public void Thief_TransitionTable()
        {
            Assert.IsTrue(ThiefFsm.CanChange(ThiefState.Flee, ThiefState.Hit));
            Assert.IsTrue(ThiefFsm.CanChange(ThiefState.Hit, ThiefState.RunOff));
            Assert.IsFalse(ThiefFsm.CanChange(ThiefState.Approach, ThiefState.Taunt), "머뭇 없이 훔치지 않음");
            Assert.IsFalse(ThiefFsm.CanChange(ThiefState.Hit, ThiefState.Flee));
            Assert.IsFalse(ThiefFsm.CanChange(ThiefState.RunOff, ThiefState.Hit));
        }

        // ------------------------------------------------------------------ 재질별 쓰레기 풀

        sealed class Trash
        {
            public readonly GrabKind Kind;
            public bool Active;
            public Trash(GrabKind kind) => Kind = kind;
        }

        static KeyedPool<GrabKind, Trash> TrashPool() =>
            new KeyedPool<GrabKind, Trash>(k => new Trash(k), t => t.Active = true, t => t.Active = false);

        [Test]
        public void TrashPool_TakeAndReturn_ReusesSameMaterial()
        {
            var pool = TrashPool();
            Trash paper = pool.Take(GrabKind.TrashPaper);
            Assert.AreEqual(GrabKind.TrashPaper, paper.Kind);
            Assert.IsTrue(paper.Active);
            Assert.IsTrue(pool.Return(paper));
            Assert.IsFalse(paper.Active);
            Assert.AreEqual(1, pool.IdleCount(GrabKind.TrashPaper));

            Trash can = pool.Take(GrabKind.Trash);
            Assert.AreNotSame(paper, can, "깡통을 달라는데 쉬는 종이를 주지 않음");
            Assert.AreSame(paper, pool.Take(GrabKind.TrashPaper), "종이는 쉬던 종이를 다시 씀");
            Assert.AreEqual(2, pool.CreatedCount);
            Assert.AreEqual(2, pool.ActiveCount);
        }

        [Test]
        public void TrashPool_DoubleOrForeignReturn_IsIgnored()
        {
            var pool = TrashPool();
            Trash paper = pool.Take(GrabKind.TrashPaper);
            Assert.IsTrue(pool.Return(paper));
            Assert.IsFalse(pool.Return(paper), "두 번 반납");
            Assert.IsFalse(pool.Return(new Trash(GrabKind.Trash)), "이 풀 것이 아님");
            Assert.IsFalse(pool.Return(null));
            Assert.AreEqual(1, pool.IdleCount(GrabKind.TrashPaper));
        }

        [Test]
        public void TrashPaper_MaterialSounds_KeepSoundIdNumbers()
        {
            Assert.AreEqual(91, (int)SoundId.TrashPickPaper);
            Assert.AreEqual(92, (int)SoundId.TrashFallPaper);
            Assert.AreEqual(93, (int)SoundId.TrashDropPaper);
            GrabKind paper = GrabSoundRules.TrashKind("Trash_Paper(Clone)");
            Assert.AreEqual(GrabKind.TrashPaper, paper);
            Assert.AreEqual(SoundId.TrashDropPaper, GrabSoundRules.DropSound(paper));
            Assert.AreEqual(SoundId.TrashFallPaper, GrabSoundRules.FallSound(paper));
            Assert.AreEqual(SoundId.TrashDrop, GrabSoundRules.DropSound(GrabSoundRules.TrashKind("Trash_Can(Clone)")));
        }

        // ------------------------------------------------------------------ 얼룩 문지르기 (PcMopPose · PcMopSwing)

        [Test]
        public void Scrub_ReachesThresholdOnce_PublishesCleanupAndSound()
        {
            var bus = new EventBus();
            var log = new BusLog(bus);
            var progress = new ScrubProgress(1.2f, bus);
            int completed = 0;
            progress.Completed += () => completed++;

            Assert.IsFalse(progress.Add(0.6f, Vector3.zero));
            Assert.AreEqual(0.5f, progress.Remaining, 1e-4f);
            Assert.AreEqual(0, log.Cleanups.Count, "문턱 전에는 알림 없음");
            Assert.IsTrue(progress.Add(0.7f, new Vector3(2f, 0f, 1f)));
            Assert.IsFalse(progress.Add(1f, Vector3.zero), "다 지운 뒤에는 다시 완료하지 않음");

            Assert.AreEqual(1, completed);
            Assert.AreEqual(1, log.Cleanups.Count);
            Assert.AreEqual(CleanupKinds.FloorStain, log.Cleanups[0].Kind);
            Assert.AreEqual(1, log.Sounds.Count);
            Assert.AreEqual(SoundId.StainClean, log.Sounds[0].Id);
            Assert.AreEqual(new Vector3(2f, 0f, 1f), log.Sounds[0].Position);
        }

        [Test]
        public void Scrub_PcScrubMotionOverStain_CompletesWithinFewSeconds()
        {
            // PC 문지르기: 조준점(얼룩 가운데) 위에서 머리가 앞뒤로 ±ScrubAmp, 초당 ScrubHz번 (PcMopSwing.ScrubOffset)
            var bus = new EventBus();
            var log = new BusLog(bus);
            var progress = new ScrubProgress(1.2f, bus);
            Vector3 stain = new Vector3(0.5f, 0f, 1.5f);
            Vector3 aim = stain + Vector3.up * PcMopPose.Above;
            Vector3 last = aim;
            float seconds = 0f;
            while (!progress.IsDone && seconds < 10f)
            {
                seconds += Dt;
                Vector3 head = aim + PcMopSwing.ScrubOffset(seconds, Vector3.forward);
                progress.Add(StainRules.Scrubbed(last, head, Dt, stain, 0.25f, 0f), stain);
                last = head;
            }
            Assert.IsTrue(progress.IsDone);
            Assert.Less(seconds, 5f, "PC 문지르기로 몇 초 안에 지워짐");
            Assert.AreEqual(1, log.Cleanups.Count);
        }

        [Test]
        public void Scrub_HeadFarFromStain_DoesNotProgress()
        {
            var progress = new ScrubProgress(1.2f);
            Vector3 stain = Vector3.zero;
            Vector3 last = new Vector3(3f, 0.02f, 0f);
            for (float t = Dt; t < 2f; t += Dt)
            {
                Vector3 head = new Vector3(3f, 0.02f, 0f) + PcMopSwing.ScrubOffset(t, Vector3.forward);
                progress.Add(StainRules.Scrubbed(last, head, Dt, stain, 0.25f, 0f), stain);
                last = head;
            }
            Assert.AreEqual(1f, progress.Remaining);
        }

        // ------------------------------------------------------------------ 빗자루 판정

        [Test]
        public void Broom_HitStartsCooldown_ThenHitsAgainAfterIt()
        {
            var check = new BroomHitCheck(0.5f);
            Vector3 head = new Vector3(0.1f, 1f, 0f);
            Assert.IsTrue(Hit(check, head));
            Assert.IsTrue(check.CoolingDown);
            Assert.IsFalse(Hit(check, head), "쿨다운 중");
            check.Tick(0.25f);
            Assert.IsFalse(Hit(check, head));
            check.Tick(0.25f);
            Assert.IsTrue(Hit(check, head), "쿨다운이 끝나면 다시");
        }

        [Test]
        public void Broom_FiltersTargetStateHoldSwingAndDistance()
        {
            var check = new BroomHitCheck(0.5f);
            Vector3 head = new Vector3(0.1f, 1f, 0f);
            Assert.IsFalse(Hit(check, head, hittable: false), "맞을 수 없는 대상");
            Assert.IsFalse(Hit(check, head, held: false), "쥐지 않은 빗자루");
            Assert.IsFalse(Hit(check, head, swing: false), "PC: 휘두르지 않음");
            Assert.IsFalse(Hit(check, new Vector3(5f, 1f, 0f)), "먼 곳");
            Assert.IsFalse(Hit(check, head, speed: 0.2f), "너무 느림 (ThiefRules.IsHit 문턱 그대로)");
            Assert.IsFalse(check.CoolingDown, "거른 판정은 쿨다운을 시작하지 않음");
            Assert.IsTrue(Hit(check, head));
        }

        [Test]
        public void Broom_InRange_MatchesThiefRulesSpec()
        {
            var check = new BroomHitCheck(0f);
            Vector3 feet = Vector3.zero;
            foreach (Vector3 head in new[] { new Vector3(0.3f, 1f, 0f), new Vector3(0.6f, 1f, 0f), new Vector3(0f, 2.5f, 0f), new Vector3(0f, -0.2f, 0f) })
                Assert.AreEqual(ThiefRules.IsHit(head, 3f, feet, 1.7f, 0.45f, 1f),
                    check.Check(true, true, true, head, 3f, feet, 1.7f, 0.45f, 1f), head.ToString());
        }

        static bool Hit(BroomHitCheck check, Vector3 head, bool hittable = true, bool held = true, bool swing = true, float speed = 3f) =>
            check.Check(hittable, held, swing, head, speed, Vector3.zero, 1.7f, 0.45f, 1f);

        // ------------------------------------------------------------------ 탐색 최적화 (이웃 거리 제한)

        [Test]
        public void Steering_NeighborBeyondReach_ChangesNothing()
        {
            float radius = 0.35f;
            float reach = CustomerAgent.NeighborReach(radius);
            Vector3 from = Vector3.zero, target = new Vector3(0f, 0f, 3f);
            var far = new List<SteeringNeighbor> { new SteeringNeighbor(new Vector3(0f, 0f, reach + 0.01f), Vector3.zero) };
            var none = new List<SteeringNeighbor>();
            Assert.AreEqual(CustomerSteering.Velocity(from, target, 1f, none, radius),
                CustomerSteering.Velocity(from, target, 1f, far, radius), "거리 제한으로 뺀 이웃은 피하기 결과에 영향이 없음");
            var near = new List<SteeringNeighbor> { new SteeringNeighbor(new Vector3(0f, 0f, reach - 0.2f), Vector3.zero) };
            Assert.AreNotEqual(CustomerSteering.Velocity(from, target, 1f, none, radius),
                CustomerSteering.Velocity(from, target, 1f, near, radius), "가까운 이웃은 그대로 피함");
        }

        // ------------------------------------------------------------------ 중앙 오디오

        [Test]
        public void SoundRelay_PlaysRequestsFromBus_NotDirectly()
        {
            var bus = new EventBus();
            var played = new List<SoundRequested>();
            var relay = new SoundRelay(bus, played.Add);

            Assert.IsTrue(SoundRequested.Publish(bus, new SoundRequested(SoundId.TrashDropPaper, Vector3.one, SoundId.TrashDrop)));
            Assert.AreEqual(1, played.Count);
            Assert.AreEqual(SoundId.TrashDropPaper, played[0].Id);
            Assert.AreEqual(SoundId.TrashDrop, played[0].Fallback, "종이 칸이 비면 깡통 칸 (BUG-041)");

            relay.Dispose();
            SoundRequested.Publish(bus, new SoundRequested(SoundId.StainClean, Vector3.zero));
            Assert.AreEqual(1, played.Count, "해제 뒤에는 받지 않음");
        }

        [Test]
        public void SoundRequested_WithoutBus_ReportsNotPublished()
        {
            Assert.IsFalse(SoundRequested.Publish(null, new SoundRequested(SoundId.BroomHit, Vector3.zero)));
            var r = new SoundRequested(SoundId.BroomHit, Vector3.zero, 3f, -1f);
            Assert.AreEqual(1f, r.Spatial);
            Assert.AreEqual(0f, r.Volume);
            Assert.AreEqual(SoundId.BroomHit, r.Fallback, "대신 낼 칸이 없으면 자기 칸");
        }
    }
}

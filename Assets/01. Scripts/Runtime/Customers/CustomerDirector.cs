using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Presentation;
using TMPro;
using UnityEngine;

namespace CardShop.Customers
{
    /// <summary>
    /// 영업 중 손님 흐름 (설계서 7-4, Q1 · Q2 · Q10 / 타이틀연출_손님_설계 3장).
    /// 등장 일정 → 문 안(입장 대사) → 진열대 구경(구매 자리 · 대기 줄) → 계산대 줄 → 계산(CheckoutCounter) 또는 인내 시간 초과 → 퇴장.
    /// 이 클래스는 순서 · 대사 · 이벤트만 맡고, 일은 부품이 합니다 (AI-005 · 큰_클래스_나누기_제안 2장):
    ///   <see cref="SpawnClock"/> 등장 시각 · <see cref="CustomerBodyFactory"/> 손님 몸 · <see cref="BrowseArea"/> 구매 자리 + 대기 줄 ·
    ///   <see cref="CheckoutLine"/> 계산대 줄(인내 시간 · 계산 · 떠나기) · <see cref="CustomerRoutes"/> 걷는 길 · CustomerLines 말풍선 대사.
    ///
    /// 손님 동선 (11-19 플레이 피드백, 사진 기준):
    /// - 진열대 뒤(창 쪽) 구매 자리 2칸에서 플레이어 쪽을 보고 구경. 자리가 차면 그 오른쪽으로 창을 따라 대기 줄.
    /// - 다 본 손님은 진열대 왼쪽 끝을 돌아 진열대 앞을 지나 계산대 줄 끝으로.
    /// - 입장 대사는 생성 즉시가 아니라 문 안에 들어왔을 때 (생성 지점은 벽 뒤라 말풍선이 보이지 않았음).
    /// 줄 규칙은 QueueMover 설명 참고 (떠나는 손님은 걸어 나가기 시작할 때까지 칸을 차지).
    /// </summary>
    public sealed class CustomerDirector : MonoBehaviour, ICustomerFloor
    {
        [SerializeField] GameFlow flow;
        [SerializeField] CustomerRoster roster;

        [Header("동선 (CustomerFloorBuilder가 배치)")]
        [Tooltip("매장 밖 등장 · 퇴장 지점")]
        [SerializeField] Transform outside;
        [Tooltip("출입문 바로 바깥. 손님은 직선으로 걸으므로 밖 → 이 지점 → 문 순서로 지나가야 벽을 뚫지 않음 (비우면 밖 → 문)")]
        [SerializeField] Transform doorOutside;
        [Tooltip("출입문. 들어오고 나갈 때 지나감")]
        [SerializeField] Transform door;
        [Tooltip("입장 통로가 꺾이는 곳 (카드 도둑 길). 비우면 문")]
        [SerializeField] Transform entryTurn;
        [Tooltip("진열대 옆 통로의 아래 끝 (카운터 앞 낮은 통로). x = 통로 x")]
        [SerializeField] Transform aisleLow;
        [Tooltip("결제한 손님이 줄을 가로지르지 않고 빠지는 카운터 오른쪽 지점")]
        [SerializeField] Transform counterExit;
        [Tooltip("진열대 뒤 구매 자리. forward = 진열대(플레이어) 쪽")]
        [SerializeField] Transform[] browseSpots;
        [Tooltip("구매 자리 대기 줄 (0번이 맨 앞). 비우면 ShopLayout.BrowseWaitPositions")]
        [SerializeField] Transform[] browseWaitSlots;
        [Tooltip("계산대 줄. 0번이 맨 앞(결제 자리), forward = 플레이어 쪽")]
        [SerializeField] Transform[] queueSlots;

        [Header("계산")]
        [Tooltip("장바구니 · 바코드 · 포스기 · 결제를 맡는 계산대")]
        [SerializeField] CheckoutCounter counter;

        [Header("말풍선")]
        [Tooltip("손님 대사 목록 (비우면 코드의 기본 문장)")]
        [SerializeField] CustomerLineSet lineSet;
        [SerializeField] TMP_FontAsset bubbleFont;

        [Header("연출 시간(초)")]
        [SerializeField] float reactionSeconds = 1.6f;
        [SerializeField] float angrySeconds = 1.8f;

        GameContext context;
        CustomerLines lines;
        CustomerBodyFactory bodies;
        BrowseArea browse;
        CheckoutLine checkout;
        readonly SpawnClock clock = new SpawnClock();
        readonly List<CustomerAgent> agents = new List<CustomerAgent>();

        // 일시정지 · 튜토리얼 정지 모두 손님 시간(등장 · 인내심 · 걷기)을 멈춤 (튜토리얼_설계 8-3)
        public bool IsPaused => flow != null && flow.IsTimeStopped;
        public bool HasCustomers => agents.Count > 0 || clock.HasPending;
        /// <summary>지금 매장 안팎에 있는 손님 (입구 종 등 연출이 읽기만 함)</summary>
        public IReadOnlyList<CustomerAgent> Agents => agents;
        /// <summary>출입문 지점 (입구 종이 문을 지나는지 판단할 때 사용)</summary>
        public Transform Door => door;

        /// <summary>손님이 걷는 통로 (도둑도 같은 통로를 씀)</summary>
        public CustomerRoutes Routes => new CustomerRoutes(
            outside.position,
            doorOutside != null ? doorOutside.position : door.position,
            door.position,
            entryTurn != null ? entryTurn.position : door.position,
            aisleLow != null ? aisleLow.position : door.position,
            counterExit != null ? counterExit.position : door.position);

        void Awake()
        {
            bodies = new CustomerBodyFactory(transform, () => outside, () => bubbleFont, () => IsPaused);
            browse = new BrowseArea(browseSpots.Length, SpotPose, WaitPose, () => Routes, StartBrowse);
            checkout = new CheckoutLine(SlotPose, counter, new CheckoutLine.Hooks
            {
                Context = () => context,
                LineSet = () => lineSet,
                Say = Say,
                Chance = Chance,
                LeavePath = LeavePath,
                Left = Remove,
                ReactionSeconds = () => reactionSeconds,
                AngrySeconds = () => angrySeconds,
            });
        }

        void OnEnable()
        {
            if (flow == null) return;
            context = flow.GetComponent<GameContext>();
            flow.Customers = this;
            if (context != null) context.Events.PhaseChanged += OnPhaseChanged;
        }

        void OnDisable()
        {
            if (flow != null && ReferenceEquals(flow.Customers, this)) flow.Customers = null;
            if (context != null) context.Events.PhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(GamePhaseId from, GamePhaseId to)
        {
            if (to == GamePhaseId.Business) BeginDay();
            else if (from == GamePhaseId.Business) { clock.Stop(); DismissAll(); }
        }

        void BeginDay()
        {
            DismissAll();
            clock.Start(null);
            if (!bodies.BeginDay(roster, context.Random))
            {
                Debug.LogWarning("[CustomerDirector] CustomerRoster가 비어 있어 손님이 오지 않습니다. Tools > CardShop > Customers > Build Customer Roster", this);
                return;
            }
            lines ??= new CustomerLines(lineSet != null ? lineSet.lines : null, context.Random, Dialogue.Table);

            CampaignConfig.DayEntry day = context.Campaign.GetDay(context.Session.Day);
            clock.Start(CustomerSchedule.Build(day, context.Campaign.spawnWindowRatio, context.Random, context.Campaign.Waves));
        }

        void Update()
        {
            if (IsPaused) return;
            float dt = Time.deltaTime;

            // 한 프레임에 여러 명 차례가 될 수 있음 (처음 한 번만 시간을 흘림)
            while (clock.Tick(dt))
            {
                dt = 0f;
                Spawn();
            }

            checkout.Tick(); // 인내 시간 대사 · 초과하면 화내고 떠남
        }

        // ------------------------------------------------------------------ 손님 흐름

        void Spawn()
        {
            CustomerAgent agent = bodies.Create("Customer");
            if (agent == null) return;
            agents.Add(agent);
            agent.State = CustomerState.Enter;
            agent.WalkPath(Routes.EnterToDoor(), null, () => ArriveAtDoor(agent));
        }

        // 문 안에 들어옴: 인사 + 입장 대사 (11-19 피드백: 생성 지점은 벽 뒤라 대사가 다 지나간 뒤에야 보였음) → 구매 자리 또는 대기 줄
        void ArriveAtDoor(CustomerAgent agent)
        {
            agent.Gesture(CustomerAnim.Wave);
            if (Chance(lineSet != null ? lineSet.enterChance : 0.5f)) Say(agent, CustomerMoment.Enter);
            browse.Enter(agent, context != null ? context.Random : null);
        }

        /// <summary>
        /// 손님 외형으로 손님이 아닌 인물(도둑)을 밖 지점에 만듭니다. 손님 목록 · 줄에는 들어가지 않으므로
        /// 다 쓰면 만든 쪽이 <see cref="ReleaseExtra"/>로 돌려줍니다. 오늘 손님 외형을 아직 못 정했으면(영업 전) null.
        /// </summary>
        public CustomerAgent SpawnExtra(string prefix) => bodies != null ? bodies.Create(prefix) : null;

        /// <summary>SpawnExtra로 꺼낸 몸을 풀로 돌려줌 (Step 3, 예전엔 Destroy)</summary>
        public void ReleaseExtra(CustomerAgent extra) => bodies?.Release(extra);

        /// <summary>
        /// 도둑을 잡음 (카드도둑_설계 2장 영웅 보너스): 줄 선 손님이 박수 치고 인내 시간을 bonusSeconds만큼 되돌려 받습니다.
        /// </summary>
        public void CheerThiefCaught(float bonusSeconds)
        {
            checkout.Cheer(bonusSeconds);
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (CustomerAgent a in agents)
            {
                if (a.State.IsLeaving() || a.Bubble == null) continue;
                sum += a.Bubble.transform.position;
                count++;
                if (Chance(0.6f)) a.Bubble.Say(Dialogue.Pick("shop", "Hero", HeroLines, context != null ? context.Random : null), 2.2f); // 대사 TSV (12-04)
            }
            // 환호 "후~"는 손님들 가운데에서 넓게 (11-20 G6: 도둑 자리에서 나니 도둑이 환호하는 것 같았음).
            // 11-21 S1: 첫 손님 한 명 자리에서 내니 그 손님이 남자면 여자 "ooh"를 내는 것처럼 들림 → 여러 명 가운데 · 공간감 낮게
            // Step 3: 소리는 중앙 오디오로 (SoundRequested → SoundRelay). 손님이 없으면 머리 쪽(공간감 0)
            Vector3 at = count > 0 ? sum / count : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            SoundRelay.Request(new SoundRequested(SoundId.ThiefCaughtCheer, at, count > 0 ? 0.4f : 0f));
        }

        ShopRemarks remarks;
        static readonly string[] HeroLines ={ "와, 멋있다!", "나이스!", "(짝짝짝)", "알바생 최고!", "잡았다!" };

        void StartBrowse(CustomerAgent agent)
        {
            agent.State = CustomerState.Browse;
            agent.Gesture(CustomerAnim.Question);
            // 가게 상태 이야기(빈 팩 선반 · 지저분한 바닥 · 인기 카드)가 있으면 반쯤은 그 말, 아니면 평소 구경 대사 (customer.tsv, 12-04)
            string remark = Chance(ShopRemarkRules.Chance) ? (remarks ??= new ShopRemarks(context)).Pick() : null;
            if (remark != null && agent.Bubble != null) agent.Bubble.Say(remark, lineSet != null ? lineSet.bubbleSeconds : 2.8f);
            else if (Chance(lineSet != null ? lineSet.browseChance : 0.6f)) Say(agent, CustomerMoment.Browse);
            agent.Wait(RandomIn(roster.browseSeconds), () => JoinQueue(agent));
        }

        // range.x ~ range.y 사이 균등 (x > y면 x)
        float RandomIn(Vector2 range) => range.x + (float)context.Random.NextDouble() * Mathf.Max(0f, range.y - range.x);

        bool Chance(float p) => context != null && context.Random.NextDouble() < p;

        // 구경을 마침: 계산대 줄 칸을 바로 잡고(선착순), 앞사람이 줄에 닿으면 구매 자리를 비우고(대기 손님이 들어옴) 걸어감.
        // 구매 대기 줄이 없으면 진열대 오른쪽으로 바로, 있으면 대기 줄을 피해 왼쪽으로 돌아감. 맨 앞 칸이면 결제 자리로 곧장
        void JoinQueue(CustomerAgent agent)
        {
            Vector3 from = default;
            bool shortcut = false, lineEmpty = false; // 출발할 때 정함 (예전 씬(통로 지점 없음)은 곧장)
            checkout.Join(agent, tail => aisleLow != null ? Routes.BrowseToQueue(from, tail, shortcut, lineEmpty) : new[] { tail },
                () => { from = agent.transform.position; shortcut = browse.Waiting == 0; lineEmpty = checkout.Members[0] == agent; browse.Release(agent); });
        }

        // 줄 칸 위치 · 방향. 준비된 칸보다 줄이 길면 마지막 두 칸 간격대로 이어서 섭니다.
        Pose SlotPose(int index) => LinePose(queueSlots, null, index);

        Pose SpotPose(int index) => new Pose(browseSpots[index].position, browseSpots[index].rotation);

        // 대기 줄은 앞사람(왼쪽, 진열대 쪽)을 보고 섬
        Pose WaitPose(int index) => LinePose(browseWaitSlots, ShopLayout.BrowseWaitPositions, index);

        static Pose LinePose(Transform[] slots, Vector3[] fallback, int index)
        {
            Vector3[] points;
            Quaternion rot;
            if (slots != null && slots.Length > 0)
            {
                points = new Vector3[slots.Length];
                for (int i = 0; i < points.Length; i++) points[i] = slots[i].position;
                rot = slots[Mathf.Min(index, slots.Length - 1)].rotation;
            }
            else
            {
                points = fallback;
                rot = Quaternion.LookRotation(Vector3.left);
            }
            Vector3 lastForward = rot * Vector3.forward;
            return new Pose(CustomerRoutes.SlotPosition(points, lastForward, index), rot);
        }

        // 계산대 줄에서 빠진 손님이 문 밖까지 걷는 길: 맨 앞(결제 자리)은 카운터 앞으로, 줄 중간은 줄 뒤 길로
        Vector3[] LeavePath(CustomerAgent agent, int index)
        {
            if (aisleLow == null || counterExit == null) return doorOutside != null
                ? new[] { door.position, doorOutside.position, outside.position }
                : new[] { door.position, outside.position }; // 예전 씬
            CustomerRoutes routes = Routes;
            return index == 0 && agent.InLine ? routes.LeaveFromCounter() : routes.LeaveFromQueue(agent.transform.position, queueSlots[0].position);
        }

        void Say(CustomerAgent agent, CustomerMoment moment, string cardName = null)
        {
            if (agent == null || agent.Bubble == null) return;
            lines ??= new CustomerLines(lineSet != null ? lineSet.lines : null, context != null ? context.Random : null, Dialogue.Table);
            agent.Bubble.Say(lines.Pick(moment, cardName), lineSet != null ? lineSet.bubbleSeconds : 2.8f);
            // 말풍선과 함께 짧은 목소리 (상황 · 성별 칸, 무작위 · 바로 전 클립은 피함) — 칸이 모두 비면 조용
            string played = Sfx.PlayFirst(CustomerVoices.Candidates(moment, agent.IsFemale), agent.Bubble.transform.position);
            // 11-21 피드백 S1: 남자가 여자 소리를 내면 logcat 이 줄로 모델을 찾아 로스터 성별을 고침
            if (Debug.isDebugBuild && played != null)
                Debug.Log($"[Voice] {agent.name} {(agent.IsFemale ? "여자" : "남자")} {moment} → {played}");
        }

        void Remove(CustomerAgent agent)
        {
            agents.Remove(agent);
            checkout.Forget(agent);
            bodies.Release(agent); // Step 3: 부수지 않고 외형별 풀로 (상태 · 타이머 · 걷던 길도 지움)
        }

        // ------------------------------------------------------------------ ICustomerFloor

        public void StopSpawning() => clock.Stop();

        /// <summary>디버그 치트: 영업 중이면 손님 한 명을 지금 바로 (일정표와 상관없이). 나왔으면 true.</summary>
        public bool DebugSpawnNow()
        {
            if (flow == null || flow.CurrentPhase != GamePhaseId.Business || !bodies.Ready) return false;
            int before = agents.Count;
            Spawn();
            return agents.Count > before;
        }

        public void DismissAll()
        {
            checkout.Clear();
            foreach (CustomerAgent a in agents) bodies?.Release(a);
            agents.Clear();
            browse.Clear();
        }
    }
}

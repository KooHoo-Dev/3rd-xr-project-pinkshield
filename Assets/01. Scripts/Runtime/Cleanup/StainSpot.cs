using CardShop.Cards;
using CardShop.Core;
using CardShop.Customers;
using CardShop.Logic;
using CardShop.Presentation;
using System.Collections.Generic;
using Core.Pure.Events;
using UnityEngine;

namespace CardShop.Cleanup
{
    /// <summary>
    /// 바닥 얼룩 (빌드피드백_11-19_FIX설계 F5, DEC-030). 대걸레(Broom + MopStation) 머리를 대고 문지르면 옅어지고 작아지다 사라집니다.
    /// 모양은 바닥에 눕힌 SpriteRenderer(코드로 만든 둥근 얼룩, WorldSign과 같은 방식) — URP 데칼은 Quest 부담 때문에 안 씀.
    /// 판정은 StainRules(순수, 테스트)가 하고, 이 클래스는 매 프레임 대걸레 머리를 넘겨주고 보이는 것만 바꿉니다.
    /// Step 3: 다 지웠는지(문턱) · 완료 이벤트 · 청소 소리 요청은 <see cref="ScrubProgress"/>(순수)가 이벤트 버스로 올림.
    /// </summary>
    public sealed class StainSpot : CleanupSpot
    {
        const float ScrubRequired = 1.2f;   // 다 지우는 데 문지를 거리 (m, 약 2초)
        const float FloorLift = 0.004f;     // 바닥과 겹쳐 깜빡이지 않게
        const float MinShrink = 0.6f;       // 거의 다 지웠을 때 크기 비율
        const float GlintPeriod = 3f;       // 반짝 간격 (초, 11-21 O2: 얼룩이 어디 있는지 잘 안 보임)
        const float GlintSeconds = 0.45f;
        const float GlintStrength = 0.45f;  // 흰빛 쪽으로 이만큼 밝아짐
        const float SlipPatienceSeconds = 3f; // 얼룩을 밟은 줄 손님 인내 시간 감소 (F6 ①)
        const float NearMargin = 0.3f;      // 머리가 반경 + 이만큼 밖이면 문지르기 계산을 안 함 (StainRules는 반경 밖을 0으로 봄)
        static readonly string[] SlipLines = { "으, 미끄러워!", "어머, 바닥이 왜 이래", "끈적끈적…" };
        static readonly Color[] Colors =
        {
            // 11-21 2차 F1: 커피 · 흙탕 · 탄산음료(어두운 갈색 · 회색)는 나무 바닥에서 잘 안 보임 → 쏟은 "슬라임 음료" 색
            new Color(1f, 0.35f, 0.7f, 0.85f),   // 분홍 슬라임
            new Color(0.45f, 0.95f, 0.3f, 0.85f), // 연두 슬라임
            new Color(0.3f, 0.8f, 1f, 0.85f),     // 하늘 슬라임
        };
        static Sprite blob;

        Broom mop;
        MopStation station;
        SpriteRenderer look;
        Color baseColor;
        ScrubProgress progress;
        float radius, glintPhase;
        float remaining => progress != null ? progress.Remaining : 1f;
        Vector3 lastHead;
        bool hasLast;

        /// <summary>밟았는지 볼 손님들 (CustomerDirector.Agents, CleanupDirector가 넣음). 없으면 밟기 없음</summary>
        public IReadOnlyList<CustomerAgent> Customers { get; set; }
        readonly HashSet<CustomerAgent> slipped = new HashSet<CustomerAgent>();

        /// <summary>일시정지 중이면 true (CleanupDirector가 넣음)</summary>
        public System.Func<bool> IsPaused { get; set; }

        // ---- 지금 바닥에 있는 얼룩 목록 (PC 대걸레 "문지르기" 조준, BUG-037). 켜질 때 넣고 꺼질 때 뺌:
        // 다 지우면 SetActive(false) → OnDisable, Discard는 Destroy → OnDisable이 먼저 불림. 같은 얼룩이 두 번 들어가지 않게 Contains로 막음
        static readonly List<StainSpot> live = new List<StainSpot>();

        void OnEnable() { if (!live.Contains(this)) live.Add(this); }
        void OnDisable() => live.Remove(this);

        /// <summary>point가 아직 남은 얼룩 위(반경 + margin 안)인가</summary>
        public static bool AnyNear(Vector3 point, float margin)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                StainSpot s = live[i];
                if (s == null) { live.RemoveAt(i); continue; } // 혹시 남은 파괴된 참조
                if (!s.IsDone && StainRules.IsNear(point, s.transform.position, s.radius, margin)) return true;
            }
            return false;
        }

        /// <summary>목록 개수 (테스트 · 진단)</summary>
        public static int LiveCount => live.Count;

        /// <summary>목록 비우기 (테스트 TearDown · 도메인 리로드를 끈 Play 시작)</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetLive() => live.Clear();

        /// <param name="bus">다 지웠을 때 CleanupCompleted · 청소 소리 요청을 올릴 곳 (GameContext.Bus). 없으면 소리를 바로 냄</param>
        public static StainSpot Create(Transform parent, Vector3 floorPos, float diameter, Broom mop, IRandomSource random, EventBus bus = null)
        {
            var go = new GameObject("FloorStain");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(floorPos + Vector3.up * FloorLift,
                Quaternion.Euler(90f, (float)random.NextDouble() * 360f, 0f)); // 눕힘: 스프라이트 앞면이 위
            go.transform.localScale = Vector3.one * diameter;
            var spot = go.AddComponent<StainSpot>();
            spot.mop = mop;
            spot.station = mop != null ? mop.GetComponent<MopStation>() : null;
            spot.radius = diameter * 0.5f;
            spot.progress = new ScrubProgress(ScrubRequired, bus);
            if (bus == null) spot.progress.Completed += () => SoundRelay.Request(SoundId.StainClean, spot.transform.position);
            spot.look = go.AddComponent<SpriteRenderer>();
            spot.look.sprite = Blob();
            spot.baseColor = Colors[random.Range(0, Colors.Length)];
            spot.look.color = spot.baseColor;
            spot.glintPhase = (float)random.NextDouble() * GlintPeriod; // 얼룩마다 반짝이는 때를 어긋나게
            return spot;
        }

        void Update()
        {
            if (!IsDone) Glint();
            if (!IsDone && (IsPaused == null || !IsPaused())) CheckSlips();
            if (IsDone || mop == null || !mop.IsHeld || (IsPaused != null && IsPaused())) { hasLast = false; return; }
            Vector3 head = mop.HeadPosition;
            float dt = Time.deltaTime;
            // Step 3: 대걸레 머리가 얼룩에서 먼 프레임(대부분)은 문지르기 계산을 건너뜀
            Vector3 c = transform.position;
            float dx = head.x - c.x, dz = head.z - c.z, near = radius + NearMargin;
            float scrubbed = hasLast && dx * dx + dz * dz <= near * near
                ? StainRules.Scrubbed(lastHead, head, dt, c, radius, c.y - FloorLift) : 0f;
            if (scrubbed > 0f) Scrub(scrubbed, (head - lastHead) / dt);
            lastHead = head;
            hasLast = true;
        }

        // 물기가 빛을 받은 것처럼 몇 초마다 한 번 밝아짐 (바닥 표시 · 화살표 없이 세상 속에서 찾게, DEC-033 원칙)
        void Glint()
        {
            float t = (Time.time + glintPhase) % GlintPeriod;
            float k = t < GlintSeconds ? Mathf.Sin(t / GlintSeconds * Mathf.PI) * GlintStrength : 0f;
            Color c = Color.Lerp(baseColor, new Color(1f, 1f, 1f, baseColor.a), k);
            c.a *= remaining;
            look.color = c;
        }

        // 얼룩 위를 지나는 손님(쏟고 나가는 손님은 빼고)은 한 번 "미끄러워!" + 줄에 서 있으면 인내 시간 −3초 (F6 ①)
        void CheckSlips()
        {
            if (Customers == null) return;
            // for: IReadOnlyList를 foreach하면 열거자가 박싱돼 얼룩마다 매 프레임 할당 (Step 3)
            for (int i = 0; i < Customers.Count; i++)
            {
                CustomerAgent a = Customers[i];
                if (a == null || a.State.IsLeaving() || slipped.Contains(a)) continue;
                Vector3 d = a.transform.position - transform.position;
                if (d.x * d.x + d.z * d.z > radius * radius) continue;
                slipped.Add(a);
                if (a.Bubble != null) a.Bubble.Say(Dialogue.Pick("shop", "Slip", SlipLines), 2f); // 대사 TSV (12-04)
                if (a.State == CustomerState.Queue) a.QueueSeconds += SlipPatienceSeconds;
            }
        }

        void Scrub(float scrubbed, Vector3 velocity)
        {
            bool cleaned = progress.Add(scrubbed, transform.position); // 다 지우면 청소 소리 요청 + CleanupCompleted (버스)
            Color c = baseColor;
            c.a *= remaining;
            look.color = c;
            transform.localScale = Vector3.one * (radius * 2f * Mathf.Lerp(MinShrink, 1f, remaining)); // 가장자리부터 작아짐
            if (station != null) station.Scrub(velocity);
            ScrubSound.Rub(transform.position); // 소리는 얼룩과 따로 (다 지워져 꺼져도 자연스럽게 줄어듦)
            if (!cleaned) return;

            gameObject.SetActive(false);
            Complete();
        }

        // 가운데가 진하고 가장자리가 울퉁불퉁 옅어지는 둥근 얼룩 (한 번만 만듦)
        static Sprite Blob()
        {
            if (blob != null) return blob;
            const int px = 64;
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[px * px];
            for (int y = 0; y < px; y++)
                for (int x = 0; x < px; x++)
                {
                    float dx = (x + 0.5f) / px * 2f - 1f, dy = (y + 0.5f) / px * 2f - 1f;
                    float angle = Mathf.Atan2(dy, dx);
                    float edge = 0.78f + 0.08f * Mathf.Sin(angle * 3f) + 0.05f * Mathf.Sin(angle * 7f + 1.3f); // 울퉁불퉁한 테두리
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / edge;
                    float a = Mathf.Clamp01((1f - d) * 6f) * Mathf.Lerp(1f, 0.75f, d);
                    pixels[y * px + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            blob = Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), px); // 1 유닛 = 지름 1m (크기는 localScale)
            return blob;
        }
    }
}

using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Interaction;
using CardShop.Logic;
using CardShop.Presentation;
using UnityEngine;

namespace CardShop.Tutorial
{
    /// <summary>
    /// 접힌 팩 발견 보상 (시연피드백 A3 · 튜토리얼_설계 5-2): 접힘 단서가 있는 팩을 손에 들고 눈앞 가까이(30cm)에서
    /// 1초 넘게 바라보면, 한 판에 한 번 사장님이 "영업비밀을 알아채버렸군…" 하고 혼잣말합니다.
    /// 단서가 "좋은 팩"이라는 사실은 직접 말하지 않습니다(확률 노출 금지). 뒤집힘 단서는 숨김 유지(9장 Q4)라 반응하지 않습니다.
    /// 안내가 아니라 발견 보상이라 튜토리얼을 꺼도 나옵니다. 씬이 열리면 스스로 생깁니다.
    /// PC (12-03 저녁): 시점 고정 대신 접힌 모서리에 포인터를 2초 올려 두기(<see cref="PcFoldHover"/>, 벗어나면 처음부터, 누르는 중엔 멈춤).
    /// PC (12-03 밤 고침): 판정은 손에 든 팩의 접힌 조각을 화면에 투영해 봄(물리 레이가 다른 콜라이더에 막혀 안 셌음).
    /// 대사는 월드 말풍선(눈앞 1.1m, 화면 절반을 덮는 팩 뒤) 대신 PC 자막 쪽 흰 말풍선(<see cref="UI.Hud.PcHud.TryAside"/>)으로.
    /// </summary>
    public sealed class FoldDiscoveryLine : MonoBehaviour
    {
        [Tooltip("눈에서 팩까지 이 거리 안이어야 '자세히 봄' (m)")]
        [SerializeField] float lookDistance = 0.45f; // 11-20 D2: 30cm · 25°는 오래 봐도 안 걸렸음
        [Tooltip("시선과 팩 방향의 각도가 이 안이어야 함 (도)")]
        [SerializeField] float lookAngle = 35f;
        [Tooltip("접힌 팩을 이만큼 들고만 있으면(자세히 안 봐도) 사장님이 살짝 귀띔 (초, 한 판에 한 번)")]
        [SerializeField] float nudgeSeconds = 4f;
        [SerializeField] string nudgeLine = "어? 그 팩… 윗부분이\n좀 다르게 생기지 않았어?";
        [Tooltip("이만큼 계속 바라보면 반응 (초)")]
        [SerializeField] float lookSeconds = 1f;
        [Tooltip("말풍선이 보이는 시간 (초)")]
        [SerializeField] float showSeconds = 4f;
        [SerializeField] string line = "그냥 알바생인 줄 알았는데,\n영업비밀을 알아채버렸군…";

        GameContext ctx;
        BossBubble bubble;
        readonly TutorialGrabWatcher grabs = new TutorialGrabWatcher();
        readonly List<TutorialSignal> ignored = new List<TutorialSignal>();
        bool sharedThisGame, nudged;
        float held, looked, hideAt = -1f, refreshIn;
        readonly Interaction.Pc.PcFoldHover pcHover = new Interaction.Pc.PcFoldHover();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (GameContext.Instance == null || FindAnyObjectByType<FoldDiscoveryLine>() != null) return;
            new GameObject("FoldDiscoveryLine").AddComponent<FoldDiscoveryLine>();
        }

        void Start()
        {
            ctx = GameContext.Instance;
            if (ctx == null) { enabled = false; return; }
            ctx.Events.SessionStarted += OnSessionStarted;
            var go = new GameObject("Bubble");
            go.transform.SetParent(transform, false);
            bubble = go.AddComponent<BossBubble>();
            bubble.Configure(UI.WorldUiKit.KoreanFont);
        }

        void OnDestroy()
        {
            if (ctx != null) ctx.Events.SessionStarted -= OnSessionStarted;
        }

        void OnSessionStarted(GameSession _) => sharedThisGame = nudged = false;

        void Update()
        {
            if (hideAt > 0f && Time.unscaledTime > hideAt) { hideAt = -1f; bubble.Hide(); }
            if (sharedThisGame || Camera.main == null) return;

            // 손 목록은 가끔만 다시 찾음 (리그가 바뀌는 페이즈 이동 대비)
            refreshIn -= Time.unscaledDeltaTime;
            if (refreshIn <= 0f) { refreshIn = 2f; grabs.Refresh(); }
            grabs.Scan(ignored, null);

            bool holding;
            float need = lookSeconds;
            if (PlayerPlatform.IsPc)
            {
                LookingAtFoldedPack(Camera.main.transform, out holding); // 들고 있나만 (귀띔용)
                pcHover.Sample(grabs.Held, out bool overFold, out bool pressing);
                pcHover.Tick(overFold, pressing, Time.unscaledDeltaTime);
                looked = pcHover.Elapsed;
                need = Interaction.Pc.PcFoldHover.Seconds;
            }
            else if (LookingAtFoldedPack(Camera.main.transform, out holding)) looked += Time.unscaledDeltaTime;
            else looked = 0f;
            held = holding ? held + Time.unscaledDeltaTime : 0f;
            // 처음 하는 사람은 단서를 모를 수 있음 (11-20 D2) → 들고만 있어도 한 번 귀띔. 답(좋은 팩)은 말하지 않음
            if (!nudged && held >= nudgeSeconds && looked < need)
            {
                nudged = true;
                Say(Dialogue.Line("fold", "Nudge", nudgeLine)); // 대사 TSV (12-04), 없으면 인스펙터 문장
            }
            if (looked < need) return;

            sharedThisGame = true;
            Say(Dialogue.Line("fold", "Found", line));
        }

        // PC는 화면 말풍선(사장님 이름표), VR은 공중 말풍선
        void Say(string message)
        {
            if (UI.Hud.PcHud.TryAside(true, message, showSeconds)) return;
            bubble.Show(TutorialSpeaker.Boss, message, null);
            hideAt = Time.unscaledTime + showSeconds;
        }

        bool LookingAtFoldedPack(Transform head, out bool holding)
        {
            holding = false;
            foreach (Transform t in grabs.Held)
            {
                var pack = t.GetComponentInParent<PackView>();
                if (pack == null || (pack.Clue & PackClue.FoldedTop) == 0) continue;
                holding = true;
                Vector3 to = pack.transform.position - head.position;
                if (to.magnitude <= lookDistance && Vector3.Angle(head.forward, to) <= lookAngle) return true;
            }
            return false;
        }
    }
}

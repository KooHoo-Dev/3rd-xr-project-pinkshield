using System;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 대사가 비어 있던 구간의 한마디 (12-04, 대사 TSV 관리): 정산 · 카드 공개 반응 · 바인더 · 마지막 평가.
    /// 무엇을 말할지는 <see cref="LoopLineRules"/>, 문장은 대사 TSV. 문장이 없으면 조용히 넘어감(폴백 = 말 안 함).
    /// PC는 화면 아래 말풍선 줄(사장님 줄은 PcBossQueue 차례, 혼잣말은 혼잣말 줄), VR은 눈앞 1m 공중 말풍선.
    /// 안내가 아니라 분위기 대사라 튜토리얼을 꺼도 나옵니다. 씬이 열리면 스스로 생깁니다 (FoldDiscoveryLine과 같은 방식).
    /// </summary>
    public sealed class LoopLines : MonoBehaviour
    {
        GameContext ctx;
        GameFlow flow;
        IDisposable packSub;
        WorldToast toast;
        int bestRarity = -1, newCards, binderDay = -1;
        bool godPack, legendaryPack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (GameContext.Instance == null || FindAnyObjectByType<LoopLines>() != null) return;
            new GameObject("LoopLines").AddComponent<LoopLines>();
        }

        void Start()
        {
            ctx = GameContext.Instance;
            if (ctx == null) { enabled = false; return; }
            flow = ctx.GetComponent<GameFlow>();
            ctx.Events.PhaseChanged += OnPhaseChanged;
            ctx.Events.Happened += OnHappened;
            packSub = ctx.Bus.Subscribe<PackOpened>(OnPackOpened);
        }

        void OnDestroy()
        {
            if (ctx == null) return;
            ctx.Events.PhaseChanged -= OnPhaseChanged;
            ctx.Events.Happened -= OnHappened;
            packSub?.Dispose();
        }

        int Day => ctx.Session != null ? ctx.Session.Day : 0;

        void OnPhaseChanged(GamePhaseId from, GamePhaseId to)
        {
            if (to == GamePhaseId.Settlement)
                Say(true, LoopLineRules.Settlement, LoopLineRules.SettlementKey(Day, ctx.Session?.Ledger, ctx.Session != null && ctx.Session.Endless.Active));
            else if (to == GamePhaseId.Final)
            {
                Say(true, LoopLineRules.Final, "Boss");
                Say(false, LoopLineRules.Final, "Self");
            }
        }

        // 팩을 열 때 결과를 모아 두고, 카드를 다 넘긴 뒤에 한마디 (열자마자 말하면 결과를 미리 알려 버림)
        void OnPackOpened(PackOpened e)
        {
            if (e.Result == null) return;
            foreach (CardData c in e.Result.Cards) if (c != null) bestRarity = Mathf.Max(bestRarity, (int)c.rarity);
            godPack |= e.Result.Special == SpecialPackType.GodPack;
            legendaryPack |= e.Result.Special == SpecialPackType.LegendaryPack;
            newCards += e.NewCards;
        }

        void OnHappened(GameMoment m)
        {
            if (m == GameMoment.RevealFinished)
            {
                string key = LoopLineRules.RevealKey(bestRarity, godPack, legendaryPack, newCards);
                bestRarity = -1; newCards = 0; godPack = legendaryPack = false;
                // 1일차 인트로 선물 팩은 사장님 안내가 이어지므로 혼잣말 없음
                if (flow == null || flow.CurrentPhase != GamePhaseId.Intro) Say(false, LoopLineRules.Reveal, key);
            }
            else if (m == GameMoment.BinderBrowsed && binderDay != Day)
            {
                binderDay = Day;
                Say(false, LoopLineRules.Binder, LoopLineRules.BinderKey(Day, ctx.Campaign.DayCount, ctx.Session.Endless.Active, ctx.Session.Ledger));
            }
        }

        void Say(bool boss, string context, string key)
        {
            if (key == null) return;
            string text = Dialogue.Pick(context, key, null, ctx.Random);
            if (string.IsNullOrEmpty(text)) return;
            text = text.Replace("{day}", Day.ToString());
            if (boss ? UI.Hud.PcHud.TryAside(true, text, 0f) : UI.Hud.PcHud.TrySelfTalk(text)) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (toast == null)
            {
                toast = WorldToast.Create(transform, UI.WorldUiKit.KoreanFont);
                toast.transform.localScale = Vector3.one * 2f; // 1m 거리에서 읽히도록 (DayTransition과 같게)
            }
            toast.Show(text, HeadPose.InFront(cam.transform, 1.0f, -0.1f).position);
        }
    }
}

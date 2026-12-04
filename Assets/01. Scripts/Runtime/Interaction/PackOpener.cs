using System.Collections;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Presentation;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction
{
    /// <summary>
    /// 개봉 요청을 받아 규칙(PackOpeningService)을 실행하고, 결과를 연출(CardRevealer)에 넘깁니다.
    /// 개봉 가능 시점: 정산 · 퇴근 전(PackOpenRules, BUG-075). 사장님 선물 팩은 1일차 인트로에서도 가능.
    /// 열 수 없을 때는 말풍선 + 거부 진동(짧게 2번)으로 알립니다. 디버그 패널용 Notice도 그대로 보냅니다.
    /// </summary>
    public sealed class PackOpener : MonoBehaviour
    {
        [SerializeField] GameFlow flow;
        [SerializeField] CardRevealer revealer;

        WorldToast toast;

        public void Configure(GameFlow gameFlow, CardRevealer cardRevealer)
        {
            flow = gameFlow;
            revealer = cardRevealer;
        }

        /// <summary>개봉 연출 중인가 (다음 무료 팩을 올릴지 정할 때 FreePackOffer가 읽음, BUG-064)</summary>
        public bool RevealBusy => revealer != null && revealer.IsBusy;

        public void TryOpen(PackView pack)
        {
            if (pack == null || pack.IsConsumed) return; // BUG-064: 이미 뜯긴 팩은 다시 열지 않음
            GameContext ctx = GameContext.Instance;
            XRBaseInputInteractor hand = HandHolding(pack);
            Vector3 toastPos = pack.transform.position + Vector3.up * 0.12f;

            if (!PackOpenRules.CanOpen(flow.CurrentPhase, pack.IsGift)) { Deny("팩은 영업이 끝난 뒤에 열 수 있어요.", toastPos, hand); return; }
            if (revealer.IsBusy) { Deny("아직 카드를 여는 중이에요.", toastPos, hand); return; }

            int cost = pack.IsGift || pack.IsFree ? 0 : ctx.Economy.packPrice;
            PackResult result;
            OpenFailReason fail;
            bool opened = pack.IsFree
                ? ctx.PackOpening.TryOpenFree(out result, out fail)
                : ctx.PackOpening.TryOpenSingle(pack.Clue, pack.IsGift, out result, out fail);
            if (!opened)
            {
                if (fail == OpenFailReason.NotEnoughMoney)
                {
                    Deny($"돈이 부족해요. (팩 {MoneyText.Format(ctx.Economy.packPrice)}, 내 자산 {MoneyText.Format(ctx.Session.Wallet.Money)})", toastPos, hand);
                    ctx.Events.RaiseHappened(GameMoment.PackDeniedMoney);
                }
                else if (fail == OpenFailReason.NoFreePack)
                    Deny("오늘 무료 팩은 이미 열었어요.", toastPos, hand);
                return;
            }

            if (hand != null) hand.SendHapticImpulse(0.6f, 0.1f); // 개봉 손맛
            var stackPose = new Pose(pack.transform.position, pack.transform.rotation); // 팩이 있던 자리(눈앞)에 카드 묶음

            // 판정은 위에서 끝났습니다. 팩은 바로 지우지 않고 그 자리에 멈춰 뜯김 연출을 한 뒤 스스로 사라집니다 (A4).
            pack.DetachForReveal();
            var tear = pack.GetComponent<PackTearEffect>();
            if (tear == null) tear = pack.gameObject.AddComponent<PackTearEffect>(); // 프리팹을 다시 만들기 전이면 기본값으로

            ctx.Events.RaiseNotice(cost == 0 ? "무료 팩 개봉!" : $"팩 개봉 (-{cost})");
            ctx.Events.RaiseHappened(pack.IsGift ? GameMoment.GiftPackOpened : pack.IsFree ? GameMoment.PackOpenedFree : GameMoment.PackOpenedPaid);
            try { revealer.RevealPack(result, stackPose, tear); } // 이전 카드 더미는 여기서 자동으로 보관함에
            catch (System.Exception e)
            {
                // BUG-064: 판정은 끝나 팩이 얼어 있는데 연출이 시작되지 못하면 팩만 화면에 남음 → 바로 지움 (카드는 이미 보유 목록에 있음)
                Debug.LogException(e, this);
                Destroy(pack.gameObject);
            }
        }

        /// <summary>
        /// 퇴근 버튼(Poke). 팩을 뜯거나 카드를 넘기는 중에는 퇴근할 수 없습니다(연출이 가게에 남지 않게).
        /// 결과함만 떠 있는(넘기기를 끝낸) 더미는 자동으로 보관함에 넣고 퇴근합니다.
        /// </summary>
        public void TryClockOut()
        {
            if (GameContext.Instance != null) GameContext.Instance.Events.RaiseHappened(GameMoment.ClockOutTried); // PC 쓰레기 경고 (PcTrashNag)
            if (revealer.IsBusy)
            {
                Deny("카드를 다 확인한 뒤에 퇴근할 수 있어요.", revealer.AnchorPosition + Vector3.up * 0.1f, null);
                return;
            }
            if (revealer.HasPile) revealer.StashPile();
            // 12-04: 쥔 · 띄운 팩은 가게에서 바로 놓고 선반으로 (집까지 따라가거나 작업 자리 · 집기 기억이 남지 않게)
            if (flow.CurrentPhase == GamePhaseId.AfterHours) HeldPackGuard.ReleaseHeldPacks();
            flow.ClockOut();
        }

        /// <summary>상자 개봉 버튼(Poke).</summary>
        public void TryOpenBox()
        {
            GameContext ctx = GameContext.Instance;
            Vector3 toastPos = revealer.AnchorPosition + Vector3.up * 0.1f;

            if (flow.CurrentPhase != GamePhaseId.AfterHours) { Deny("상자는 영업이 끝난 뒤에 열 수 있어요.", toastPos, null); return; }
            if (revealer.IsBusy) { Deny("상자를 여는 중이에요.", toastPos, null); return; }
            if (!ctx.PackOpening.TryOpenBox(out PackResult[] results, out OpenFailReason fail))
            {
                if (fail == OpenFailReason.NotEnoughMoney)
                    Deny($"돈이 부족해요. (상자 {MoneyText.Format(ctx.Economy.boxPrice)}, 내 자산 {MoneyText.Format(ctx.Session.Wallet.Money)})", toastPos, null);
                return;
            }

            revealer.RevealBox(results);
            ctx.Events.RaiseHappened(GameMoment.BoxOpened);
        }

        void Deny(string message, Vector3 at, XRBaseInputInteractor hand)
        {
            Sfx.Play(SoundId.UiDeny, at);
            GameContext.Instance.Events.RaiseNotice(message);
            if (PlayerPlatform.IsPc) { if (hand != null) StartCoroutine(DenyPulse(hand)); return; } // PC: 같은 말이 위 알림 → 사장님 말풍선으로 나감 (BUG-077: 월드 쪽지와 겹쳐 떴음)
            if (toast == null) toast = WorldToast.Create(transform, UI.WorldUiKit.KoreanFont);
            toast.Show(message, at);
            if (hand != null) StartCoroutine(DenyPulse(hand));
        }

        static IEnumerator DenyPulse(XRBaseInputInteractor hand)
        {
            hand.SendHapticImpulse(0.4f, 0.05f);
            yield return new WaitForSeconds(0.1f);
            if (hand != null) hand.SendHapticImpulse(0.4f, 0.05f);
        }

        static XRBaseInputInteractor HandHolding(PackView pack)
        {
            var selecting = pack.Grab.interactorsSelecting;
            return selecting.Count > 0 ? selecting[0] as XRBaseInputInteractor : null;
        }
    }
}

using System.Collections;
using CardShop.Core;
using CardShop.Interaction.Pc;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction
{
    /// <summary>
    /// 쥔 카드팩 정리 (12-04 카드팩 포인터 고정 고침). 퇴근 · 집 · 다음 날처럼 가게 하루를 벗어나면(<see cref="PackHoldRules.ClearOnPhase"/>)
    /// 손에 쥔 · 눈앞에 띄운 팩을 모두 놓고 선반으로 돌려보내고, PC 손의 집기 기억 · 팩 작업 자리도 비웁니다.
    /// 전환 연출(DayTransition)이 화면이 가려진 뒤 손을 놓게 하지만, 띄운 팩의 화면 따라오기 · PC 집기 기억은 그대로라
    /// 다음 프레임에 다시 잡히거나 집 화면까지 따라올 여지가 있었음 → 페이즈가 바뀐 프레임과 그 뒤 몇 프레임 동안 한 번 더 확인합니다.
    /// 씬을 고치지 않아도 되게 씬이 열리면 스스로 생깁니다.
    /// </summary>
    public sealed class HeldPackGuard : MonoBehaviour
    {
        const int RecheckFrames = 3; // XRI는 넘긴 "선택 중" 값을 다음 프레임에 읽으므로 몇 프레임 더 봄

        GameContext context;
        Coroutine recheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindAnyObjectByType<GameFlow>() == null || FindAnyObjectByType<HeldPackGuard>() != null) return;
            new GameObject("HeldPackGuard").AddComponent<HeldPackGuard>();
        }

        void Start()
        {
            context = GameContext.Instance;
            if (context != null) context.Events.PhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            if (context != null) context.Events.PhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(GamePhaseId from, GamePhaseId to)
        {
            if (!PackHoldRules.ClearOnPhase(from, to)) return;
            ReleaseHeldPacks();
            if (recheck != null) StopCoroutine(recheck);
            recheck = StartCoroutine(Recheck());
        }

        IEnumerator Recheck()
        {
            for (int i = 0; i < RecheckFrames; i++)
            {
                yield return null;
                ReleaseHeldPacks();
            }
            recheck = null;
        }

        /// <summary>손에 쥔 · 눈앞에 띄운 팩을 모두 놓고 선반으로. 정리한 팩 수 (퇴근 버튼 · 페이즈 전환이 부름)</summary>
        public static int ReleaseHeldPacks()
        {
            int count = 0;
            foreach (PackView pack in FindObjectsByType<PackView>(FindObjectsSortMode.None))
                if (Release(pack)) count++;
            if (count > 0 && PcFocusView.Current != null) PcFocusView.Current.DropHeld(); // PC 집기 기억을 지워 곧바로 다시 집지 않게
            return count;
        }

        static bool Release(PackView pack)
        {
            XRGrabInteractable grab = pack != null ? pack.Grab : null;
            if (grab == null || !grab.enabled) return false; // 뜯기는 중인 팩(연출이 지움)
            var tear = pack.GetComponent<TearGestureOpen>();
            bool held = HeldByHand(grab);
            bool presented = tear != null && tear.IsPresented;
            if (!held && !presented) return false;

            if (held && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            if (tear != null) tear.ForceEndPresent(); // 작업 자리(시점 고정 · 커서 풀림)도 여기서 나옴
            SendHome(pack);
            return true;
        }

        /// <summary>손(소켓이 아닌 인터랙터)이 쥐고 있음</summary>
        public static bool HeldByHand(XRGrabInteractable grab)
        {
            if (grab == null) return false;
            foreach (IXRSelectInteractor i in grab.interactorsSelecting)
                if (PackHoldRules.IsHandGrab(i is XRSocketInteractor)) return true;
            return false;
        }

        /// <summary>선반 팩이면 바로 선반 칸으로 (떨어뜨려 3초 기다리지 않게). 무료 · 선물 팩은 만든 쪽이 제자리로 돌려놓음</summary>
        public static void SendHome(PackView pack)
        {
            if (pack == null || pack.Shelf == null || pack.Grab == null || !pack.Grab.enabled || pack.Grab.isSelected) return;
            pack.Shelf.Return(pack);
        }
    }
}

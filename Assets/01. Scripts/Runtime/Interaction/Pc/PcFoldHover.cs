using CardShop.Cards;
using CardShop.Interaction;
using CardShop.Logic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 팩의 접힌 모서리에 포인터를 <see cref="Seconds"/>초 동안 올려 두면 사장님 시크릿 대사 (12-03 저녁, FoldDiscoveryLine의 PC 판).
    /// VR은 "들고 눈앞에서 바라보기"이지만 PC는 시점을 팩에 고정하기 어려워 포인터 호버로 바꿈.
    /// - 접힌 부분(접힘 조각 렌더러 상자 + 여유 <see cref="Slack"/>)에서 벗어나면 0으로 돌아감
    /// - 마우스 버튼을 누르고 있는 동안(팩 뜯기 꾹 · 끌기 · 카드 넘기기)은 세지 않고 멈춤 → 조작과 겹치지 않음. 입력은 읽기만 하고 먹지 않음
    /// 시간 계산은 <see cref="Tick"/>(순수 계산, PcFoldHoverTests).
    /// </summary>
    public sealed class PcFoldHover
    {
        public const float Seconds = 2f;
        public const float Slack = 0.015f;
        const float RayLength = 3f;

        float onFold;
        PcHand hand;

        public float Elapsed => onFold;

        /// <summary>한 프레임: 접힌 곳 위면 쌓고(누르는 중이면 멈춤), 벗어나면 0. Seconds에 닿은 그 프레임에 true</summary>
        public bool Tick(bool overFold, bool buttonHeld, float dt)
        {
            if (!overFold) { onFold = 0f; return false; }
            if (buttonHeld) return false;
            bool before = onFold >= Seconds;
            onFold += dt;
            return !before && onFold >= Seconds;
        }

        /// <summary>이번 프레임: 포인터 레이가 접힌 팩의 접힌 모서리에 닿았는가 · 마우스를 누르고 있는가</summary>
        public void Sample(out bool overFold, out bool buttonHeld)
        {
            overFold = false;
            Mouse m = Mouse.current;
            buttonHeld = m != null && (m.leftButton.isPressed || m.rightButton.isPressed);
            if (hand == null) hand = Object.FindAnyObjectByType<PcHand>();
            Transform origin = hand != null && hand.Interactor != null ? hand.Interactor.rayOriginTransform : null;
            if (origin == null) return;
            if (!Physics.Raycast(origin.position, origin.forward, out RaycastHit hit, RayLength, ~0, QueryTriggerInteraction.Ignore)) return;
            var pack = hit.collider.GetComponentInParent<PackView>();
            if (pack == null || (pack.Clue & PackClue.FoldedTop) == 0 || pack.FoldHinge == null) return;
            foreach (Renderer r in pack.FoldHinge.GetComponentsInChildren<Renderer>())
            {
                Bounds b = r.bounds;
                b.Expand(Slack * 2f);
                if (b.Contains(hit.point)) { overFold = true; return; }
            }
        }
    }
}

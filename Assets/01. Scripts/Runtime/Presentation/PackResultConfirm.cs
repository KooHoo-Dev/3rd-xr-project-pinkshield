using CardShop.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardShop.Presentation
{
    /// <summary>
    /// PC 팩 결과판 "확인" 단계 (12-03 어지럼 줄이기): 한 팩의 마지막 카드를 넘기면 결과판(<see cref="PackResultPanel"/>)이 뜨고,
    /// Space 또는 왼쪽 클릭을 한 번 누르면 결과판이 사라지고 자유 시점으로 돌아옵니다. 판이 떠 있는 동안은 시점이 고정(<see cref="Waiting"/>, PcRig가 읽음).
    /// 결과판이 스스로 부르고(Arm · Disarm), 개봉 진행기(CardRevealer)는 이 단계를 모릅니다.
    /// VR은 아무것도 하지 않음 (판이 그대로 남는 기존 흐름).
    /// </summary>
    public sealed class PackResultConfirm : MonoBehaviour
    {
        const float Grace = 0.35f; // 판이 뜬 직후 이 시간 동안은 누름을 받지 않음 (넘기던 연타가 바로 닫지 않게)

        static PackResultConfirm armed;

        PackResultPanel panel;
        float armedAt;

        /// <summary>결과판 확인을 기다리는 중 (PC 시점 고정 · 조준 입력 막기에 씀)</summary>
        public static bool Waiting => armed != null && armed.isActiveAndEnabled;

        public static PackResultConfirm Attach(PackResultPanel panel)
        {
            var c = panel.gameObject.AddComponent<PackResultConfirm>();
            c.panel = panel;
            return c;
        }

        /// <summary>팩 결과판이 떴을 때</summary>
        public void Arm()
        {
            if (!PlayerPlatform.IsPc) return;
            armed = this;
            armedAt = Time.unscaledTime;
        }

        /// <summary>결과판이 닫히거나 글자 판으로 바뀔 때</summary>
        public void Disarm()
        {
            if (armed == this) armed = null;
        }

        void Update()
        {
            if (armed != this || Time.unscaledTime < armedAt + Grace) return;
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            if (flow != null && flow.IsPaused) return; // 일시정지 메뉴를 누르는 클릭이 결과판을 닫지 않게
            if (!Pressed(Keyboard.current, Mouse.current)) return;
            panel.Hide(); // Hide가 Disarm도 함
        }

        /// <summary>확인 입력 = Space 또는 왼쪽 클릭을 이번 프레임에 누름</summary>
        public static bool Pressed(Keyboard k, Mouse m) =>
            (k != null && k.spaceKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);

        void OnDisable() => Disarm();
    }
}

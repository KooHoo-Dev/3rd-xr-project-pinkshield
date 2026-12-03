using System.Collections.Generic;
using CardShop.Cards;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 손에 든 팩의 접힌 모서리에 포인터를 <see cref="Seconds"/>초 동안 올려 두면 사장님 시크릿 대사 (12-03 저녁, FoldDiscoveryLine의 PC 판).
    /// VR은 "들고 눈앞에서 바라보기"이지만 PC는 시점을 팩에 고정하기 어려워 포인터 호버로 바꿈.
    /// - 12-03 밤 고침 (Play: 2초 넘게 올려도 대사가 안 나옴): 예전엔 포인터 레이를 물리로 쏘아 "처음 맞은 콜라이더"가 그 팩일 때만 셌음.
    ///   눈앞 35cm에 띄운 팩 앞에 계산대 · 선반 콜라이더가 끼거나(내려다보고 집은 팩), 레이가 팩 두께 상자의 다른 면에 맞으면 0으로 돌아갔음.
    ///   → 물리 레이를 쓰지 않고, <b>손에 든 팩</b>의 접힌 조각을 화면에 투영한 사각형(+여유 <see cref="SlackPx"/>)에 포인터가 들어가는지로 봄
    /// - 접힌 부분에서 벗어나면 0으로 돌아감
    /// - 마우스 버튼을 누르고 있는 동안(팩 뜯기 꾹 · 끌기 · 카드 넘기기)은 세지 않고 멈춤 → 조작과 겹치지 않음. 입력은 읽기만 하고 먹지 않음
    /// 시간 계산은 <see cref="Tick"/>, 화면 판정은 <see cref="Near"/>(순수 계산, PcFoldHoverTests).
    /// </summary>
    public sealed class PcFoldHover
    {
        public const float Seconds = 2f;
        /// <summary>접힌 조각 화면 사각형 둘레 여유 (px, 1080p 기준 — 화면 높이에 비례)</summary>
        public const float SlackPx = 28f;

        float onFold;
        PcHand hand;
        readonly Vector3[] corners = new Vector3[8];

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

        /// <summary>포인터가 화면 사각형(+여유)에 들어가는가</summary>
        public static bool Near(Rect screenRect, Vector2 pointer, float slackPx)
        {
            if (screenRect.width <= 0f && screenRect.height <= 0f) return false;
            return pointer.x >= screenRect.xMin - slackPx && pointer.x <= screenRect.xMax + slackPx
                && pointer.y >= screenRect.yMin - slackPx && pointer.y <= screenRect.yMax + slackPx;
        }

        /// <summary>이번 프레임: 손에 든 접힌 팩의 접힌 모서리 위에 포인터가 있는가 · 마우스를 누르고 있는가</summary>
        public void Sample(IReadOnlyList<Transform> held, out bool overFold, out bool buttonHeld)
        {
            overFold = false;
            Mouse m = Mouse.current;
            buttonHeld = m != null && (m.leftButton.isPressed || m.rightButton.isPressed);
            Camera cam = Camera.main;
            if (cam == null || held == null) return;
            if (hand == null) hand = Object.FindAnyObjectByType<PcHand>();
            Vector2 pointer = hand != null ? hand.PointerScreen : (m != null ? m.position.ReadValue() : Vector2.zero);
            float slack = SlackPx * Screen.height / 1080f;
            for (int i = 0; i < held.Count; i++)
            {
                PackView pack = held[i] != null ? held[i].GetComponentInParent<PackView>() : null;
                if (pack == null || (pack.Clue & PackClue.FoldedTop) == 0 || pack.FoldHinge == null) continue;
                foreach (Renderer r in pack.FoldHinge.GetComponentsInChildren<Renderer>())
                    if (r.enabled && ScreenRect(cam, r.bounds, out Rect rect) && Near(rect, pointer, slack)) { overFold = true; return; }
            }
        }

        // 월드 상자 8 꼭짓점을 화면에 투영한 사각형 (카메라 뒤면 false)
        bool ScreenRect(Camera cam, Bounds b, out Rect rect)
        {
            rect = default;
            Vector3 c = b.center, e = b.extents;
            int n = 0;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        corners[n++] = cam.WorldToScreenPoint(c + Vector3.Scale(e, new Vector3(x, y, z)));
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                if (corners[i].z <= 0f) return false;
                min = Vector2.Min(min, corners[i]);
                max = Vector2.Max(max, corners[i]);
            }
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }
    }
}

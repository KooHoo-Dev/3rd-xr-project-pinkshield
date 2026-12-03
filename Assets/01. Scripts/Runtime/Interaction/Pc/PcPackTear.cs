using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 팩 뜯기 진행도 계산 (12-03 어지럼 줄이기). 순수 계산이라 테스트됨. TearGestureOpen이 매 프레임 부름.
    /// - Space를 누르는 동안 cutSeconds에 걸쳐 차오르고, 떼면 rewindSeconds에 걸쳐 되감김
    /// - 왼쪽 클릭을 누른 채 오른쪽으로 끌면 끈 거리만큼 참 (dragPixels만큼 끌면 다 잘림). 끌지 않은 클릭은 안 자름 (클릭은 카드 넘기기용)
    /// - 둘 중 큰 쪽이 진행도. 다 잘려 개봉이 요청되면 <see cref="NeedRelease"/>: 두 입력을 모두 뗄 때까지 다시 자르지 않음
    /// </summary>
    public sealed class PcPackTear
    {
        /// <summary>12-03: 0.8 → 0.5초 (느릿하게 열리는 느낌 줄이기)</summary>
        public const float DefaultCutSeconds = 0.5f;
        /// <summary>12-03: 360 → 240px (끌기도 Space와 같은 비율로 빠르게)</summary>
        public const float DefaultDragPixels = 240f;

        public float CutSeconds = DefaultCutSeconds;
        public float RewindSeconds = 0.25f;
        /// <summary>끌어서 다 자르는 거리 (px)</summary>
        public float DragPixels = DefaultDragPixels;

        float space, drag, dragStartX;
        bool dragging;

        /// <summary>0~1 자른 정도</summary>
        public float Progress => Mathf.Max(space, drag);
        /// <summary>개봉이 요청된 뒤 입력을 뗄 때까지 true</summary>
        public bool NeedRelease { get; private set; }

        /// <param name="mouseDown">왼쪽 클릭을 이번 프레임에 누르기 시작</param>
        public float Step(bool spaceHeld, bool mouseDown, bool mouseHeld, float mouseX, float dt)
        {
            if (!spaceHeld && !mouseHeld) NeedRelease = false;
            if (mouseDown) { dragging = true; dragStartX = mouseX; }
            if (!mouseHeld) dragging = false;

            float cut = dt / Mathf.Max(0.05f, CutSeconds);
            float rewind = dt / Mathf.Max(0.05f, RewindSeconds);
            space = spaceHeld && !NeedRelease ? Mathf.Min(1f, space + cut) : Mathf.Max(0f, space - rewind);

            float target = dragging && !NeedRelease ? Mathf.Clamp01((mouseX - dragStartX) / Mathf.Max(1f, DragPixels)) : 0f;
            drag = target > drag ? target : Mathf.Max(target, drag - rewind); // 끌면 바로 따라가고, 되돌리면 천천히 되감김
            return Progress;
        }

        /// <summary>다 잘림 확인 후 부름: 진행도를 비우고 입력을 뗄 때까지 잠금</summary>
        public void Complete()
        {
            space = drag = 0f;
            dragging = false;
            NeedRelease = true;
        }

        public void Reset()
        {
            space = drag = 0f;
            dragging = false;
            NeedRelease = false;
        }
    }
}

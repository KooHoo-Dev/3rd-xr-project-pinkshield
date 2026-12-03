using System;

namespace CardShop.Logic
{
    /// <summary>
    /// 팩 윗부분 자르기 진행 (순수 C#, Step2_CardBinderTests). TearGestureOpen은 입력 · 선 그리기만 하고 진행 판단은 여기서 합니다.
    /// - VR: 오른손 레이가 지나간 가로 위치(팩 로컬 x)를 넓혀 가며, 자른 폭 / 팩 폭이 문턱을 넘으면 개봉 요청.
    /// - PC: 누르는 동안 cutSeconds에 걸쳐 0 → 1, 떼면 rewindSeconds에 걸쳐 되감김. 1이 되면 개봉 요청 —
    ///   거부되면 한 번 뗄 때까지 다시 자르지 않음 (거부 쪽지 연타 방지).
    /// 진행도(Progress)는 항상 0~1.
    /// </summary>
    public sealed class TearCut
    {
        readonly float width;
        readonly float threshold;
        float holdProgress;
        bool needRelease;
        int lastTick;

        /// <param name="width">팩 폭 (로컬 단위, 0보다 커야 함)</param>
        /// <param name="threshold">VR 개봉 문턱 (자른 폭 비율 0~1)</param>
        public TearCut(float width, float threshold)
        {
            if (width <= 0f) throw new ArgumentOutOfRangeException(nameof(width));
            this.width = width;
            this.threshold = Clamp01(threshold);
            Reset();
        }

        /// <summary>자른 구간 왼쪽 끝 (로컬 x). 아직 안 잘랐으면 Max보다 큼</summary>
        public float Min { get; private set; }
        /// <summary>자른 구간 오른쪽 끝 (로컬 x)</summary>
        public float Max { get; private set; }
        /// <summary>자른 구간이 있는가 (선을 그릴지)</summary>
        public bool HasCut => Max > Min;
        /// <summary>자른 정도 0~1</summary>
        public float Progress => HasCut ? Clamp01((Max - Min) / width) : 0f;
        /// <summary>PC: 누른 시간으로 잰 진행 0~1 (되감기 포함)</summary>
        public float HoldProgress => holdProgress;

        /// <summary>새로 들 때 · 개봉 요청 뒤: 자른 것을 지움 (PC 되감기 상태 · 뗄 때까지 기다림은 그대로)</summary>
        public void Reset()
        {
            Min = 1f;
            Max = -1f; // Max < Min = 아직 안 자름
            lastTick = 0;
        }

        /// <summary>새로 손에 듦: 자른 것 · PC 진행 · 기다림을 모두 처음으로</summary>
        public void Begin()
        {
            Reset();
            holdProgress = 0f;
            needRelease = false;
        }

        /// <summary>VR: 레이가 x(로컬)를 지나감 → 자른 구간을 넓힘 (팩 폭 밖은 끝에 맞춤)</summary>
        public void Stroke(float x)
        {
            float half = width * 0.5f;
            x = x < -half ? -half : x > half ? half : x;
            if (Max < Min) Min = Max = x; // 첫 획
            if (x < Min) Min = x;
            if (x > Max) Max = x;
        }

        /// <summary>VR: 문턱을 넘음 → 개봉 요청할 때 (요청한 쪽이 Reset)</summary>
        public bool Ready => Progress >= threshold;

        /// <summary>VR 진동 눈금: 10%를 새로 넘을 때마다 true (세기용 진행도는 Progress)</summary>
        public bool TakeTick()
        {
            int tick = (int)Math.Floor(Progress * 10f);
            if (tick <= lastTick) return false;
            lastTick = tick;
            return true;
        }

        /// <summary>
        /// PC: 한 프레임. held = Space · 왼쪽 클릭을 누르는 중. dt가 0이면(일시정지) 그대로.
        /// 끝까지 자르면 true (개봉 요청) — 그 뒤로는 뗄 때까지 자르지 않음.
        /// </summary>
        public bool Hold(bool held, float dt, float cutSeconds, float rewindSeconds)
        {
            if (!held) needRelease = false;
            dt = Math.Max(0f, dt);
            if (held && !needRelease) holdProgress = Math.Min(1f, holdProgress + dt / Math.Max(0.05f, cutSeconds));
            else holdProgress = Math.Max(0f, holdProgress - dt / Math.Max(0.05f, rewindSeconds));

            if (holdProgress <= 0f) { Reset(); return false; }
            Min = -width * 0.5f;
            Max = Min + width * holdProgress;
            if (holdProgress < 1f) return false;

            holdProgress = 0f;
            needRelease = true;
            Reset();
            return true;
        }

        /// <summary>PC: 다른 곳(PcPackTear)에서 잰 진행 0~1을 선으로 — 왼쪽 끝부터 그만큼. 0 이하면 지움</summary>
        public void ShowProgress(float progress)
        {
            if (progress <= 0f) { Reset(); return; }
            Min = -width * 0.5f;
            Max = Min + width * Clamp01(progress);
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}

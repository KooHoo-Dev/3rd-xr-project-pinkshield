using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>대상 하이라이트 종류: 튜토리얼(금색 · 느린 숨 · 하나) · 경고(코랄 빨강 · 빠른 숨 · 여러 개)</summary>
    public enum HighlightKind { Tutorial = 0, Warning = 1 }

    /// <summary>
    /// 하이라이트 하나 (12-04, <see cref="PcTargetHighlightSystem"/>): 대상 · 종류 · 남은 시간 · 사라지는 정도.
    /// 대상 자리는 켜진 자식 Renderer bounds의 합으로 재고(손에 들려 움직여도 매 프레임), Renderer가 없으면 자리에 10cm 상자.
    /// </summary>
    public sealed class TargetHighlightMarker
    {
        public const float FallbackSize = 0.1f;
        public const float FadeSeconds = 0.5f;

        static readonly List<Renderer> buffer = new List<Renderer>();
        readonly Func<Transform, bool> resolved;

        public Transform Target { get; }
        public HighlightKind Kind { get; }
        /// <summary>남은 시간 (튜토리얼은 끝없음 — 단계가 끝나면 바로 지움)</summary>
        public float Left { get; private set; }
        /// <summary>1 = 다 보임, 0 = 다 사라짐 (만료 뒤 FadeSeconds 동안 줄어듦)</summary>
        public float Fade { get; private set; } = 1f;

        internal TargetHighlightMarker(Transform target, HighlightKind kind, float seconds, Func<Transform, bool> resolved)
        {
            Target = target;
            Kind = kind;
            Left = seconds;
            this.resolved = resolved;
        }

        /// <summary>대상이 부서졌는가 (Unity null 포함)</summary>
        public bool IsDestroyed => Target == null;
        /// <summary>대상이 하이어라키에서 켜져 있는가 (풀로 돌아간 쓰레기는 꺼짐)</summary>
        public bool IsAlive => Target != null && Target.gameObject.activeInHierarchy;
        /// <summary>대상이 처리됐는가 (쓰레기를 주움 등, 부른 쪽이 정한 조건)</summary>
        public bool IsResolved => resolved != null && Target != null && resolved(Target);
        public bool Expired => Fade <= 0f;

        internal void Tick(float dt)
        {
            if (float.IsPositiveInfinity(Left)) return;
            if (Left > 0f) { Left -= dt; return; }
            Fade = Mathf.Max(0f, Fade - dt / FadeSeconds);
        }

        public bool TryGetBounds(out Bounds b) => TryGetBounds(Target, out b);

        /// <summary>켜진 자식 Renderer bounds의 합. Renderer가 없으면 자리에 10cm 상자. 대상이 없거나 꺼져 있으면 false</summary>
        public static bool TryGetBounds(Transform target, out Bounds b)
        {
            b = default;
            if (target == null || !target.gameObject.activeInHierarchy) return false;
            target.GetComponentsInChildren(false, buffer);
            bool found = false;
            for (int i = 0; i < buffer.Count; i++)
            {
                Renderer r = buffer[i];
                if (r == null || !r.enabled) continue;
                if (found) b.Encapsulate(r.bounds);
                else { b = r.bounds; found = true; }
            }
            buffer.Clear();
            if (!found) b = new Bounds(target.position, Vector3.one * FallbackSize);
            return true;
        }

        /// <summary>대상 윗면 가운데에서 gap(m)만큼 위 (▼ 표시 자리)</summary>
        public static Vector3 Top(Bounds b, float gap) => new Vector3(b.center.x, b.max.y + gap, b.center.z);
    }

    /// <summary>
    /// 지금 켜진 하이라이트 목록 (12-04, 순수에 가까움 · PcTargetHighlightTests). 그리기는 <see cref="PcTargetHighlightSystem"/>.
    /// - 튜토리얼: 하나만. 새 대상이 오면 바꾸고, 사장님 말풍선 단계가 끝나면(<see cref="SyncStep"/>) 바로 지움. 대상이 잠깐 꺼져도 남겨 둠(다시 켜지면 그림).
    /// - 경고: 최대 <see cref="MaxWarnings"/>개. 같은 대상을 다시 경고하면 시간만 새로. 처리되거나(resolved) 꺼지면 바로 빠지고, 만료되면 흐려지며 빠짐.
    /// </summary>
    public sealed class TargetHighlightRegistry
    {
        public const int MaxWarnings = 4;

        readonly List<TargetHighlightMarker> items = new List<TargetHighlightMarker>();
        bool stepWasActive;

        /// <summary>그릴 순서 (튜토리얼이 맨 앞)</summary>
        public IReadOnlyList<TargetHighlightMarker> Items => items;
        public TargetHighlightMarker Tutorial { get; private set; }
        public int WarningCount => Tutorial != null ? items.Count - 1 : items.Count;

        /// <summary>튜토리얼 대상을 하나로 정함. null이면 지움. 같은 대상이면 그대로</summary>
        public void SetTutorialTarget(Transform target)
        {
            if (Tutorial != null && Tutorial.Target == target) return;
            if (Tutorial != null) items.Remove(Tutorial);
            Tutorial = target != null ? new TargetHighlightMarker(target, HighlightKind.Tutorial, float.PositiveInfinity, null) : null;
            if (Tutorial != null) items.Insert(0, Tutorial);
        }

        public void ClearTutorial() => SetTutorialTarget(null);

        /// <summary>
        /// 경고 대상들을 seconds 동안 표시. resolved(대상)가 true가 되면 그 대상만 바로 빠짐. 실제로 표시한 수를 돌려줌.
        /// </summary>
        public int ShowWarningTargets(IReadOnlyList<Transform> targets, float seconds, Func<Transform, bool> resolved = null)
        {
            if (targets == null || seconds <= 0f) return 0;
            int shown = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                Transform t = targets[i];
                if (t == null) continue;
                RemoveWarning(t);
                if (WarningCount >= MaxWarnings) break;
                var m = new TargetHighlightMarker(t, HighlightKind.Warning, seconds, resolved);
                if (m.IsResolved) continue;
                items.Add(m);
                shown++;
            }
            return shown;
        }

        public void ClearWarnings()
        {
            items.Clear();
            if (Tutorial != null) items.Add(Tutorial);
        }

        public void ClearAll()
        {
            items.Clear();
            Tutorial = null;
        }

        /// <summary>
        /// 사장님 말풍선 차례(<see cref="PcBossQueue.Step"/>)와 맞춤: 단계가 있다가 없어지면 튜토리얼 하이라이트를 바로 지움.
        /// 처음부터 단계가 없던 때는 건드리지 않음 (단계 글이 한 프레임 늦게 들어와도 막 정한 대상을 지우지 않게).
        /// </summary>
        public void SyncStep(bool stepActive)
        {
            if (stepWasActive && !stepActive) ClearTutorial();
            stepWasActive = stepActive;
        }

        /// <summary>처리 · 꺼짐 · 만료된 것을 뺌.</summary>
        /// <param name="running">false면 만료 시간을 세지 않음 (일시정지 · 시간 멈춤 · 모달로 가려진 동안)</param>
        public void Tick(float dt, bool running)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                TargetHighlightMarker m = items[i];
                bool gone = m.Kind == HighlightKind.Tutorial ? m.IsDestroyed : !m.IsAlive || m.IsResolved;
                if (!gone && running) m.Tick(dt);
                if (!gone && !m.Expired) continue;
                items.RemoveAt(i);
                if (m == Tutorial) Tutorial = null;
            }
        }

        void RemoveWarning(Transform t)
        {
            for (int i = items.Count - 1; i >= 0; i--)
                if (items[i].Kind == HighlightKind.Warning && items[i].Target == t) items.RemoveAt(i);
        }
    }
}

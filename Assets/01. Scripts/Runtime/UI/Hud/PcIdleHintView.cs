using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Cleanup;
using CardShop.Core;
using CardShop.Customers;
using CardShop.Interaction;
using CardShop.Interaction.Pc;
using CardShop.Presentation;
using CardShop.Tutorial;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 3초 멈춤 안내 그리기 (12-03 밤). 언제 켤지 · 무엇을 가리킬지는 <see cref="PcIdleHint"/>(순수 계산).
    /// 켜지면 대상에 튜토리얼과 같은 분홍 외곽선(<see cref="TargetHighlighter"/>, 따로 하나)을 두르고, 대상 위에 짧은 단서 칩("[좌클릭] 계산하기").
    /// 마우스를 조금이라도 움직이거나 키 · 버튼 · 휠을 누르거나 상태가 바뀌면 바로 끔. 튜토리얼 할 일 카드가 떠 있으면(튜토리얼이 직접 강조)
    /// · 일시정지 · 옵션 "다음 할 일 안내"를 끄면 켜지 않음. 대상은 켜질 때 한 번만 찾음(가끔이라 Find 사용).
    /// </summary>
    public sealed class PcIdleHintView : MonoBehaviour
    {
        const string Key = "pc-idle";
        const float CueLift = 0.06f;      // 대상 윗면 위 (m)
        const float Margin = 16f;
        const float MouseDeadZone = 0.5f; // px — 손 떨림 수준의 아주 작은 움직임은 무시

        readonly PcIdleHint clock = new PcIdleHint();
        readonly List<HighlightTarget> list = new List<HighlightTarget>(1);
        PcNextStepBar bar;
        PcObjective objective;
        TargetHighlighter highlighter;
        HudBox cue;
        Canvas canvas;
        GameFlow flow;
        HighlightTarget current;

        public static PcIdleHintView Create(Transform canvas, PcNextStepBar bar, PcObjective objective)
        {
            var v = canvas.gameObject.AddComponent<PcIdleHintView>();
            v.bar = bar;
            v.objective = objective;
            v.canvas = canvas.GetComponent<Canvas>();
            v.cue = new HudBox(canvas, "IdleCue", Vector2.zero, new Vector2(0.5f, 0f), 20f, 420f, new Vector2(16f, 10f), false);
            var go = new GameObject("PcIdleHighlighter");
            go.transform.SetParent(canvas.parent, false);
            v.highlighter = go.AddComponent<TargetHighlighter>();
            return v;
        }

        void LateUpdate()
        {
            if (flow == null && GameContext.Instance != null) flow = GameContext.Instance.GetComponent<GameFlow>();
            bool blocked = bar == null || (objective != null && objective.Visible) || (flow != null && flow.IsPaused)
                           || !PcHudOptions.IsOn(PcHudOption.NextStep);
            PcNextState s = bar != null ? bar.State : default;
            string state = $"{s.Context}|{s.Phase}|{s.CustomerAtCounter}|{s.CleanupPending}|{s.BinderCardPicked}|{s.FreePacksLeft}|{blocked}";
            bool show = clock.Tick(AnyInput(), state, Time.unscaledDeltaTime) && !blocked;

            if (!show) { if (current != null) Clear(); return; }
            if (current == null && !TryShow(s)) { clock.Reset(); return; } // 가리킬 것이 없으면 다시 3초 뒤에
            if (current == null || !current.IsAlive || !Place()) Clear();
        }

        static bool AnyInput()
        {
            Mouse m = Mouse.current;
            Keyboard k = Keyboard.current;
            if (m != null && (m.delta.ReadValue().sqrMagnitude > MouseDeadZone * MouseDeadZone || m.scroll.ReadValue().sqrMagnitude > 0f
                              || m.leftButton.isPressed || m.rightButton.isPressed || m.middleButton.isPressed)) return true;
            return k != null && k.anyKey.isPressed;
        }

        bool TryShow(PcNextState s)
        {
            PcIdleTarget kind = PcIdleHint.Pick(s);
            PcCleanupKind cleanup = PcCleanupKind.Trash;
            GameObject go = kind switch
            {
                PcIdleTarget.Counter => Go(FindAnyObjectByType<CheckoutCounter>()),
                PcIdleTarget.FreePack => NearestFreePack(),
                PcIdleTarget.Binder => Go(FindAnyObjectByType<BinderView>()),
                PcIdleTarget.Cleanup => NearestCleanup(out cleanup),
                _ => null,
            };
            string text = PcIdleHint.Cue(kind, cleanup);
            if (go == null || text == null) return false;
            current = HighlightTarget.Mark(go, Key);
            list.Clear();
            list.Add(current);
            highlighter.Show(list);
            cue.Show(text, null, default, UiTheme.SoftGold);
            return Place();
        }

        static GameObject Go(Component c) => c != null && c.gameObject.activeInHierarchy ? c.gameObject : null;

        GameObject NearestFreePack()
        {
            GameObject best = null;
            float bestD = float.MaxValue;
            foreach (PackView p in FindObjectsByType<PackView>(FindObjectsSortMode.None))
                if (p.IsFree && p.gameObject.activeInHierarchy) Closer(p.gameObject, ref best, ref bestD);
            return best;
        }

        GameObject NearestCleanup(out PcCleanupKind kind)
        {
            GameObject best = null;
            float bestD = float.MaxValue;
            kind = PcCleanupKind.Trash;
            foreach (TrashSpot t in FindObjectsByType<TrashSpot>(FindObjectsSortMode.None))
                if (!t.IsDone && Closer(t.gameObject, ref best, ref bestD)) kind = PcCleanupKind.Trash;
            foreach (RackPack p in FindObjectsByType<RackPack>(FindObjectsSortMode.None))
                if (!p.InRack && Closer(p.gameObject, ref best, ref bestD)) kind = PcCleanupKind.MessyPack;
            foreach (StainSpot st in FindObjectsByType<StainSpot>(FindObjectsSortMode.None))
                if (!st.IsDone && Closer(st.gameObject, ref best, ref bestD)) kind = PcCleanupKind.Stain;
            return best;
        }

        static bool Closer(GameObject go, ref GameObject best, ref float bestD)
        {
            Camera cam = Camera.main;
            if (cam == null || !go.activeInHierarchy) return false;
            float d = (go.transform.position - cam.transform.position).sqrMagnitude;
            if (d >= bestD) return false;
            bestD = d;
            best = go;
            return true;
        }

        // 단서 칩을 대상 위 화면 자리에 (카메라 뒤면 칩만 숨기고 외곽선은 그대로). 대상이 꺼졌으면 false
        bool Place()
        {
            if (current == null || !current.TryGetBounds(out Bounds b)) return false;
            Camera cam = Camera.main;
            Vector3 sp = cam != null ? cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y + CueLift, b.center.z)) : Vector3.back;
            bool front = sp.z > 0f;
            cue.Root.gameObject.SetActive(front);
            if (!front) return true;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 size = cue.Size * scale;
            float m = Margin * scale;
            float x = Mathf.Clamp(sp.x, m + size.x * 0.5f, Screen.width - m - size.x * 0.5f);
            float y = Mathf.Clamp(sp.y, m, Screen.height - m - size.y);
            cue.Root.anchoredPosition = new Vector2(x, y) / scale;
            cue.Tick(1f);
            return true;
        }

        void Clear()
        {
            current = null;
            highlighter.Hide();
            cue.Hide();
        }
    }
}

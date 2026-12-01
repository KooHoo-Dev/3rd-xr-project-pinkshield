using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using CardShop.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Debug = UnityEngine.Debug;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 클릭 진단 로그 (12-01, "클릭해도 반응이 없다" 원인 찾기). 클릭 한 번을 5단계로 찍습니다.
    ///   [1 입력]  마우스 · 키가 눌렸나 + 막는 조건(커서 잠금 · 일시정지 · timeScale · 다시 잠근 클릭 무시)
    ///   [2 레이]  포인터 화면 좌표 → 레이 시작 · 방향 · 거리 · 대상 레이어
    ///   [3 판정]  UI 히트(캔버스 정렬 순서) · 3D 히트 · 레이 위 물체 순서(누가 먼저 가로채나) · 상호작용 대상에서 빠진 이유
    ///   [4 XRI]   다음 프레임에 XRI가 누름을 받았나 (select · activate · uiPress) · 쥔 것
    ///   [5 실행]  UI pointerDown/Click · Button.onClick · XRI selectEntered · activated 진입
    /// 켜고 끄기: Play 중 F8 (에디터는 켜진 채 시작). 호출은 [Conditional]이라 출시 빌드(에디터 · Development 아님)에서는 코드째 빠집니다.
    /// </summary>
    public sealed class PcInputLog : MonoBehaviour
    {
        const string Tag = "[PcClick]";
        const float ProbeDistance = 10f;     // 레이 위 물체를 손 닿는 거리보다 멀리까지 봄 (거리 탈락 확인)

#if UNITY_EDITOR
        public static bool Enabled = true;   // 에디터는 켜진 채 시작 (진단 중). 다 찾으면 false로
#else
        public static bool Enabled;
#endif

        static PcInputLog instance;
        PcHand hand;
        XRRayInteractor ray;
        UIInputModule module;
        int checkFrame = -1, checkUntil = -1;
        Vector2 pointer;
        bool pointerFree, menu;
        readonly HashSet<Button> hookedButtons = new HashSet<Button>();
        readonly RaycastHit[] hits = new RaycastHit[8];
        XRBaseInteractable watched;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Attach(PcHand hand)
        {
            if (instance != null) return;
            instance = hand.gameObject.AddComponent<PcInputLog>();
            instance.hand = hand;
            instance.ray = hand.Interactor;
            instance.ray.selectEntered.AddListener(instance.OnSelectEntered);
            instance.ray.selectExited.AddListener(instance.OnSelectExited);
            Debug.Log($"{Tag} 클릭 진단 로그: F8로 켜고 끔 (지금 {(Enabled ? "켜짐" : "꺼짐")})");
        }

        /// <summary>PcRig가 매 프레임 넘기는 포인터 자리</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void SetPointer(Vector2 screen, bool free, bool inMenu)
        {
            if (instance == null) return;
            instance.pointer = screen;
            instance.pointerFree = free;
            instance.menu = inMenu;
        }

        /// <summary>PcHand가 입력을 읽은 직후. 눌림 · 뗌이 있는 프레임만 찍음</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Pressed(bool grabDown, bool useDown, bool grabUp, bool useUp, bool blocked, bool select, bool use)
        {
            if (instance == null || !Enabled) return;
            if (!grabDown && !useDown && !grabUp && !useUp) return;
            instance.LogInput(grabDown, useDown, grabUp, useUp, blocked, select, use);
        }

        void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.f8Key.wasPressedThisFrame)
            {
                Enabled = !Enabled;
                Debug.Log($"{Tag} 클릭 진단 로그 {(Enabled ? "켜짐" : "꺼짐")}");
            }
            HookUiModule();
        }

        // XRI가 눌림을 받는 것은 다음 프레임 (PcHand → QueueManualState → 다음 프레임 적용)
        void LateUpdate()
        {
            if (!Enabled || checkFrame < 0 || Time.frameCount < checkFrame) return;
            Debug.Log($"{Tag} [4 XRI] f{Time.frameCount} select={ray.selectInput.ReadIsPerformed()} activate={ray.activateInput.ReadIsPerformed()} " +
                      $"uiPress={ray.uiPressInput.ReadIsPerformed()} 쥔것={(ray.hasSelection ? Name(ray.interactablesSelected[0]) : "없음")} " +
                      $"호버={(ray.interactablesHovered.Count > 0 ? Name(ray.interactablesHovered[0]) : "없음")} UI위={ray.IsOverUIGameObject()}");
            if (Time.frameCount >= checkUntil) checkFrame = -1;
        }

        void LogInput(bool grabDown, bool useDown, bool grabUp, bool useUp, bool blocked, bool select, bool use)
        {
            Mouse m = Mouse.current;
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            string what = grabDown ? "집기 누름" : useDown ? "쓰기 누름" : grabUp ? "집기 뗌" : "쓰기 뗌";
            var sb = new StringBuilder();
            sb.Append($"{Tag} [1 입력] f{Time.frameCount} {what} | 마우스 L={m?.leftButton.isPressed} R={m?.rightButton.isPressed} ")
              .Append($"| 커서 {Cursor.lockState} 보임={Cursor.visible} 창포커스={Application.isFocused} ")
              .Append($"| 일시정지={(flow != null && flow.IsPaused)} 메뉴모드={menu} 전환중={(flow != null && flow.IsTransitioning)} timeScale={Time.timeScale} ")
              .Append($"| 다시잠금무시={blocked} → XRI에 넘김 select={select} use={use}");
            if (blocked) sb.Append("  ※ 입력 차단: 커서를 다시 잠근 클릭이라 버튼을 뗄 때까지 무시");
            Debug.Log(sb.ToString());

            if (!grabDown && !useDown) return;
            LogRay();
            LogTargets();
            checkFrame = Time.frameCount + 1;
            checkUntil = Time.frameCount + 2;
        }

        void LogRay()
        {
            Transform t = hand.transform;
            Camera cam = Camera.main;
            Vector3 viewport = cam != null ? cam.ScreenToViewportPoint(pointer) : Vector3.zero;
            Debug.Log($"{Tag} [2 레이] 포인터 화면=({pointer.x:0},{pointer.y:0}) 뷰포트=({viewport.x:0.000},{viewport.y:0.000}) 화면={Screen.width}x{Screen.height} 자유={pointerFree} " +
                      $"| 레이 시작={t.position:F3} 방향={t.forward:F3} 최대거리={ray.maxRaycastDistance}m " +
                      $"| 물리 마스크={MaskNames(ray.raycastMask)} 상호작용 레이어={ray.interactionLayers.value}");
        }

        void LogTargets()
        {
            // UI: XRI가 고른 UI 히트 (TrackedDeviceGraphicRaycaster)
            if (ray.TryGetCurrentUIRaycastResult(out RaycastResult ui) && ui.gameObject != null)
            {
                Canvas c = ui.gameObject.GetComponentInParent<Canvas>();
                Selectable sel = ui.gameObject.GetComponentInParent<Selectable>();
                Debug.Log($"{Tag} [3 판정] UI 히트 = {Path(ui.gameObject.transform)} 거리={ui.distance:0.00}m 레이어={LayerMask.LayerToName(ui.gameObject.layer)} " +
                          $"캔버스={(c != null ? c.rootCanvas.name : "?")} 정렬={(c != null ? c.sortingOrder : 0)} 레이캐스터={(ui.module != null ? ui.module.GetType().Name : "?")} " +
                          $"| 누를 것={(sel != null ? $"{sel.name} 활성={sel.IsInteractable()}" : "Selectable 없음 → 배경/글자가 가로챔")}");
            }
            else Debug.Log($"{Tag} [3 판정] UI 히트 없음");

            // 3D: XRI가 고른 히트 + 그것이 상호작용 대상인지
            if (ray.TryGetCurrent3DRaycastHit(out RaycastHit h3) && h3.collider != null)
                Debug.Log($"{Tag} [3 판정] 3D 히트 = {Path(h3.collider.transform)} 거리={h3.distance:0.00}m 레이어={LayerMask.LayerToName(h3.collider.gameObject.layer)} | {Candidate(h3.collider)}");
            else Debug.Log($"{Tag} [3 판정] 3D 히트 없음 (손 닿는 거리 {ray.maxRaycastDistance}m · 물리 마스크 안)");

            bool hasHit = ray.TryGetHitInfo(out Vector3 _, out Vector3 _, out int _, out bool valid);
            Debug.Log($"{Tag} [3 판정] XRI 결론: 히트={hasHit} 유효대상={valid} 호버={ray.interactablesHovered.Count}개" +
                      (ray.interactablesHovered.Count > 0 ? $" (첫째 {Name(ray.interactablesHovered[0])})" : ""));

            // 레이 위 물체 순서: 마스크 · 거리와 상관없이 무엇이 앞에 있나 (가로채는 것 찾기)
            Transform t = hand.transform;
            int n = Physics.RaycastNonAlloc(t.position, t.forward, hits, ProbeDistance, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, 0, n, Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance)));
            var sb = new StringBuilder($"{Tag} [3 판정] 레이 위 물체 {n}개 (가까운 순, {ProbeDistance}m까지):");
            for (int i = 0; i < n; i++)
            {
                Collider col = hits[i].collider;
                bool inMask = (ray.raycastMask.value & (1 << col.gameObject.layer)) != 0;
                sb.Append($"\n   {i + 1}. {Path(col.transform)} {hits[i].distance:0.00}m 레이어={LayerMask.LayerToName(col.gameObject.layer)} 트리거={col.isTrigger} ")
                  .Append(hits[i].distance > ray.maxRaycastDistance ? "[거리 밖] " : "")
                  .Append(inMask ? "" : "[물리 마스크 밖] ")
                  .Append(Candidate(col));
            }
            Debug.Log(sb.ToString());
        }

        // 상호작용 대상 판별: 컴포넌트 · 켜짐 · 상호작용 레이어
        string Candidate(Collider col)
        {
            var it = col.GetComponentInParent<XRBaseInteractable>(true);
            if (it == null) return "상호작용 컴포넌트 없음 (막기만 함)";
            bool layerOk = (it.interactionLayers.value & ray.interactionLayers.value) != 0;
            string why = !it.isActiveAndEnabled ? "꺼져 있음" : !layerOk ? "상호작용 레이어 안 맞음" : "후보 OK";
            return $"대상={it.GetType().Name}({it.name}) {why}";
        }

        // ---------------------------------------------------------------- [5 실행] 핸들러 진입
        void HookUiModule()
        {
            if (module != null || EventSystem.current == null) return;
            module = EventSystem.current.currentInputModule as UIInputModule;
            if (module == null) return;
            module.pointerDown += OnUiPointerDown;
            module.pointerClick += OnUiPointerClick;
        }

        void OnUiPointerDown(GameObject target, PointerEventData e)
        {
            if (!Enabled || !IsMine(e)) return;
            Debug.Log($"{Tag} [5 실행] UI pointerDown → {(target != null ? Path(target.transform) : "대상 없음")}");
            // Button.onClick 진입을 보려고, 처음 누른 버튼에 로그 리스너를 붙임 (기존 리스너 뒤에 불리므로 "실행 직후")
            Button b = target != null ? target.GetComponentInParent<Button>() : null;
            if (b != null && hookedButtons.Add(b))
            {
                Button captured = b;
                b.onClick.AddListener(() => { if (Enabled) Debug.Log($"{Tag} [5 실행] Button.onClick 실행 끝 → {Path(captured.transform)}"); });
            }
        }

        void OnUiPointerClick(GameObject target, PointerEventData e)
        {
            if (!Enabled || !IsMine(e)) return;
            Debug.Log($"{Tag} [5 실행] UI pointerClick 직전 → {(target != null ? Path(target.transform) : "대상 없음")} (다음 줄에 onClick이 없으면 버튼이 꺼졌거나 리스너 없음)");
        }

        // 마우스 포인터(XRUIInputModule의 마우스 입력)와 손 레이를 구분
        bool IsMine(PointerEventData e) => e is TrackedDeviceEventData td && td.interactor == (IUIInteractor)ray;

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (Enabled) Debug.Log($"{Tag} [5 실행] XRI selectEntered → {Name(args.interactableObject)}");
            watched = args.interactableObject as XRBaseInteractable;
            if (watched != null) watched.activated.AddListener(OnActivated);
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (Enabled) Debug.Log($"{Tag} [5 실행] XRI selectExited → {Name(args.interactableObject)} (취소={args.isCanceled})");
            if (watched != null) watched.activated.RemoveListener(OnActivated);
            watched = null;
        }

        void OnActivated(ActivateEventArgs args)
        {
            if (Enabled) Debug.Log($"{Tag} [5 실행] XRI activated(쓰기) → {Name(args.interactableObject)}");
        }

        void OnDestroy()
        {
            if (module != null) { module.pointerDown -= OnUiPointerDown; module.pointerClick -= OnUiPointerClick; }
            if (ray != null) { ray.selectEntered.RemoveListener(OnSelectEntered); ray.selectExited.RemoveListener(OnSelectExited); }
            if (watched != null) watched.activated.RemoveListener(OnActivated);
            if (instance == this) instance = null;
        }

        static string Name(IXRInteractable i) => i is Component c ? c.name : "?";

        static string Path(Transform t)
        {
            string p = t.name;
            for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        static string MaskNames(LayerMask mask)
        {
            if (mask.value == 0) return "없음(메뉴 모드)";
            if (mask.value == ~0) return "전부";
            var sb = new StringBuilder();
            for (int i = 0; i < 32; i++)
                if ((mask.value & (1 << i)) != 0) sb.Append(LayerMask.LayerToName(i)).Append(',');
            return sb.ToString().TrimEnd(',');
        }
    }
}

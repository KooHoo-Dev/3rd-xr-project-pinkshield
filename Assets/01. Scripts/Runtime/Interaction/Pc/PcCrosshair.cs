using CardShop.UI;
using CardShop.UI.Hud;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 슬라임 커서 (PC_포팅_설계 3-2, 12-01 통합). 화면에 보이는 커서는 이것 하나이고, 가운데가 손(<see cref="PcHand"/>) 레이가 닿는 곳.
    /// 자리는 PcRig가 <see cref="SetPointer"/>로 넘김 (둘러볼 때 화면 가운데 · 일시정지 메뉴에서 마우스 자리, <see cref="PcPointer"/>).
    /// - 평소: 작고 조금 투명한 슬라임 / 잡거나 누를 수 있는 것(물건 · 누름 버튼 · 눌리는 화면 버튼) 위: 냠! 얼굴로 커지며 통 튐 / 쥐는 동안: 꾹(반투명)
    /// - 그림은 Resources/PcCursor/Slime_Idle · Slime_Hover · Slime_Hold (Gemini 생성 → 카드아트_작업키트/9_UI). 그림이 없으면 점.
    /// 12-01 이전에는 점(실제 판정) 오른쪽 아래에 슬라임을 따로 그려, 슬라임을 버튼에 대고 눌러도 점 자리가 눌려 빗나갔음.
    /// </summary>
    public sealed class PcCrosshair : MonoBehaviour
    {
        const float Dot = 6f, DotHover = 9f;   // px (1080p 기준, 화면 크기에 맞춰 늘어남)
        const float SlimeSize = 30f, SlimeHoverSize = 44f;   // 가운데가 판정 자리라 평소에는 작게 (가리키는 글자를 덜 가림)
        static readonly Color SlimeIdle = new Color(1f, 1f, 1f, 0.8f);
        const float PopSeconds = 0.18f, PopScale = 1.25f;
        static readonly Color Idle = new Color(1f, 0.97f, 0.9f, 0.85f);
        static readonly Color Hover = new Color(1f, 0.82f, 0.35f, 1f);
        static readonly Color Holding = new Color(1f, 0.97f, 0.9f, 0.35f);
        static readonly Color SlimeHolding = new Color(1f, 1f, 1f, 0.7f);

        enum State { Idle, Hover, Holding }

        PcHand hand;
        Canvas canvas;
        RectTransform mark;
        Image image;
        RectTransform slime;
        Image slimeImage;
        Sprite idleSprite, hoverSprite, holdSprite;
        State state = (State)(-1);
        float popTime = 1f;
        HudBox prompt;                          // 조준점 아래 키 안내 ([좌클릭] 봉투에 담기 등, PcHand.Prompt)
        string promptShown;
        Vector2 pointerAt;

        public static PcCrosshair Create(Transform parent, PcHand hand)
        {
            var go = new GameObject("PcCrosshair");
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = UI.Hud.PcUiLayers.Cursor; // 화면 전환 검은 막(DayTransition) 바로 아래
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var c = go.AddComponent<PcCrosshair>();
            c.hand = hand;
            c.canvas = canvas;
            var center = new Vector2(0.5f, 0.5f);
            // 이름 칩 + 설명 + 키 (PcHoverInfo). 커서 캔버스(맨 위)가 아니라 자기 층(HoverLabel)에 — 모달 판보다 늘 아래 (12-04)
            var labelLayer = new GameObject("HoverLabelLayer", typeof(RectTransform));
            labelLayer.transform.SetParent(go.transform, false);
            var lr = (RectTransform)labelLayer.transform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = lr.offsetMax = Vector2.zero;
            var labelCanvas = labelLayer.AddComponent<Canvas>();
            labelCanvas.overrideSorting = true;
            labelCanvas.sortingOrder = UI.Hud.PcUiLayers.HoverLabel;
            c.prompt = new HudBox(labelLayer.transform, "Prompt", center, new Vector2(0.5f, 1f), 22f, 560f, new Vector2(16f, 12f), true);
            c.idleSprite = LoadSprite("Slime_Idle");
            c.hoverSprite = LoadSprite("Slime_Hover");
            c.holdSprite = LoadSprite("Slime_Hold");
            if (c.idleSprite != null)
            {
                c.slimeImage = NewImage(go.transform, "Slime", out c.slime);
                c.slimeImage.preserveAspect = true;
            }
            else
            {
                c.image = NewImage(go.transform, "Mark", out c.mark); // 그림이 없을 때만 점
                c.image.sprite = UiSprites.Circle();
            }
            return c;
        }

        static Image NewImage(Transform parent, string name, out RectTransform rect)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        // 텍스처로 읽어 스프라이트를 만듦 (가져오기 설정을 Sprite로 바꾸지 않아도 되게)
        static Sprite LoadSprite(string file)
        {
            var tex = Resources.Load<Texture2D>("PcCursor/" + file);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>포인터 화면 자리 (px). 해상도가 바뀌어도 맞게 캔버스 배율로 나눔</summary>
        public void SetPointer(Vector2 screenPosition)
        {
            Vector2 at = PcPointer.ToCanvas(screenPosition, new Vector2(Screen.width, Screen.height), canvas != null ? canvas.scaleFactor : 1f);
            if (slime != null) slime.anchoredPosition = at;
            if (mark != null) mark.anchoredPosition = at;
            pointerAt = at;
        }

        // 반응은 "누를 수 있는 것" 위에서만: 판 배경 · 글자 같은 UI 위에서는 평소 모양
        bool CanUseHovered(bool ignoreWorld)
        {
            var ray = hand.Interactor;
            if (!ignoreWorld && ray.interactablesHovered.Count > 0) return true; // 넘기기 · 결과판 중에는 뒤쪽 물건에 반응하지 않음
            if (!ray.TryGetCurrentUIRaycastResult(out RaycastResult ui) || ui.gameObject == null) return false;
            Selectable sel = ui.gameObject.GetComponentInParent<Selectable>();
            if (sel != null) return sel.IsInteractable();
            return ui.gameObject.GetComponentInParent<IPointerClickHandler>() != null
                || ui.gameObject.GetComponentInParent<IDragHandler>() != null; // 컴퓨터 화면 넘기기 등
        }

        // 조준점 바로 아래 작은 판: 지금 할 수 있는 키 (설계 3-5 키 안내의 첫 부분)
        // 지금 키 줄 자리 (HUD가 없으면 걷기로 봄) · 결과판이 떠 있는지
        static PcKeyContext DockContext()
        {
            PcHud hud = PcHud.Instance;
            return hud != null && hud.KeyDock != null ? hud.KeyDock.Context : PcKeyContext.Walk;
        }

        static bool ResultShown() => PcPackResultView.Instance != null && PcPackResultView.Instance.Visible;

        void UpdatePrompt(bool modal)
        {
            // 호버 카드: 분홍 이름 칩 + 짧은 설명 + 금색 키 뱃지 (옛 흰 글씨 이름표 대신, 12-03 저녁). 옵션 "가리킨 물건 안내"로 끔
            // 모달이 열려 있으면 뒤쪽 물건 호버를 읽지 않고(PcHoverInfo.Read를 부르지 않음), 떠 있던 이름표도 이 프레임에 숨김 (12-04, PcModalRule)
            if (modal)
            {
                ClearHover();
                return;
            }
            PcHoverCard card = PcHudOptions.IsOn(PcHudOption.WorldHints) ? PcHoverInfo.Read(hand) : default;
            string want = card.Empty ? null : card.Title + "|" + card.Body;
            if (want != promptShown)
            {
                promptShown = want;
                if (want == null) prompt.Hide();
                else prompt.Show(card.Body, card.Title, UiTheme.SoftPink, UiTheme.SoftGold);
            }
            if (!prompt.Visible) return;
            prompt.Root.anchoredPosition = pointerAt + new Vector2(0f, -52f); // 이름 칩이 위로 걸치는 만큼 더 내림
            prompt.Tick(1f);
        }

        /// <summary>떠 있는 이름표를 바로 숨기고 지금 가리킨 대상 기억을 비움 (모달에 들어가는 프레임)</summary>
        public void ClearHover()
        {
            promptShown = null;
            if (prompt != null && prompt.Visible) prompt.Hide();
        }

        /// <summary>이름표가 보이는지 (테스트 · 대상 하이라이트가 옅어짐 PcTargetHighlightSystem)</summary>
        public bool HoverLabelVisible => prompt != null && prompt.Visible;

        void LateUpdate()
        {
            if (hand == null || hand.Interactor == null) return;
            // 키 줄 자리는 한 프레임 늦을 수 있어 넘기기(hand.Revealing, PcRig가 Update에서 넣음) · 결과판도 직접 봄 (BUG-071 보탬)
            PcKeyContext dock = DockContext();
            bool revealing = hand.Revealing, result = ResultShown();
            UpdatePrompt(PcModalRule.BlocksWorldHover(dock, revealing, result));
            bool holding = hand.Interactor.hasSelection;
            bool hover = !holding && CanUseHovered(PcModalRule.IgnoresWorldTargets(dock, revealing, result));
            State now = holding ? State.Holding : hover ? State.Hover : State.Idle;

            if (mark != null)
            {
                float dot = hover ? DotHover : Dot;
                mark.sizeDelta = new Vector2(dot, dot);
                image.color = holding ? Holding : hover ? Hover : Idle;
            }

            if (slime == null) return;
            if (now != state)
            {
                if (now == State.Hover) popTime = 0f; // 잡을 수 있는 것을 만나면 통 튐
                state = now;
                slimeImage.sprite = now == State.Hover && hoverSprite != null ? hoverSprite
                    : now == State.Holding && holdSprite != null ? holdSprite : idleSprite;
                slimeImage.color = now == State.Holding ? SlimeHolding : now == State.Hover ? Color.white : SlimeIdle;
            }
            popTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(popTime / PopSeconds);
            float pop = 1f + (PopScale - 1f) * Mathf.Sin(t * Mathf.PI); // 커졌다 돌아옴
            float size = (now == State.Hover ? SlimeHoverSize : SlimeSize) * pop;
            slime.sizeDelta = new Vector2(size, size);
        }
    }
}

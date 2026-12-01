using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace CardShop.UI
{
    /// <summary>
    /// 월드 캔버스를 다른 모든 것 위에 그립니다 (12-01 일시정지 판 버그).
    /// 원인: 월드의 반투명 물체는 "정렬 순서(sortingOrder)"가 거리보다 먼저라, 안내 칠판 글자(순서 1)가 더 멀리 있어도
    /// 일시정지 판(순서 0) 뒤에 그려져 판 위로 비쳤음. 자막 · 알림(TextPlate.DrawOnTop)은 Overlay 큐라 더 늦게 그려짐.
    /// 해결: 이 캔버스의 그림 · 글자를 Overlay 큐 + 깊이 검사 끔(ZTest Always)으로, 캔버스 순서는 가장 높게.
    /// 버튼이 나중에 복제돼 붙어도 되도록 보일 때마다 부릅니다 (재질은 하나를 같이 씀).
    /// </summary>
    public static class WorldUiOnTop
    {
        public const int SortingOrder = 1000;      // 자막 · 알림(최대 4)보다 위
        static Material imageMaterial;

        public static void Apply(GameObject root)
        {
            if (root == null) return;
            Canvas canvas = root.GetComponentInParent<Canvas>(true);
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = SortingOrder;
                // 판이 벽보다 멀리 떠도 벽에 막혀 클릭이 안 되는 일이 없게 (그림은 벽 위로 보이므로 판정도 같게)
                if (canvas.TryGetComponent(out TrackedDeviceGraphicRaycaster raycaster)) raycaster.checkFor3DOcclusion = false;
            }

            Material mat = ImageMaterial();
            foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
            {
                if (g is TMP_Text t)
                {
                    Material m = t.fontMaterial; // 이 글자만의 재질 (공용 글꼴 재질은 그대로)
                    m.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
                    m.renderQueue = (int)RenderQueue.Overlay;
                }
                else if (mat != null && (g.material == null || g.material == g.defaultMaterial)) g.material = mat;
            }
        }

        static Material ImageMaterial()
        {
            if (imageMaterial != null) return imageMaterial;
            Shader shader = Shader.Find("UI/Default");
            if (shader == null) return null;
            imageMaterial = new Material(shader) { name = "WorldUiOnTop", hideFlags = HideFlags.DontSave, renderQueue = (int)RenderQueue.Overlay };
            imageMaterial.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            return imageMaterial;
        }
    }
}

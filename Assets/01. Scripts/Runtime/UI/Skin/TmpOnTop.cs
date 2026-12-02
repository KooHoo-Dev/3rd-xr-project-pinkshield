using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace CardShop.UI
{
    /// <summary>
    /// TMP 글자를 "맨 위"(깊이 검사 끔 + Overlay 큐 + 정렬 순서)로 그립니다. 본 글자뿐 아니라 딸린 조각(TMP_SubMesh · TMP_SubMeshUI)까지.
    /// 12-01 혼잣말 글자 빠짐 버그 (스크린샷 22:13 "오 · 유니크 · 은거 · 시판…"):
    /// 한글 글꼴은 실행 중에 글자를 더하고(Dynamic) 아틀라스가 여러 장이라, 첫 장(1024²)이 차면 새 글자는 두 번째 장 →
    /// 자식 조각(TMP_SubMesh)이 따로 그림. 예전에는 본 글자의 MeshRenderer 정렬 순서 · 재질만 바꿔서
    /// 조각은 만들어질 때 복사한 옛 정렬 순서(2) · 보통 재질 그대로 → 맨 위(500)로 올라간 종이 판이 그 글자들을 덮었음.
    /// - 정렬 순서: MeshRenderer가 아니라 TextMeshPro.sortingOrder로 넣어야 TMP가 조각에도 넣어 줌 (나중에 생기는 조각도 본 글자 값을 복사)
    /// - 재질: 본 글자 재질(이 글자만의 사본)을 바꾼 뒤 다시 그리면 TMP가 두 번째 장 재질을 "이 사본"에서 만듦.
    ///   사본이 전에 이미 쓰였으면 TMP가 예전 두 번째 장 재질을 재사용하므로(깊이 · 큐는 다시 복사 안 함), 지금 쓰는 조각 재질도 맞춤.
    ///   지금 쓰는 조각 재질(textInfo.meshInfo[1..])은 이 사본에서 나온 것이라 다른 글자와 같이 쓰지 않음 — 안 쓰는 옛 조각은 건드리지 않음
    /// </summary>
    public static class TmpOnTop
    {
        /// <param name="sortingOrder">3D 글자(TextMeshPro)의 정렬 순서. 캔버스 글자(UGUI)는 캔버스가 정하므로 쓰지 않음</param>
        public static void Apply(TMP_Text text, int sortingOrder)
        {
            if (text == null) return;
            if (text is TextMeshPro world) world.sortingOrder = sortingOrder;

            SetOnTop(text.fontMaterial); // 이 글자만의 사본 (공용 글꼴 재질은 그대로)
            text.ForceMeshUpdate(true);

            TMP_TextInfo info = text.textInfo;
            if (info == null || info.meshInfo == null) return;
            int n = Mathf.Min(info.materialCount, info.meshInfo.Length);
            for (int i = 1; i < n; i++) SetOnTop(info.meshInfo[i].material); // 0은 본 글자
        }

        static void SetOnTop(Material m)
        {
            if (m == null) return;
            m.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            m.renderQueue = (int)RenderQueue.Overlay;
        }
    }
}

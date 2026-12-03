using TMPro;
using UnityEngine;

namespace CardShop.Decor
{
    /// <summary>
    /// 간판 네온 모양 (12-03 PC 타이틀 다듬기). ShopFrontSign이 실행 중에 붙입니다 — 씬 · 프리팹은 그대로.
    /// ① 판 가장자리 네온관: Quad + CardShop/NeonTube 셰이더 (밝기 _Lit). ② 글자 후광: 글자를 복사해 조금 두껍고 흐리게(_FaceDilate · _OutlineSoftness,
    /// 셰이더 키워드가 필요 없어 빌드에서 빠지지 않음) 뒤에 그림. ③ 원래 분홍 테 상자는 어둡게 눌러 관이 빛나 보이게.
    /// </summary>
    public sealed class SignNeonGlow : MonoBehaviour
    {
        const string ShaderName = "CardShopNeonTube"; // Resources

        static readonly int LitId = Shader.PropertyToID("_Lit");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int SizeId = Shader.PropertyToID("_Size");
        static readonly int HalfId = Shader.PropertyToID("_Half");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>관 바깥으로 후광이 퍼질 여백 (m)</summary>
        const float GlowMargin = 0.14f;
        /// <summary>판 가장자리에서 관까지 안쪽 거리 (m)</summary>
        const float TubeInset = 0.035f;

        Material tubeMat;
        TMP_Text halo;

        public TMP_Text Halo => halo;

        /// <summary>판(Board) 크기 · 글자를 받아 네온관 · 후광을 만듭니다. 셰이더가 없으면 후광만.</summary>
        public void Build(TMP_Text label, Transform board, Transform frame, Color tubeColor)
        {
            if (label == null) return;
            Vector2 size = board != null ? (Vector2)board.localScale : new Vector2(3.2f, 0.5f);
            float front = label.transform.localPosition.z;

            var shader = Resources.Load<Shader>(ShaderName);
            if (shader != null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "NeonTube";
                Destroy(quad.GetComponent<Collider>()); // 손 · 레이를 막지 않게
                quad.transform.SetParent(transform, false);
                quad.transform.localPosition = new Vector3(0f, 0f, front + 0.004f); // 글자보다 조금 앞 (관은 가장자리라 글자와 겹치지 않음)
                quad.transform.localRotation = label.transform.localRotation;
                Vector2 quadSize = size + Vector2.one * (GlowMargin * 2f);
                quad.transform.localScale = new Vector3(quadSize.x, quadSize.y, 1f);

                tubeMat = new Material(shader) { name = "NeonTube (실행 중)" };
                tubeMat.SetColor(ColorId, tubeColor);
                tubeMat.SetVector(SizeId, quadSize);
                tubeMat.SetVector(HalfId, size * 0.5f - Vector2.one * TubeInset);
                var r = quad.GetComponent<MeshRenderer>();
                r.sharedMaterial = tubeMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                SetBorder(0f);
            }

            // 원래 분홍 테 상자 → 짙은 자두색 (관이 광원처럼 보이게)
            if (frame != null && frame.TryGetComponent(out Renderer fr))
            {
                var block = new MaterialPropertyBlock();
                fr.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(0.2f, 0.12f, 0.24f));
                fr.SetPropertyBlock(block);
            }

            BuildHalo(label);
        }

        void BuildHalo(TMP_Text label)
        {
            var go = Instantiate(label.gameObject, label.transform.parent, false);
            go.name = "NeonHalo";
            go.transform.localPosition = label.transform.localPosition - new Vector3(0f, 0f, 0.0015f); // 글자 바로 뒤
            halo = go.GetComponent<TMP_Text>();
            if (halo == null) { Destroy(go); return; }
            Material m = halo.fontMaterial; // 이 글자만의 복사본
            m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.32f);
            m.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.55f);
            if (halo is TextMeshPro h && label is TextMeshPro l) h.sortingOrder = l.sortingOrder - 1;
            halo.UpdateMeshPadding();
            halo.raycastTarget = false;
        }

        /// <summary>테두리 네온관 밝기 (0~1)</summary>
        public void SetBorder(float level)
        {
            if (tubeMat != null) tubeMat.SetFloat(LitId, Mathf.Clamp01(level));
        }

        void OnDestroy()
        {
            if (tubeMat != null) Destroy(tubeMat);
        }
    }
}

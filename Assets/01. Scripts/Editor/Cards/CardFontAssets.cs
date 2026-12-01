using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CardShop.Cards.EditorTools
{
    /// <summary>
    /// 카드 글꼴 TMP 에셋 (카드_앞면_UI_개선_제안 3-1, 12-01): 이름 · 번호 = 주아, 설명 · 정보 = G마켓 산스 Medium.
    /// 없으면 TTF에서 동적(Dynamic) SDF 에셋을 만들고, 없는 글자(주아의 가운뎃점 "·" 등)는 Noto Sans KR로 대신 그리게 둡니다.
    /// 본문 글꼴을 바꾸려면 BodyTtf · BodySdf 두 줄만 바꾸면 됩니다 (G마켓 산스 라이선스 확인 전 대비).
    /// </summary>
    public static class CardFontAssets
    {
        const string Dir = "Assets/99. External Assets/Font/";
        public const string TitleTtf = Dir + "Jua/Jua-Regular.ttf";
        public const string TitleSdf = Dir + "Jua/Jua-Regular SDF.asset";
        public const string BodyTtf = Dir + "GmarketSans/GmarketSansTTFMedium.ttf";
        public const string BodySdf = Dir + "GmarketSans/GmarketSansTTFMedium SDF.asset";

        public static TMP_FontAsset Title() => Ensure(TitleTtf, TitleSdf);
        public static TMP_FontAsset Body() => Ensure(BodyTtf, BodySdf);

        static TMP_FontAsset Ensure(string ttfPath, string sdfPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogWarning($"[CardFontAssets] 글꼴 파일이 없습니다: {ttfPath} → 기본 글꼴을 씁니다.");
                return null;
            }

            // 지금 NotoSansKR SDF와 같은 동적 방식: 쓰는 글자만 실행 중에 아틀라스에 더해짐
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (asset == null)
            {
                Debug.LogWarning($"[CardFontAssets] SDF 에셋을 만들지 못했습니다: {ttfPath}");
                return null;
            }
            asset.name = System.IO.Path.GetFileNameWithoutExtension(sdfPath);
            AssetDatabase.CreateAsset(asset, sdfPath);
            asset.atlasTextures[0].name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            var noto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DataPaths.Font);
            if (noto != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { noto };

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CardFontAssets] 만들었습니다: {sdfPath}");
            return asset;
        }
    }
}

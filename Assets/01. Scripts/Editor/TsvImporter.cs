using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace CardShop.EditorTools
{
    /// <summary>
    /// .tsv를 TextAsset으로 가져옴 (12-04, 대사 TSV 관리). Unity 기본 가져오기는 .txt · .csv는 알지만 .tsv는 몰라
    /// Resources.Load로 읽을 수 없음 → 글 그대로 TextAsset 하나로 만듦. 빌드에도 그대로 들어감.
    /// </summary>
    [ScriptedImporter(1, "tsv")]
    public sealed class TsvImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            var asset = new TextAsset(File.ReadAllText(ctx.assetPath));
            ctx.AddObjectToAsset("text", asset);
            ctx.SetMainObject(asset);
        }
    }
}

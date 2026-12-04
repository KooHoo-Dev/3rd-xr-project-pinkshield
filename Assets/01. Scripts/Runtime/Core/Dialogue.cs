using System.Collections.Generic;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.Core
{
    /// <summary>
    /// 게임이 쓰는 대사 표 (12-04, 대사 TSV 관리). Assets/Resources/Dialogue/*.tsv를 처음 쓸 때 한 번 읽어 한 표로 합칩니다.
    /// 파일이 없거나 줄이 깨져도 게임은 멈추지 않음: 깨진 줄은 경고만 남기고 버리고, 찾는 대사가 없으면 부른 쪽의 기본 문장(fallback)을 씀.
    /// 표 만들기 · 찾기는 순수 <see cref="DialogueTable"/>, 이 클래스는 읽기 · 무작위 고르기만.
    /// .tsv 파일은 에디터의 TsvImporter가 TextAsset으로 가져옵니다 (Unity 기본은 .tsv를 모름).
    /// </summary>
    public static class Dialogue
    {
        public const string Folder = "Dialogue";

        static DialogueTable table;
        static readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();

        /// <summary>지금 표 (처음 부를 때 읽음)</summary>
        public static DialogueTable Table => table ??= Load();

        /// <summary>점검용: 표를 바꿔 끼움 (null이면 다음에 다시 읽음)</summary>
        public static void Use(DialogueTable t)
        {
            table = t;
            lastPick.Clear();
        }

        /// <summary>Resources/Dialogue의 TSV를 모두 읽어 한 표로. errors에 깨진 줄</summary>
        public static DialogueTable Load(List<string> errors = null)
        {
            var t = new DialogueTable();
            var problems = errors ?? new List<string>();
            TextAsset[] files = Resources.LoadAll<TextAsset>(Folder);
            foreach (TextAsset f in files) t.Add(f.text, f.name + ".tsv", problems);
            if (errors == null)
            {
                foreach (string p in problems) Debug.LogWarning($"[Dialogue] 버린 줄: {p}");
                if (files.Length == 0) Debug.LogWarning($"[Dialogue] Resources/{Folder}에 TSV가 없어 코드 기본 대사를 씁니다.");
            }
            return t;
        }

        /// <summary>(context, key)의 첫 대사, 없으면 fallback</summary>
        public static string Line(string context, string key, string fallback) => Table.Line(context, key, fallback);

        /// <summary>(context, key) 묶음에서 하나 (바로 전 문장은 피함). 묶음이 비면 fallback 목록에서</summary>
        public static string Pick(string context, string key, IReadOnlyList<string> fallback, IRandomSource random = null)
        {
            IReadOnlyList<string> pool = Table.Pool(context, key);
            if (pool.Count == 0) pool = fallback;
            if (pool == null || pool.Count == 0) return null;
            string id = context + "/" + key;
            int index = random != null ? random.Range(0, pool.Count) : Random.Range(0, pool.Count);
            if (pool.Count > 1 && lastPick.TryGetValue(id, out int last) && index == last) index = (index + 1) % pool.Count;
            lastPick[id] = index;
            return pool[index];
        }
    }
}

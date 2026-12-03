using System.Collections.Generic;
using CardShop.Core;
using TMPro;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 늘 떠 있던 옛 흰 글씨 월드 이름표("쓰레기통" · "대걸레 (청소 · 도둑 잡기)" · "스캐너" · "봉투" · "판매 진열대" · "오늘 무료 팩" ·
    /// 계산대 버튼 글씨)를 숨기고, 포인터가 그 물건에 닿았을 때만 조준점 아래 안내 판에 이름을 보여 줍니다 (12-03 저녁, UI 통합).
    /// 씬은 고치지 않음: 씬이 열리면 이름표를 찾아 끄고 "물건 → 이름"을 기억해 둡니다. VR은 그대로.
    /// 글 만들기는 <see cref="Split"/> · <see cref="Compose"/>(순수 계산, PcWorldNamesTests).
    /// </summary>
    public sealed class PcWorldNames : MonoBehaviour
    {
        /// <summary>숨길 이름표 글의 앞부분 (빌더가 씬에 구운 이름표)</summary>
        public static readonly string[] Known = { "판매 진열대", "쓰레기통", "대걸레", "오늘 무료 팩", "스캐너", "봉투" };
        const string NameColor = "#FFB3D1"; // 분홍 이름 (안내 판 테두리는 금색, 바탕은 딥 퍼플)

        static readonly Dictionary<Transform, string> names = new Dictionary<Transform, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            names.Clear();
            if (!PlayerPlatform.IsPc || FindAnyObjectByType<PcWorldNames>() != null) return;
            new GameObject("PcWorldNames").AddComponent<PcWorldNames>();
        }

        void Start()
        {
            foreach (TextMeshPro t in FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null || t.name != "Label" || t.transform.parent == null) continue;
                bool known = IsKnown(t.text);
                bool counterButton = !known && t.GetComponentInParent<PokeButton>(true) != null && UnderCounterKey(t.transform);
                if (!known && !counterButton) continue;
                names[t.transform.parent] = Clean(t.text);
                t.gameObject.SetActive(false);
            }
        }

        static bool UnderCounterKey(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                var k = t.GetComponent<PlacementKey>();
                if (k != null && k.key != null && k.key.StartsWith("Counter/")) return true;
            }
            return false;
        }

        /// <summary>옛 월드 이름표 글인가 (앞부분이 Known 중 하나)</summary>
        public static bool IsKnown(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (string k in Known)
                if (text.StartsWith(k)) return true;
            return false;
        }

        // 리치 텍스트 · 줄바꿈 정리
        static string Clean(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", "").Replace("\n", " ").Trim();

        /// <summary>닿은 물건(또는 그 부모)에 기억해 둔 이름. 없으면 null</summary>
        public static string NameOf(Transform hit)
        {
            for (Transform t = hit; t != null; t = t.parent)
                if (names.TryGetValue(t, out string n)) return n;
            return null;
        }

        /// <summary>"대걸레 (청소 · 도둑 잡기)" → ("대걸레", "청소 · 도둑 잡기"). 괄호가 없으면 설명은 null</summary>
        public static (string title, string note) Split(string label)
        {
            if (string.IsNullOrEmpty(label)) return (null, null);
            int open = label.IndexOf('(');
            int close = label.LastIndexOf(')');
            if (open <= 0 || close < open) return (label.Trim(), null);
            return (label.Substring(0, open).Trim(), label.Substring(open + 1, close - open - 1).Trim());
        }

        /// <summary>안내 판 글: 분홍 굵은 이름 + 흐린 설명, 그 아래 키 안내. 둘 다 없으면 null</summary>
        public static string Compose(string label, string action)
        {
            (string title, string note) = Split(label);
            if (string.IsNullOrEmpty(title)) return string.IsNullOrEmpty(action) ? null : action;
            string head = $"<color={NameColor}><b>{title}</b></color>" + (string.IsNullOrEmpty(note) ? "" : $"  <size=80%><color=#CCC2EB>{note}</color></size>");
            return string.IsNullOrEmpty(action) ? head : head + "\n" + action;
        }
    }
}

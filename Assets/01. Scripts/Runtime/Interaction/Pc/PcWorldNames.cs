using System.Collections.Generic;
using CardShop.Cleanup;
using CardShop.Core;
using CardShop.Customers;
using TMPro;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 늘 떠 있던 옛 흰 글씨 월드 이름표("쓰레기통" · "대걸레 (청소 · 도둑 잡기)" · "스캐너" · "봉투" · "판매 진열대" · "오늘 무료 팩" ·
    /// 계산대 버튼 글씨)를 숨기고, 포인터가 그 물건에 닿았을 때만 조준점 아래 안내 판에 이름을 보여 줍니다 (12-03 저녁, UI 통합).
    /// 씬은 고치지 않음: 씬이 열리면 이름표를 찾아 끄고, 계산대 버튼은 빈 명판까지 끔. VR은 그대로.
    /// 이름은 가리킨 물건의 종류(스캐너 · 봉투 · 카드 팩 · 대걸레 …)와 버튼 글씨에서 읽음 (12-03 밤: 이름표는 물건의 자식이 아니라
    /// 계산대 · 가게 뿌리 아래에 있어서 "이름표의 부모 = 물건"으로 기억하면 엉뚱한 이름 · "물건"으로 나왔음).
    /// 이름 나누기는 <see cref="Split"/>(순수 계산), 호버 카드 글은 <see cref="PcHoverInfo"/>.
    /// </summary>
    public sealed class PcWorldNames : MonoBehaviour
    {
        /// <summary>숨길 이름표 글의 앞부분 (빌더가 씬에 구운 이름표)</summary>
        public static readonly string[] Known = { "판매 진열대", "쓰레기통", "대걸레", "오늘 무료 팩", "스캐너", "봉투" };

        static readonly Dictionary<PokeButton, string> buttons = new Dictionary<PokeButton, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            buttons.Clear();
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
                t.gameObject.SetActive(false);
                Transform plate = t.transform.parent;
                if (counterButton && plate.name == "Nameplate") plate.gameObject.SetActive(false); // 글씨 없는 빈 명판도 (PokeButtonLook)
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

        /// <summary>
        /// 가리킨 물건의 이름 (괄호 안은 짧은 설명, <see cref="Split"/>). 물건 종류로 정하고, 누름 버튼은 버튼 글씨. 모르면 null.
        /// 바인더 · 컴퓨터 · 계산대 · 꽂이 자체는 들어가기 카드(<see cref="PcHoverInfo.EnterCard"/>)가 이름을 줌.
        /// </summary>
        public static string NameOf(Collider c)
        {
            if (c == null) return null;
            PokeButton button = c.GetComponentInParent<PokeButton>();
            if (button != null) return ButtonName(button);
            if (c.GetComponentInParent<BarcodeScanner>() != null) return "스캐너";
            if (c.GetComponentInParent<PaperBag>() != null) return "봉투";
            if (c.GetComponentInParent<TrashSpot>() != null) return "쓰레기";
            if (c.GetComponentInParent<TrashBin>() != null) return "쓰레기통";
            if (c.GetComponentInParent<Broom>() != null || c.GetComponentInParent<MopStation>() != null) return "대걸레 (청소 · 도둑 잡기)";
            if (c.GetComponentInParent<ScannableItem>() != null) return "손님이 고른 물건 (스캐너로 찍고 봉투에)";
            PackView pack = c.GetComponentInParent<PackView>();
            if (pack != null && pack.IsFree || Under(c.transform, "FreePack")) return "무료 카드 팩 (퇴근 후 개봉)";
            if (pack != null || c.GetComponentInParent<RackPack>() != null) return "카드 팩";
            if (Under(c.transform, "SalesStand")) return "판매 진열대";
            return null;
        }

        // 조상 중 이름이 prefix로 시작하는 것이 있나 (씬 · 인테리어 프리팹의 오브젝트 이름)
        static bool Under(Transform t, string prefix)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith(prefix)) return true;
            return false;
        }

        // 버튼 글씨 ("상자 열기 (500)" → "상자 열기"; 값은 짧은 설명 표가 줌). 숨긴 글씨도 읽음
        static string ButtonName(PokeButton b)
        {
            if (buttons.TryGetValue(b, out string n)) return n;
            n = null;
            foreach (TextMeshPro t in b.GetComponentsInChildren<TextMeshPro>(true))
                if (t.name == "Label") { n = Split(Clean(t.text)).title; break; }
            buttons[b] = n;
            return n;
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
    }
}

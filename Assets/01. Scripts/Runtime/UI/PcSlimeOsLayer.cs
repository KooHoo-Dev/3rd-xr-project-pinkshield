using System.Collections.Generic;
using CardShop.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// PC 전용 SlimeOS 덮개 (UIUX 개선안 3번 화면, DEC-052). 집 모니터(<see cref="HomeComputer"/>)의 월드 캔버스는 VR과 같이 쓰고,
    /// PC에서만 이 컴포넌트가 붙어 겉모양과 흐름을 시안대로 덮습니다. VR은 <see cref="Install"/>이 아무것도 하지 않음.
    /// - 창: 제목 줄 #4C3575 · 몸통 #2B213D, 작업 표시줄 #2B1E42 (창 잉크 테 · 하늘색 바탕화면은 PcMockupDress, DEC-051)
    /// - 버튼: 굵은 잉크 테 + 색 두께 (<see cref="PcUiTone.AddRim"/>)
    /// - 커뮤니티 · 시세: 예보 · 인기 · 분위기 칸마다 게시글 칸 + 분홍 왼쪽 띠
    /// - 홈쇼핑: 오른쪽에 장바구니 · 예상 잔액 · 배송 단계 띠 (<see cref="PcOrderCartPanel"/>)
    /// 쪽(판매 · 진열, 슬라이마켓)은 다른 설치기가 나중에 붙이므로, 화면 루트 수가 바뀔 때마다 새 것만 칠합니다.
    /// </summary>
    public sealed class PcSlimeOsLayer : MonoBehaviour
    {
        HomeComputer computer;
        readonly List<Transform> roots = new List<Transform>();
        readonly HashSet<Transform> themed = new HashSet<Transform>();
        int seen = -1;

        /// <summary>PC면 모니터에 덮개를 붙임 (HomeUpgradeInstaller가 모니터를 만든 직후 부름). VR이면 아무것도 안 함</summary>
        public static void Install(HomeComputer computer)
        {
            if (computer == null || !PlayerPlatform.IsPc || computer.GetComponent<PcSlimeOsLayer>() != null) return;
            computer.gameObject.AddComponent<PcSlimeOsLayer>().computer = computer;
        }

        void LateUpdate()
        {
            if (computer == null) return;
            roots.Clear();
            computer.CollectScreenRoots(roots);
            if (roots.Count == seen) return;
            seen = roots.Count;
            foreach (Transform root in roots)
                if (root != null && themed.Add(root)) Theme(root);
        }

        static void Theme(Transform root)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                switch (image.name)
                {
                    case "OsTitleBar": image.color = PcUiTone.TitleBar; break;
                    case "Bar": if (image.transform.parent != null && image.transform.parent.parent != null && image.transform.parent.parent.name == "SlimeOsTaskbar") image.color = PcUiTone.OsBar; break;
                    case "Background": if (Near(image.color, UiTheme.OsWindow)) image.color = PcUiTone.Panel; break;
                }
            }
            foreach (Button b in root.GetComponentsInChildren<Button>(true)) PcUiTone.AddRim(b);

            if (root.name == "CommunityWindow") Posts(root);
            if (root.TryGetComponent(out MarketScreen market)) PcOrderCartPanel.Attach(market);
        }

        // 커뮤니티: 예보 · 인기 TOP3 · 분위기 글을 게시글 칸으로 (시안 community-post: 옅은 칸 + 분홍 왼쪽 띠)
        static void Posts(Transform root)
        {
            if (root.childCount == 0) return;
            Transform c = root.GetChild(0);
            foreach (string name in new[] { "Forecast", "Top", "Mood" })
            {
                Transform text = c.Find(name);
                if (!(text is RectTransform rt)) continue;
                Image post = PcUiTone.Rounded(c, "Post_" + name, rt.anchorMin, rt.anchorMax, PcUiTone.Post, 8f);
                var prt = (RectTransform)post.transform;
                prt.offsetMin = new Vector2(-6f, 4f);
                prt.offsetMax = new Vector2(6f, -4f);
                post.transform.SetSiblingIndex(text.GetSiblingIndex()); // 글자 바로 뒤
                Image stripe = WorldUiKit.AddImage(post.transform, "Stripe", Vector2.zero, new Vector2(0f, 1f), PcUiTone.Pink);
                stripe.raycastTarget = false;
                ((RectTransform)stripe.transform).offsetMax = new Vector2(8f, 0f);
                if (text.TryGetComponent(out TMP_Text t)) t.margin = new Vector4(22f, 0f, 10f, 0f);
            }
            foreach (Transform child in c) if (child.name == "Divider") child.gameObject.SetActive(false); // 칸이 나눠 주므로 옅은 줄은 끔
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.06f;
    }
}

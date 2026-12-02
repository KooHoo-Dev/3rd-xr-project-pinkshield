using System.Collections.Generic;
using CardShop.Interaction.Pc;
using CardShop.UI;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-038: PC 조준 꽂기의 칸 고르기 · BUG-036: 컴퓨터 쪽 캔버스 목록</summary>
    public class PcRackDropTests
    {
        // 꽂이 칸 3개: 눈앞 2m, 좌우 0.1m 간격 (높이 1m)
        static readonly List<Vector3> Slots = new List<Vector3>
        {
            new Vector3(-0.1f, 1f, 2f), new Vector3(0f, 1f, 2f), new Vector3(0.1f, 1f, 2f),
        };
        static readonly Vector3 Eye = new Vector3(0f, 1f, 0f);
        const float Reach = 3f;

        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made) if (go != null) Object.DestroyImmediate(go);
            made.Clear();
        }

        static List<bool> Empty(params bool[] e) => new List<bool>(e);

        [Test]
        public void HitPoint_PicksNearestEmptySlotWithin30cm()
        {
            var hit = new Vector3(0.08f, 1f, 2.02f); // 오른쪽 칸 가까이 닿음
            Assert.AreEqual(2, PcRackDrop.PickSlot(hit, Eye, Vector3.forward, Reach, Slots, Empty(true, true, true)));
        }

        [Test]
        public void HitPoint_SkipsOccupiedSlots()
        {
            var hit = new Vector3(0.08f, 1f, 2.02f);
            Assert.AreEqual(1, PcRackDrop.PickSlot(hit, Eye, Vector3.forward, Reach, Slots, Empty(true, true, false)), "찬 칸은 빼고 다음으로 가까운 빈 칸");
        }

        [Test]
        public void AllFull_ReturnsNone()
        {
            var hit = new Vector3(0f, 1f, 2f);
            Assert.AreEqual(-1, PcRackDrop.PickSlot(hit, Eye, Vector3.forward, Reach, Slots, Empty(false, false, false)), "만석이면 꽂기 안내 없음");
        }

        [Test]
        public void FarHit_FallsBackToRayDistance()
        {
            // 레이가 칸 사이를 지나 멀리 벽(4m 뒤 · 도달 밖)에 닿음 → ② 레이와 칸 사이 거리로
            Vector3 dir = new Vector3(-0.1f, 0f, 2f).normalized; // 왼쪽 칸을 똑바로 (가운데 칸은 레이에서 약 0.1m)
            Assert.AreEqual(0, PcRackDrop.PickSlot(null, Eye, dir, Reach, Slots, Empty(true, true, true)));
            Assert.AreEqual(0, PcRackDrop.PickSlot(new Vector3(-0.5f, 1f, 6f), Eye, dir, 10f, Slots, Empty(true, true, true)),
                "닿은 곳이 칸 뒤쪽이면 가리지 않음");
        }

        [Test]
        public void RayFallback_RespectsDistanceReachAndBlocking()
        {
            Vector3 aside = new Vector3(0.5f, 0f, 2f).normalized; // 칸에서 한참 옆
            Assert.AreEqual(-1, PcRackDrop.PickSlot(null, Eye, aside, Reach, Slots, Empty(true, true, true)), "레이와 0.12m 밖");
            Assert.AreEqual(-1, PcRackDrop.PickSlot(null, Eye, Vector3.forward, 1.5f, Slots, Empty(true, true, true)), "도달 거리 밖");
            Assert.AreEqual(-1, PcRackDrop.PickSlot(null, Eye, Vector3.back, Reach, Slots, Empty(true, true, true)), "뒤쪽");
            var wall = new Vector3(0f, 1f, 1.2f); // 칸보다 0.8m 앞에서 막힘 (닿은 곳에서 칸까지는 0.3m 밖)
            Assert.AreEqual(-1, PcRackDrop.PickSlot(wall, Eye, Vector3.forward, Reach, Slots, Empty(true, true, true)), "앞이 막힘");
        }

        [Test]
        public void CanvasPage_CollectsItsCanvases()
        {
            RectTransform a = Rect("A"), b = Rect("B");
            var page = new CanvasPage(a, null, b);
            var roots = new List<Transform>();
            page.CollectRoots(roots);
            CollectionAssert.AreEqual(new Transform[] { a, b }, roots, "넣은 캔버스 그대로 (null 빼고)");
            RectTransform c = Rect("C");
            page.Add(c);
            roots.Clear();
            page.CollectRoots(roots);
            Assert.Contains(c, roots, "나중에 더한 캔버스(판매 · 진열 판 등)도");
        }

        RectTransform Rect(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            made.Add(go);
            return (RectTransform)go.transform;
        }
    }
}

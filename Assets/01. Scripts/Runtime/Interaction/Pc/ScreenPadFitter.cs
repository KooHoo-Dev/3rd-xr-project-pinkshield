using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 화면 버튼의 클릭 판정 넓히기 (PcScreenInput에서 나눔, BUG-078 + 12-04 동기화). 버튼 그림의 raycastPadding만 바꾸고 모양은 그대로, <see cref="Restore"/>하면 되돌림.
    /// 계산은 순수 <see cref="ButtonPadding"/>(변마다 이웃과의 틈의 절반까지만).
    /// 12-04: 예전에는 화면을 볼 때 한 번만 계산해서, 바인더 페이지 · 탭 전환이나 판매 판이 열려 켜지는 버튼이 생기면 값이 어긋났음
    /// (꺼져 있던 판의 버튼은 이웃이 없다고 보고 사방 18%로 넓어져 서로 겹침). 이제 꺼진 버튼은 넓히지 않고(패딩 0),
    /// 레이아웃이 바뀌면 <see cref="NotifyLayoutChanged"/>로 알려 <see cref="Fit"/>을 다시 부름.
    /// </summary>
    public sealed class ScreenPadFitter
    {
        const float PadRatio = 0.18f; // 버튼 판정을 짧은 변의 이 비율만큼 사방으로 넓힘 (12-02 널널한 클릭)

        /// <summary>바인더 Refresh · 판매 판 열고 닫기처럼 켜진 버튼이 바뀌었을 때 (PcScreenInput이 듣고 다시 맞춤)</summary>
        public static event Action LayoutChanged;
        public static void NotifyLayoutChanged() => LayoutChanged?.Invoke();

        readonly List<(Graphic graphic, Vector4 before)> padded = new List<(Graphic, Vector4)>();
        readonly HashSet<Graphic> seen = new HashSet<Graphic>();
        readonly List<Graphic> targets = new List<Graphic>();

        /// <summary>이전 값을 되돌린 뒤, 지금 켜진 버튼만 이웃과 겹치지 않게 다시 넓힘 (몇 번 불러도 같은 결과)</summary>
        public void Fit(IReadOnlyList<Transform> roots)
        {
            Restore();
            seen.Clear();
            targets.Clear();
            foreach (Transform root in roots)
            {
                if (root == null) continue;
                foreach (Selectable s in root.GetComponentsInChildren<Selectable>(false)) // 켜진 것만
                {
                    Graphic g = s.targetGraphic;
                    if (g != null && g.raycastTarget && g.isActiveAndEnabled && seen.Add(g)) targets.Add(g); // 두 번 넓히면 되돌릴 값이 넓힌 값이 됨
                }
            }
            foreach (Graphic g in targets)
            {
                Rect r = g.rectTransform.rect;
                float pad = Mathf.Min(r.width, r.height) * PadRatio;
                Canvas canvas = g.canvas;
                Vector4 p = new Vector4(pad, pad, pad, pad);
                if (canvas != null)
                {
                    // 캔버스 좌표 → 그림 자기 좌표 배율 (부모가 크기를 바꿔도 맞게)
                    float unit = Mathf.Max(0.0001f, g.transform.lossyScale.x / Mathf.Max(0.0001f, canvas.transform.lossyScale.x));
                    p = ButtonPadding.Compute(CanvasRect(g, canvas), NeighborRects(g, canvas), pad * unit) / unit;
                }
                padded.Add((g, g.raycastPadding));
                g.raycastPadding = -p; // raycastPadding 음수 = 바깥으로
            }
        }

        public void Restore()
        {
            foreach (var (graphic, before) in padded) if (graphic != null) graphic.raycastPadding = before;
            padded.Clear();
        }

        // 버튼 그림의 사각형을 소속 캔버스 안 좌표로 (같은 캔버스끼리만 이웃으로 비교)
        static Rect CanvasRect(Graphic g, Canvas canvas)
        {
            var c = new Vector3[4];
            g.rectTransform.GetWorldCorners(c);
            Transform t = canvas.transform;
            Vector2 a = t.InverseTransformPoint(c[0]), b = t.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        List<Rect> NeighborRects(Graphic self, Canvas canvas)
        {
            var list = new List<Rect>();
            foreach (Graphic o in targets)
                if (o != self && o.canvas == canvas) list.Add(CanvasRect(o, canvas)); // targets는 켜진 것만
            return list;
        }
    }
}

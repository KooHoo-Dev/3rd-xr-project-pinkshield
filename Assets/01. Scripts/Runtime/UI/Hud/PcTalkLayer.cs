using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 손님 말풍선 (12-03 밤). 월드 구름 말풍선(SpeechBubble) 대신 화면에 작은 흰 말풍선을 화자 머리 바로 위에 띄움 —
    /// 크기가 거리와 상관없이 일정하고, 왼쪽 위 SLIME PAY 카드 · 할 일 판 · 화면 위 띠를 가리지 않게 비켜 놓음(<see cref="PcTalkPlacement"/>).
    /// 모양은 혼잣말 · 사장님 말과 같음(<see cref="PcTalkStyle"/>). 대사 · 시간 · 일시정지는 부르는 쪽(SpeechBubble)이 정함. VR은 쓰지 않음.
    /// 화자가 카메라 뒤에 있으면 숨기고(시간은 흐름), 화자가 사라지면 지움.
    /// </summary>
    public sealed class PcTalkLayer : MonoBehaviour
    {
        const float Margin = 16f;          // 화면 둘레 · 피할 판 둘레 (px, 1080p 기준)
        const float TopReserve = 64f;      // 화면 위 띠 (px, 1080p 기준) — 위쪽 안내가 들어오는 자리
        const float FadeSeconds = 0.3f;
        const float TailSize = 14f;

        sealed class Entry
        {
            public HudBox Box;
            public RectTransform Tail;
            public Func<Vector3?> Anchor;
            public Func<bool> Paused;
            public float Left;
            public TypewriterText Typing;
        }

        readonly Dictionary<object, Entry> entries = new Dictionary<object, Entry>();
        readonly List<object> gone = new List<object>();
        readonly List<Rect> avoid = new List<Rect>(4);
        readonly Vector3[] corners = new Vector3[4];
        readonly List<RectTransform> avoidRects = new List<RectTransform>();
        Canvas canvas;

        public static PcTalkLayer Instance { get; private set; }

        /// <param name="avoidRects">비켜 갈 화면 판 (꺼져 있으면 무시)</param>
        public static PcTalkLayer Create(Transform canvas, params RectTransform[] avoidRects)
        {
            GameObject go = HudKit.Fill(canvas, "PcTalk").gameObject; // 캔버스를 꽉 채움 → 말풍선 기준점 (0,0) = 화면 왼쪽 아래
            var l = go.AddComponent<PcTalkLayer>();
            l.canvas = canvas.GetComponent<Canvas>();
            foreach (RectTransform r in avoidRects) if (r != null) l.avoidRects.Add(r);
            Instance = l;
            return l;
        }

        /// <summary>PC면 화면 말풍선으로 띄우고 true. owner마다 하나 (다시 부르면 글을 바꿈)</summary>
        public static bool TrySay(object owner, Func<Vector3?> anchor, string text, float seconds, Func<bool> paused)
        {
            PcTalkLayer l = Instance;
            if (l == null || owner == null || string.IsNullOrEmpty(text)) return false;
            if (!l.entries.TryGetValue(owner, out Entry e)) l.entries[owner] = e = l.NewEntry();
            e.Anchor = anchor;
            e.Paused = paused;
            e.Left = Mathf.Max(0.5f, seconds);
            PcTalkStyle.Show(e.Box, PcTalker.Customer, PaperBubble.EmphasisByColor(text));
            e.Typing.Restart();
            return true;
        }

        public static void Hide(object owner)
        {
            PcTalkLayer l = Instance;
            if (l == null || owner == null || !l.entries.TryGetValue(owner, out Entry e)) return;
            e.Left = 0f;
            e.Box.Hide();
            e.Tail.gameObject.SetActive(false);
        }

        Entry NewEntry()
        {
            var e = new Entry { Box = PcTalkStyle.NewBox(transform, "Talk", Vector2.zero, new Vector2(0.5f, 0f)) };
            e.Box.Body.fontStyle |= FontStyles.Bold;
            e.Typing = new TypewriterText(e.Box.Body);
            // 꼬리: 판 아래 머리 쪽의 작은 마름모 (테두리 색 하나 + 흰 하나). 판 자식이면 판 위에 그려지므로 판 바로 앞 형제로
            e.Tail = HudKit.Rect(transform, "Tail", Vector2.zero, new Vector2(0.5f, 0.5f));
            e.Tail.SetSiblingIndex(e.Box.Root.GetSiblingIndex());
            e.Tail.gameObject.SetActive(false);
            e.Tail.sizeDelta = Vector2.one * (TailSize + 4f);
            e.Tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
            AddImage(e.Tail, PcTalkStyle.Line);
            RectTransform inner = HudKit.Rect(e.Tail, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            inner.sizeDelta = Vector2.one * TailSize;
            AddImage(inner, PcTalkStyle.Fill);
            return e;
        }

        static void AddImage(RectTransform rt, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            CollectAvoid();
            gone.Clear();
            foreach (KeyValuePair<object, Entry> kv in entries)
            {
                Entry e = kv.Value;
                bool ownerGone = kv.Key is UnityEngine.Object o && o == null;
                if (!e.Box.Visible) { e.Tail.gameObject.SetActive(false); if (ownerGone) Drop(kv.Key, e); continue; }
                if (ownerGone) { Drop(kv.Key, e); continue; }
                float dt = Time.unscaledDeltaTime;
                if (e.Paused == null || !e.Paused()) { e.Left -= dt; e.Typing.Tick(dt); }
                Vector3? world = e.Anchor != null ? e.Anchor() : null;
                if (e.Left <= 0f || !world.HasValue) { e.Box.Hide(); e.Tail.gameObject.SetActive(false); continue; }
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(world.Value) : Vector3.back;
                bool front = sp.z > 0f;
                if (!front) { e.Box.Tick(0f); e.Tail.gameObject.SetActive(false); continue; } // 뒤에 있으면 안 보이게 (시간은 흐름)
                Vector2 size = e.Box.Size * scale;
                Rect r = PcTalkPlacement.Place(sp, size, new Vector2(Screen.width, Screen.height), avoid,
                    Margin * scale, TopReserve * scale, out bool tail);
                e.Box.Root.anchoredPosition = new Vector2(r.center.x, r.yMin) / scale;
                e.Tail.gameObject.SetActive(tail && e.Left > FadeSeconds); // 흐려지는 동안은 꼬리 먼저 뺌 (꼬리는 투명도가 따로라)
                if (tail) e.Tail.anchoredPosition = new Vector2(sp.x, r.yMin) / scale;
                e.Box.Tick(Mathf.Clamp01(e.Left / FadeSeconds));
            }
            foreach (object k in gone) entries.Remove(k);
        }

        void Drop(object key, Entry e)
        {
            e.Box.Hide();
            Destroy(e.Box.Root.gameObject);
            Destroy(e.Tail.gameObject);
            gone.Add(key);
        }

        void CollectAvoid()
        {
            avoid.Clear();
            foreach (RectTransform rt in avoidRects)
            {
                if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                rt.GetWorldCorners(corners); // 화면 겹침 캔버스: 월드 = 화면 px
                avoid.Add(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}

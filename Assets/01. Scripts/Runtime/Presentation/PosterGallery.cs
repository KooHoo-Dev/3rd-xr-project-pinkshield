using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 가게 · 집 액자 그림을 매일 바꿈 (BUG-046 + 12-02 피드백 D). 고르기는 <see cref="PosterPicker"/>(1일차 무작위, 2일차부터 얻은 카드 중심).
    /// - 액자 = 이름이 "Poster" · "WallPoster"이고 아래에 "PosterBg" · "PosterArt" 판이 있는 것 (DecorFactory가 만든 액자, 씬 · 프리팹을 고치지 않음)
    /// - 배경 판 = 카드 배경, 그림 판 = 캐릭터 (필드 · 알 카드는 배경만). 배경이 없는 카드는 예전 단색 바탕 그대로
    /// - 최적화: 카드 그림은 카드 데이터가 이미 들고 있어 새로 불러오는 그림 0장. 재질도 복사하지 않고 판마다 MaterialPropertyBlock
    /// 영업 시작 · 집에 올 때마다 다시 고릅니다. 스스로 붙습니다.
    /// </summary>
    public sealed class PosterGallery : MonoBehaviour
    {
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        readonly List<Transform> frames = new List<Transform>();
        readonly System.Random random = new System.Random();
        MaterialPropertyBlock block;
        GameContext context;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (GameContext.Instance != null && FindAnyObjectByType<PosterGallery>() == null)
                new GameObject("PosterGallery").AddComponent<PosterGallery>();
        }

        void Start()
        {
            context = GameContext.Instance;
            if (context == null) return;
            context.Events.PhaseChanged += OnPhaseChanged;
            Refresh();
        }

        void OnDestroy()
        {
            if (context != null) context.Events.PhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(GamePhaseId from, GamePhaseId to)
        {
            if (to == GamePhaseId.Business || to == GamePhaseId.Home) Refresh();
        }

        void Refresh()
        {
            if (context.Cards == null || context.Session == null) return;
            FindFrames();
            var candidates = new List<PosterPicker.Candidate>();
            foreach (CardData c in context.Cards.cards)
                if (c != null && (c.background != null || c.character != null))
                    candidates.Add(new PosterPicker.Candidate(c.id, (int)c.rarity, context.Session.Collection.IsDiscovered(c.id)));
            List<string> picks = PosterPicker.Pick(candidates, frames.Count, context.Session.Day, random);
            for (int i = 0; i < frames.Count && i < picks.Count; i++) Apply(frames[i], context.Cards.Get(picks[i]));
        }

        void FindFrames()
        {
            frames.Clear();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if ((t.name == "Poster" || t.name == "WallPoster") && t.Find("PosterArt") != null && t.Find("PosterBg") != null)
                    frames.Add(t);
        }

        void Apply(Transform frame, CardData card)
        {
            if (card == null) return;
            block ??= new MaterialPropertyBlock();
            var bg = frame.Find("PosterBg").GetComponent<Renderer>();
            var art = frame.Find("PosterArt").GetComponent<Renderer>();
            if (bg == null || art == null) return;

            if (card.background != null) SetTexture(bg, card.background);
            else bg.SetPropertyBlock(null); // 배경이 없는 카드: 예전 단색 바탕

            art.enabled = card.character != null; // 필드 · 알 카드는 배경 그림이 곧 그림
            if (card.character == null) return;
            // 캐릭터 그림은 정사각형인데 판은 세로로 김 → 늘이지 않고 양옆을 조금 잘라 맞춤 (액자는 정적 묶음이라 크기를 바꿔도 안 바뀜)
            Vector3 size = art.transform.lossyScale;
            float aspect = Mathf.Abs(size.y) > 0.0001f ? Mathf.Clamp01(Mathf.Abs(size.x / size.y)) : 1f;
            SetTexture(art, card.character, new Vector4(aspect, 1f, (1f - aspect) * 0.5f, 0f));
        }

        void SetTexture(Renderer r, Texture2D tex, Vector4? tiling = null)
        {
            block.Clear();
            block.SetTexture(BaseMap, tex);
            block.SetVector(BaseMapSt, tiling ?? new Vector4(1f, 1f, 0f, 0f));
            block.SetColor(BaseColor, Color.white);
            r.SetPropertyBlock(block);
        }
    }
}

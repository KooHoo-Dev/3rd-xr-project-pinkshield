using System;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using Core.Pure.Events;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 중앙 오디오 중계 (Step 3): 이벤트 버스의 <see cref="SoundRequested"/>를 받아 실제로 소리를 냅니다(기본은 Sfx).
    /// GameContext가 하나 만들어 들고 있습니다. 소리를 내는 쪽은 <see cref="Request"/>만 부르면 되고 AudioSource · SoundBank를 모릅니다.
    /// </summary>
    public sealed class SoundRelay : IDisposable
    {
        readonly IDisposable subscription;

        /// <param name="play">요청 하나를 실제로 내는 일 (테스트는 가짜를 넣음). 비우면 Sfx</param>
        public SoundRelay(EventBus bus, Action<SoundRequested> play = null)
        {
            if (bus == null) throw new ArgumentNullException(nameof(bus));
            subscription = bus.Subscribe(play ?? Sfx.Play);
        }

        public void Dispose() => subscription.Dispose();

        /// <summary>
        /// 매장 소리 요청: 게임 화면(GameContext)이 있으면 버스로, 없으면(타이틀 · 테스트 씬) 바로 Sfx로.
        /// </summary>
        public static void Request(in SoundRequested request)
        {
            GameContext ctx = GameContext.Instance;
            if (!SoundRequested.Publish(ctx != null ? ctx.Bus : null, request)) Sfx.Play(request);
        }

        public static void Request(SoundId id, Vector3 position, float spatial = 1f) =>
            Request(new SoundRequested(id, position, spatial));

        /// <summary>머리 자리에서 (공간감 0, 예전 Sfx.Play(id)와 같음)</summary>
        public static void RequestAtHead(SoundId id)
        {
            Camera cam = Camera.main;
            Request(new SoundRequested(id, cam != null ? cam.transform.position : Vector3.zero, 0f));
        }
    }
}

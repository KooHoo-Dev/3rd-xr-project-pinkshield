using System;
using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.UI.Hud;
using TMPro;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 개봉 결과를 어디에 보일지 고르는 곳 (12-03 UI 개편, DEC-048).
    /// PC = 화면 가운데 결과판(<see cref="PcPackResultView"/>, 1팩 · 상자 모두), VR = 지금처럼 계산대 더미 위 월드 결과함(<see cref="PackResultPanel"/>)
    /// · 상자 결과판(BoxResultBoard, CardRevealer가 그대로 부름).
    /// 개봉 진행기(CardRevealer)는 "결과를 보여 줘 / 닫아 줘"만 부르고, PC · VR 차이는 여기서만 나눔.
    /// </summary>
    public sealed class RevealResultRouter
    {
        readonly Transform parent;
        readonly Func<TMP_FontAsset> font;
        PackResultPanel world;

        public RevealResultRouter(Transform parent, Func<TMP_FontAsset> font)
        {
            this.parent = parent;
            this.font = font;
        }

        /// <summary>PC: 화면 가운데 결과판을 씀 (VR이면 false)</summary>
        public bool OnScreen => PlayerPlatform.IsPc && View != null;

        static PcPackResultView View
        {
            get
            {
                if (!PlayerPlatform.IsPc) return null;
                PcHud hud = PcHud.Ensure();
                return hud != null ? hud.PackResult : null;
            }
        }

        /// <summary>PC: 한 팩 결과를 화면 가운데에</summary>
        public void ShowPackOnScreen(PackResult pack, CardRarityStyles styles) => View?.ShowPack(pack, styles);

        /// <summary>PC: 상자 결과(팩별 한 줄 + 하이라이트)를 화면 가운데에</summary>
        public void ShowBoxOnScreen(IReadOnlyList<PackResult> packs, CardRarityStyles styles, int highlightCount) =>
            View?.ShowBox(packs, styles, highlightCount);

        /// <summary>VR: 계산대 더미 위 월드 결과함</summary>
        public void ShowPackInWorld(PackResult pack, CardRarityStyles styles, Vector3 position, Quaternion rotation, float fontSize, float popSeconds)
        {
            if (world == null) world = PackResultPanel.Create(parent, font());
            world.Show(pack, styles, position, rotation, fontSize, popSeconds);
        }

        /// <summary>떠 있는 결과판을 모두 닫음 (새 개봉 · 영업 시작 · 정리)</summary>
        public void Hide()
        {
            if (world != null) world.Hide();
            PcPackResultView v = PcPackResultView.Instance;
            if (v != null) v.Close();
        }
    }
}

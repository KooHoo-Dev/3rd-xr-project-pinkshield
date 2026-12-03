using CardShop.Decor;
using CardShop.UI;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-03 PC 타이틀 · 간판 다듬기: VR 표기 없는 제목 · 작은 부제, 네온 점등 곡선, 메뉴 먼저 → 간판 점등 순서
    /// </summary>
    public class TitleSignPolishTests
    {
        // ---------------------------------------------------------------- 문구
        [Test]
        public void Title_NoVrWord()
        {
            foreach (string s in new[] { TitleBoard.GameTitle, TitleBoard.SubTitle, TitleBoard.Tagline, TitleBoard.HeadingText })
                StringAssert.DoesNotContain("VR", s);
        }

        [Test]
        public void Title_MainThenSmallSubtitle()
        {
            Assert.AreEqual("슬라임 카드샵", TitleBoard.GameTitle);
            Assert.AreEqual("시뮬레이터", TitleBoard.SubTitle);
            string h = TitleBoard.HeadingText;
            Assert.IsTrue(h.StartsWith(TitleBoard.GameTitle + "\n"), "제목이 첫 줄, 부제는 바로 아래 줄");
            int sub = h.IndexOf(TitleBoard.SubTitle);
            int size = h.IndexOf("<size=");
            Assert.IsTrue(size >= 0 && size < sub, "부제는 작은 글자 태그 안");
        }

        [Test]
        public void Title_StartLabelKept()
        {
            Assert.AreEqual("출근하기", TitleBoard.StartLabel);
        }

        // ---------------------------------------------------------------- 점등 곡선
        [Test]
        public void Ignition_StartsOffEndsOn()
        {
            Assert.AreEqual(0f, NeonIgnition.Level(-1f));
            Assert.AreEqual(0f, NeonIgnition.Level(0f));
            Assert.AreEqual(1f, NeonIgnition.Level(NeonIgnition.Duration));
            Assert.AreEqual(1f, NeonIgnition.Level(10f));
        }

        [Test]
        public void Ignition_NeverOverBright()
        {
            for (float t = -0.1f; t < NeonIgnition.Duration + 0.1f; t += 0.005f)
            {
                float k = NeonIgnition.Level(t);
                Assert.That(k, Is.InRange(0f, 1f), $"t={t}");
            }
        }

        [Test]
        public void Ignition_HasOneSoftFlicker()
        {
            // 한 번 살짝 꺼졌다가(점등감) 다시 올라감 — 0까지 꺼지지는 않음
            float peak = NeonIgnition.Level(NeonIgnition.Duration * 0.18f);
            float dip = NeonIgnition.Level(NeonIgnition.Duration * 0.3f);
            float later = NeonIgnition.Level(NeonIgnition.Duration * 0.8f);
            Assert.Less(dip, peak);
            Assert.Greater(dip, 0f);
            Assert.Greater(later, peak);
        }

        [Test]
        public void Ignition_BorderFirstThenLettersInOrder()
        {
            float gap = NeonIgnition.DefaultLetterGap;
            Assert.Greater(NeonIgnition.LetterStart(0, gap), 0f, "테두리가 먼저");
            for (int i = 1; i < 14; i++)
                Assert.Greater(NeonIgnition.LetterStart(i, gap), NeonIgnition.LetterStart(i - 1, gap));
            Assert.AreEqual(NeonIgnition.LetterStart(13, gap) + NeonIgnition.Duration, NeonIgnition.TotalTime(14, gap), 1e-5f);
        }

        [Test]
        public void Ignition_WholeSignUnderTwoSeconds()
        {
            // "Slime CardShop" 14자 — 짧게 끝나야 메뉴를 보는 동안 자연스러움
            Assert.Less(NeonIgnition.TotalTime(14, NeonIgnition.DefaultLetterGap), 2f);
        }

        // ---------------------------------------------------------------- 메뉴 먼저
        [Test]
        public void Menu_PressableBeforeFullyRisen()
        {
            Assert.IsFalse(TitleIntro.CanPress(0f));
            Assert.IsTrue(TitleIntro.CanPress(TitleIntro.InteractableFrom));
            Assert.IsTrue(TitleIntro.CanPress(1f));
            Assert.Less(TitleIntro.InteractableFrom, 1f, "다 떠오르기 전에 이미 누를 수 있음 (간판 점등보다 먼저)");
        }

        [Test]
        public void Sign_LightAllStopsIgnitionImmediately()
        {
            var go = new GameObject("SignTest");
            try
            {
                var sign = go.AddComponent<ShopFrontSign>(); // label 없음: 글자 · 네온은 건너뜀
                sign.SetLit(0);
                Assert.IsFalse(sign.IsIgniting);
                sign.LightAll();
                Assert.IsFalse(sign.IsIgniting);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

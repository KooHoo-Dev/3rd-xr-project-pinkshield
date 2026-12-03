using System.Collections.Generic;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using CardShop.UI;
using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-03 저녁 묶음: 결과 카드 칸 넘침 · 상태 카드 비율 · 월드 이름표 → 호버 이름 · 접힌 팩 호버 2초 ·
    /// 계산 시점 손님 얼굴 · 손님 줄 선착순 · 바인더 옆 판매 판 문구
    /// </summary>
    public class PcUiEveningTests
    {
        // ---------------------------------------------------------------- 결과 카드 칸
        [Test]
        public void ResultTile_CharacterNeverBiggerThanInner()
        {
            Assert.AreEqual(100f, PcResultCardTile.CharacterSide(100f, 140f, 1.4f), 1e-4f, "큰 배율이어도 안쪽 너비까지");
            Assert.AreEqual(90f, PcResultCardTile.CharacterSide(100f, 90f, 1.2f), 1e-4f, "높이가 더 좁으면 높이까지");
            Assert.AreEqual(50f, PcResultCardTile.CharacterSide(100f, 140f, 0.2f), 1e-4f, "아래한도 0.5배");
            Assert.LessOrEqual(PcResultCardTile.GlowBelow, 6f, "등급 빛이 아래 등급 줄까지 번지지 않음");
        }

        // ---------------------------------------------------------------- 상태 카드
        [Test]
        public void StatusCard_HeaderOnly_WhenNoClock_AndGrowsWithClock()
        {
            Assert.AreEqual(PcStatusBar.Header, PcStatusBar.CardHeight(0f), 1e-4f);
            Assert.Greater(PcStatusBar.CardHeight(56f), PcStatusBar.Header + 56f, "시계 칸은 띠 아래 띄우고 아래 여백");
            Assert.LessOrEqual(PcStatusBar.Width, 400f, "위 가운데 알림 줄(최대 900px)과 겹치지 않게");
        }

        // ---------------------------------------------------------------- 월드 이름 → 호버
        [Test]
        public void WorldNames_KnownLabels()
        {
            foreach (string s in new[] { "판매 진열대", "쓰레기통", "대걸레 (청소 · 도둑 잡기)", "오늘 무료 팩 (퇴근 후 개봉)", "스캐너\n(E 꾹)", "봉투 (찍은 물건을 넣기)" })
                Assert.IsTrue(PcWorldNames.IsKnown(s), s);
            Assert.IsFalse(PcWorldNames.IsKnown("[돌아가기]"), "작업 자리 버튼 글씨는 그대로");
            Assert.IsFalse(PcWorldNames.IsKnown(null));
        }

        [Test]
        public void WorldNames_SplitAndCompose()
        {
            var (title, note) = PcWorldNames.Split("대걸레 (청소 · 도둑 잡기)");
            Assert.AreEqual("대걸레", title);
            Assert.AreEqual("청소 · 도둑 잡기", note);
            Assert.AreEqual(("쓰레기통", (string)null), PcWorldNames.Split("쓰레기통"));

            string s = PcWorldNames.Compose("쓰레기통", "[좌클릭] 버리기");
            StringAssert.Contains("<b>쓰레기통</b>", s);
            StringAssert.EndsWith("\n[좌클릭] 버리기", s, "이름 아래에 키 안내");
            Assert.AreEqual("[좌클릭] 버리기", PcWorldNames.Compose(null, "[좌클릭] 버리기"), "이름 없으면 키 안내만");
            Assert.IsNull(PcWorldNames.Compose(null, null));
        }

        // ---------------------------------------------------------------- 접힌 팩 호버
        [Test]
        public void FoldHover_TwoSecondsOnFold_ResetsWhenLeaving_PausesWhilePressing()
        {
            var h = new PcFoldHover();
            Assert.IsFalse(h.Tick(true, false, 1.5f));
            Assert.IsFalse(h.Tick(false, false, 0.1f), "벗어나면");
            Assert.AreEqual(0f, h.Elapsed, "처음부터");
            Assert.IsFalse(h.Tick(true, false, 1.5f));
            Assert.IsFalse(h.Tick(true, true, 5f), "누르는 중(뜯기 · 끌기 · 넘기기)은 세지 않음");
            Assert.AreEqual(1.5f, h.Elapsed, 1e-4f);
            Assert.IsTrue(h.Tick(true, false, 0.6f), "2초 누적 → 한 번");
            Assert.IsFalse(h.Tick(true, false, 1f), "같은 호버에서 또 울리지 않음");
        }

        // ---------------------------------------------------------------- 계산 시점
        [Test]
        public void CheckoutFraming_FaceInsideView()
        {
            var parts = new Bounds(new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 0.3f, 0.6f));
            Vector3 facing = PcCheckoutFraming.Facing(Vector3.back, Vector3.back); // 플레이어는 -z
            Bounds b = PcCheckoutFraming.WithFace(parts, facing, 0f);
            Vector3 face = new Vector3(0f, PcCheckoutFraming.FaceHeight, PcCheckoutFraming.FaceBehind);
            Assert.IsTrue(b.Contains(face) || (b.ClosestPoint(face) - face).sqrMagnitude < 1e-6f, "손님 얼굴 자리(계산대 건너편)를 판에 넣음");
            PcCheckoutFraming.Place(b, facing, 60f, 16f / 9f, out Vector3 pos, out Quaternion rot, out _);
            Vector3 local = Quaternion.Inverse(rot) * (face - pos);
            Assert.Greater(local.z, 0f);
            Assert.LessOrEqual(local.y / local.z, Mathf.Tan(30f * Mathf.Deg2Rad), "얼굴 윗부분이 화면 위로 잘리지 않음");
        }

        // ---------------------------------------------------------------- 손님 줄 선착순
        [Test]
        public void CustomerLine_WalksInOnlyAfterEveryoneAheadArrived()
        {
            var line = new CustomerLine<string>();
            line.Join("1번");
            line.Join("2번");
            var arrived = new HashSet<string>();
            Assert.IsTrue(line.AheadArrived("1번", arrived.Contains), "맨 앞은 바로 출발");
            Assert.IsFalse(line.AheadArrived("2번", arrived.Contains), "1번이 아직 걸어오는 중이면 2번은 기다림 (새치기처럼 안 보이게)");
            arrived.Add("1번");
            Assert.IsTrue(line.AheadArrived("2번", arrived.Contains));
            line.Leave("1번");
            Assert.IsTrue(line.AheadArrived("2번", _ => false), "앞사람이 떠나면 맨 앞");
            Assert.IsFalse(line.AheadArrived("없는 손님", _ => true));
        }

        // ---------------------------------------------------------------- 바인더 옆 판매 판
        [Test]
        public void BinderSellBar_Texts()
        {
            StringAssert.Contains("판매 등록 완료", BinderSellBar.DisplayText(DisplayResult.Ok, "불꽃 슬라임", "SR"));
            StringAssert.Contains("SR 이상", BinderSellBar.DisplayText(DisplayResult.RarityTooLow, "불꽃 슬라임", "SR"));
            StringAssert.Contains("가득", BinderSellBar.DisplayText(DisplayResult.DisplayFull, "x", "SR"));
            StringAssert.Contains("+$12", BinderSellBar.SellText(true, "불꽃 슬라임", 12));
            StringAssert.Contains("묶어", BinderSellBar.SellText(false, "x", 0));
            StringAssert.Contains("진열장에 세웠어요", BinderSellBar.ShowcaseText(ShowcaseResult.Ok, "x"));
            StringAssert.Contains("가득", BinderSellBar.ShowcaseText(ShowcaseResult.Full, "x"));
        }
    }
}

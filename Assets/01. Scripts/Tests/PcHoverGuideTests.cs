using CardShop.Core;
using CardShop.Interaction.Pc;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 저녁 보완: 호버 카드(이름 + 설명 + 키 뱃지) · "다음 할 일" 한 줄</summary>
    public class PcHoverGuideTests
    {
        static string Key(string k) => PcAim.Key(k);

        // ---------------------------------------------------------------- 키 뱃지
        [Test]
        public void Key_IsGoldBadge_KeepsBracketText()
        {
            string k = PcAim.Key("좌클릭");
            StringAssert.Contains("[좌클릭]", k);
            StringAssert.StartsWith("<mark=", k, "금색 뱃지 바탕");
            StringAssert.Contains("#FFD98A", k);
        }

        // ---------------------------------------------------------------- 호버 카드
        [Test]
        public void Hover_WorldName_WithNoteAndAimKeys()
        {
            PcHoverCard c = PcHoverInfo.Build("대걸레 (청소 · 도둑 잡기)", PcAimKind.Grabbable, $"{Key("우클릭")} 집기", PcEnterHint.None);
            Assert.AreEqual("대걸레", c.Title);
            Assert.AreEqual("청소 · 도둑 잡기", c.Note);
            StringAssert.Contains("[우클릭]", c.Body);
            StringAssert.Contains("청소 · 도둑 잡기", c.Body);
        }

        [Test]
        public void Hover_NoWorldName_UsesAimTitleAndNote()
        {
            PcHoverCard c = PcHoverInfo.Build(null, PcAimKind.Trash, PcAim.Prompt(PcAimKind.Trash), PcEnterHint.None);
            Assert.AreEqual("쓰레기", c.Title);
            Assert.IsNotNull(c.Note);
            PcHoverCard bin = PcHoverInfo.Build("쓰레기통", PcAimKind.BinTarget, PcAim.Prompt(PcAimKind.BinTarget), PcEnterHint.None);
            Assert.AreEqual("주운 쓰레기를 버리는 곳", bin.Note, "괄호 설명 없는 이름표는 표에서");
        }

        [Test]
        public void Hover_CounterItem_ShowsEnterInsteadOfGrab()
        {
            PcHoverCard c = PcHoverInfo.Build("스캐너\n(E 꾹)", PcAimKind.Grabbable, $"{Key("우클릭")} 집기", PcEnterHint.Counter);
            Assert.AreEqual("스캐너", c.Title);
            StringAssert.Contains("계산 자리로", c.Keys);
            StringAssert.DoesNotContain("[우클릭]", c.Keys, "계산대 물건은 계산 자리 안에서 다룸");
        }

        [Test]
        public void Hover_PayButton_KeepsPress_RackPackShowsBoth()
        {
            PcHoverCard pay = PcHoverInfo.Build("결제", PcAimKind.Button, PcAim.Prompt(PcAimKind.Button), PcEnterHint.Counter);
            StringAssert.Contains("누르기", pay.Keys, "누름 버튼은 그대로 누름");
            Assert.AreEqual("계산 자리에서는 Space로도 결제", pay.Note);

            PcHoverCard rack = PcHoverInfo.Build(null, PcAimKind.Grabbable, $"{Key("우클릭")} 집기", PcEnterHint.Rack);
            Assert.AreEqual("팩 꽂이", rack.Title);
            StringAssert.Contains("꽂이 앞으로", rack.Keys);
            StringAssert.Contains("[우클릭]", rack.Keys);
        }

        [Test]
        public void Hover_EnterOnly_AndEmpty()
        {
            PcHoverCard b = PcHoverInfo.Build(null, PcAimKind.None, null, PcEnterHint.Binder);
            Assert.AreEqual("바인더", b.Title);
            StringAssert.Contains("펼쳐 보기", b.Keys);
            Assert.IsTrue(PcHoverInfo.Build(null, PcAimKind.None, null, PcEnterHint.None).Empty);
            PcHoverCard nameOnly = PcHoverInfo.Build("판매 진열대", PcAimKind.None, null, PcEnterHint.None);
            Assert.AreEqual("판매 진열대", nameOnly.Title);
            Assert.IsNull(nameOnly.Keys);
            Assert.IsFalse(nameOnly.Empty);
        }

        // ---------------------------------------------------------------- 다음 할 일
        static PcNextState Walk(GamePhaseId phase) => new PcNextState { Context = PcKeyContext.Walk, Phase = phase };

        [Test]
        public void Next_Business_CustomerFirst_ThenCleanup_ThenWait()
        {
            PcNextState s = Walk(GamePhaseId.Business);
            s.CustomerAtCounter = true;
            s.CleanupPending = 2;
            StringAssert.Contains("계산대를", PcNextStep.Resolve(s), "손님이 먼저");
            s.CustomerAtCounter = false;
            StringAssert.Contains("치울 곳 2군데", PcNextStep.Resolve(s));
            s.CleanupPending = 0;
            StringAssert.Contains("손님이 오면", PcNextStep.Resolve(s));
        }

        [Test]
        public void Next_StationsAndBinder()
        {
            Assert.IsNull(PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Checkout, Phase = GamePhaseId.Business }), "계산 자리는 주문 쪽지가");
            Assert.IsNull(PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Result }), "결과판은 [좌클릭] 닫기가");
            Assert.IsNull(PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Holding }), "쥐고 있으면 조준 안내가");
            Assert.IsNull(PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Hidden }));
            StringAssert.Contains("Space 꾹", PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.PackTear }));
            StringAssert.Contains("넘겨", PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Reveal }));
            StringAssert.Contains("고르면", PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Binder }));
            StringAssert.Contains("옆 판에서", PcNextStep.Resolve(new PcNextState { Context = PcKeyContext.Binder, BinderCardPicked = true }));
        }

        [Test]
        public void Next_AfterHoursAndHome()
        {
            PcNextState a = Walk(GamePhaseId.AfterHours);
            Assert.IsNull(PcNextStep.Resolve(a), "무료 팩이 없으면 없음");
            a.FreePacksLeft = 1;
            StringAssert.Contains("무료 팩", PcNextStep.Resolve(a));
            StringAssert.Contains("바인더", PcNextStep.Resolve(Walk(GamePhaseId.Home)));
            Assert.IsNull(PcNextStep.Resolve(Walk(GamePhaseId.Title)));
        }
    }
}

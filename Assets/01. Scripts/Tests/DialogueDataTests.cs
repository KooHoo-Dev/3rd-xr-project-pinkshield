using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Tutorial;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>
    /// 실제 대사 TSV(Assets/Resources/Dialogue) 검사 (12-04 대사 TSV 전환): 깨진 줄 없음 · 빠진 상황 없음 · 오타 key 없음 ·
    /// 화자가 튜토리얼 단계와 맞음 · 자리표시({card} 등)가 그 자리에서 채워지는 것만. 대사를 고친 뒤 이 테스트가 실수를 잡아 줌.
    /// </summary>
    public class DialogueDataTests
    {
        static DialogueTable table;
        static readonly Regex Slot = new Regex(@"\{(\w+)\}");

        static DialogueTable T()
        {
            if (table != null) return table;
            var errors = new List<string>();
            table = Dialogue.Load(errors);
            Assert.IsEmpty(errors, "깨진 줄: " + string.Join(" / ", errors));
            return table;
        }

        [Test]
        public void Files_LoadWithoutErrors()
        {
            Assert.Greater(T().Count, 300, "TSV 네 개(customer · self · boss · tutorial)가 Resources/Dialogue에 있어야 함");
        }

        static void EveryEnumHas<TEnum>(string context, int min) where TEnum : struct, Enum
        {
            Dictionary<TEnum, List<string>> d = T().ForEnum<TEnum>(context);
            foreach (TEnum v in Enum.GetValues(typeof(TEnum)))
                Assert.IsTrue(d.TryGetValue(v, out List<string> l) && l.Count >= min, $"{context}/{v}: {min}줄 이상 필요 (반복 줄이기)");
        }

        [Test] public void Customer_EveryMoment_HasVariety() => EveryEnumHas<CustomerMoment>(CustomerLines.TsvContext, 5);
        [Test] public void Morning_EveryMood_HasVariety() => EveryEnumHas<MorningMood>("morning", 4);
        [Test] public void Evening_EveryMood_HasVariety() => EveryEnumHas<EveningMood>("evening", 4);

        [Test]
        public void NewSections_AreFilled()
        {
            foreach (EveningMood m in new[] { EveningMood.WorkPlain, EveningMood.WorkBusy, EveningMood.WorkQuiet, EveningMood.WorkClean,
                         EveningMood.WorkMessy, EveningMood.WorkLost, EveningMood.WorkThief, EveningMood.WorkRobbed })
                Assert.GreaterOrEqual(T().Pool(LoopLineRules.Settlement, m.ToString()).Count, 3, "정산 " + m);
            foreach (string k in new[] { "SuperRare", "Unique", "Legendary", "GodPack", "ManyNew" })
                Assert.GreaterOrEqual(T().Pool(LoopLineRules.Reveal, k).Count, 3, "카드 공개 " + k);
            foreach (string k in new[] { "Plain", "New", "NoPacks", "LastDay" })
                Assert.GreaterOrEqual(T().Pool(LoopLineRules.Binder, k).Count, 3, "바인더 " + k);
            Assert.IsTrue(T().Has(LoopLineRules.Final, "Boss") && T().Has(LoopLineRules.Final, "Self"), "엔딩");
            for (int day = 1; day <= 7; day++)
                Assert.IsFalse(string.IsNullOrWhiteSpace(T().Line(TutorialTsv.Memo, "day" + day)), $"{day}일차 메모");
        }

        [Test]
        public void OtherSources_AreCovered()
        {
            foreach (string k in new[] { "Hero", "Spill", "Slip" }) Assert.GreaterOrEqual(T().Pool("shop", k).Count, 4, k);
            foreach (string k in new[] { "Enter", "Steal", "Caught", "Escape" }) Assert.GreaterOrEqual(T().Pool("thief", k).Count, 4, "도둑 " + k);
            foreach (TrashNagTrigger trig in Enum.GetValues(typeof(TrashNagTrigger))) Assert.IsTrue(T().Has("trash-nag", trig.ToString()), "쓰레기 경고 " + trig);
            Assert.IsTrue(T().Has("fold", "Nudge") && T().Has("fold", "Found"), "접힌 팩");
            Assert.GreaterOrEqual(T().Pool("guard", "Edge").Count, 3, "구역 경계");
            Assert.IsTrue(T().Has("evening", "Fallback"));
        }

        [Test]
        public void NewKeys_AreFilled_ParkedKeysStayOut()
        {
            foreach (string k in new[] { LoopLineRules.BigSale, LoopLineRules.EndlessDay })
                Assert.GreaterOrEqual(T().Pool(LoopLineRules.Settlement, k).Count, 3, "정산 " + k);
            Assert.IsNotNull(TutorialTsv.EndlessMemo(T(), 8), "연장 근무 메모");
            foreach (string k in new[] { ShopRemarkRules.EmptyShelf, ShopRemarkRules.Messy, ShopRemarkRules.Popular })
                Assert.GreaterOrEqual(T().Pool(CustomerLines.TsvContext, k).Count, 3, "구경 손님 " + k);
            // 기능이 없어 주석 처리한 줄 (단골 손님 · 포스터 누르기): 다시 켜려면 코드부터
            Assert.IsFalse(T().Has(CustomerLines.TsvContext, "Regular"), "shop/Regular는 보류");
            Assert.IsFalse(T().Has(RoomTalk.Decor, "Poster"), "decor/Poster는 보류");
        }

        /// <summary>
        /// 돈 자리표시(packPrice · boxPrice · cleanupBonus · cleanupPenalty · picked*)는 코드가 MoneyText로 "$10"처럼 채움.
        /// 그래서 대사에 "${packPrice}"라고 쓰면 "$$10"이 됨 → 어떤 자리표시 앞에도 $를 붙이지 않음 (12-04 통화 기호 통일).
        /// </summary>
        [Test]
        public void NoDollarBeforePlaceholder()
        {
            var dollar = new Regex(@"\$\{\w+\}");
            foreach (DialogueTable.Row r in T().Rows)
                Assert.IsFalse(dollar.IsMatch(r.Line), $"{r.Source}:{r.LineNumber} '{dollar.Match(r.Line).Value}' — 값에 $가 이미 붙어 '$$'가 됨. $를 지워 주세요");
            foreach (TutorialStep s in TutorialDefaults.Steps())
                Assert.IsFalse(dollar.IsMatch((s.line ?? "") + (s.idleHint ?? "")), $"코드 기본 대본 {s.key}: 자리표시 앞 $");
        }

        static HashSet<string> TutorialKeys(out Dictionary<string, TutorialStep> byKey)
        {
            byKey = new Dictionary<string, TutorialStep>();
            foreach (TutorialStep s in TutorialPcText.ToPc(TutorialDefaults.Steps())) byKey[s.key] = s;
            return new HashSet<string>(byKey.Keys);
        }

        [Test]
        public void Tutorial_KeysExist_SpeakerMatches_EveryStepCovered()
        {
            HashSet<string> keys = TutorialKeys(out Dictionary<string, TutorialStep> byKey);
            var covered = new HashSet<string>();
            foreach (DialogueTable.Row r in T().Rows)
            {
                if (!r.Context.StartsWith("tutorial", StringComparison.Ordinal)) continue;
                Assert.IsTrue(keys.Contains(r.Key), $"{r.Source}:{r.LineNumber} 없는 단계 '{r.Key}' (오타?)");
                string want = byKey[r.Key].speaker == TutorialSpeaker.Self ? "self" : "boss";
                Assert.AreEqual(want, r.Speaker, $"{r.Source}:{r.LineNumber} {r.Key} 화자");
                if (r.Context == TutorialTsv.Line || r.Context == TutorialTsv.PcLine) covered.Add(r.Key);
            }
            foreach (string k in keys) Assert.IsTrue(covered.Contains(k), $"튜토리얼 '{k}' 문구가 TSV에 없음");
        }

        [Test]
        public void Placeholders_OnlyWhereFilled()
        {
            // 튜토리얼 자리표시는 코드 기본 대본이 이미 쓰는 것만 (TutorialDirector가 채움)
            var tutorialSlots = new HashSet<string>();
            foreach (TutorialStep s in TutorialDefaults.Steps())
                foreach (Match m in Slot.Matches(s.line ?? "")) tutorialSlots.Add(m.Groups[1].Value);
            foreach (DialogueTable.Row r in T().Rows)
                foreach (Match m in Slot.Matches(r.Line))
                {
                    string slot = m.Groups[1].Value;
                    bool ok = r.Context.StartsWith("tutorial", StringComparison.Ordinal) ? tutorialSlots.Contains(slot)
                        : r.Context == "shop" ? slot == "card" && r.Key == nameof(CustomerMoment.PaidCard)
                        : r.Context == RoomTalk.Decor || r.Context == RoomTalk.Delivery
                            ? RoomTalk.Slots.TryGetValue(r.Key, out string[] room) && Array.IndexOf(room, slot) >= 0
                        : r.Context == "evening" ?Array.IndexOf(new[] { "customers", "cleanups", "new", "packs", "day" }, slot) >= 0
                        : slot == "day" && (r.Context == "morning" || r.Context == LoopLineRules.Reveal || r.Context == LoopLineRules.Binder
                            || r.Context == LoopLineRules.Settlement || r.Context == LoopLineRules.Final);
                    Assert.IsTrue(ok, $"{r.Source}:{r.LineNumber} '{{{slot}}}'는 {r.Context}/{r.Key}에서 채워지지 않음");
                }
            // 연장 근무 날은 일차가 8, 9…라 {day}를 쓰지 않음
            foreach (string l in T().Pool("morning", nameof(MorningMood.Endless))) StringAssert.DoesNotContain("{day}", l);
        }

        [Test]
        public void TutorialTsv_OverridesText_KeepsTiming()
        {
            List<TutorialStep> code = TutorialDefaults.Steps();
            List<TutorialStep> tsv = TutorialTsv.Apply(TutorialDefaults.Steps(), T());
            Assert.AreEqual(code.Count, tsv.Count);
            for (int i = 0; i < code.Count; i++)
            {
                Assert.AreEqual(code[i].key, tsv[i].key);
                Assert.AreEqual(code[i].seconds, tsv[i].seconds);
                Assert.AreEqual(code[i].startOn, tsv[i].startOn);
                Assert.IsFalse(string.IsNullOrEmpty(tsv[i].line), tsv[i].key);
            }
            List<TutorialStep> pc = TutorialTsv.ApplyPc(TutorialPcText.ToPc(tsv), T());
            TutorialStep pay = pc.Find(s => s.key == "pay-pay");
            StringAssert.Contains("Space", pay.line);
        }

        [Test]
        public void TutorialTsv_EmptyTable_KeepsCode()
        {
            List<TutorialStep> code = TutorialDefaults.Steps();
            List<TutorialStep> same = TutorialTsv.Apply(TutorialDefaults.Steps(), DialogueTable.Empty);
            for (int i = 0; i < code.Count; i++) Assert.AreEqual(code[i].line, same[i].line);
            CollectionAssert.AreEqual(TutorialDefaults.Memos(), TutorialTsv.Memos(TutorialDefaults.Memos(), null));
            List<string> memos = TutorialTsv.Memos(TutorialDefaults.Memos(), T());
            Assert.AreEqual(7, memos.Count);
            Assert.IsFalse(string.IsNullOrEmpty(memos[5]), "6일차 메모가 채워짐");
        }
    }
}

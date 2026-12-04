using System.Collections.Generic;
using CardShop.Core;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>대사 TSV 읽기 · 찾기 · 깨진 줄 · 폴백 (12-04 대사 TSV 전환)</summary>
    public class DialogueTableTests
    {
        const string Sample =
            "# 주석\n" +
            "speaker\tcontext\tkey\tline\n" +
            "\n" +
            "boss\tmemo\tday1\t첫날!\\n환영해\n" +
            "customer\tshop\tEnter\t안녕하세요\n" +
            "customer\tshop\tEnter\t구경할게요\n" +
            "customer\tshop\tHero\t나이스!\n";

        [Test]
        public void Parse_SkipsCommentsHeaderAndBlank_GroupsPools()
        {
            var errors = new List<string>();
            DialogueTable t = DialogueTable.Parse(Sample, "sample.tsv", errors);
            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual(4, t.Count);
            CollectionAssert.AreEqual(new[] { "안녕하세요", "구경할게요" }, t.Pool("shop", "Enter"));
            Assert.AreEqual("boss", t.SpeakerOf("memo", "day1"));
        }

        [Test]
        public void Unescape_NewlineTabBackslash()
        {
            DialogueTable t = DialogueTable.Parse(Sample);
            Assert.AreEqual("첫날!\n환영해", t.Line("memo", "day1"));
            Assert.AreEqual("a\tb\\c\\x", DialogueTable.Unescape("a\\tb\\\\c\\x"));
        }

        [Test]
        public void CrLfAndBom_AreHandled()
        {
            DialogueTable t = DialogueTable.Parse("﻿speaker\tcontext\tkey\tline\r\nself\tguard\tEdge\t멈춰\r\n");
            Assert.AreEqual("멈춰", t.Line("guard", "Edge"));
        }

        [Test]
        public void BrokenRows_AreDroppedWithReason_RestStays()
        {
            var errors = new List<string>();
            DialogueTable t = DialogueTable.Parse(
                "boss\tmemo\tday1\n" +                 // 3칸
                "ghost\tmemo\tday2\t유령\n" +          // 모르는 화자
                "boss\tmemo\t \t빈 key\n" +           // 빈 칸
                "boss\tmemo\tday3\t좋은 줄\n", "bad.tsv", errors);
            Assert.AreEqual(3, errors.Count);
            StringAssert.StartsWith("bad.tsv:1", errors[0]);
            StringAssert.StartsWith("bad.tsv:2", errors[1]);
            StringAssert.StartsWith("bad.tsv:3", errors[2]);
            Assert.AreEqual("좋은 줄", t.Line("memo", "day3"));
            Assert.AreEqual(1, t.Count);
        }

        [Test]
        public void Missing_FallsBack()
        {
            DialogueTable t = DialogueTable.Parse(Sample);
            Assert.AreEqual("기본", t.Line("shop", "Nope", "기본"));
            Assert.IsNull(t.Line("nope", "Enter"));
            Assert.AreEqual(0, t.Pool(null, null).Count);
            Assert.AreEqual(0, DialogueTable.Parse(null).Count);
            Assert.AreEqual(0, DialogueTable.Parse("").Count);
        }

        [Test]
        public void ForEnum_KeepsKnownKeysOnly()
        {
            Dictionary<CustomerMoment, List<string>> d = DialogueTable.Parse(Sample).ForEnum<CustomerMoment>("shop");
            Assert.AreEqual(1, d.Count, "Hero는 CustomerMoment가 아니라 빠짐");
            Assert.AreEqual(2, d[CustomerMoment.Enter].Count);
        }

        [Test]
        public void Prefer_TsvFirstThenSecond()
        {
            var tsv = new Dictionary<CustomerMoment, List<string>> { [CustomerMoment.Enter] = new List<string> { "TSV" }, [CustomerMoment.Paid] = new List<string>() };
            var so = new Dictionary<CustomerMoment, List<string>> { [CustomerMoment.Enter] = new List<string> { "SO" }, [CustomerMoment.Paid] = new List<string> { "SO 결제" } };
            Dictionary<CustomerMoment, List<string>> m = DialogueTable.Prefer(tsv, so);
            Assert.AreEqual("TSV", m[CustomerMoment.Enter][0]);
            Assert.AreEqual("SO 결제", m[CustomerMoment.Paid][0], "TSV가 빈 상황은 SO");
        }

        [Test]
        public void Add_MergesFiles()
        {
            var t = new DialogueTable();
            t.Add("self\tguard\tEdge\t하나\n", "a.tsv");
            t.Add("self\tguard\tEdge\t둘\n", "b.tsv");
            Assert.AreEqual(2, t.Pool("guard", "Edge").Count);
        }

        [Test]
        public void CustomerLines_UsesTsvThenSoThenDefaults()
        {
            DialogueTable t = DialogueTable.Parse("customer\tshop\tEnter\tTSV 인사\n");
            var lines = new CustomerLines("Paid|SO 결제", new SystemRandomSource(1), t);
            Assert.AreEqual("TSV 인사", lines.Pick(CustomerMoment.Enter));
            Assert.AreEqual("SO 결제", lines.Pick(CustomerMoment.Paid));
            Assert.IsFalse(string.IsNullOrEmpty(lines.Pick(CustomerMoment.Angry)), "둘 다 없으면 코드 기본 문장");
        }

        [Test]
        public void Pick_AvoidsRepeat_AndFallsBack()
        {
            Dialogue.Use(DialogueTable.Parse("self\tguard\tEdge\tA\nself\tguard\tEdge\tB\n"));
            try
            {
                var rnd = new SystemRandomSource(7);
                string prev = Dialogue.Pick("guard", "Edge", null, rnd);
                for (int i = 0; i < 20; i++)
                {
                    string next = Dialogue.Pick("guard", "Edge", null, rnd);
                    Assert.AreNotEqual(prev, next);
                    prev = next;
                }
                Assert.AreEqual("기본", Dialogue.Pick("guard", "Missing", new[] { "기본" }, rnd));
                Assert.IsNull(Dialogue.Pick("guard", "Missing", null, rnd));
            }
            finally { Dialogue.Use(null); }
        }
    }
}

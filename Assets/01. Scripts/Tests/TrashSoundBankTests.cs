using System;
using System.Collections.Generic;
using System.Linq;
using CardShop.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// BUG-041: 소리 칸 에셋(Resources/SoundBank)의 쓰레기 칸 — 종이 칸이 비지 않았고, 깡통 칸에 종이 클립이 섞이지 않음.
    /// 종이 클립 이름은 DevLog/사운드_에셋_후보.md 기준 (TrashDrop_03은 들어 보고 확인할 항목 — 바뀌면 여기도 고침).
    /// </summary>
    public class TrashSoundBankTests
    {
        const string BankPath = "Assets/Resources/SoundBank.asset";
        static readonly string[] PaperClips = { "TrashPick_03", "TrashFall_04", "TrashDrop_03" };

        static SoundBank Bank()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            Assert.IsNotNull(bank, BankPath);
            return bank;
        }

        static List<string> ClipNames(SoundBank bank, SoundId id)
        {
            SoundBank.Entry e = bank.Get(id);
            Assert.IsNotNull(e, id + " 칸이 없음");
            return e.clips.Where(c => c != null).Select(c => c.name).ToList();
        }

        [Test]
        public void PaperSlots_AreNotEmpty()
        {
            SoundBank bank = Bank();
            foreach (SoundId id in new[] { SoundId.TrashPickPaper, SoundId.TrashFallPaper, SoundId.TrashDropPaper })
                Assert.IsNotEmpty(ClipNames(bank, id), id + " 칸이 비어 있음");
        }

        [Test]
        public void CanSlots_HaveNoPaperClips()
        {
            SoundBank bank = Bank();
            foreach (SoundId id in new[] { SoundId.TrashPick, SoundId.TrashFall, SoundId.TrashDrop })
            {
                List<string> names = ClipNames(bank, id);
                Assert.IsNotEmpty(names, id + " 칸이 비어 있음 (종이 칸의 대신 칸)");
                foreach (string paper in PaperClips) CollectionAssert.DoesNotContain(names, paper, id + "에 종이 클립");
            }
        }

        [Test]
        public void SoundIds_AreUnique()
        {
            int[] values = Enum.GetValues(typeof(SoundId)).Cast<int>().ToArray();
            Assert.AreEqual(values.Length, values.Distinct().Count(), "SoundId 값이 겹침 (에셋 칸이 어긋남)");
            Assert.AreEqual(91, (int)SoundId.TrashPickPaper);
            Assert.AreEqual(92, (int)SoundId.TrashFallPaper);
            Assert.AreEqual(93, (int)SoundId.TrashDropPaper);
        }
    }
}

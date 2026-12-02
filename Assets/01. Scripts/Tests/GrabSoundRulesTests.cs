using CardShop.Cards;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>잡기 · 떨어짐 소리 고르기 (11-21 피드백 S3 · S5).</summary>
    public class GrabSoundRulesTests
    {
        [Test]
        public void Components_WinOverName()
        {
            Assert.AreEqual(GrabKind.TrashPaper, GrabSoundRules.Classify(true, false, false, "CustomerItem_Box")); // 쓰레기 표시가 이름보다 먼저 (깡통 이름이 아니면 종이)
            Assert.AreEqual(GrabKind.Pack, GrabSoundRules.Classify(false, true, false, "Scanner"));
            Assert.AreEqual(GrabKind.Box, GrabSoundRules.Classify(false, false, true, "Pack"));
        }

        [Test]
        public void Name_GuessesCounterItems()
        {
            Assert.AreEqual(GrabKind.Box, GrabSoundRules.Classify(false, false, false, "CustomerItem_Box(Clone)"));
            Assert.AreEqual(GrabKind.Pack, GrabSoundRules.Classify(false, false, false, "CustomerItem_Pack(Clone)"));
            Assert.AreEqual(GrabKind.Card, GrabSoundRules.Classify(false, false, false, "CustomerItem_Card(Clone)"));
            Assert.AreEqual(GrabKind.Item, GrabSoundRules.Classify(false, false, false, "BarcodeScanner")); // "can"이 들어 있어도 쓰레기 아님
            Assert.AreEqual(GrabKind.Item, GrabSoundRules.Classify(false, false, false, "PaperBag"));
            Assert.AreEqual(GrabKind.Item, GrabSoundRules.Classify(false, false, false, null));
        }

        [Test]
        public void EveryKind_HasPickAndFallSound()
        {
            Assert.AreEqual(SoundId.PackPick, GrabSoundRules.PickSound(GrabKind.Pack));
            Assert.AreEqual(SoundId.BoxPick, GrabSoundRules.PickSound(GrabKind.Box));
            Assert.AreEqual(SoundId.TrashPick, GrabSoundRules.PickSound(GrabKind.Trash));
            Assert.AreEqual(SoundId.CardPick, GrabSoundRules.PickSound(GrabKind.Card));
            Assert.AreEqual(SoundId.ItemPick, GrabSoundRules.PickSound(GrabKind.Item));
            Assert.AreEqual(SoundId.TrashFall, GrabSoundRules.FallSound(GrabKind.Trash));
            Assert.AreEqual(SoundId.PackFall, GrabSoundRules.FallSound(GrabKind.Pack));
            Assert.AreEqual(SoundId.PackFall, GrabSoundRules.FallSound(GrabKind.Card));
            Assert.AreEqual(SoundId.BoxPick, GrabSoundRules.FallSound(GrabKind.Box));
        }

        // BUG-041: 쓰레기 재질 — 깡통만 깡통 소리, 종이 · 신문 · 컵 · 모르는 쓰레기는 종이 소리
        [Test]
        public void Trash_CanIsCan_OthersArePaper()
        {
            Assert.AreEqual(GrabKind.Trash, GrabSoundRules.Classify(true, false, false, "Trash_Can(Clone)"));
            Assert.AreEqual(GrabKind.Trash, GrabSoundRules.Classify(true, false, false, "Trash_Can"));
            foreach (string n in new[] { "Trash_Paper(Clone)", "Trash_Newspaper(Clone)", "Trash_CoffeeCup(Clone)", "Trash_Wrapper", "Something", null })
                Assert.AreEqual(GrabKind.TrashPaper, GrabSoundRules.Classify(true, false, false, n), n);
            Assert.AreEqual(GrabKind.TrashPaper, GrabSoundRules.Classify(false, false, false, "Trash_Paper(Clone)"), "쓰레기 표시가 없어도 이름으로");
        }

        [Test]
        public void TrashPaper_UsesPaperSlots_WithCanFallback()
        {
            Assert.AreEqual(SoundId.TrashPickPaper, GrabSoundRules.PickSound(GrabKind.TrashPaper));
            Assert.AreEqual(SoundId.TrashFallPaper, GrabSoundRules.FallSound(GrabKind.TrashPaper));
            Assert.AreEqual(SoundId.TrashDropPaper, GrabSoundRules.DropSound(GrabKind.TrashPaper));
            Assert.AreEqual(SoundId.TrashDrop, GrabSoundRules.DropSound(GrabKind.Trash));
            Assert.AreEqual(SoundId.TrashPick, GrabSoundRules.Fallback(SoundId.TrashPickPaper), "종이 칸이 비면 깡통 칸 (무음 방지)");
            Assert.AreEqual(SoundId.TrashFall, GrabSoundRules.Fallback(SoundId.TrashFallPaper));
            Assert.AreEqual(SoundId.TrashDrop, GrabSoundRules.Fallback(SoundId.TrashDropPaper));
            Assert.AreEqual(SoundId.PackPick, GrabSoundRules.Fallback(SoundId.PackPick), "그 밖의 칸은 그대로");
        }

        [Test]
        public void SoftPlacement_IsSilent_HardDropIsLouder()
        {
            Assert.AreEqual(0f, GrabSoundRules.ImpactVolume(0.3f));
            float soft = GrabSoundRules.ImpactVolume(GrabSoundRules.MinImpactSpeed);
            float hard = GrabSoundRules.ImpactVolume(5f);
            Assert.That(soft, Is.GreaterThan(0f));
            Assert.That(hard, Is.GreaterThan(soft));
            Assert.That(hard, Is.LessThanOrEqualTo(1f));
        }
    }
}

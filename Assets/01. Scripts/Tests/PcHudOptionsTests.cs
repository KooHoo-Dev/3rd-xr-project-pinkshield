using System.Collections.Generic;
using CardShop.UI.Hud;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편 ②: 정보 UI 표시 옵션 — 기본 켜짐 · 저장 · 경고는 늘 보임</summary>
    public class PcHudOptionsTests
    {
        sealed class MemoryStore : IPcHudOptionStore
        {
            public readonly Dictionary<string, bool> Values = new Dictionary<string, bool>();
            public bool TryGet(string key, out bool value) => Values.TryGetValue(key, out value);
            public void Set(string key, bool value) => Values[key] = value;
        }

        MemoryStore store;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryStore();
            PcHudOptions.UseStore(store);
        }

        [TearDown]
        public void TearDown() => PcHudOptions.UseStore(null);

        [Test]
        public void Default_AllOn()
        {
            foreach (PcHudOption o in PcHudOptions.All) Assert.IsTrue(PcHudOptions.IsOn(o), o.ToString());
            Assert.AreEqual(5, PcHudOptions.All.Length, "시계 옵션은 12-03 밤에, 청소 메모 옵션은 12-04에 뺌");
        }

        [Test]
        public void Toggle_SavesAndSurvivesReload()
        {
            PcHudOptions.Toggle(PcHudOption.KeyDock);
            Assert.IsFalse(PcHudOptions.IsOn(PcHudOption.KeyDock));
            PcHudOptions.UseStore(store); // 껐다 켠 셈 (기억을 비우고 저장소에서 다시 읽음)
            Assert.IsFalse(PcHudOptions.IsOn(PcHudOption.KeyDock), "저장된 값이 남음");
            Assert.IsTrue(PcHudOptions.IsOn(PcHudOption.SelfTalk), "다른 옵션은 그대로");
        }

        [Test]
        public void Changed_FiresOnlyOnRealChange()
        {
            int calls = 0;
            void OnChanged(PcHudOption o, bool on) => calls++;
            PcHudOptions.Changed += OnChanged;
            try
            {
                PcHudOptions.Set(PcHudOption.Notices, true);  // 이미 켜짐
                Assert.AreEqual(0, calls);
                PcHudOptions.Set(PcHudOption.Notices, false);
                Assert.AreEqual(1, calls);
            }
            finally { PcHudOptions.Changed -= OnChanged; }
        }

        [Test]
        public void Notices_Off_WarningsStillShow()
        {
            PcHudOptions.Set(PcHudOption.Notices, false);
            Assert.IsTrue(PcHudOptions.ShowNotice(true), "경고는 늘 보임 (확정 4번)");
            Assert.IsFalse(PcHudOptions.ShowNotice(false));
            PcHudOptions.Set(PcHudOption.Notices, true);
            Assert.IsTrue(PcHudOptions.ShowNotice(false));
        }

        [Test]
        public void Label_KoreanOnOff()
        {
            Assert.AreEqual("아래 키 줄: 켬", PcHudOptions.Label(PcHudOption.KeyDock));
            PcHudOptions.Toggle(PcHudOption.KeyDock);
            Assert.AreEqual("아래 키 줄: 끔", PcHudOptions.Label(PcHudOption.KeyDock));
        }
    }
}

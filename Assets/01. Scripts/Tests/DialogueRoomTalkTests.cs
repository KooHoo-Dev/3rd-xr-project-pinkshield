using System.Collections.Generic;
using CardShop.Core;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>
    /// 집 혼잣말(에어컨 · 스탠드 · 진열장 · 택배 · 그날 밤) self.tsv 이관 (12-04): 실제 TSV 키, 조회 · 폴백 · 바로 앞 문장 피하기.
    /// 문장은 퇴고로 자주 바뀌므로 실제 TSV 검사는 "키가 있고 비지 않음 · 화자 self · 자리표시 맞음"까지만 봄 (문구 글자 그대로는 안 봄).
    /// </summary>
    public class DialogueRoomTalkTests
    {
        [TearDown] public void Reset() => Dialogue.Use(null);

        static IEnumerable<(string context, string key)> AllKeys()
        {
            foreach (string c in new[] { RoomTalk.Decor, RoomTalk.Delivery, RoomTalk.Evening })
                foreach (string k in RoomTalk.Keys(c)) yield return (c, k);
        }

        [Test]
        public void SelfTsv_HasEveryRoomKey_AsSelf()
        {
            var errors = new List<string>();
            DialogueTable t = Dialogue.Load(errors);
            Assert.IsEmpty(errors, string.Join(" / ", errors));
            foreach ((string context, string key) in AllKeys())
            {
                Assert.IsTrue(t.Has(context, key), $"{context}/{key}: self.tsv에 한 줄 이상");
                Assert.AreEqual("self", t.SpeakerOf(context, key), $"{context}/{key} 화자");
            }
            foreach (string key in new[] { RoomTalk.Doorbell, RoomTalk.DecorArrived, RoomTalk.Upgraded })
                foreach (string line in t.Pool(RoomTalk.Delivery, key))
                    StringAssert.Contains("{name}", line, $"delivery/{key}: 무엇이 왔는지 이름이 들어가야 함");
        }

        [Test]
        public void CodeDefaults_ExistExceptNightLines()
        {
            foreach ((string context, string key) in AllKeys())
            {
                if (context == RoomTalk.Evening) Assert.IsNull(RoomTalk.Default(key), "그날 밤 한마디는 TSV가 비면 조용");
                else Assert.IsFalse(string.IsNullOrEmpty(RoomTalk.Default(key)), $"{context}/{key} 기본 문장");
            }
        }

        [Test]
        public void ReadsTsv_FillsNameAndLevel()
        {
            Dialogue.Use(DialogueTable.Parse(
                "self\tdecor\tAirConOn\t켰다\n" +
                "self\tdecor\tAirConOff\t껐다\n" +
                "self\tdecor\tLampOn\t불 켬\n" +
                "self\tdecor\tLampOff\t불 끔\n" +
                "self\tdecor\tShowcase\t반짝\n" +
                "self\tdelivery\tDoorbell\t{name} 왔다\n" +
                "self\tdelivery\tDecorArrived\t{name} 놓음\n" +
                "self\tdelivery\tUpgraded\t{name} {level}단계\n" +
                "self\tevening\tDecorNew\t새 가구\n" +
                "self\tevening\tShowcaseSet\t세트!\n"));
            var rnd = new SystemRandomSource(3);
            Assert.AreEqual("켰다", RoomTalk.AirCon(true, rnd));
            Assert.AreEqual("껐다", RoomTalk.AirCon(false, rnd));
            Assert.AreEqual("불 켬", RoomTalk.Lamp(true, rnd));
            Assert.AreEqual("불 끔", RoomTalk.Lamp(false, rnd));
            Assert.AreEqual("반짝", RoomTalk.ShowcaseCard(rnd));
            Assert.AreEqual("침대 왔다", RoomTalk.DoorbellLine("침대", rnd));
            Assert.AreEqual("화분 놓음", RoomTalk.Opened(true, "화분", 1, rnd), "꾸미기 가구는 DecorArrived");
            Assert.AreEqual("침대 2단계", RoomTalk.Opened(false, "침대", 2, rnd), "업그레이드는 Upgraded");
            Assert.AreEqual("새 가구", RoomTalk.Night(RoomTalk.DecorNew, rnd));
            Assert.AreEqual("세트!", RoomTalk.Night(RoomTalk.ShowcaseSet, rnd));
        }

        [Test]
        public void MissingOrEmptyTsv_FallsBackToCodeLine()
        {
            var rnd = new SystemRandomSource(5);
            Dialogue.Use(DialogueTable.Empty);
            Assert.AreEqual(RoomTalk.Default(RoomTalk.AirConOn), RoomTalk.AirCon(true, rnd));
            Assert.AreEqual(RoomTalk.Default(RoomTalk.LampOff), RoomTalk.Lamp(false, rnd));
            Assert.AreEqual(RoomTalk.Fill(RoomTalk.Default(RoomTalk.Doorbell), "침대", 0), RoomTalk.DoorbellLine("침대", rnd));
            string arrived = RoomTalk.Opened(true, "화분", 1, rnd), upgraded = RoomTalk.Opened(false, "침대", 3, rnd);
            StringAssert.Contains("화분", arrived);
            StringAssert.Contains("침대", upgraded);
            StringAssert.Contains("3", upgraded, "단계 숫자");
            StringAssert.DoesNotContain("{", arrived + upgraded, "자리표시가 남지 않음");
            Assert.IsNull(RoomTalk.Night(RoomTalk.DecorNew, rnd), "그날 밤 한마디는 기본 문장 없음 → 말 안 함");

            // 빈 값 줄은 TSV가 버림(에러로 남김) → 그 키만 폴백, 다른 키는 TSV 그대로
            var errors = new List<string>();
            Dialogue.Use(DialogueTable.Parse("self\tdecor\tAirConOn\t \nself\tdecor\tAirConOff\tTSV 끔\n", "self.tsv", errors));
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(RoomTalk.Default(RoomTalk.AirConOn), RoomTalk.AirCon(true, rnd));
            Assert.AreEqual("TSV 끔", RoomTalk.AirCon(false, rnd));
        }

        [Test]
        public void SameKey_NeverRepeatsBackToBack()
        {
            Dialogue.Use(DialogueTable.Parse(
                "self\tdecor\tAirConOn\tA\nself\tdecor\tAirConOn\tB\nself\tdecor\tAirConOn\tC\n" +
                "self\tdelivery\tDoorbell\t{name} 1\nself\tdelivery\tDoorbell\t{name} 2\n"));
            var rnd = new SystemRandomSource(11);
            string air = RoomTalk.AirCon(true, rnd), bell = RoomTalk.DoorbellLine("침대", rnd);
            for (int i = 0; i < 30; i++)
            {
                string nextAir = RoomTalk.AirCon(true, rnd), nextBell = RoomTalk.DoorbellLine("침대", rnd);
                Assert.AreNotEqual(air, nextAir, "에어컨: 바로 앞 문장 피하기 (PC 혼잣말 줄은 같은 글을 20초 안에 다시 안 띄움)");
                Assert.AreNotEqual(bell, nextBell, "초인종");
                air = nextAir;
                bell = nextBell;
            }
        }

        [Test]
        public void Fill_HandlesNullAndUnknownKey()
        {
            Assert.IsNull(RoomTalk.Fill(null, "x", 1));
            Assert.AreEqual(" Lv0 완성!", RoomTalk.Fill("{name} Lv{level} 완성!", null, 0));
            Assert.IsNull(RoomTalk.Default("Nope"));
            CollectionAssert.IsEmpty(RoomTalk.Keys("nope"));
        }
    }
}

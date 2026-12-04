using System.Collections.Generic;
using CardShop.Core;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>집 혼잣말(에어컨 · 택배) self.tsv 이관 (12-04): 실제 TSV 키 · 문구, 조회 · 폴백 · 바로 앞 문장 피하기</summary>
    public class DialogueRoomTalkTests
    {
        [TearDown] public void Reset() => Dialogue.Use(null);

        [Test]
        public void SelfTsv_HasEveryRoomKey_AsSelf_WithVariety()
        {
            var errors = new List<string>();
            DialogueTable t = Dialogue.Load(errors);
            Assert.IsEmpty(errors, string.Join(" / ", errors));
            foreach (string context in new[] { RoomTalk.Decor, RoomTalk.Delivery })
                foreach (string key in RoomTalk.Keys(context))
                {
                    Assert.GreaterOrEqual(t.Pool(context, key).Count, 3, $"{context}/{key}: 3줄 이상 (반복 줄이기)");
                    Assert.AreEqual("self", t.SpeakerOf(context, key), $"{context}/{key} 화자");
                    CollectionAssert.Contains(t.Pool(context, key), RoomTalk.Default(key), $"{context}/{key}: 원래 코드 문장도 TSV에 남아 있음");
                }
        }

        [Test]
        public void ReadsTsv_FillsNameAndLevel()
        {
            Dialogue.Use(DialogueTable.Parse(
                "self\tdecor\tAirConOn\t켰다\n" +
                "self\tdecor\tAirConOff\t껐다\n" +
                "self\tdelivery\tDoorbell\t{name} 왔다\n" +
                "self\tdelivery\tDecorArrived\t{name} 놓음\n" +
                "self\tdelivery\tUpgraded\t{name} {level}단계\n"));
            var rnd = new SystemRandomSource(3);
            Assert.AreEqual("켰다", RoomTalk.AirCon(true, rnd));
            Assert.AreEqual("껐다", RoomTalk.AirCon(false, rnd));
            Assert.AreEqual("침대 왔다", RoomTalk.DoorbellLine("침대", rnd));
            Assert.AreEqual("화분 놓음", RoomTalk.Opened(true, "화분", 1, rnd), "꾸미기 가구는 DecorArrived");
            Assert.AreEqual("침대 2단계", RoomTalk.Opened(false, "침대", 2, rnd), "업그레이드는 Upgraded");
        }

        [Test]
        public void MissingOrEmptyTsv_FallsBackToCodeLine()
        {
            var rnd = new SystemRandomSource(5);
            Dialogue.Use(DialogueTable.Empty);
            Assert.AreEqual("에어컨 켬 · 시원하다~", RoomTalk.AirCon(true, rnd));
            Assert.AreEqual("에어컨 끔", RoomTalk.AirCon(false, rnd));
            Assert.AreEqual("띵동! 침대 택배 왔어요", RoomTalk.DoorbellLine("침대", rnd));
            Assert.AreEqual("화분 도착! 방에 놓았어요", RoomTalk.Opened(true, "화분", 1, rnd));
            Assert.AreEqual("침대 Lv3 완성!", RoomTalk.Opened(false, "침대", 3, rnd));

            // 빈 값 줄은 TSV가 버림(에러로 남김) → 그 키만 폴백, 다른 키는 TSV 그대로
            var errors = new List<string>();
            Dialogue.Use(DialogueTable.Parse("self\tdecor\tAirConOn\t \nself\tdecor\tAirConOff\tTSV 끔\n", "self.tsv", errors));
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual("에어컨 켬 · 시원하다~", RoomTalk.AirCon(true, rnd));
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

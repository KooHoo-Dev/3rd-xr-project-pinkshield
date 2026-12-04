using System.Collections.Generic;
using CardShop.Core;

namespace CardShop.Logic
{
    /// <summary>
    /// 집에서 하는 혼잣말 고르기 (12-04, 남은 혼잣말 self.tsv 이관). 순수 C#, DialogueRoomTalkTests.
    /// - decor: DecorReaction (에어컨 · 스탠드 켬 · 끔), CardCase (진열장에 카드를 꽂음)
    /// - delivery: RoomUpgradeView (택배 초인종 · 꾸미기 도착 · 업그레이드 완성). {name} = 업그레이드 이름, {level} = 단계
    /// - evening: 그날 밤 방이 바뀐 뒤 (DecorNew = 그날 택배를 다 열었고 꾸미기가 있었음, ShowcaseSet = 진열장 세트가 새로 생김)
    /// self.tsv의 (context, key) 묶음에서 바로 앞 문장은 피해 고르고, 줄이 없거나 비었을 때만 아래 코드 기본 문장을 씁니다
    /// (evening 두 키는 기본 문장이 없어 TSV가 비면 말하지 않음). 화면에 띄우는 길(PC 혼잣말 줄 · VR 월드 쪽지)은 부르는 쪽이 정합니다.
    /// </summary>
    public static class RoomTalk
    {
        public const string Decor = "decor", Delivery = "delivery", Evening = "evening";
        public const string AirConOn = "AirConOn", AirConOff = "AirConOff", LampOn = "LampOn", LampOff = "LampOff", Showcase = "Showcase";
        public const string Doorbell = "Doorbell", DecorArrived = "DecorArrived", Upgraded = "Upgraded";
        public const string DecorNew = "DecorNew", ShowcaseSet = "ShowcaseSet";

        static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>
        {
            [AirConOn] = "에어컨 켰다. 아, 시원하다~",
            [AirConOff] = "에어컨 껐다. 슬슬 쌀쌀하네",
            [LampOn] = "조명 켰다. 방이 아늑해지네",
            [LampOff] = "조명 껐다. 이제 잘 준비하자",
            [Showcase] = "진열장 카드들, 오늘도 영롱하다",
            [Doorbell] = "띵동! {name} 택배 왔다",
            [DecorArrived] = "{name} 도착! 방에 놓았다",
            [Upgraded] = "{name} Lv{level} 완성!",
        };

        /// <summary>키마다 채울 수 있는 자리표시 (DialogueDataTests가 TSV 오타를 잡는 데 씀). 없는 키는 자리표시 없음</summary>
        public static readonly Dictionary<string, string[]> Slots = new Dictionary<string, string[]>
        {
            [Doorbell] = new[] { "name" },
            [DecorArrived] = new[] { "name" },
            [Upgraded] = new[] { "name", "level" },
        };

        public static IEnumerable<string> Keys(string context) =>
            context == Decor ? new[] { AirConOn, AirConOff, LampOn, LampOff, Showcase }
            : context == Delivery ? new[] { Doorbell, DecorArrived, Upgraded }
            : context == Evening ? new[] { DecorNew, ShowcaseSet }
            : new string[0];

        /// <summary>코드 기본 문장 (TSV가 없을 때). 없으면 null</summary>
        public static string Default(string key) => key != null && Defaults.TryGetValue(key, out string s) ? s : null;

        public static string AirCon(bool on, IRandomSource random = null) => Say(Decor, on ? AirConOn : AirConOff, null, 0, random);

        public static string Lamp(bool on, IRandomSource random = null) => Say(Decor, on ? LampOn : LampOff, null, 0, random);

        public static string ShowcaseCard(IRandomSource random = null) => Say(Decor, Showcase, null, 0, random);

        public static string DoorbellLine(string name, IRandomSource random = null) => Say(Delivery, Doorbell, name, 0, random);

        /// <summary>상자를 연 뒤: 꾸미기 가구면 "도착", 아니면 "Lv 완성"</summary>
        public static string Opened(bool decor, string name, int level, IRandomSource random = null) =>
            Say(Delivery, decor ? DecorArrived : Upgraded, name, level, random);

        /// <summary>그날 밤 방이 바뀐 뒤 한마디 (evening/DecorNew · ShowcaseSet). TSV가 비면 null</summary>
        public static string Night(string key, IRandomSource random = null) => Say(Evening, key, null, 0, random);

        static string Say(string context, string key, string name, int level, IRandomSource random)
        {
            string fallback = Default(key);
            string line = Dialogue.Pick(context, key, fallback != null ? new[] { fallback } : null, random);
            return Fill(string.IsNullOrWhiteSpace(line) ? fallback : line, name, level);
        }

        public static string Fill(string line, string name, int level) =>
            line?.Replace("{name}", name ?? "").Replace("{level}", level.ToString());
    }
}

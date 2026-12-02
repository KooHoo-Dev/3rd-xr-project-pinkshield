using System;
using System.Collections.Generic;

namespace CardShop.Logic
{
    /// <summary>
    /// 가게 · 집 액자에 걸 카드 고르기 (BUG-046 + 12-02 피드백 D). 순수 C#, PosterPickerTests.
    /// - 1일차: 카드 50종 중 무작위
    /// - 2일차부터: 내가 얻은 카드 중심 (사용자 제안: "내가 뽑은 카드가 가게에 걸린다"는 보상감).
    ///   높은 등급부터(같은 등급은 무작위), 얻은 카드가 액자 수보다 적으면 남은 자리는 무작위.
    /// - 같은 날 액자끼리 겹치지 않음
    /// </summary>
    public static class PosterPicker
    {
        public readonly struct Candidate
        {
            public readonly string Id;
            public readonly int Rarity;
            public readonly bool Owned;
            public Candidate(string id, int rarity, bool owned) { Id = id; Rarity = rarity; Owned = owned; }
        }

        public static List<string> Pick(IReadOnlyList<Candidate> cards, int slots, int day, Random random)
        {
            var result = new List<string>();
            if (cards == null || slots <= 0) return result;

            var pool = new List<Candidate>(cards);
            Shuffle(pool, random);
            if (day > 1)
            {
                var owned = pool.FindAll(c => c.Owned);
                owned.Sort((a, b) => b.Rarity.CompareTo(a.Rarity)); // List.Sort는 안정 정렬이 아니지만 섞은 뒤라 같은 등급은 무작위
                foreach (Candidate c in owned)
                    if (result.Count < slots) result.Add(c.Id);
            }
            foreach (Candidate c in pool)
                if (result.Count < slots && !result.Contains(c.Id)) result.Add(c.Id);
            return result;
        }

        static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}

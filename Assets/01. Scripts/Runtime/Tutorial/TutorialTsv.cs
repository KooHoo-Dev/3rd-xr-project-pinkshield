using System.Collections.Generic;
using CardShop.Core;

namespace CardShop.Tutorial
{
    /// <summary>
    /// 튜토리얼 대사를 대사 TSV로 덮어씀 (12-04, 대사 TSV 관리). 순수 C#, DialogueDataTests.
    /// 단계 key로 찾음: tutorial(말풍선) · tutorial-hint(멈춰 있을 때 힌트) · tutorial-pc · tutorial-pc-hint(PC 조작 문구).
    /// 순서: 코드 기본(TutorialDefaults) → TSV 공통 → PC면 TutorialPcText(+PcWording) → TSV PC. TSV에 없는 칸은 앞 단계 문장 그대로.
    /// 카운터 메모는 memo / day1~day7. 단계 시간 · 신호 · 순서는 코드에서만 바꿈(TSV는 글만).
    /// </summary>
    public static class TutorialTsv
    {
        public const string Line = "tutorial", Hint = "tutorial-hint", PcLine = "tutorial-pc", PcHint = "tutorial-pc-hint", Memo = "memo";

        /// <summary>공통(VR · PC 함께) 문구를 덮어씀. 넘긴 목록의 단계를 고침 (TutorialDefaults.Steps()는 매번 새 목록)</summary>
        public static List<TutorialStep> Apply(List<TutorialStep> steps, DialogueTable t) => Override(steps, t, Line, Hint);

        /// <summary>PC 문구를 덮어씀 (TutorialPcText.ToPc가 만든 복사본에)</summary>
        public static List<TutorialStep> ApplyPc(List<TutorialStep> steps, DialogueTable t) => Override(steps, t, PcLine, PcHint);

        static List<TutorialStep> Override(List<TutorialStep> steps, DialogueTable t, string lineContext, string hintContext)
        {
            if (steps == null || t == null || t.Count == 0) return steps;
            foreach (TutorialStep s in steps)
            {
                if (string.IsNullOrEmpty(s.key)) continue;
                s.line = t.Line(lineContext, s.key, s.line);
                s.idleHint = t.Line(hintContext, s.key, s.idleHint);
            }
            return steps;
        }

        /// <summary>일차별 메모 (0번 = 1일차). TSV memo/dayN이 있으면 그 글</summary>
        public static List<string> Memos(List<string> memos, DialogueTable t)
        {
            if (memos == null || t == null || t.Count == 0) return memos;
            var result = new List<string>(memos);
            for (int day = 1; day <= 7; day++)
            {
                string text = t.Line(Memo, "day" + day);
                if (text == null) continue;
                while (result.Count < day) result.Add("");
                result[day - 1] = text;
            }
            return result;
        }

        /// <summary>연장 근무 날 메모 (memo/endless). 여러 줄이면 일차마다 돌아가며, 없으면 null(메모 안 붙임)</summary>
        public static string EndlessMemo(DialogueTable t, int day)
        {
            IReadOnlyList<string> pool = t != null ? t.Pool(Memo, Endless) : null;
            return pool == null || pool.Count == 0 ? null : pool[(day < 0 ? -day : day) % pool.Count];
        }

        public const string Endless = "endless";
    }
}

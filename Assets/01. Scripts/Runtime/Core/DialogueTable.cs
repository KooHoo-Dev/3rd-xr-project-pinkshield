using System;
using System.Collections.Generic;
using System.Text;

namespace CardShop.Core
{
    /// <summary>
    /// 대사 TSV 한 벌 (12-04, 대사 TSV 관리). 순수 C#, DialogueTableTests.
    /// 한 줄 = speaker \t context \t key \t line. 같은 (context, key) 줄이 여러 개면 무작위로 고를 묶음(pool)이 됩니다.
    /// - 빈 줄 · '#'로 시작하는 줄 · 첫 칸이 "speaker"인 머리줄은 건너뜀
    /// - 대사 안의 \n은 줄바꿈, \t는 탭, \\는 역슬래시
    /// - 칸 수가 틀리거나 빈 칸 · 모르는 화자가 있으면 그 줄만 버리고 errors에 "파일:줄 — 이유"를 남김 (나머지는 그대로 씀)
    /// 찾기는 (context, key)로만 합니다. speaker는 누가 말하는지 적어 두는 칸이자 검사용(튜토리얼 단계 화자와 맞는지 등).
    /// </summary>
    public sealed class DialogueTable
    {
        /// <summary>쓸 수 있는 화자</summary>
        public static readonly string[] Speakers = { "boss", "self", "customer", "thief" };

        public struct Row
        {
            public string Speaker, Context, Key, Line, Source;
            public int LineNumber;
        }

        static readonly IReadOnlyList<string> None = Array.Empty<string>();
        readonly Dictionary<string, List<string>> pools = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        readonly Dictionary<string, string> speakers = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly List<Row> rows = new List<Row>();

        public static readonly DialogueTable Empty = new DialogueTable();

        /// <summary>읽은 줄 수 (버린 줄 빼고)</summary>
        public int Count => rows.Count;
        public IReadOnlyList<Row> Rows => rows;

        public static DialogueTable Parse(string text, string source = "tsv", List<string> errors = null)
        {
            var t = new DialogueTable();
            t.Add(text, source, errors);
            return t;
        }

        /// <summary>TSV 글 하나를 더함 (파일 여러 개를 한 표로)</summary>
        public void Add(string text, string source, List<string> errors = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (text[0] == '﻿') text = text.Substring(1); // UTF-8 BOM (엑셀 · 메모장 저장)
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                if (raw.Trim().Length == 0 || raw.TrimStart()[0] == '#') continue;
                string[] cells = raw.Split('\t');
                if (cells.Length > 0 && cells[0].Trim().Equals("speaker", StringComparison.OrdinalIgnoreCase)) continue; // 머리줄
                string why = Check(cells);
                if (why != null) { errors?.Add($"{source}:{i + 1} — {why}"); continue; }
                var row = new Row
                {
                    Speaker = cells[0].Trim(), Context = cells[1].Trim(), Key = cells[2].Trim(),
                    Line = Unescape(cells[3].Trim()), Source = source, LineNumber = i + 1,
                };
                rows.Add(row);
                string id = Id(row.Context, row.Key);
                if (!pools.TryGetValue(id, out List<string> pool)) pools[id] = pool = new List<string>();
                pool.Add(row.Line);
                speakers[id] = row.Speaker;
            }
        }

        static string Check(string[] cells)
        {
            if (cells.Length != 4) return $"칸이 {cells.Length}개 (speaker · context · key · line 4칸이어야 함, 대사 안 탭은 \\t)";
            for (int c = 0; c < 4; c++)
                if (cells[c].Trim().Length == 0) return $"{c + 1}번째 칸이 비었음";
            if (Array.IndexOf(Speakers, cells[0].Trim()) < 0) return $"모르는 화자 '{cells[0].Trim()}' ({string.Join(" · ", Speakers)})";
            return null;
        }

        static string Id(string context, string key) => context + "\u001f" + key;

        /// <summary>(context, key)의 대사 묶음. 없으면 빈 목록</summary>
        public IReadOnlyList<string> Pool(string context, string key) =>
            context != null && key != null && pools.TryGetValue(Id(context, key), out List<string> p) ? p : None;

        /// <summary>(context, key)의 첫 대사, 없으면 fallback</summary>
        public string Line(string context, string key, string fallback = null)
        {
            IReadOnlyList<string> p = Pool(context, key);
            return p.Count > 0 ? p[0] : fallback;
        }

        public bool Has(string context, string key) => Pool(context, key).Count > 0;

        /// <summary>(context, key)를 적은 화자 (없으면 null)</summary>
        public string SpeakerOf(string context, string key) =>
            context != null && key != null && speakers.TryGetValue(Id(context, key), out string s) ? s : null;

        /// <summary>context 안에서 key가 enum 이름인 줄을 enum별 묶음으로 (MorningLines · EveningLines · CustomerLines의 custom 모양). 모르는 key는 건너뜀</summary>
        public Dictionary<T, List<string>> ForEnum<T>(string context) where T : struct, Enum
        {
            var result = new Dictionary<T, List<string>>();
            foreach (Row r in rows)
            {
                if (r.Context != context || !Enum.TryParse(r.Key, true, out T value) || !Enum.IsDefined(typeof(T), value)) continue;
                if (!result.TryGetValue(value, out List<string> list)) result[value] = list = new List<string>();
                list.Add(r.Line);
            }
            return result;
        }

        /// <summary>상황마다 first에 문장이 있으면 first, 없으면 second (TSV가 SO 목록보다 앞섬)</summary>
        public static Dictionary<T, List<string>> Prefer<T>(Dictionary<T, List<string>> first, Dictionary<T, List<string>> second) where T : struct, Enum
        {
            var result = second != null ? new Dictionary<T, List<string>>(second) : new Dictionary<T, List<string>>();
            if (first != null)
                foreach (KeyValuePair<T, List<string>> kv in first)
                    if (kv.Value != null && kv.Value.Count > 0) result[kv.Key] = kv.Value;
            return result;
        }

        /// <summary>\n · \t · \\ 를 실제 글자로</summary>
        public static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch != '\\' || i + 1 >= s.Length) { sb.Append(ch); continue; }
                char next = s[++i];
                if (next == 'n') sb.Append('\n');
                else if (next == 't') sb.Append('\t');
                else if (next == '\\') sb.Append('\\');
                else sb.Append('\\').Append(next); // 모르는 건 그대로
            }
            return sb.ToString();
        }
    }
}

using System.Collections.Generic;
using System.Text;

namespace CardShop.Interaction.Pc
{
    /// <summary>화면 아래 키 줄이 보여 줄 "지금 있는 자리" (<see cref="PcKeyGuide.Resolve"/>)</summary>
    public enum PcKeyContext
    {
        Hidden = 0,   // 일시정지 · 메뉴
        Walk = 1,     // 빈손으로 돌아다님
        Holding = 2,  // 무언가 쥐고 있음
        Checkout = 3, // 계산 작업 자리
        Rack = 4,     // 팩 꽂이 작업 자리
        PackTear = 5, // 팩 개봉 작업 자리 (뜯기 전)
        Reveal = 6,   // 카드 넘기기
        Binder = 7,   // 바인더 화면 보기
        Monitor = 8,  // 집 컴퓨터 화면 보기
        Result = 9,   // 화면 가운데 개봉 결과판이 떠 있음 (12-03 UI 개편, PcPackResultView)
    }

    /// <summary>키 칩 하나: [키] 하는 일</summary>
    public readonly struct PcKeyHint
    {
        public readonly string Key, Label;

        public PcKeyHint(string key, string label)
        {
            Key = key;
            Label = label;
        }
    }

    /// <summary>
    /// 자리마다 "지금 쓸 수 있는 키"를 정하는 한 곳 (PC_KBM_조작_설계 4장 "화면마다 지금 쓸 수 있는 키만", 12-03 UI 개편 1단계).
    /// 키 줄(PcKeyDock)이 이 목록을 그대로 그립니다. 문구는 실제 코드 조작 기준 —
    /// 작업 자리 진입은 왼쪽 클릭만(F 아님), 계산 자리 E 꾹 = 스캐너 · Space = 결제, 팩 뜯기 = Space 꾹 0.5초 또는 좌클릭 드래그(그냥 클릭은 넘기기),
    /// 바인더 = A/D · 방향키로 쪽 넘기기. 새 단축키(Tab 바인더 · C 컴퓨터)는 없음. 순수 계산, PcKeyGuideTests.
    /// </summary>
    public static class PcKeyGuide
    {
        static readonly PcKeyHint[] None = new PcKeyHint[0];

        static readonly Dictionary<PcKeyContext, PcKeyHint[]> Table = new Dictionary<PcKeyContext, PcKeyHint[]>
        {
            [PcKeyContext.Walk] = new[]
            {
                new PcKeyHint("WASD", "걷기"), new PcKeyHint("Shift", "달리기"), new PcKeyHint("우클릭 · E", "집기"),
                new PcKeyHint("좌클릭", "누르기 · 작업 자리 들어가기"), new PcKeyHint("Tab 꾹", "지갑"), new PcKeyHint("Esc", "휴식"),
            },
            [PcKeyContext.Holding] = new[]
            {
                new PcKeyHint("좌클릭", "쓰기 · 넣기"), new PcKeyHint("우클릭", "내려놓기"),
                new PcKeyHint("R 꾹", "돌려 보기"), new PcKeyHint("휠", "가까이 · 멀리"),
            },
            [PcKeyContext.Checkout] = new[]
            {
                new PcKeyHint("E 꾹", "스캐너 (떼면 제자리)"), new PcKeyHint("좌클릭", "스캔 · 찍은 물건 봉투로"),
                new PcKeyHint("Space", "결제"), new PcKeyHint("Esc · 우클릭", "나가기"),
            },
            [PcKeyContext.Rack] = new[]
            {
                new PcKeyHint("좌클릭", "빈 칸에 꽂기"), new PcKeyHint("우클릭", "꺼내기"), new PcKeyHint("Esc", "나가기"),
            },
            [PcKeyContext.PackTear] = new[]
            {
                new PcKeyHint("Space 꾹", "뜯기"), new PcKeyHint("좌클릭 드래그 →", "뜯기"),
                new PcKeyHint("우클릭", "내려놓기"), new PcKeyHint("Esc", "나가기"),
            },
            [PcKeyContext.Reveal] = new[]
            {
                new PcKeyHint("좌클릭 · Space", "한 장 넘기기"),
            },
            [PcKeyContext.Binder] = new[]
            {
                new PcKeyHint("A/D · ←→", "쪽 넘기기"), new PcKeyHint("휠", "쪽 넘기기"),
                new PcKeyHint("좌클릭", "누르기"), new PcKeyHint("Esc · 우클릭", "돌아가기"),
            },
            [PcKeyContext.Monitor] = new[]
            {
                new PcKeyHint("좌클릭", "누르기"), new PcKeyHint("방향키 · Enter", "고르기"), new PcKeyHint("Esc · 우클릭", "돌아가기"),
            },
            [PcKeyContext.Result] = new[]
            {
                new PcKeyHint("좌클릭", "결과 닫기"), new PcKeyHint("WASD", "걷기"),
            },
        };

        /// <summary>
        /// 지금 자리 고르기. 앞의 것이 이김: 일시정지 → 작업 자리(계산 · 꽂이 · 넘기기 · 팩 뜯기) → 화면 보기(바인더 · 모니터) → 넘기기 → 결과판 → 쥔 것 → 걷기.
        /// 작업 자리 종류는 <see cref="PcStation.Kind"/> 하나로 구분 (12-03 ③: 예전엔 E · 꺼내기 표시로 짐작).
        /// </summary>
        public static PcKeyContext Resolve(bool paused, bool focusActive, PcStationKind? station,
            bool viewingBinder, bool revealing, bool holding, bool resultShown = false)
        {
            if (paused) return PcKeyContext.Hidden;
            if (station.HasValue)
            {
                if (station.Value == PcStationKind.Checkout) return PcKeyContext.Checkout;
                if (station.Value == PcStationKind.Rack) return PcKeyContext.Rack;
                return revealing ? PcKeyContext.Reveal : PcKeyContext.PackTear;
            }
            if (focusActive) return viewingBinder ? PcKeyContext.Binder : PcKeyContext.Monitor;
            if (revealing) return PcKeyContext.Reveal;
            if (resultShown) return PcKeyContext.Result;
            return holding ? PcKeyContext.Holding : PcKeyContext.Walk;
        }

        /// <summary>그 자리의 키 목록 (Hidden이면 빈 목록)</summary>
        public static IReadOnlyList<PcKeyHint> For(PcKeyContext context) => Table.TryGetValue(context, out PcKeyHint[] list) ? list : None;

        /// <summary>키 줄 한 줄 글 (키는 PcAim.Key 색 칩). Hidden이면 빈 글</summary>
        public static string Line(PcKeyContext context)
        {
            IReadOnlyList<PcKeyHint> list = For(context);
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append("   ");
                sb.Append(PcAim.Key(list[i].Key)).Append(' ').Append(list[i].Label);
            }
            return sb.ToString();
        }
    }
}

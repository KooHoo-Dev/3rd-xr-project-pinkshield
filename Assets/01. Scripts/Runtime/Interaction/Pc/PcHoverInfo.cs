using CardShop.Cleanup;
using CardShop.Core;
using CardShop.Customers;
using CardShop.Presentation;
using CardShop.UI;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>조준점 아래 호버 카드 한 장: 이름(분홍 칩) · 짧은 설명 · 키 안내(금색 키 뱃지)</summary>
    public readonly struct PcHoverCard
    {
        public readonly string Title, Note, Keys;

        public PcHoverCard(string title, string note, string keys)
        {
            Title = title;
            Note = note;
            Keys = keys;
        }

        public bool Empty => string.IsNullOrEmpty(Title) && string.IsNullOrEmpty(Keys);

        /// <summary>판 본문: 설명(흐린 색) 다음 줄에 키 안내. 둘 다 없으면 ""</summary>
        public string Body =>
            string.IsNullOrEmpty(Note) ? Keys ?? ""
            : string.IsNullOrEmpty(Keys) ? $"<color=#CCC2EB>{Note}</color>"
            : $"<color=#CCC2EB>{Note}</color>\n{Keys}";
    }

    /// <summary>들어갈 수 있는 작업 자리 · 화면 (가리켰을 때 "[좌클릭] 들어가기" 안내)</summary>
    public enum PcEnterHint { None, Counter, Rack, Binder, Computer }

    /// <summary>
    /// PC 호버 안내 (12-03 저녁 보완, DEC-050 이어서): 옛 흰 글씨 이름표 · 화살표를 끈 자리를 "가리키면 이름 + 할 일 + 키" 카드로 채움.
    /// - 이름: 가리킨 물건 종류 · 버튼 글씨(<see cref="PcWorldNames.NameOf"/>) → 없으면 조준 종류(<see cref="PcAimKind"/>)에서 ("쓰레기", "봉투" …).
    ///   "물건" · "버튼" 같은 뭉뚱그린 이름은 쓰지 않음 (12-03 밤 사용자 지적) — 모르면 이름 칩 없이 키만
    /// - 설명: 이름표 괄호 설명 → 없으면 아래 표 → 조준 종류 설명
    /// - 키: 조준 안내(<see cref="PcAim.Prompt"/>, 실제 입력과 같은 값) → 없으면 작업 자리 들어가기 안내(계산대 · 꽂이 · 바인더 · 컴퓨터)
    /// 글 만들기는 순수 계산(<see cref="Build"/>, PcHoverInfoTests). 그리는 곳은 <see cref="PcCrosshair"/>, 옵션 "가리킨 물건 안내"로 끔.
    /// </summary>
    public static class PcHoverInfo
    {
        // 괄호 설명이 없는 이름표 · 버튼 글의 짧은 설명
        static readonly string[,] Notes =
        {
            { "판매 진열대", "손님이 팩을 골라 가는 곳" },
            { "쓰레기통", "주운 쓰레기를 버리는 곳" },
            { "결제", "계산 자리에서는 Space로도 결제" },
            { "퇴근", "영업이 끝나면 눌러서 퇴근" },
            { "상자 열기", "돈을 내고 10팩 상자 열기" },
            { "스캐너", "계산 자리에서 E를 꾹 누르면 들어요" },
            { "카드 팩", "집어서 살펴보거나 꽂이에 꽂아요" },
        };

        public static string TitleFor(PcAimKind kind) => kind switch
        {
            PcAimKind.Trash or PcAimKind.CarryTrash => "쓰레기",
            PcAimKind.PackReady or PcAimKind.PackCutting => "카드팩",
            PcAimKind.BagTarget => "봉투",
            PcAimKind.BinTarget => "쓰레기통",
            PcAimKind.MopSwing => "대걸레",
            PcAimKind.MopScrub => "얼룩",
            PcAimKind.RackTarget => "팩 꽂이",
            _ => null,
        };

        public static string NoteFor(PcAimKind kind) => kind switch
        {
            PcAimKind.Trash => "치우면 알바비가 올라요",
            PcAimKind.CarryTrash => "쓰레기통에 버려 주세요",
            PcAimKind.PackReady => "윗부분을 잘라 열어요",
            PcAimKind.PackCutting => "끝까지 자르면 열려요",
            PcAimKind.BagTarget => "찍은 물건을 담는 곳",
            PcAimKind.MopSwing => "얼룩을 닦고, 도둑을 혼내요",
            PcAimKind.MopScrub => "꾹 문지르면 지워져요",
            PcAimKind.RackTarget => "빈 칸에 꽂으면 정리 끝",
            _ => null,
        };

        /// <summary>이름 글에 맞는 짧은 설명 (표에 없으면 null)</summary>
        public static string NoteFor(string title)
        {
            if (string.IsNullOrEmpty(title)) return null;
            for (int i = 0; i < Notes.GetLength(0); i++)
                if (title.StartsWith(Notes[i, 0])) return Notes[i, 1];
            return null;
        }

        /// <summary>작업 자리 · 화면 들어가기 카드</summary>
        public static PcHoverCard EnterCard(PcEnterHint hint) => hint switch
        {
            PcEnterHint.Counter => new PcHoverCard("계산대", "손님 물건 찍기 · 담기 · 결제", $"{PcAim.Key("좌클릭")} 계산 자리로"),
            PcEnterHint.Rack => new PcHoverCard("팩 꽂이", "흐트러진 팩 정리", $"{PcAim.Key("좌클릭")} 꽂이 앞으로"),
            PcEnterHint.Binder => new PcHoverCard("바인더", "카드 정리 · 바로 판매 · 진열", $"{PcAim.Key("좌클릭")} 펼쳐 보기"),
            PcEnterHint.Computer => new PcHoverCard("컴퓨터", "판매 · 진열 · 슬라임 홈쇼핑", $"{PcAim.Key("좌클릭")} 화면 보기"),
            _ => default,
        };

        /// <summary>
        /// 호버 카드 (순수 계산). worldName = 옛 이름표 글(없으면 null), aim · aimKeys = 조준 종류와 그 키 안내, enter = 들어갈 수 있는 자리.
        /// 조준 안내가 있으면 그 키를, 없으면 들어가기 키를 씀. 이름만 있고 키가 없으면 이름 · 설명만.
        /// </summary>
        public static PcHoverCard Build(string worldName, PcAimKind aim, string aimKeys, PcEnterHint enter)
        {
            (string title, string note) = PcWorldNames.Split(worldName);
            // 들어갈 수 있는 자리 위의 물건(계산대 위 물건 · 스캐너 · 꽂이 팩): 왼쪽 클릭이 "들어가기"라 그 안내가 먼저.
            // 꽂이 팩은 오른쪽 클릭 집기도 되므로 같이, 계산대 물건은 계산 자리 안에서 다루므로 들어가기만. 누름 버튼은 그대로 누름
            if (enter != PcEnterHint.None && (aim == PcAimKind.None || aim == PcAimKind.Grabbable))
            {
                PcHoverCard e = EnterCard(enter);
                string keys = aim == PcAimKind.Grabbable && enter != PcEnterHint.Counter && !string.IsNullOrEmpty(aimKeys) ? e.Keys + "   " + aimKeys : e.Keys;
                return new PcHoverCard(title ?? e.Title, note ?? NoteFor(title) ?? e.Note, keys);
            }
            if (!string.IsNullOrEmpty(aimKeys))
            {
                string t = title ?? TitleFor(aim);
                return new PcHoverCard(t, note ?? NoteFor(t) ?? NoteFor(aim), aimKeys);
            }
            if (!string.IsNullOrEmpty(title)) return new PcHoverCard(title, note ?? NoteFor(title), null);
            return default;
        }

        /// <summary>이번 프레임 PC 손이 가리키는 것의 카드 (화면 보기 중이면 빈 카드)</summary>
        public static PcHoverCard Read(PcHand hand)
        {
            if (hand == null || hand.Interactor == null) return default;
            PcFocusView focus = hand.Focus;
            if (focus != null && focus.Active && !focus.InStation) return default; // 모니터 · 바인더 화면: 화면 UI가 안내
            bool holding = hand.Interactor.hasSelection;
            string name = null;
            PcEnterHint enter = PcEnterHint.None;
            if (!holding && hand.Interactor.TryGetCurrent3DRaycastHit(out RaycastHit hit))
            {
                name = PcWorldNames.NameOf(hit.collider);
                if (focus == null || !focus.Active) enter = EnterAt(hit.collider);
            }
            return Build(name, hand.Aim, hand.Prompt, enter);
        }

        // 가리킨 콜라이더가 들어갈 수 있는 자리인가 (계산대는 영업 중에만, PcCheckoutInput과 같은 조건)
        static PcEnterHint EnterAt(Collider c)
        {
            if (c == null) return PcEnterHint.None;
            if (c.GetComponentInParent<BinderView>() != null) return PcEnterHint.Binder;
            if (c.GetComponentInParent<HomeComputer>() != null) return PcEnterHint.Computer;
            if (c.GetComponentInParent<PackRack>() != null || c.GetComponentInParent<RackPack>() != null) return PcEnterHint.Rack;
            bool counter = c.GetComponentInParent<CheckoutCounter>() != null || c.GetComponentInParent<BarcodeScanner>() != null
                || c.GetComponentInParent<PaperBag>() != null || c.GetComponentInParent<PosTerminal>() != null || c.GetComponentInParent<ScannableItem>() != null;
            if (!counter) return PcEnterHint.None;
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            return flow != null && flow.CurrentPhase == GamePhaseId.Business ? PcEnterHint.Counter : PcEnterHint.None;
        }
    }
}

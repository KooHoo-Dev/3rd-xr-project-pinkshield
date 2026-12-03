using CardShop.Cleanup;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 평소 조작에서 "지금 조준점이 무엇을 할 수 있나"를 한 번만 정하는 곳 (12-01 키 상호작용 통합).
    /// PcHand는 이 값으로 왼쪽 클릭을 어디에 쓸지 고르고, 조준점 아래 안내(<see cref="Prompt"/>)도 같은 값에서 만듦
    /// → 안내 문구와 실제 입력이 서로 어긋나지 않음 (안내만 바꾸고 입력을 안 바꾸는 일이 없게).
    /// 키 이름 · 색도 여기 한 곳(<see cref="Key"/>).
    /// </summary>
    public enum PcAimKind
    {
        None,
        Grabbable,      // 빈손 · 집을 수 있는 물건 → 오른쪽 클릭 집기
        Trash,          // 빈손 · 바닥 쓰레기 → 왼쪽 클릭 줍기
        Button,         // 빈손 · 누름 버튼(결제 · 퇴근 · 상자) → 왼쪽 클릭
        PackReady,      // 눈앞에 띄운 팩 → Space 꾹
        PackCutting,    // 자르는 중
        BagTarget,      // 찍은 물건을 들고 봉투를 봄 → 왼쪽 클릭 담기
        BinTarget,      // 쓰레기를 들고 쓰레기통을 봄 → 왼쪽 클릭 버리기
        CarryTrash,     // 쓰레기를 들고 다른 곳을 봄 → 쓰레기통 안내
        MopSwing,       // 대걸레를 듦 → 왼쪽 클릭 휘두르기 (도둑은 휘두를 때만 맞음)
        MopScrub,       // 대걸레를 들고 얼룩을 봄 → 왼쪽 클릭 꾹 문지르기 (BUG-037, 도둑은 안 맞음)
        RackTarget,     // 떨어진 팩을 들고 꽂이 빈 칸을 봄 → 왼쪽 클릭 꽂기 (BUG-038)
    }

    public static class PcAim
    {
        const string KeyColor = "#FFD98A";
        static readonly UnityEngine.RaycastHit[] hits = new UnityEngine.RaycastHit[16];

        const string BadgeColor = "#FFD98A2E"; // 금색 반투명 뱃지 바탕 (12-03 저녁: 키를 뱃지처럼)

        /// <summary>키 이름을 금색 뱃지로 (예: [좌클릭]). 호버 카드 · 아래 키 줄 · 다음 할 일이 같이 씀</summary>
        public static string Key(string name) => $"<mark={BadgeColor}><color={KeyColor}>[{name}]</color></mark>";

        public static PcAimKind Resolve(XRRayInteractor ray, bool holding)
        {
            if (ray == null) return PcAimKind.None;
            if (holding)
            {
                var held = (UnityEngine.Component)ray.interactablesSelected[0];
                var pack = held.GetComponent<TearGestureOpen>();
                if (pack != null && pack.PcPresented) return pack.PcProgress > 0f ? PcAimKind.PackCutting : PcAimKind.PackReady;
                if (held.GetComponent<CardShop.Customers.Broom>() != null)
                    return PcMopPose.AimingStain(ray.transform, held.transform, hits) ? PcAimKind.MopScrub : PcAimKind.MopSwing;
                if (PcTrashDrop.Aiming(ray, out _, out _)) return PcAimKind.BinTarget;
                if (held.GetComponent<TrashSpot>() != null) return PcAimKind.CarryTrash;
                if (PcBagDrop.Aiming(ray, out _, out _)) return PcAimKind.BagTarget;
                if (PcRackDrop.Aiming(ray, out _, out _)) return PcAimKind.RackTarget;
                return PcAimKind.None;
            }
            if (ray.interactablesHovered.Count == 0) return PcAimKind.None;
            var hovered = ray.interactablesHovered[0];
            if (!(hovered is XRGrabInteractable)) return PcAimKind.Button;
            if (!PcTrashDrop.IsLooseTrash(hovered)) return PcAimKind.Grabbable;
            return PcTrashDrop.HoveringFarTrash(ray) ? PcAimKind.None : PcAimKind.Trash; // 줍는 거리 밖이면 안내도 없음
        }

        /// <summary>조준점 아래 안내. 없으면 null</summary>
        public static string Prompt(PcAimKind kind) => kind switch
        {
            PcAimKind.Grabbable => $"{Key("우클릭")} 집기",
            PcAimKind.Trash => $"{Key("좌클릭")} 쓰레기 줍기",
            PcAimKind.Button => $"{Key("좌클릭")} 누르기",
            PcAimKind.PackReady => $"{Key("Space 꾹")} 또는 {Key("좌클릭 드래그")} 뜯기 · {Key("우클릭")} 내려놓기",
            PcAimKind.PackCutting => $"{Key("Space")} 계속 누르기 · 끌기 — 떼면 되감겨요",
            PcAimKind.BagTarget => $"{Key("좌클릭")} 봉투에 담기",
            PcAimKind.BinTarget => $"{Key("좌클릭")} 쓰레기통에 버리기",
            PcAimKind.MopSwing => $"{Key("좌클릭")} 휘두르기 · {Key("우클릭")} 내려놓기",
            PcAimKind.MopScrub => $"{Key("좌클릭 꾹")} 문지르기 · {Key("우클릭")} 내려놓기",
            PcAimKind.RackTarget => $"{Key("좌클릭")} 빈 칸에 꽂기",
            PcAimKind.CarryTrash => $"쓰레기통을 보고 {Key("좌클릭")} · {Key("우클릭")} 내려놓기",
            _ => null,
        };
    }
}

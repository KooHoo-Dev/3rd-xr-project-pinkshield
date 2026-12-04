using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 집 혼잣말 띄우기 한 곳 (12-04): PC는 화면 아래 혼잣말 줄(PcHud.TrySelfTalk → PcSubtitle, BUG-077 보라 판 · 금 테),
    /// VR은 그 자리 위 월드 쪽지(WorldToast). DecorReaction · RoomUpgradeView가 각자 하던 것과 같은 길입니다.
    /// 빈 문장(TSV 비었고 기본 문장도 없음)은 말하지 않음.
    /// </summary>
    public static class RoomSelfTalk
    {
        public static void Say(Component owner, ref WorldToast toast, string text, Vector3 at)
        {
            if (string.IsNullOrEmpty(text) || owner == null) return;
            if (UI.Hud.PcHud.TrySelfTalk(text)) return;
            if (toast == null) toast = WorldToast.Create(owner.transform, UI.WorldUiKit.KoreanFont);
            toast.Show(text, at);
        }
    }
}

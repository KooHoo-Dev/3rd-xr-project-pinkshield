using CardShop.Cards;
using CardShop.Core;
using CardShop.Presentation;
using CardShop.UI.Hud;
using UnityEngine;

namespace CardShop.Tutorial
{
    /// <summary>
    /// PC 튜토리얼 자막 (PC_UI_전면개편_설계 1단계): 대사 = 화면 아래 자막(<see cref="PcSubtitle"/>), 할 일 = 왼쪽 위 카드(<see cref="PcObjective"/>).
    /// 공중 자막(<see cref="TutorialCaption"/>)과 같은 약속을 지킴: 할 일을 마치면 ✓를 잠깐 보여 준 뒤 다음 안내,
    /// 튜토리얼 정지(GameFlow.IsHeld) 중에는 "[시간 멈춤]", 풀리면 잠깐 "▶ 다시 시작!".
    /// 다른 점: 화면에 고정이라 다시 놓기(Reposition)가 필요 없고, 진동 대신 판이 톡 튐.
    /// </summary>
    public sealed class PcTutorialCaption : MonoBehaviour, ITutorialCaption
    {
        const float DoneSeconds = 0.6f;    // TutorialCaption과 같게
        const float ResumeSeconds = 1.5f;

        PcHud hud;
        float doneUntil = -1f;
        System.Action afterDone;
        bool held;
        float resumedUntil = -1f;
        GameFlow flow;

        public static PcTutorialCaption Create(Transform parent)
        {
            var go = new GameObject("PcTutorialCaption");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PcTutorialCaption>();
        }

        PcHud Hud => hud != null ? hud : hud = PcHud.Ensure();

        public void Show(TutorialSpeaker who, string message, string taskLine)
        {
            if (Defer(() => Show(who, message, taskLine))) return;
            if (Hud == null) return;
            Hud.Subtitle.ShowLine(who == TutorialSpeaker.Boss, message);
            if (string.IsNullOrEmpty(taskLine)) Hud.Objective.Hide();
            else Hud.Objective.Show(taskLine);
            Sfx.Play(SoundId.TutorialDing);
        }

        public void SetBody(string message)
        {
            if (Hud != null && doneUntil < 0f) Hud.Subtitle.SetLineText(message);
        }

        public void Complete()
        {
            if (Hud == null || !Hud.Objective.Visible) return;
            Hud.Objective.Complete();
            doneUntil = Time.unscaledTime + DoneSeconds;
        }

        public void Nudge()
        {
            if (Hud == null) return;
            Hud.Subtitle.NudgeLine();
            Hud.Objective.Nudge();
        }

        public void Hide(bool now = false)
        {
            if (now) { doneUntil = -1f; afterDone = null; }
            else if (Defer(() => Hide())) return;
            if (Hud == null) return;
            Hud.Subtitle.HideLine();
            Hud.Objective.Hide();
        }

        public void Reposition() { } // 화면 고정이라 다시 놓을 일이 없음

        bool Defer(System.Action action)
        {
            if (doneUntil < 0f) return false;
            afterDone = action;
            return true;
        }

        void LateUpdate()
        {
            WatchHold();
            if (doneUntil < 0f || Time.unscaledTime < doneUntil) return;
            doneUntil = -1f;
            System.Action next = afterDone;
            afterDone = null;
            if (next != null) next();
            else if (Hud != null) Hud.Objective.Hide(); // 다음 안내가 아직이면 ✓ 카드는 내림 (할 일 없는 동안 빈 화면)
        }

        // 튜토리얼 정지가 바뀌면 할 일 카드에 상태 줄 (TutorialCaption.WatchHold와 같은 규칙)
        void WatchHold()
        {
            if (flow == null && GameContext.Instance != null) flow = GameContext.Instance.GetComponent<GameFlow>();
            bool now = flow != null && flow.IsHeld;
            if (resumedUntil >= 0f && Time.unscaledTime >= resumedUntil) resumedUntil = -1f;
            if (now != held) { held = now; resumedUntil = now ? -1f : Time.unscaledTime + ResumeSeconds; }
            if (Hud != null) Hud.Objective.SetHold(held, resumedUntil >= 0f);
        }
    }
}

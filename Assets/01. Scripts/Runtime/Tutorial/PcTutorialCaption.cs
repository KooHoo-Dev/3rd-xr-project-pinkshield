using CardShop.Cards;
using CardShop.Core;
using CardShop.Presentation;
using CardShop.UI.Hud;
using UnityEngine;

namespace CardShop.Tutorial
{
    /// <summary>
    /// PC 튜토리얼 자막: 대사 + 할 일을 화면 아래 **사장님 말풍선 한 줄**(<see cref="PcSubtitle"/>)에 함께 (12-04, 안내 채널 하나로 —
    /// 예전 왼쪽 위 할 일 카드 PcObjective는 쓰지 않음). 단계 차례는 TutorialDirector가 정하고, 경고 · 알림은 말풍선 차례(<see cref="PcBossQueue"/>)가 끼워 넣음.
    /// 공중 자막(<see cref="TutorialCaption"/>)과 같은 약속: 할 일을 마치면 ✓를 잠깐 보여 준 뒤 다음 안내,
    /// 튜토리얼 정지(GameFlow.IsHeld) 중에는 "[시간 멈춤]", 풀리면 잠깐 "▶ 다시 시작!". 글 만들기는 <see cref="Compose"/>(순수).
    /// </summary>
    public sealed class PcTutorialCaption : MonoBehaviour, ITutorialCaption
    {
        const float DoneSeconds = 0.6f;    // TutorialCaption과 같게
        const float ResumeSeconds = 1.5f;
        const string TaskColor = "#C2408A";   // 흰 말풍선 위 진한 분홍 (TutorialCaption 할 일 줄과 같은 계열)
        const string DoneColor = "#2E8B57";
        const string HoldColor = "#C23A47";

        PcHud hud;
        float doneUntil = -1f;
        System.Action afterDone;
        bool held, done, isBoss = true;
        float resumedUntil = -1f;
        GameFlow flow;
        string message, task;

        public static PcTutorialCaption Create(Transform parent)
        {
            var go = new GameObject("PcTutorialCaption");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PcTutorialCaption>();
        }

        PcHud Hud => hud != null ? hud : hud = PcHud.Ensure();

        /// <summary>말풍선 글: 대사 + (할 일 ▶ / ✓ 완료!) + 상태 줄</summary>
        public static string Compose(string message, string taskLine, bool done, bool held, bool resumed)
        {
            string s = message ?? "";
            if (done) return s + $"\n<color={DoneColor}><b>✓ 완료!</b></color>";
            if (!string.IsNullOrEmpty(taskLine)) s += $"\n<color={TaskColor}><b>▶ {taskLine}</b></color>";
            if (held) s += $"\n<size=85%><color={HoldColor}>[시간 멈춤] 따라 해 보세요</color></size>";
            else if (resumed) s += $"\n<size=85%><color={DoneColor}>▶ 다시 시작!</color></size>";
            return s;
        }

        string Text => Compose(message, task, done, held, resumedUntil >= 0f);

        public void Show(TutorialSpeaker who, string message, string taskLine)
        {
            if (Defer(() => Show(who, message, taskLine))) return;
            if (Hud == null) return;
            this.message = message;
            task = taskLine;
            done = false;
            isBoss = who == TutorialSpeaker.Boss;
            Hud.Subtitle.ShowLine(isBoss, Text);
            Sfx.Play(SoundId.TutorialDing);
        }

        public void SetBody(string message)
        {
            if (Hud == null || doneUntil >= 0f) return;
            this.message = message;
            Hud.Subtitle.SetLineText(Text);
        }

        public void Complete()
        {
            if (Hud == null || string.IsNullOrEmpty(task) || done) return;
            done = true;
            Hud.Subtitle.SetLineText(Text);
            doneUntil = Time.unscaledTime + DoneSeconds;
        }

        public void Nudge()
        {
            if (Hud != null) Hud.Subtitle.NudgeLine();
        }

        public void Hide(bool now = false)
        {
            if (now) { doneUntil = -1f; afterDone = null; }
            else if (Defer(() => Hide())) return;
            message = task = null;
            if (Hud != null) Hud.Subtitle.HideLine();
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
            else { task = null; done = false; if (message != null && Hud != null) Hud.Subtitle.SetLineText(Text); } // 다음 안내가 아직이면 ✓ 줄만 내림
        }

        // 튜토리얼 정지가 바뀌면 말풍선에 상태 줄 (TutorialCaption.WatchHold와 같은 규칙)
        void WatchHold()
        {
            if (flow == null && GameContext.Instance != null) flow = GameContext.Instance.GetComponent<GameFlow>();
            bool now = flow != null && flow.IsHeld;
            bool wasResumed = resumedUntil >= 0f;
            if (resumedUntil >= 0f && Time.unscaledTime >= resumedUntil) resumedUntil = -1f;
            bool changed = now != held || wasResumed != (resumedUntil >= 0f);
            if (now != held) { held = now; resumedUntil = now ? -1f : Time.unscaledTime + ResumeSeconds; changed = true; }
            if (changed && message != null && Hud != null) Hud.Subtitle.SetLineText(Text);
        }
    }
}

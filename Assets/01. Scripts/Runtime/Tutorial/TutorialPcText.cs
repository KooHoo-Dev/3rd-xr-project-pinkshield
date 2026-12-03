using System.Collections.Generic;
using CardShop.Core;
using UnityEngine;

namespace CardShop.Tutorial
{
    /// <summary>
    /// PC판이면 튜토리얼 단계의 대사 · 힌트를 PC 문구로 바꾼 복사본을 돌려줍니다 (PC_튜토리얼_문구_초안, 12-01 확정).
    /// - 조작을 가르치는 단계는 단계 key로 찾은 PC 전용 문구(<see cref="Lines"/>)로 통째로 바꿈
    /// - 표에 없는 단계는 낱말만 바꿈(<see cref="PcWording"/>) → 새 단계가 생겨도 VR 말이 남지 않게
    /// - PC에만 있는 단계: intro-move (걷기 · 둘러보기, intro-menu 다음),
    ///   pay-enter (첫 계산: 계산대를 왼쪽 클릭해 계산 자리로, pay-hold 다음 · 12-03 저녁) → E 스캐너 → 봉투 → Space 결제
    /// - after-wallet: 손목 대신 왼쪽 위 SLIME PAY 카드 (말하기 단계, 강조 테는 PcWalletHighlight)
    /// 시퀀스 에셋(SO)의 단계를 그대로 고치면 에디터 Play 중 에셋이 바뀌어 저장되므로 복사본에만 바꿉니다.
    /// </summary>
    public static class TutorialPcText
    {
        public const string MoveKey = "intro-move";
        const string MoveAfter = "intro-menu";
        const string MoveLine = "마우스로 둘러보고 WASD로 걸어 봐.\nShift는 달리기!";
        public const string EnterKey = "pay-enter";
        const string EnterLine = "계산은 계산 자리에서!\n계산대를 왼쪽 클릭해 봐.";
        const string EnterHint = "계산대를 보고 왼쪽 클릭 (나올 땐 Esc · 오른쪽 클릭)";
        /// <summary>일당 뒤 "지갑 보기" 단계. PC는 손목 지갑이 없어 왼쪽 위 상태 카드를 강조하며 말하고 몇 초 뒤 끝 (12-03 밤)</summary>
        public const string WalletKey = "after-wallet";
        public const float WalletSeconds = 5f;

        // key → (말풍선, 힌트). null이면 그 칸은 낱말 바꾸기로
        static readonly Dictionary<string, (string line, string hint)> Lines = new Dictionary<string, (string, string)>
        {
            // 1일차 인트로
            ["intro-menu"] = ("급할 땐 Esc.\n다 아는 거면 거기서 안내를 건너뛰어.", null),
            ["intro-grab"] = ("첫날 기념 선물이야!\n팩을 보고 오른쪽 클릭!", "조준점을 팩에 대고 오른쪽 클릭 (또는 E)"),
            ["intro-tear"] = ("Space를 꾹, 또는 왼쪽 클릭한 채\n오른쪽으로 끌면 스르륵 잘려!", "Space 꾹 (떼면 되감겨), 또는 왼쪽 클릭한 채 오른쪽으로 끌기"),
            ["intro-flip"] = ("Space나 왼쪽 클릭 한 번에 한 장씩.\n꾹 누르면 빨리 넘어가.", "Space나 왼쪽 클릭을 눌러 봐."),
            // 첫 계산
            // 12-03: 계산대 왼쪽 클릭 = 계산 자리 (들어가자마자 계산 안내) · E 꾹 = 스캐너 · Space = 결제
            ["pay-grab"] = ("좋아! 이제 E를 꾹 눌러\n스캐너를 들어.", "E를 누르고 있으면 스캐너! 떼면 제자리로."),
            ["pay-scan"] = ("E를 누른 채 빨간 빛을\n바코드에 대고 왼쪽 클릭!", "E를 누른 채 바코드에 맞추고 왼쪽 클릭!"),
            ["pay-bag"] = ("찍은 물건을 왼쪽 클릭하면\n봉투에 쏙 들어가.", "E를 떼면 스캐너는 제자리. 찍은 물건을 왼쪽 클릭 (또는 봉투로 끌기)!"),
            ["pay-pay"] = ("다 담았으면\nSpace로 결제!", "Space를 누르면 바로 결제!"),
            // 청소 · 도둑
            ["trash-1"] = (null, "쓰레기에 왼쪽 클릭으로 줍고, 쓰레기통을 보며 왼쪽 클릭!"),
            ["messy-1"] = (null, "떨어진 팩을 오른쪽 클릭으로 집고, 빈 칸을 보며 왼쪽 클릭!"),
            ["stain-1"] = (null, "얼룩을 보며 왼쪽 클릭을 꾹!"),
            ["thief-hold"] = ("저 복면, 도둑이야!\n대걸레를 집고 한 대 쳐!", "카운터 옆 대걸레에 오른쪽 클릭! 도둑을 보며 왼쪽 클릭으로 휘둘러!"),
            // 정산 뒤 · 집
            [WalletKey] = ("오늘 일당 들어왔다!\n왼쪽 위 SLIME PAY 카드가 내 지갑이야.", null),
            ["home-market"] = ("모니터 ▶를 누르면 슬라임 홈쇼핑.\n가구를 사면 오늘 밤 바로 와!", null),
            ["decor-lamp"] = ("새 조명은 왼쪽 클릭하면\n켜고 끌 수 있네.", null),
            ["decor-aircon"] = ("에어컨도 왼쪽 클릭으로 켜고 꺼.\n아, 시원하다~", null),
            ["home-delivery"] = ("띵동! 상자를 오른쪽 클릭으로 집으면\n설치 끝. 효과는 내일 영업부터.", null),
        };

        public static List<TutorialStep> ForPlatform(List<TutorialStep> steps) => PlayerPlatform.IsPc ? ToPc(steps) : steps;

        public static List<TutorialStep> ToPc(List<TutorialStep> steps)
        {
            var result = new List<TutorialStep>(steps.Count + 1);
            foreach (TutorialStep s in steps)
            {
                TutorialStep copy = Clone(s);
                Lines.TryGetValue(copy.key ?? "", out var pc);
                copy.line = pc.line ?? PcWording.Convert(copy.line);
                copy.idleHint = pc.hint ?? PcWording.Convert(copy.idleHint);
                if (copy.key == WalletKey) { copy.doneOn = TutorialSignal.None; copy.seconds = WalletSeconds; copy.timeout = 0f; } // 손목을 돌릴 일이 없음
                result.Add(copy);

                if (copy.key == MoveAfter) result.Add(MoveStep(copy));
                if (copy.key == TutorialDefaults.PayHoldKey) result.Add(EnterStep(copy));
            }
            // 원래 pay-hold 뒤에 오던 단계(pay-grab)는 pay-enter 뒤로
            if (result.Exists(s => s.key == EnterKey))
                foreach (TutorialStep s in result)
                    if (s.key != EnterKey && s.after == TutorialDefaults.PayHoldKey) s.after = EnterKey;
            // 원래 intro-menu 뒤에 오던 단계는 intro-move 뒤로
            if (result.Exists(s => s.key == MoveKey))
                foreach (TutorialStep s in result)
                    if (s.key != MoveKey && s.after == MoveAfter) s.after = MoveKey;
            return result;
        }

        // 첫 계산 정지(pay-hold)를 복제: 계산 자리에 들어가면 끝나는 정지 단계
        static TutorialStep EnterStep(TutorialStep hold)
        {
            TutorialStep enter = Clone(hold);
            enter.key = EnterKey;
            enter.after = TutorialDefaults.PayHoldKey;
            enter.startOn = TutorialSignal.None;
            enter.doneOn = TutorialSignal.CheckoutStationEntered;
            enter.kind = TutorialStepKind.Hold;
            enter.seconds = 1.5f;
            enter.timeout = TutorialDefaults.SafetySeconds;
            enter.line = EnterLine;
            enter.idleHint = EnterHint;
            return enter;
        }

        // intro-menu와 같은 말하기 단계(1일차 인트로)를 복제해 문구만 바꿈
        static TutorialStep MoveStep(TutorialStep menu)
        {
            TutorialStep move = Clone(menu);
            move.key = MoveKey;
            move.after = MoveAfter;
            move.startOn = TutorialSignal.None;
            move.line = MoveLine;
            move.idleHint = null;
            move.targets = System.Array.Empty<string>();
            return move;
        }

        static TutorialStep Clone(TutorialStep s) => JsonUtility.FromJson<TutorialStep>(JsonUtility.ToJson(s));
    }
}

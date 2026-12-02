using System.Collections.Generic;
using CardShop.Core;
using UnityEngine;

namespace CardShop.Tutorial
{
    /// <summary>
    /// PC판이면 튜토리얼 단계의 대사 · 힌트를 PC 문구로 바꾼 복사본을 돌려줍니다 (PC_튜토리얼_문구_초안, 12-01 확정).
    /// - 조작을 가르치는 단계는 단계 key로 찾은 PC 전용 문구(<see cref="Lines"/>)로 통째로 바꿈
    /// - 표에 없는 단계는 낱말만 바꿈(<see cref="PcWording"/>) → 새 단계가 생겨도 VR 말이 남지 않게
    /// - PC에만 있는 단계: intro-move (걷기 · 둘러보기, intro-menu 다음)
    /// 시퀀스 에셋(SO)의 단계를 그대로 고치면 에디터 Play 중 에셋이 바뀌어 저장되므로 복사본에만 바꿉니다.
    /// </summary>
    public static class TutorialPcText
    {
        public const string MoveKey = "intro-move";
        const string MoveAfter = "intro-menu";
        const string MoveLine = "마우스로 둘러보고 WASD로 걸어 봐.\nShift는 달리기!";

        // key → (말풍선, 힌트). null이면 그 칸은 낱말 바꾸기로
        static readonly Dictionary<string, (string line, string hint)> Lines = new Dictionary<string, (string, string)>
        {
            // 1일차 인트로
            ["intro-menu"] = ("급할 땐 Esc.\n다 아는 거면 거기서 안내를 건너뛰어.", null),
            ["intro-grab"] = ("첫날 기념 선물이야!\n팩을 보고 오른쪽 클릭!", "조준점을 팩에 대고 오른쪽 클릭 (또는 E)"),
            ["intro-tear"] = ("Space를 꾹 누르고 있으면\n윗부분이 스르륵 잘려!", "Space를 꾹 누르고 있기 (떼면 되감겨)"),
            ["intro-flip"] = ("Space나 왼쪽 클릭 한 번에 한 장씩.\n꾹 누르면 빨리 넘어가.", "Space나 왼쪽 클릭을 눌러 봐."),
            // 첫 계산
            ["pay-grab"] = ("먼저 스캐너부터 집자.\n계산대 위에 있어.", "스캐너에 대고 오른쪽 클릭 (또는 E)!"),
            ["pay-scan"] = ("빨간 빛을 바코드에 대고\n왼쪽 클릭!", "조준점을 바코드에 맞추고 왼쪽 클릭 (또는 F)!"),
            ["pay-bag"] = ("찍은 물건을 오른쪽 클릭으로 집고\n봉투를 보며 왼쪽 클릭!", "스캐너를 오른쪽 클릭으로 내려놓고, 물건을 집어 봉투에 왼쪽 클릭!"),
            ["pay-pay"] = ("다 담았으면 결제 버튼에\n왼쪽 클릭!", "빈손으로 초록 결제 버튼을 보고 왼쪽 클릭!"),
            // 청소 · 도둑
            ["trash-1"] = (null, "쓰레기에 왼쪽 클릭으로 줍고, 쓰레기통을 보며 왼쪽 클릭!"),
            ["messy-1"] = (null, "떨어진 팩을 오른쪽 클릭으로 집고 빈 칸을 보며 한 번 더!"),
            ["stain-1"] = (null, "대걸레를 집고 얼룩을 보며 마우스를 좌우로!"),
            ["thief-hold"] = ("저 복면, 도둑이야!\n대걸레를 집고 한 대 쳐!", "카운터 옆 대걸레에 오른쪽 클릭! 도둑을 보며 왼쪽 클릭으로 휘둘러!"),
            // 정산 뒤 · 집
            ["after-wallet"] = ("오늘 일당 들어왔다!\nTab을 꾹 눌러 지갑을 봐.", null),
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
                result.Add(copy);

                if (copy.key == MoveAfter) result.Add(MoveStep(copy));
            }
            // 원래 intro-menu 뒤에 오던 단계는 intro-move 뒤로
            if (result.Exists(s => s.key == MoveKey))
                foreach (TutorialStep s in result)
                    if (s.key != MoveKey && s.after == MoveAfter) s.after = MoveKey;
            return result;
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

using System;
using System.Collections.Generic;
using Core.Pure.Data;

namespace CardShop.Logic
{
    /// <summary>
    /// 경제 상태 저장본 (프레임워크 Save 규약의 SaveSection 데이터, JsonUtility로 직렬화되는 필드만).
    /// 돈 · 가진 카드(재고) · 도감 · 업그레이드 단계와 택배 · 쓴 돈 · 마지막 정산 일차. 목록은 정렬해 두어 같은 상태면 같은 글자가 나옵니다.
    /// 지금 게임에는 저장 기능이 없습니다(GameSession) — 저장을 붙일 때 ShopEconomy.CreateSaveSection()을 SaveSystem에 등록하면 됩니다.
    /// </summary>
    [Serializable]
    public sealed class EconomySnapshot : Dto
    {
        public int money;
        public int upgradeSpent;
        public int settledDay;
        public List<UpgradeEntry> upgrades = new List<UpgradeEntry>();
        public List<CardCount> owned = new List<CardCount>();
        public List<string> discovered = new List<string>();

        [Serializable]
        public sealed class UpgradeEntry
        {
            public int kind;
            public int level;
            public int status;
        }

        [Serializable]
        public sealed class CardCount
        {
            public string id = string.Empty;
            public int count;
        }
    }
}

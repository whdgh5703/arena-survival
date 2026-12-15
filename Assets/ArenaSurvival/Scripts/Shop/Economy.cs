using System;
using UnityEngine;

namespace ArenaSurvival
{
    // 골드 지갑. 전투 중에는 메모리에만 더하고, 웨이브 클리어·판 종료·상점 거래 때 저장한다.
    public static class Wallet
    {
        public static event Action Changed;
        public static int Gold => SaveSystem.Data.gold;

        public static void Add(int amount, bool save)
        {
            SaveSystem.Data.gold = Mathf.Max(0, SaveSystem.Data.gold + amount);
            if (save) SaveSystem.Save();
            Changed?.Invoke();
        }

        public static bool TrySpend(int amount)
        {
            if (amount > SaveSystem.Data.gold) return false;
            SaveSystem.Data.gold -= amount;
            SaveSystem.Save();
            Changed?.Invoke();
            return true;
        }

        public static void Notify() => Changed?.Invoke();
    }

    // 가격표: 구매·판매·강화·가방 확장·새로 고침
    public static class Economy
    {
        public const int MaxLevel = 10;
        public const int RerollCost = 40;
        public const int BaseBag = 20;
        public const int BagStep = 5;
        static readonly int[] BuyPrices = { 60, 180, 500, 1600 };
        static readonly float[] EnhanceFactor = { 1f, 1.4f, 2f, 3f };
        static readonly int[] BagCosts = { 250, 500, 900, 1500 };

        public static int MaxBagExpansions => BagCosts.Length;
        public static int BuyPrice(ItemGrade grade) => BuyPrices[(int)grade];
        public static int SellPrice(ItemInstance item) => Mathf.RoundToInt(BuyPrice(item.grade) * 0.3f * (1f + 0.35f * item.level));
        public static int EnhanceCost(ItemInstance item) => Mathf.RoundToInt(50f * (item.level + 1) * EnhanceFactor[(int)item.grade]);
        public static int BagExpandCost(int expansions) => expansions < BagCosts.Length ? BagCosts[expansions] : -1;
        // 강화 1단계마다 연사·이동 속도 +12% (공격력·체력은 2단계마다 +1)
        public static float LevelMultiplier(int level) => 1f + 0.12f * level;
    }
}

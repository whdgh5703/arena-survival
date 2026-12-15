using UnityEngine;

namespace ArenaSurvival
{
    public enum ItemGrade { Common, Rare, Epic, Legendary }
    public enum EquipSlot { Weapon, Helmet, Armor, Gloves, Boots, Accessory }
    public enum ItemSet { Hunter, Guardian }

    // 등급별 확률·배율·색을 한곳에서 관리한다.
    public static class Grades
    {
        // 등급이 높을수록 확률이 낮다: 일반 70 / 희귀 22 / 영웅 7 / 전설 1 (%)
        static readonly float[] Weights = { 70f, 22f, 7f, 1f };
        static readonly float[] Multipliers = { 1f, 1.3f, 1.7f, 2.5f };
        static readonly Color[] Colors =
        {
            new Color(0.85f, 0.87f, 0.9f),
            new Color(0.3f, 0.62f, 1f),
            new Color(0.72f, 0.38f, 1f),
            new Color(1f, 0.76f, 0.2f),
        };

        public static float Multiplier(ItemGrade grade) => Multipliers[(int)grade];
        public static Color Color(ItemGrade grade) => Colors[(int)grade];
        public static string Name(ItemGrade grade) => Loc.Grade(grade);

        // minimum 이상의 등급 중에서 가중치에 따라 하나를 뽑는다. (보스는 영웅 이상)
        public static ItemGrade Roll(ItemGrade minimum = ItemGrade.Common)
        {
            float total = 0f;
            for (int i = (int)minimum; i < Weights.Length; i++) total += Weights[i];
            float pick = Random.value * total;
            for (int i = (int)minimum; i < Weights.Length; i++)
            {
                pick -= Weights[i];
                if (pick <= 0f) return (ItemGrade)i;
            }
            return ItemGrade.Legendary;
        }

        // 정수 능력치는 배율을 곱한 뒤 올림 → 희귀 등급부터 체감되도록
        // 정수 능력치(공격력·체력)는 강화 2단계마다 +1 (곱하기만 하면 반올림 때문에 안 오르는 구간이 생김)
        public static int Scale(int value, ItemGrade grade, int level = 0) =>
            value == 0 ? 0 : Mathf.CeilToInt(value * Multiplier(grade) - 0.001f) + level / 2;

        public static float Scale(float value, ItemGrade grade, int level = 0) => value * Multiplier(grade) * Economy.LevelMultiplier(level);
    }
}

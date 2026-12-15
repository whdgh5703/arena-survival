namespace ArenaSurvival
{
    // 장착한 장비와 세트 효과로 얻는 능력치 합계
    public struct EquipmentBonus
    {
        public int damage;
        public float fireRatePercent;
        public float moveSpeedPercent;
        public int maxHealth;
        public int bulletCount;
        // 흡혈 비율 (6세트 효과)
        public float lifesteal;
    }
}

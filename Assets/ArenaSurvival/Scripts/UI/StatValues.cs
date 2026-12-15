namespace ArenaSurvival
{
    // 능력치 9가지를 한 번에 넘기기 위한 묶음 (HUD·가방·로비 능력치 패널에서 사용)
    public struct StatValues
    {
        public int maxHealth;
        public int damage;
        public float fireRate;
        public float moveSpeed;
        public int bulletCount;
        public int pierce;
        public float critChance;
        public float dashCooldown;
        public float lifesteal;
    }
}

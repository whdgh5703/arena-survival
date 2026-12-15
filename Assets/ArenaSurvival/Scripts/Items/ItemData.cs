using UnityEngine;

namespace ArenaSurvival
{
    // 장비 한 종류의 기본 정보(일반 등급 기준). 등급 배율은 ItemInstance에서 곱한다.
    [CreateAssetMenu(menuName = "Arena Survival/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        [SerializeField] string displayName = "Item";
        [SerializeField] string shortName = "ITEM";
        [SerializeField] EquipSlot slot;
        [SerializeField] ItemSet set;
        [SerializeField] Sprite icon;
        [Header("Stats (Common)")]
        [SerializeField] int damage;
        [SerializeField] float fireRatePercent;
        [SerializeField] float moveSpeedPercent;
        [SerializeField] int maxHealth;

        // 저장 파일에는 에셋 이름을 ID로 기록한다.
        public string Id => name;
        public string DisplayName => displayName;
        public string ShortName => shortName;
        public EquipSlot Slot => slot;
        public ItemSet Set => set;
        public Sprite Icon => icon;
        public int Damage => damage;
        public float FireRatePercent => fireRatePercent;
        public float MoveSpeedPercent => moveSpeedPercent;
        public int MaxHealth => maxHealth;
    }
}

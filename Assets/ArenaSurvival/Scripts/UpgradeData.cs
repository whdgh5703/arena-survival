using UnityEngine;

namespace ArenaSurvival
{
    public enum UpgradeType { Damage, FireRate, MoveSpeed, MaxHealth, Multishot, Pierce, DashCooldown, CritChance }

    // 업그레이드 한 종류의 정보. Assets/ArenaSurvival/Upgrades 에 에셋으로 저장한다.
    [CreateAssetMenu(menuName = "Arena Survival/Upgrade", fileName = "Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        [SerializeField] string displayName = "Upgrade";
        [SerializeField, TextArea] string description = "";
        [SerializeField] UpgradeType type;
        // Damage·MaxHealth·Multishot·Pierce·CritChance: 더하는 값 / FireRate·MoveSpeed·DashCooldown: 곱하는 배율
        [SerializeField] float amount = 1f;
        [SerializeField] Color color = Color.white;
        [SerializeField] Sprite icon;

        public string DisplayName => displayName;
        public string Description => description;
        public UpgradeType Type => type;
        public float Amount => amount;
        public Color Color => color;
        public Sprite Icon => icon;
    }
}

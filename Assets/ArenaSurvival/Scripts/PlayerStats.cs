using System;
using UnityEngine;

namespace ArenaSurvival
{
    // 플레이어 능력치를 한곳에서 관리한다.
    // 최종 능력치 = 기본 능력치(Inspector) + 장비·세트 효과 + 이번 판 업그레이드
    public class PlayerStats : MonoBehaviour
    {
        [SerializeField] int baseMaxHealth = 5;
        [SerializeField] float baseMoveSpeed = 5f;
        [SerializeField] int baseDamage = 1;
        [SerializeField] float baseFireInterval = 0.18f;
        [SerializeField] float bulletSpeed = 14f;
        [SerializeField] float minFireInterval = 0.05f;
        [SerializeField] float baseDashCooldown = 1.2f;
        [SerializeField, Range(0f, 1f)] float baseCritChance = 0.05f;

        public int MaxHealth { get; private set; }
        public float MoveSpeed { get; private set; }
        public int Damage { get; private set; }
        public float FireInterval { get; private set; }
        public float BulletSpeed => bulletSpeed;
        public int BulletCount { get; private set; }
        public int Pierce { get; private set; }
        public float DashCooldown { get; private set; }
        // 치명타: 피해 2배
        public float CritChance { get; private set; }
        // 흡혈 (6세트 효과): 적에게 준 피해의 이 비율만큼 체력이 차오른다. (모인 양이 1이 될 때마다 체력 +1)
        public float Lifesteal { get; private set; }
        public event Action Changed;

        // 이번 판에 고른 업그레이드 (전투 중 장비를 바꾸면 장비 효과를 다시 계산한 뒤 이 순서대로 다시 더한다)
        readonly System.Collections.Generic.List<UpgradeData> applied = new System.Collections.Generic.List<UpgradeData>();

        void Awake() => ResetStats(new EquipmentBonus());

        // 새 판을 시작할 때: 업그레이드는 지우고 장비 효과만 반영한다.
        public void ResetStats(EquipmentBonus bonus)
        {
            applied.Clear();
            SetEquipment(bonus);
            Changed?.Invoke();
        }

        // 전투 중 장비를 바꿀 때: 장비 효과만 새로 바꾸고, 이번 판 업그레이드는 그대로 유지한다.
        public void ChangeEquipment(EquipmentBonus bonus)
        {
            SetEquipment(bonus);
            foreach (var upgrade in applied) AddUpgrade(upgrade);
            Changed?.Invoke();
        }

        void SetEquipment(EquipmentBonus bonus)
        {
            MaxHealth = baseMaxHealth + bonus.maxHealth;
            MoveSpeed = baseMoveSpeed * (1f + bonus.moveSpeedPercent / 100f);
            Damage = baseDamage + bonus.damage;
            FireInterval = Mathf.Max(minFireInterval, baseFireInterval / (1f + bonus.fireRatePercent / 100f));
            BulletCount = 1 + bonus.bulletCount;
            Pierce = 0;
            DashCooldown = baseDashCooldown;
            CritChance = baseCritChance;
            Lifesteal = bonus.lifesteal;
        }

        public void Apply(UpgradeData upgrade)
        {
            applied.Add(upgrade);
            AddUpgrade(upgrade);
            Changed?.Invoke();
        }

        void AddUpgrade(UpgradeData upgrade)
        {
            switch (upgrade.Type)
            {
                case UpgradeType.Damage: Damage += Mathf.RoundToInt(upgrade.Amount); break;
                case UpgradeType.FireRate: FireInterval = Mathf.Max(minFireInterval, FireInterval * upgrade.Amount); break;
                case UpgradeType.MoveSpeed: MoveSpeed *= upgrade.Amount; break;
                case UpgradeType.MaxHealth: MaxHealth += Mathf.RoundToInt(upgrade.Amount); break;
                case UpgradeType.Multishot: BulletCount += Mathf.RoundToInt(upgrade.Amount); break;
                case UpgradeType.Pierce: Pierce += Mathf.RoundToInt(upgrade.Amount); break;
                case UpgradeType.DashCooldown: DashCooldown = Mathf.Max(0.3f, DashCooldown * upgrade.Amount); break;
                case UpgradeType.CritChance: CritChance = Mathf.Min(1f, CritChance + upgrade.Amount); break;
            }
        }

        public string Summary() =>
            Loc.Format("stats.summary", MaxHealth, Damage, 1f / FireInterval, MoveSpeed, BulletCount, Pierce, CritChance * 100f, DashCooldown);

        // 능력치 패널(아이콘 + 숫자)에 넘겨줄 현재 값
        public StatValues Values() => new StatValues
        {
            maxHealth = MaxHealth, damage = Damage, fireRate = 1f / FireInterval, moveSpeed = MoveSpeed,
            bulletCount = BulletCount, pierce = Pierce, critChance = CritChance, dashCooldown = DashCooldown, lifesteal = Lifesteal,
        };

        // 로비에서 장비를 바꿀 때 미리보기용 (실제 값은 바꾸지 않음): 업그레이드 없이 장비만 반영한 값
        public StatValues PreviewValues(EquipmentBonus bonus) => new StatValues
        {
            maxHealth = baseMaxHealth + bonus.maxHealth,
            damage = baseDamage + bonus.damage,
            fireRate = 1f / Mathf.Max(minFireInterval, baseFireInterval / (1f + bonus.fireRatePercent / 100f)),
            moveSpeed = baseMoveSpeed * (1f + bonus.moveSpeedPercent / 100f),
            bulletCount = 1 + bonus.bulletCount,
            pierce = 0,
            critChance = baseCritChance,
            dashCooldown = baseDashCooldown,
            lifesteal = bonus.lifesteal,
        };

        public string Preview(EquipmentBonus bonus)
        {
            var v = PreviewValues(bonus);
            return Loc.Format("stats.summary", v.maxHealth, v.damage, v.fireRate, v.moveSpeed, v.bulletCount, v.pierce, v.critChance * 100f, v.dashCooldown);
        }

        // 업그레이드 카드에 "지금 → 고른 뒤" 를 보여주기 위한 계산 (실제 값은 바꾸지 않음)
        public string UpgradePreview(UpgradeData upgrade)
        {
            float a = upgrade.Amount;
            switch (upgrade.Type)
            {
                case UpgradeType.Damage: return Arrow(Damage, Damage + Mathf.RoundToInt(a), "0", "");
                case UpgradeType.FireRate: return Arrow(1f / FireInterval, 1f / Mathf.Max(minFireInterval, FireInterval * a), "0.0", Loc.Get("unit.perSec"));
                case UpgradeType.MoveSpeed: return Arrow(MoveSpeed, MoveSpeed * a, "0.0", "");
                case UpgradeType.MaxHealth: return Arrow(MaxHealth, MaxHealth + Mathf.RoundToInt(a), "0", "");
                case UpgradeType.Multishot: return Arrow(BulletCount, BulletCount + Mathf.RoundToInt(a), "0", "");
                case UpgradeType.Pierce: return Arrow(Pierce, Pierce + Mathf.RoundToInt(a), "0", "");
                case UpgradeType.DashCooldown: return Arrow(DashCooldown, Mathf.Max(0.3f, DashCooldown * a), "0.0", Loc.Get("unit.sec"));
                case UpgradeType.CritChance: return Arrow(CritChance * 100f, Mathf.Min(1f, CritChance + a) * 100f, "0", "%");
            }
            return "";
        }

        static string Arrow(float now, float next, string format, string unit) =>
            $"{now.ToString(format)}{unit}  <color=#6BFF8A>→  {next.ToString(format)}{unit}</color>";
    }
}

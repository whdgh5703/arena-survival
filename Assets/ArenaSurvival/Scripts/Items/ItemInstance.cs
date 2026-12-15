using System;
using System.Collections.Generic;

namespace ArenaSurvival
{
    // 실제로 얻은 장비 한 개 = 장비 종류(ID) + 등급. JSON으로 저장된다.
    [Serializable]
    public class ItemInstance
    {
        public string id;
        public ItemGrade grade;
        // 강화 단계 (0~10). 단계마다 능력치 +12%
        public int level;
        [NonSerialized] public ItemData data;

        public ItemInstance() { }

        public ItemInstance(ItemData data, ItemGrade grade)
        {
            this.data = data;
            id = data.Id;
            this.grade = grade;
        }

        public bool IsValid => data != null;
        public int Damage => Grades.Scale(data.Damage, grade, level);
        public float FireRatePercent => Grades.Scale(data.FireRatePercent, grade, level);
        public float MoveSpeedPercent => Grades.Scale(data.MoveSpeedPercent, grade, level);
        public int MaxHealth => Grades.Scale(data.MaxHealth, grade, level);
        public string DisplayName => (level > 0 ? $"+{level} " : "") + Loc.Item(data);

        public List<string> StatLines()
        {
            var lines = new List<string>();
            if (Damage != 0) lines.Add(Loc.Format("stat.damage", Damage));
            if (FireRatePercent != 0) lines.Add(Loc.Format("stat.fireRate", FireRatePercent));
            if (MoveSpeedPercent != 0) lines.Add(Loc.Format("stat.moveSpeed", MoveSpeedPercent));
            if (MaxHealth != 0) lines.Add(Loc.Format("stat.maxHealth", MaxHealth));
            return lines;
        }
    }
}

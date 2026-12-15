using TMPro;
using UnityEngine;

namespace ArenaSurvival
{
    // 아이콘 + 이름 + 값 칸 9개로 능력치를 보여준다. (체력·공격·연사·이동·탄·관통·치명타·대시·흡혈)
    public class StatsPanel : MonoBehaviour
    {
        public const int Count = 9;
        static readonly string[] Keys = { "panel.hp", "panel.damage", "panel.rate", "panel.speed", "panel.shots", "panel.pierce", "panel.crit", "panel.dash", "panel.lifesteal" };

        [SerializeField] TMP_Text[] values;
        [SerializeField] TMP_Text[] names;
        [SerializeField] TMP_Text caption;

        StatValues last;
        string lastCaption = "";

        void OnEnable() => Loc.Changed += Redraw;
        void OnDisable() => Loc.Changed -= Redraw;

        public void Show(StatValues stats, string captionKey = "")
        {
            last = stats;
            lastCaption = captionKey;
            Redraw();
        }

        void Redraw()
        {
            var s = last;
            string[] text =
            {
                s.maxHealth.ToString(),
                s.damage.ToString(),
                s.fireRate.ToString("0.0") + Loc.Get("unit.perSec"),
                s.moveSpeed.ToString("0.0"),
                s.bulletCount.ToString(),
                s.pierce.ToString(),
                (s.critChance * 100f).ToString("0") + "%",
                s.dashCooldown.ToString("0.0") + Loc.Get("unit.sec"),
                (s.lifesteal * 100f).ToString("0") + "%",
            };
            for (int i = 0; i < values.Length && i < Count; i++)
            {
                // 이름 칸이 따로 없으면(HUD 한 줄) 값 앞에 이름을 흐리게 붙인다.
                bool hasName = names != null && i < names.Length && names[i];
                if (hasName) names[i].text = Loc.Get(Keys[i]);
                values[i].text = hasName ? text[i] : $"<color=#9AA6BF>{Loc.Get(Keys[i])}</color> {text[i]}";
                // 치명타 칸은 노란색으로 눈에 띄게
                if (i == 6) values[i].color = new Color(1f, 0.85f, 0.35f);
                // 흡혈 칸은 붉은색 (0%일 때는 흐리게)
                if (i == 8) values[i].color = s.lifesteal > 0f ? new Color(1f, 0.45f, 0.5f) : new Color(0.6f, 0.65f, 0.75f);
            }
            if (caption) caption.text = lastCaption == "" ? "" : Loc.Get(lastCaption);
        }
    }
}

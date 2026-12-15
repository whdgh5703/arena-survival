using UnityEngine;

namespace ArenaSurvival
{
    // 필드에 떨어진 장비. 등급 색으로 빛나고, 플레이어가 닿으면 자동으로 줍는다. (직접 버린 장비는 줍지 않음)
    public class DroppedItem : MonoBehaviour
    {
        [SerializeField] SpriteRenderer icon;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] SpriteRenderer pillar;
        [SerializeField] float lifetime = 15f;
        [SerializeField] float playerDropLifetime = 30f;
        LootManager loot;
        float despawnTime;
        float seed;
        Vector3 iconBase;
        // 플레이어가 가방에서 직접 버린 장비: 다시 주워지지 않는다. (자석·웨이브 끝 흡수도 받지 않음)
        bool discarded;

        public ItemInstance Item { get; private set; }
        public bool Discarded => discarded;

        public void Init(ItemInstance item, LootManager loot, bool droppedByPlayer)
        {
            Item = item;
            this.loot = loot;
            discarded = droppedByPlayer;
            despawnTime = Time.time + (droppedByPlayer ? playerDropLifetime : lifetime);
            seed = Random.value * 10f;
            iconBase = icon.transform.localPosition;
            var color = Grades.Color(item.grade);
            // 장비 그림을 그대로 보여주고, 뒤의 빛은 등급 색
            if (item.data.Icon)
            {
                icon.sprite = item.data.Icon;
                icon.color = Color.white;
            }
            else icon.color = color;
            // 버린 장비는 주울 수 없다는 것을 알 수 있게 흐리게 보인다.
            if (discarded) icon.color = new Color(icon.color.r, icon.color.g, icon.color.b, 0.45f);
            glow.color = new Color(color.r, color.g, color.b, discarded ? 0.12f : 0.35f);
            pillar.color = new Color(color.r, color.g, color.b, 0.25f);
            // 전설은 빛기둥까지 세운다.
            pillar.enabled = item.grade == ItemGrade.Legendary;
        }

        void Update()
        {
            // 자석: 가까이 있으면 플레이어 쪽으로 끌려간다. (버린 장비는 제외)
            if (!discarded && loot.CanAttract)
            {
                Vector2 toPlayer = loot.PlayerPosition - (Vector2)transform.position;
                if (toPlayer.magnitude < loot.MagnetRadius)
                    transform.position += (Vector3)(toPlayer.normalized * (loot.Vacuuming ? 18f : 7f) * Time.deltaTime);
            }

            float t = Time.time + seed;
            icon.transform.localPosition = iconBase + Vector3.up * Mathf.Sin(t * 3f) * 0.08f;
            float pulse = 1f + Mathf.Sin(t * 4f) * 0.15f * (1 + (int)Item.grade * 0.5f);
            glow.transform.localScale = Vector3.one * (0.9f + 0.25f * (int)Item.grade) * pulse;

            float left = despawnTime - Time.time;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            // 사라지기 3초 전부터 깜빡인다.
            bool visible = left > 3f || Mathf.Repeat(Time.time * 6f, 1f) < 0.6f;
            icon.enabled = glow.enabled = visible;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (discarded || !other.GetComponent<PlayerController>()) return;
            loot.TryPickup(this);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    // 적이 죽을 때 장비를 떨어뜨리고, 플레이어가 주울 때 가방 상태를 확인한다.
    public class LootManager : MonoBehaviour
    {
        [SerializeField] DroppedItem prefab;
        [SerializeField] HealthOrb healthOrbPrefab;
        [SerializeField] Coin coinPrefab;
        [SerializeField, Range(0f, 1f)] float healthOrbChance = 0.04f;
        [SerializeField] InventoryManager inventory;
        [SerializeField] PickupFeed feed;
        [SerializeField] GameManager game;
        [SerializeField] Transform root;
        [SerializeField] Transform player;
        [SerializeField] float magnetRadius = 2.2f;
        float nextFullMessage;
        float vacuumUntil;

        public event Action<ItemInstance> ItemPicked;
        // 이번 판에 모은 골드
        public int RunGold { get; set; }
        // 스테이지 골드 배율
        public float GoldMultiplier { get; set; } = 1f;
        float nextCoinSound;
        public int FieldCount => root.GetComponentsInChildren<DroppedItem>().Length;
        public Vector2 PlayerPosition => player.position;
        public float MagnetRadius => Vacuuming ? 100f : magnetRadius;
        // 웨이브 클리어 직후 잠깐 동안은 필드의 모든 장비를 끌어온다.
        public bool Vacuuming => Time.time < vacuumUntil;
        // 전투 중이고 가방에 자리가 있을 때만 장비가 플레이어 쪽으로 끌려온다.
        public bool CanAttract => game.Playing && !inventory.IsFull;
        public bool CanAttractOrb => game.Playing;

        public void RollDrop(EnemyBase enemy)
        {
            // 골드: 몬스터마다 정해진 양 × 스테이지 배율. 큰 금액은 동전 여러 개로 나눈다.
            int gold = Mathf.Max(1, Mathf.RoundToInt(enemy.Gold * GoldMultiplier));
            while (gold > 0)
            {
                int value = Mathf.Min(gold, 5);
                gold -= value;
                PoolManager.Get(coinPrefab, enemy.transform.position, Quaternion.identity).Init(value, this);
            }
            // 회복 구슬은 장비와 따로 굴린다. 보스는 3개를 떨어뜨린다.
            int orbs = enemy.IsBoss ? 3 : (UnityEngine.Random.value < healthOrbChance ? 1 : 0);
            for (int i = 0; i < orbs; i++)
            {
                var offset = UnityEngine.Random.insideUnitCircle * (enemy.IsBoss ? 1.2f : 0f);
                Instantiate(healthOrbPrefab, (Vector2)enemy.transform.position + offset, Quaternion.identity, root).Init(this);
            }
            if (UnityEngine.Random.value > enemy.DropChance) return;
            // 보스는 반드시 영웅 이상을 떨어뜨린다.
            var grade = Grades.Roll(enemy.IsBoss ? ItemGrade.Epic : ItemGrade.Common);
            Spawn(new ItemInstance(inventory.Database.RandomItem(), grade), enemy.transform.position, false);
        }

        public DroppedItem Spawn(ItemInstance item, Vector2 position, bool droppedByPlayer)
        {
            var dropped = Instantiate(prefab, position, Quaternion.identity, root);
            dropped.Init(item, this, droppedByPlayer);
            return dropped;
        }

        public void TryPickup(DroppedItem dropped)
        {
            if (!game.Playing) return;
            if (inventory.TryAdd(dropped.Item))
            {
                feed.ShowPickup(dropped.Item);
                ItemPicked?.Invoke(dropped.Item);
                Destroy(dropped.gameObject);
                return;
            }
            // 가방이 가득 차면 줍지 않고, 안내 문구는 2초에 한 번만 띄운다.
            if (Time.unscaledTime < nextFullMessage) return;
            nextFullMessage = Time.unscaledTime + 2f;
            feed.ShowMessage(Loc.Get("feed.bagFull"), new Color(1f, 0.45f, 0.4f));
            SoundManager.Play(Sfx.Drop, 0.6f);
        }

        public bool CollectCoin(Coin coin)
        {
            if (!game.Playing) return false;
            RunGold += coin.Value;
            Wallet.Add(coin.Value, false);
            if (Time.unscaledTime >= nextCoinSound)
            {
                nextCoinSound = Time.unscaledTime + 0.06f;
                SoundManager.Play(Sfx.Coin, 0.35f);
            }
            return true;
        }

        public bool TryHeal(PlayerController player)
        {
            if (!game.Playing) return false;
            player.Health.Heal(1);
            feed.ShowMessage(Loc.Get("feed.heal"), new Color(0.45f, 1f, 0.55f));
            SoundManager.Play(Sfx.Pickup, 0.8f);
            Effects.Puff(player.transform.position, new Color(0.45f, 1f, 0.55f), 1.6f);
            return true;
        }

        public void Vacuum() => vacuumUntil = Time.time + 1.5f;

        public void Clear()
        {
            foreach (var coin in FindObjectsByType<Coin>()) PoolManager.Release(coin);
            var children = new List<GameObject>();
            foreach (Transform child in root) children.Add(child.gameObject);
            foreach (var child in children) Destroy(child);
        }
    }
}

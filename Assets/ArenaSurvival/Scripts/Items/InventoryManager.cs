using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    // 가방(기본 20칸, 상점에서 최대 40칸까지 확장)과 장착 장비(6부위)를 관리하고, 바뀔 때마다 저장한다.
    public class InventoryManager : MonoBehaviour
    {
        public static readonly int SlotCount = Enum.GetValues(typeof(EquipSlot)).Length;

        [SerializeField] ItemDatabase database;
        readonly List<ItemInstance> bag = new List<ItemInstance>();
        ItemInstance[] equipped;

        public IReadOnlyList<ItemInstance> Bag => bag;
        public int Capacity => Economy.BaseBag + Economy.BagStep * SaveSystem.Data.bagExpansions;
        public bool IsFull => bag.Count >= Capacity;
        public ItemDatabase Database => database;
        public event Action Changed;

        void Awake() => LoadFromSave();

        public void LoadFromSave()
        {
            bag.Clear();
            equipped = new ItemInstance[SlotCount];
            var save = SaveSystem.Data;
            foreach (var item in save.bag)
                if (database.Resolve(item) && bag.Count < Capacity) bag.Add(item);
            for (int i = 0; i < save.equipped.Count && i < SlotCount; i++)
            {
                var item = save.equipped[i];
                if (database.Resolve(item) && (int)item.data.Slot == i) equipped[i] = item;
            }
            Changed?.Invoke();
        }

        public ItemInstance GetEquipped(EquipSlot slot) => equipped[(int)slot];

        public bool TryAdd(ItemInstance item)
        {
            if (IsFull) return false;
            bag.Add(item);
            Commit();
            return true;
        }

        // 가방에서 꺼낸다. (전투 중 버리기 → 바닥에 떨어뜨릴 때 사용)
        public ItemInstance TakeFromBag(int index)
        {
            if (index < 0 || index >= bag.Count) return null;
            var item = bag[index];
            bag.RemoveAt(index);
            Commit();
            return item;
        }

        public void Delete(int index) => TakeFromBag(index);

        // 로비에서 판매: 가방에서 빼고 골드를 받는다.
        public int Sell(int index)
        {
            if (index < 0 || index >= bag.Count) return 0;
            int price = Economy.SellPrice(bag[index]);
            bag.RemoveAt(index);
            Wallet.Add(price, false);
            Commit();
            return price;
        }

        // 여러 개 판매: 뒤쪽 칸부터 지워야 앞 칸 번호가 밀리지 않는다. 저장은 한 번만 한다.
        public int SellMany(IEnumerable<int> indices)
        {
            var sorted = new List<int>(indices);
            sorted.Sort((a, b) => b.CompareTo(a));
            int total = 0, last = -1;
            foreach (int index in sorted)
            {
                if (index == last || index < 0 || index >= bag.Count) continue;
                total += Economy.SellPrice(bag[index]);
                bag.RemoveAt(index);
                last = index;
            }
            if (last < 0) return 0;
            Wallet.Add(total, false);
            Commit();
            return total;
        }

        // 합성: 같은 등급 장비 3개 → 한 등급 위 장비 1개.
        // 셋이 같은 부위면 그 부위, 같은 세트면 그 세트로 나온다. 강화 단계는 셋 중 가장 높은 값을 이어받는다.
        public const int SynthesisCount = 3;

        public bool CanSynthesize(ICollection<int> indices)
        {
            if (indices.Count != SynthesisCount) return false;
            ItemGrade? grade = null;
            foreach (int index in indices)
            {
                if (index < 0 || index >= bag.Count) return false;
                if (grade == null) grade = bag[index].grade;
                else if (bag[index].grade != grade) return false;
            }
            return grade < ItemGrade.Legendary;
        }

        public ItemInstance Synthesize(ICollection<int> indices)
        {
            if (!CanSynthesize(indices)) return null;
            var parts = new List<ItemInstance>();
            foreach (int index in indices) parts.Add(bag[index]);
            bool sameSlot = parts.TrueForAll(p => p.data.Slot == parts[0].data.Slot);
            bool sameSet = parts.TrueForAll(p => p.data.Set == parts[0].data.Set);
            var candidates = new List<ItemData>();
            foreach (var data in database.Items)
                if ((!sameSlot || data.Slot == parts[0].data.Slot) && (!sameSet || data.Set == parts[0].data.Set))
                    candidates.Add(data);
            if (candidates.Count == 0) candidates.AddRange(database.Items);
            var result = new ItemInstance(candidates[UnityEngine.Random.Range(0, candidates.Count)], parts[0].grade + 1);
            foreach (var p in parts) result.level = Mathf.Max(result.level, p.level);
            var sorted = new List<int>(indices);
            sorted.Sort((a, b) => b.CompareTo(a));
            foreach (int index in sorted) bag.RemoveAt(index);
            bag.Add(result);
            Commit();
            return result;
        }

        // 강화: 골드를 내고 단계를 1 올린다. (최대 +10)
        public bool Enhance(ItemInstance item)
        {
            if (item == null || item.level >= Economy.MaxLevel) return false;
            if (!Wallet.TrySpend(Economy.EnhanceCost(item))) return false;
            item.level++;
            Commit();
            return true;
        }

        // 가방의 장비를 장착한다. 같은 부위에 있던 장비는 가방으로 돌아간다.
        public void Equip(int bagIndex)
        {
            if (bagIndex < 0 || bagIndex >= bag.Count) return;
            var item = bag[bagIndex];
            int slot = (int)item.data.Slot;
            var previous = equipped[slot];
            equipped[slot] = item;
            if (previous != null) bag[bagIndex] = previous;
            else bag.RemoveAt(bagIndex);
            Commit();
        }

        // 장착 해제: 가방이 가득 차 있으면 실패한다.
        public bool Unequip(EquipSlot slot)
        {
            var item = equipped[(int)slot];
            if (item == null || IsFull) return false;
            equipped[(int)slot] = null;
            bag.Add(item);
            Commit();
            return true;
        }

        // 정렬: 등급 높은 순 → 강화 높은 순 → 부위 순 → 세트 순
        public void SortBag()
        {
            bag.Sort((a, b) =>
            {
                int byGrade = b.grade.CompareTo(a.grade);
                if (byGrade != 0) return byGrade;
                int byLevel = b.level.CompareTo(a.level);
                if (byLevel != 0) return byLevel;
                int bySlot = a.data.Slot.CompareTo(b.data.Slot);
                return bySlot != 0 ? bySlot : a.data.Set.CompareTo(b.data.Set);
            });
            Commit();
        }

        public int CountSet(ItemSet set)
        {
            int count = 0;
            foreach (var item in equipped)
                if (item != null && item.data.Set == set) count++;
            return count;
        }

        // 장착 장비 능력치 + 세트 효과
        public EquipmentBonus GetBonus()
        {
            var bonus = new EquipmentBonus();
            foreach (var item in equipped)
            {
                if (item == null) continue;
                bonus.damage += item.Damage;
                bonus.fireRatePercent += item.FireRatePercent;
                bonus.moveSpeedPercent += item.MoveSpeedPercent;
                bonus.maxHealth += item.MaxHealth;
            }
            AddSetBonus(ItemSet.Hunter, CountSet(ItemSet.Hunter), ref bonus);
            AddSetBonus(ItemSet.Guardian, CountSet(ItemSet.Guardian), ref bonus);
            return bonus;
        }

        // 6세트를 모두 맞추면 받는 흡혈 (준 피해의 5%만큼 회복)
        public const float SetLifesteal = 0.05f;

        // 세트 효과 (장착 수 count 에 따라)
        public static void AddSetBonus(ItemSet set, int count, ref EquipmentBonus bonus)
        {
            if (set == ItemSet.Hunter)
            {
                if (count >= 3) bonus.fireRatePercent += 15f;
                if (count >= 6) { bonus.bulletCount += 1; bonus.lifesteal += SetLifesteal; }
            }
            else if (set == ItemSet.Guardian)
            {
                if (count >= 3) bonus.maxHealth += 2;
                if (count >= 6) { bonus.maxHealth += 3; bonus.damage += 1; bonus.lifesteal += SetLifesteal; }
            }
        }

        public static string SetDescription(ItemSet set) => Loc.Get("set.desc." + set);

        public string SetSummary()
        {
            int hunter = CountSet(ItemSet.Hunter);
            int guardian = CountSet(ItemSet.Guardian);
            return SetLine(ItemSet.Hunter, hunter) + "\n" + SetLine(ItemSet.Guardian, guardian);
        }

        static string SetLine(ItemSet set, int count)
        {
            return Loc.Format("inv.setSummary", Loc.Set(set), count, count >= 3 ? "ON" : "--", count >= 6 ? "ON" : "--", SetDescription(set));
        }

        void Commit()
        {
            var save = SaveSystem.Data;
            save.bag = new List<ItemInstance>(bag);
            save.equipped = new List<ItemInstance>();
            foreach (var item in equipped) save.equipped.Add(item ?? new ItemInstance());
            SaveSystem.Save();
            Changed?.Invoke();
        }

        // 가방 확장처럼 크기만 바뀌었을 때 화면을 다시 그리게 한다.
        public void NotifyChanged() => Changed?.Invoke();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    // 상점: 진열 장비 4개(판이 끝날 때마다 바뀜, 골드로 새로 고침), 구매, 가방 확장.
    // 강화·판매는 로비의 장비 화면에서 InventoryManager를 통해 한다.
    public class ShopManager : MonoBehaviour
    {
        public const int OfferCount = 4;
        [SerializeField] InventoryManager inventory;

        public event Action Changed;
        public IReadOnlyList<ItemInstance> Offers => SaveSystem.Data.shopOffers;
        public InventoryManager Inventory => inventory;

        void Start()
        {
            // 저장된 진열을 불러온다. 팔린 자리(빈 id)는 그대로 두고, 깨진 데이터가 있으면 새로 뽑는다.
            var offers = SaveSystem.Data.shopOffers;
            bool broken = offers.Count != OfferCount;
            foreach (var offer in offers)
                if (offer != null && !string.IsNullOrEmpty(offer.id) && !inventory.Database.Resolve(offer)) broken = true;
            if (broken) Restock(false);
        }

        // 진열 장비를 새로 뽑는다. 상점 진열은 일반 등급이 덜 나오고 영웅·전설이 조금 더 나온다.
        public void Restock(bool notify = true)
        {
            var offers = SaveSystem.Data.shopOffers;
            offers.Clear();
            for (int i = 0; i < OfferCount; i++)
            {
                var grade = Grades.Roll();
                if (grade == ItemGrade.Common && UnityEngine.Random.value < 0.5f) grade = ItemGrade.Rare;
                offers.Add(new ItemInstance(inventory.Database.RandomItem(), grade));
            }
            SaveSystem.Save();
            if (notify) Changed?.Invoke();
        }

        public bool CanBuy(int index) =>
            index >= 0 && index < Offers.Count && Offers[index] != null && !string.IsNullOrEmpty(Offers[index].id)
            && Wallet.Gold >= Economy.BuyPrice(Offers[index].grade) && !inventory.IsFull;

        public bool Buy(int index)
        {
            if (!CanBuy(index)) return false;
            var item = Offers[index];
            if (!Wallet.TrySpend(Economy.BuyPrice(item.grade))) return false;
            SaveSystem.Data.shopOffers[index] = new ItemInstance();   // 팔린 자리는 비워 둔다.
            inventory.TryAdd(item);
            SoundManager.Play(item.grade >= ItemGrade.Epic ? Sfx.PickupEpic : Sfx.Pickup);
            Changed?.Invoke();
            return true;
        }

        public bool Reroll()
        {
            if (!Wallet.TrySpend(Economy.RerollCost)) return false;
            Restock();
            SoundManager.Play(Sfx.Select);
            return true;
        }

        public int NextBagCost => Economy.BagExpandCost(SaveSystem.Data.bagExpansions);

        public bool ExpandBag()
        {
            int cost = NextBagCost;
            if (cost < 0 || !Wallet.TrySpend(cost)) return false;
            SaveSystem.Data.bagExpansions++;
            SaveSystem.Save();
            inventory.NotifyChanged();
            SoundManager.Play(Sfx.PickupEpic);
            Changed?.Invoke();
            return true;
        }
    }
}

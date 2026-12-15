using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaSurvival
{
    // 상점 화면: 진열 장비 4개 구매, 진열 새로 고침, 가방 확장
    public class ShopPanel : MonoBehaviour
    {
        [SerializeField] ShopManager shop;
        [SerializeField] TMP_Text goldText;
        [SerializeField] TMP_Text noticeText;
        [SerializeField] Image[] cardStripes;
        [SerializeField] TMP_Text[] cardNames;
        [SerializeField] Image[] cardIcons;
        [SerializeField] TMP_Text[] cardInfos;
        [SerializeField] Button[] buyButtons;
        [SerializeField] TMP_Text[] buyLabels;
        [SerializeField] TMP_Text rerollLabel;
        [SerializeField] Button expandButton;
        [SerializeField] TMP_Text expandLabel;
        [SerializeField] TMP_Text bagText;

        public void Open()
        {
            noticeText.text = "";
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close() => gameObject.SetActive(false);

        void OnEnable()
        {
            shop.Changed += Refresh;
            Wallet.Changed += Refresh;
            Loc.Changed += Refresh;
        }

        void OnDisable()
        {
            shop.Changed -= Refresh;
            Wallet.Changed -= Refresh;
            Loc.Changed -= Refresh;
        }

        public void Buy(int index)
        {
            var item = index < shop.Offers.Count ? shop.Offers[index] : null;
            if (shop.Buy(index)) noticeText.text = Loc.Format("shop.bought", item.DisplayName);
            else noticeText.text = Loc.Get(shop.Inventory.IsFull ? "shop.bagFull" : "inv.notEnoughGold");
        }

        public void Reroll()
        {
            noticeText.text = shop.Reroll() ? Loc.Get("shop.rerolled") : Loc.Get("inv.notEnoughGold");
        }

        public void Expand()
        {
            noticeText.text = shop.ExpandBag() ? Loc.Format("shop.expanded", shop.Inventory.Capacity) : Loc.Get("inv.notEnoughGold");
        }

        void Refresh()
        {
            if (!gameObject.activeSelf) return;
            goldText.text = Loc.Format("gold.have", Wallet.Gold);
            for (int i = 0; i < cardNames.Length; i++)
            {
                var item = i < shop.Offers.Count ? shop.Offers[i] : null;
                bool sold = item == null || item.data == null;
                if (sold)
                {
                    cardNames[i].text = Loc.Get("shop.sold");
                    cardNames[i].color = new Color(1f, 1f, 1f, 0.35f);
                    cardInfos[i].text = "";
                    cardStripes[i].color = new Color(0.3f, 0.3f, 0.35f);
                    cardIcons[i].enabled = false;
                    buyLabels[i].text = "-";
                    buyButtons[i].interactable = false;
                    continue;
                }
                cardNames[i].text = item.DisplayName;
                cardNames[i].color = Grades.Color(item.grade);
                cardStripes[i].color = Grades.Color(item.grade);
                cardIcons[i].enabled = item.data.Icon;
                cardIcons[i].sprite = item.data.Icon;
                cardInfos[i].text = $"{Grades.Name(item.grade)} · {Loc.Slot(item.data.Slot)}\n{Loc.Format("set.full", Loc.Set(item.data.Set))}\n" +
                                    string.Join("\n", item.StatLines());
                buyLabels[i].text = Loc.Format("shop.buy", Economy.BuyPrice(item.grade));
                buyButtons[i].interactable = shop.CanBuy(i);
            }
            rerollLabel.text = Loc.Format("shop.reroll", Economy.RerollCost);
            int cost = shop.NextBagCost;
            expandLabel.text = cost < 0 ? Loc.Get("shop.bagMax") : Loc.Format("shop.expand", Economy.BagStep, cost);
            expandButton.interactable = cost >= 0 && Wallet.Gold >= cost;
            bagText.text = Loc.Format("inv.bag", shop.Inventory.Bag.Count, shop.Inventory.Capacity);
        }
    }
}

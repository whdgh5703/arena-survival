using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArenaSurvival
{
    // 가방·장비 칸 하나. 마우스를 올리면 정보를 보여주고, 클릭하면 선택한다.
    public class ItemCell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] InventoryView view;
        [SerializeField] Image background;
        [SerializeField] TMP_Text label;
        [SerializeField] Image icon;
        [SerializeField] Sprite emptyIcon;
        [SerializeField] TMP_Text levelBadge;
        [SerializeField] Image check;
        [SerializeField] Outline outline;
        [SerializeField] bool isEquipSlot;
        [SerializeField] int index;

        public bool IsEquipSlot => isEquipSlot;
        public int Index => index;
        public ItemInstance Item { get; private set; }

        public void Show(ItemInstance item, string emptyLabel, bool selected, bool marked = false)
        {
            Item = item;
            if (item == null)
            {
                background.color = new Color(0.13f, 0.15f, 0.21f);
                // 빈 장착 칸은 그 부위의 그림을 흐리게 보여준다.
                icon.enabled = emptyIcon;
                icon.sprite = emptyIcon;
                icon.color = new Color(0f, 0f, 0f, 0.45f);
                label.text = emptyLabel;
                label.color = new Color(1f, 1f, 1f, 0.3f);
                levelBadge.text = "";
            }
            else
            {
                var c = Grades.Color(item.grade);
                background.color = new Color(c.r * 0.38f + 0.05f, c.g * 0.38f + 0.05f, c.b * 0.38f + 0.07f);
                icon.enabled = item.data.Icon;
                icon.sprite = item.data.Icon;
                icon.color = Color.white;
                // 세트 이름은 줄이지 않고 그대로 보여준다.
                label.text = $"{Loc.ItemShort(item.data)}\n<size=82%>{Loc.Format("set.full", Loc.Set(item.data.Set))}</size>";
                label.color = c;
                levelBadge.text = item.level > 0 ? $"+{item.level}" : "";
            }
            // 여러 개 선택 중이면 초록 체크와 초록 테두리로 표시한다.
            check.enabled = marked && item != null;
            outline.enabled = selected || check.enabled;
            outline.effectColor = check.enabled ? new Color(0.45f, 1f, 0.4f) : Color.white;
        }

        public void OnPointerEnter(PointerEventData eventData) => view.Hover(this);
        public void OnPointerExit(PointerEventData eventData) => view.Hover(null);
        public void OnPointerClick(PointerEventData eventData) => view.Click(this);
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArenaSurvival
{
    // 로비(장착·해제·강화·판매·상점·스테이지 선택)와 전투 중 가방 창(TAB, 버리면 바닥에 떨어짐)에서 같이 쓰는 화면.
    // 가방은 한 페이지에 20칸씩 보여주고, 확장하면 페이지가 늘어난다.
    public class InventoryView : MonoBehaviour
    {
        public enum Mode { Lobby, Battle }
        const int PageSize = 20;

        [SerializeField] GameManager game;
        [SerializeField] InventoryManager inventory;
        [SerializeField] PlayerStats stats;
        [SerializeField] ShopPanel shopPanel;
        [SerializeField] ItemCell[] bagCells;
        [SerializeField] ItemCell[] equipCells;
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text subHeader;
        [SerializeField] TMP_Text goldText;
        [SerializeField] TMP_Text bagLabel;
        [SerializeField] TMP_Text pageLabel;
        [SerializeField] GameObject pageButtons;
        [SerializeField] TMP_Text detailName;
        [SerializeField] Image detailIcon;
        [SerializeField] Image detailGlow;
        [SerializeField] Image stageImage;
        [SerializeField] TMP_Text detailInfo;
        [SerializeField] StatsPanel statsPanel;
        [SerializeField] TMP_Text setText;
        [SerializeField] TMP_Text noticeText;
        [SerializeField] Button primaryButton;
        [SerializeField] TMP_Text primaryLabel;
        [SerializeField] Button enhanceButton;
        [SerializeField] TMP_Text enhanceLabel;
        [SerializeField] Button secondaryButton;
        [SerializeField] TMP_Text secondaryLabel;
        [SerializeField] GameObject lobbyButtons;
        [SerializeField] TMP_Text stageText;
        [SerializeField] GameObject battleHint;
        [SerializeField] GameObject confirmDialog;
        [SerializeField] TMP_Text confirmText;
        [SerializeField] Button multiButton;
        [SerializeField] Button synthButton;
        [SerializeField] TMP_Text synthLabel;
        [SerializeField] TMP_Text confirmYesLabel;
        [SerializeField] TMP_Text multiLabel;

        Mode mode;
        int page;
        int selectedBag = -1;
        int selectedEquip = -1;
        ItemCell hovered;
        // 여러 개 판매용으로 체크한 가방 칸 번호
        readonly HashSet<int> marked = new HashSet<int>();
        bool multi;
        bool confirmingMany;
        bool confirmingSynth;
        float? primaryHomeX;

        public Mode CurrentMode => mode;
        int PageCount => Mathf.Max(1, Mathf.CeilToInt(inventory.Capacity / (float)PageSize));

        public void Open(Mode newMode)
        {
            mode = newMode;
            page = 0;
            selectedBag = selectedEquip = -1;
            hovered = null;
            multi = false;
            marked.Clear();
            noticeText.text = "";
            confirmDialog.SetActive(false);
            shopPanel.Close();
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            confirmDialog.SetActive(false);
            shopPanel.Close();
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            inventory.Changed += Refresh;
            Loc.Changed += Refresh;
            Wallet.Changed += Refresh;
            game.StageSelected += Refresh;
        }

        void OnDisable()
        {
            inventory.Changed -= Refresh;
            Loc.Changed -= Refresh;
            Wallet.Changed -= Refresh;
            game.StageSelected -= Refresh;
        }

        public void Hover(ItemCell cell)
        {
            hovered = cell != null && cell.Item != null ? cell : null;
            RefreshDetail();
        }

        public void Click(ItemCell cell)
        {
            if (confirmDialog.activeSelf) return;
            noticeText.text = "";
            // Ctrl + 클릭(로비)은 바로 여러 개 선택으로 들어간다.
            bool ctrl = Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;
            if (ctrl && !cell.IsEquipSlot && cell.Item != null && !multi) SetMulti(true);
            if (multi)
            {
                if (!cell.IsEquipSlot && cell.Item != null)
                {
                    int index = page * PageSize + cell.Index;
                    if (!marked.Remove(index)) marked.Add(index);
                    SoundManager.Play(Sfx.Select, 0.5f);
                }
                Refresh();
                return;
            }
            if (cell.Item == null) selectedBag = selectedEquip = -1;
            else if (cell.IsEquipSlot)
            {
                selectedEquip = cell.Index;
                selectedBag = -1;
            }
            else
            {
                selectedBag = page * PageSize + cell.Index;
                selectedEquip = -1;
            }
            SoundManager.Play(Sfx.Select, 0.5f);
            Refresh();
        }

        public void PrevPage() { page = (page + PageCount - 1) % PageCount; Refresh(); }
        public void NextPage() { page = (page + 1) % PageCount; Refresh(); }

        // 여러 개 선택 켜기/끄기
        public void ToggleMulti()
        {
            if (confirmDialog.activeSelf) return;
            SetMulti(!multi);
            SoundManager.Play(Sfx.Select, 0.6f);
            Refresh();
        }

        void SetMulti(bool on)
        {
            multi = on;
            marked.Clear();
            noticeText.text = "";
            // 하나만 고르던 장비가 있으면 그대로 체크해서 넘겨준다.
            if (on && selectedBag >= 0) marked.Add(selectedBag);
            selectedBag = selectedEquip = -1;
        }

        // 합성: 여러 개 선택 중 같은 등급 3개를 고르면 확인 창 → 한 등급 위 장비 1개
        public void Synthesize()
        {
            if (mode != Mode.Lobby || confirmDialog.activeSelf) return;
            if (!multi)
            {
                SetMulti(true);
                noticeText.text = Loc.Get("inv.synthStart");
                SoundManager.Play(Sfx.Select, 0.6f);
                Refresh();
                return;
            }
            if (!inventory.CanSynthesize(marked))
            {
                noticeText.text = Loc.Get("inv.synthNeed");
                Refresh();
                return;
            }
            ItemInstance first = null;
            bool sameSlot = true;
            foreach (int index in marked)
            {
                var item = inventory.Bag[index];
                if (first == null) first = item;
                else if (item.data.Slot != first.data.Slot) sameSlot = false;
            }
            var next = first.grade + 1;
            confirmText.text = Loc.Format("inv.confirmSynth",
                ColorUtility.ToHtmlStringRGB(Grades.Color(first.grade)), Grades.Name(first.grade),
                ColorUtility.ToHtmlStringRGB(Grades.Color(next)), Grades.Name(next),
                Loc.Get(sameSlot ? "inv.synthSameSlot" : "inv.synthRandom"));
            confirmYesLabel.text = Loc.Get("inv.synth");
            confirmingSynth = true;
            confirmingMany = false;
            confirmDialog.SetActive(true);
        }

        int MarkedPrice()
        {
            int total = 0;
            foreach (int index in marked)
                if (index < inventory.Bag.Count) total += Economy.SellPrice(inventory.Bag[index]);
            return total;
        }

        // 장착/해제: 로비와 전투(가방 창) 모두 가능. 전투 중에는 바로 능력치에 반영된다.
        // (여러 개 선택 중에는 "일반 모두" 체크)
        public void Primary()
        {
            if (multi)
            {
                for (int i = 0; i < inventory.Bag.Count; i++)
                    if (inventory.Bag[i].grade == ItemGrade.Common) marked.Add(i);
                SoundManager.Play(Sfx.Select);
                Refresh();
                return;
            }
            if (selectedBag >= 0)
            {
                var slot = (int)inventory.Bag[selectedBag].data.Slot;
                inventory.Equip(selectedBag);
                selectedBag = -1;
                selectedEquip = slot;
            }
            else if (selectedEquip >= 0)
            {
                if (inventory.Unequip((EquipSlot)selectedEquip))
                {
                    selectedEquip = -1;
                    selectedBag = inventory.Bag.Count - 1;
                    page = selectedBag / PageSize;
                }
                else noticeText.text = Loc.Get("inv.bagFullNotice");
            }
            if (mode == Mode.Battle) game.ApplyEquipmentInBattle();
            SoundManager.Play(Sfx.Select);
            Refresh();
        }

        // 로비: 강화 (골드 사용)
        public void Enhance()
        {
            if (multi)
            {
                marked.Clear();
                Refresh();
                return;
            }
            var item = SelectedItem();
            if (mode != Mode.Lobby || item == null) return;
            if (inventory.Enhance(item))
            {
                SoundManager.Play(Sfx.PickupEpic);
                noticeText.text = Loc.Format("inv.enhanced", item.DisplayName);
            }
            else noticeText.text = Loc.Get(item.level >= Economy.MaxLevel ? "inv.maxLevel" : "inv.notEnoughGold");
            Refresh();
        }

        // 로비: 판매(확인 창) / 전투: 바닥에 버리기
        public void Secondary()
        {
            if (multi && mode == Mode.Battle)
            {
                // 전투 중 여러 개 버리기: 확인 없이 바로 바닥에 떨어뜨린다. (하나 버리기와 같음)
                int dropped = game.DropManyFromBag(marked);
                marked.Clear();
                noticeText.text = dropped > 0 ? Loc.Format("inv.droppedMany", dropped) : "";
                Refresh();
                return;
            }
            if (multi)
            {
                if (marked.Count == 0) return;
                int rare = 0;
                foreach (int index in marked)
                    if (index < inventory.Bag.Count && inventory.Bag[index].grade >= ItemGrade.Epic) rare++;
                confirmText.text = Loc.Format("inv.confirmSellMany", marked.Count, MarkedPrice(), rare > 0 ? Loc.Format("inv.rareWarning", rare) : "");
                confirmYesLabel.text = Loc.Get("inv.sell");
                confirmingSynth = false;
                confirmingMany = true;
                confirmDialog.SetActive(true);
                return;
            }
            if (selectedBag < 0) return;
            if (mode == Mode.Battle)
            {
                game.DropFromBag(selectedBag);
                selectedBag = -1;
                Refresh();
                return;
            }
            var item = inventory.Bag[selectedBag];
            confirmText.text = Loc.Format("inv.confirmSell", ColorUtility.ToHtmlStringRGB(Grades.Color(item.grade)), item.DisplayName, Economy.SellPrice(item));
            confirmingMany = false;
            confirmingSynth = false;
            confirmYesLabel.text = Loc.Get("inv.sell");
            confirmDialog.SetActive(true);
        }

        // 확인 창의 판매 버튼
        public void ConfirmDelete()
        {
            if (confirmingSynth)
            {
                confirmingSynth = false;
                confirmDialog.SetActive(false);
                var result = inventory.Synthesize(marked);
                if (result != null)
                {
                    noticeText.text = Loc.Format("inv.synthDone", ColorUtility.ToHtmlStringRGB(Grades.Color(result.grade)), result.DisplayName);
                    SoundManager.Play(result.grade >= ItemGrade.Epic ? Sfx.PickupLegendary : Sfx.PickupEpic);
                    // 결과 장비를 바로 골라서 상세 정보를 보여준다.
                    multi = false;
                    marked.Clear();
                    selectedBag = inventory.Bag.Count - 1;
                    page = selectedBag / PageSize;
                }
                Refresh();
                return;
            }
            if (confirmingMany)
            {
                int count = marked.Count;
                int price = inventory.SellMany(marked);
                noticeText.text = Loc.Format("inv.soldMany", count, price);
                SoundManager.Play(Sfx.Coin);
                marked.Clear();
                confirmingMany = false;
                confirmDialog.SetActive(false);
                Refresh();
                return;
            }
            if (selectedBag >= 0)
            {
                int price = inventory.Sell(selectedBag);
                noticeText.text = Loc.Format("inv.sold", price);
                SoundManager.Play(Sfx.Coin);
            }
            selectedBag = -1;
            confirmDialog.SetActive(false);
            Refresh();
        }

        public void CancelDelete() => confirmDialog.SetActive(false);

        // 정렬: 등급 높은 순 → 강화 → 부위 순
        public void Sort()
        {
            if (confirmDialog.activeSelf) return;
            inventory.SortBag();
            selectedBag = -1;
            marked.Clear();   // 정렬하면 칸 번호가 바뀌므로 체크도 지운다.
            page = 0;
            SoundManager.Play(Sfx.Select, 0.6f);
            Refresh();
        }

        public void OpenShop()
        {
            if (mode != Mode.Lobby) return;
            shopPanel.Open();
        }

        ItemInstance SelectedItem()
        {
            if (selectedBag >= 0 && selectedBag < inventory.Bag.Count) return inventory.Bag[selectedBag];
            if (selectedEquip >= 0) return inventory.GetEquipped((EquipSlot)selectedEquip);
            return null;
        }

        public void Refresh()
        {
            if (!gameObject.activeSelf) return;
            if (selectedBag >= inventory.Bag.Count) selectedBag = -1;
            marked.RemoveWhere(i => i >= inventory.Bag.Count);
            if (selectedEquip >= 0 && inventory.GetEquipped((EquipSlot)selectedEquip) == null) selectedEquip = -1;
            page = Mathf.Clamp(page, 0, PageCount - 1);

            for (int i = 0; i < bagCells.Length; i++)
            {
                int index = page * PageSize + i;
                bool exists = index < inventory.Capacity;
                bagCells[i].gameObject.SetActive(exists);
                if (exists) bagCells[i].Show(index < inventory.Bag.Count ? inventory.Bag[index] : null, "", index == selectedBag, marked.Contains(index));
            }
            for (int i = 0; i < equipCells.Length; i++)
                equipCells[i].Show(inventory.GetEquipped((EquipSlot)i), "<size=70%>" + Loc.Slot((EquipSlot)i) + "</size>", i == selectedEquip);

            bool lobby = mode == Mode.Lobby;
            header.text = Loc.Get(lobby ? "inv.lobbyHeader" : "inv.bagHeader");
            // 로비에서는 기록 대신 스테이지 선택줄을 보여주므로 비워 둔다.
            subHeader.text = lobby ? "" : Loc.Get("inv.bagSub");
            goldText.text = Loc.Format("gold.have", Wallet.Gold);
            bagLabel.text = Loc.Format("inv.bag", inventory.Bag.Count, inventory.Capacity);
            pageButtons.SetActive(PageCount > 1);
            pageLabel.text = $"{page + 1} / {PageCount}";
            lobbyButtons.SetActive(lobby);
            battleHint.SetActive(!lobby);

            var item = SelectedItem();
            multiButton.gameObject.SetActive(true);
            synthButton.gameObject.SetActive(lobby);
            bool canSynth = multi && inventory.CanSynthesize(marked);
            synthLabel.text = Loc.Get(canSynth ? "inv.synthReady" : "inv.synth");
            multiLabel.text = Loc.Get(multi ? "inv.multiDone" : "inv.multi");
            primaryButton.gameObject.SetActive(true);
            // 전투 중에는 강화 버튼이 없으므로 장착 버튼을 그 자리로 옮겨 [장착][버리기]가 붙어 보이게 한다.
            var primaryRect = (RectTransform)primaryButton.transform;
            if (primaryHomeX == null) primaryHomeX = primaryRect.anchoredPosition.x;
            float primaryX = !lobby && !multi ? ((RectTransform)enhanceButton.transform).anchoredPosition.x : primaryHomeX.Value;
            primaryRect.anchoredPosition = new Vector2(primaryX, primaryRect.anchoredPosition.y);
            primaryLabel.text = Loc.Get(selectedEquip >= 0 ? "inv.unequip" : "inv.equip");
            primaryButton.interactable = item != null;
            enhanceButton.gameObject.SetActive(lobby);
            if (item == null) enhanceLabel.text = Loc.Get("inv.enhance");
            else if (item.level >= Economy.MaxLevel) enhanceLabel.text = Loc.Get("inv.maxLevel");
            else enhanceLabel.text = Loc.Format("inv.enhanceCost", Economy.EnhanceCost(item));
            enhanceButton.interactable = item != null && item.level < Economy.MaxLevel && Wallet.Gold >= Economy.EnhanceCost(item);
            secondaryLabel.text = lobby
                ? (selectedBag >= 0 ? Loc.Format("inv.sellPrice", Economy.SellPrice(inventory.Bag[selectedBag])) : Loc.Get("inv.sell"))
                : Loc.Get("inv.drop");
            secondaryButton.interactable = selectedBag >= 0;
            if (multi)
            {
                primaryButton.gameObject.SetActive(true);
                enhanceButton.gameObject.SetActive(true);
                primaryLabel.text = Loc.Get("inv.selectCommon");
                primaryButton.interactable = inventory.Bag.Count > 0;
                enhanceLabel.text = Loc.Get("inv.clearMarks");
                enhanceButton.interactable = marked.Count > 0;
                secondaryLabel.text = !lobby ? (marked.Count > 0 ? Loc.Format("inv.dropMany", marked.Count) : Loc.Get("inv.drop"))
                    : marked.Count > 0 ? Loc.Format("inv.sellMany", marked.Count, MarkedPrice()) : Loc.Get("inv.sell");
                secondaryButton.interactable = marked.Count > 0;
            }

            if (lobby) RefreshStage();
            var bonus = inventory.GetBonus();
            statsPanel.Show(lobby ? stats.PreviewValues(bonus) : stats.Values(), lobby ? "stats.caption.next" : "stats.caption.now");
            setText.text = inventory.SetSummary();
            RefreshDetail();
        }

        void RefreshStage()
        {
            int stage = game.SelectedStage;
            var data = game.Stages[stage];
            // 다음 행성이 잠겨 있으면 기록 줄 옆에 안내를 붙인다.
            bool locked = stage >= game.StagesUnlocked - 1 && stage < game.Stages.Length - 1;
            int best = SaveSystem.Data.BestWave(stage);
            stageImage.sprite = data.Planet;
            stageImage.enabled = data.Planet;
            stageText.text = Loc.Format("stage.label", stage + 1, Loc.Get(data.NameKey)) + "\n" +
                             $"<size=72%><color=#C8D2E6>{Loc.Format("stage.best", best, data.Waves.Length)}</color>" +
                             (locked ? $"   <color=#8C96AA>·  {Loc.Get("stage.locked")}</color>" : "") + "</size>";
        }

        void RefreshDetail()
        {
            ItemInstance item = hovered ? hovered.Item : null;
            if (item == null) item = SelectedItem();
            if (item == null)
            {
                detailName.text = "";
                detailIcon.enabled = false;
                detailGlow.enabled = false;
                detailInfo.text = multi ? (mode == Mode.Lobby ? Loc.Format("inv.helpMulti", marked.Count, MarkedPrice()) : Loc.Format("inv.helpMultiDrop", marked.Count))
                                        : Loc.Get(mode == Mode.Lobby ? "inv.helpLobby" : "inv.helpBattle");
                return;
            }
            detailName.text = item.DisplayName;
            detailName.color = Grades.Color(item.grade);
            detailIcon.enabled = item.data.Icon;
            detailIcon.sprite = item.data.Icon;
            detailGlow.enabled = true;
            var glow = Grades.Color(item.grade);
            detailGlow.color = new Color(glow.r, glow.g, glow.b, 0.55f);
            var lines = new List<string>
            {
                $"{Grades.Name(item.grade)}  ·  {Loc.Slot(item.data.Slot)}  ·  " + Loc.Format("inv.levelLine", item.level, Economy.MaxLevel),
                Loc.Format("inv.setLine", Loc.Set(item.data.Set), inventory.CountSet(item.data.Set)),
                "",
            };
            lines.AddRange(item.StatLines());
            // 가방 장비라면 같은 부위에 장착 중인 장비와 비교해서 보여준다.
            var equipped = inventory.GetEquipped(item.data.Slot);
            if (equipped != null && equipped != item)
            {
                lines.Add("");
                lines.Add("<size=85%>" + Loc.Format("inv.vsEquipped", $"<color=#{ColorUtility.ToHtmlStringRGB(Grades.Color(equipped.grade))}>{equipped.DisplayName}</color>") + "</size>");
                lines.Add("<size=85%>" + Compare(item, equipped) + "</size>");
            }
            lines.Add("");
            lines.Add("<size=80%>" + InventoryManager.SetDescription(item.data.Set) + "</size>");
            detailInfo.text = string.Join("\n", lines);
        }

        static string Compare(ItemInstance item, ItemInstance equipped)
        {
            var parts = new List<string>();
            Diff(parts, item.Damage - equipped.Damage, Loc.Get("diff.damage"), "");
            Diff(parts, item.FireRatePercent - equipped.FireRatePercent, Loc.Get("diff.rate"), "%");
            Diff(parts, item.MoveSpeedPercent - equipped.MoveSpeedPercent, Loc.Get("diff.speed"), "%");
            Diff(parts, item.MaxHealth - equipped.MaxHealth, Loc.Get("diff.hp"), "");
            return parts.Count == 0 ? Loc.Get("inv.sameStats") : string.Join("  ", parts);
        }

        static void Diff(List<string> parts, float delta, string label, string unit)
        {
            if (Mathf.Abs(delta) < 0.05f) return;
            string color = delta > 0 ? "#6BFF8A" : "#FF6B6B";
            parts.Add($"<color={color}>{label} {(delta > 0 ? "+" : "")}{delta:0.#}{unit}</color>");
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}

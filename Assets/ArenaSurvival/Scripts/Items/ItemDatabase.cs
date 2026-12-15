using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    // 게임에 존재하는 모든 장비 목록. 저장 파일의 ID를 ItemData로 되돌릴 때 쓴다.
    [CreateAssetMenu(menuName = "Arena Survival/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] List<ItemData> items = new List<ItemData>();

        public IReadOnlyList<ItemData> Items => items;

        public ItemData Find(string id)
        {
            foreach (var item in items)
                if (item && item.Id == id) return item;
            return null;
        }

        public ItemData RandomItem() => items[Random.Range(0, items.Count)];

        // 저장 파일에서 읽은 장비의 data를 다시 연결한다. 없는 ID면 false.
        public bool Resolve(ItemInstance item)
        {
            if (item == null || string.IsNullOrEmpty(item.id)) return false;
            item.data = Find(item.id);
            return item.data != null;
        }
    }
}

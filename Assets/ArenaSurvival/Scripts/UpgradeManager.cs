using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    // 업그레이드 후보를 뽑고, 고른 업그레이드를 플레이어에게 적용한다.
    public class UpgradeManager : MonoBehaviour
    {
        [SerializeField] UpgradeData[] pool;
        [SerializeField] PlayerController player;

        // 중복 없이 count개를 무작위로 고른다.
        public UpgradeData[] Roll(int count)
        {
            var candidates = new List<UpgradeData>(pool);
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
            return candidates.GetRange(0, Mathf.Min(count, candidates.Count)).ToArray();
        }

        public void Apply(UpgradeData upgrade) => player.ApplyUpgrade(upgrade);

        // 이어하기: 저장된 에셋 이름으로 업그레이드를 찾는다.
        public UpgradeData Find(string assetName)
        {
            foreach (var upgrade in pool)
                if (upgrade.name == assetName) return upgrade;
            return null;
        }
    }
}

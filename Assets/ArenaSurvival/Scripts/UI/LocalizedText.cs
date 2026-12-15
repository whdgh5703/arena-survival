using TMPro;
using UnityEngine;

namespace ArenaSurvival
{
    // 고정 문구용: 번역 키를 들고 있다가 언어가 바뀌면 글자를 바꾼다.
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() => Loc.Changed -= Apply;

        void Apply() => GetComponent<TMP_Text>().text = Loc.Get(key);
    }
}

using TMPro;
using UnityEngine;

namespace ArenaSurvival
{
    // 설정 창: 타이틀과 일시정지 메뉴에서 연다. 값은 PlayerPrefs에 바로 저장된다.
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text languageText;
        [SerializeField] TMP_Text volumeText;
        [SerializeField] TMP_Text shakeText;
        [SerializeField] TMP_Text numbersText;
        [SerializeField] TMP_Text perfText;
        [SerializeField] TMP_Text fullscreenText;

        void OnEnable()
        {
            Settings.Changed += Refresh;
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Settings.Changed -= Refresh;
            Loc.Changed -= Refresh;
        }

        // 한국어 ⇄ 영어
        public void ToggleLanguage() => Loc.Current = Loc.Korean ? Language.English : Language.Korean;

        public void Open() => gameObject.SetActive(true);
        public void Close() => gameObject.SetActive(false);

        public void VolumeDown() => Settings.Volume = Mathf.Round(Settings.Volume * 10f - 1f) / 10f;
        public void VolumeUp() => Settings.Volume = Mathf.Round(Settings.Volume * 10f + 1f) / 10f;
        public void ToggleShake() => Settings.ScreenShake = !Settings.ScreenShake;
        public void ToggleNumbers() => Settings.DamageNumbers = !Settings.DamageNumbers;
        public void TogglePerf() => Settings.PerfOverlay = !Settings.PerfOverlay;
        public void ToggleFullscreen() => Settings.Fullscreen = !Settings.Fullscreen;

        void Refresh()
        {
            languageText.text = Loc.Format("settings.language", "<color=#6BD8FF>" + Loc.Get("settings.languageName") + "</color>");
            volumeText.text = Loc.Format("settings.volume", Mathf.RoundToInt(Settings.Volume * 100f));
            shakeText.text = Loc.Format("settings.shake", OnOff(Settings.ScreenShake));
            numbersText.text = Loc.Format("settings.numbers", OnOff(Settings.DamageNumbers));
            perfText.text = Loc.Format("settings.perf", OnOff(Settings.PerfOverlay));
            fullscreenText.text = Loc.Format("settings.fullscreen", OnOff(Settings.Fullscreen));
        }

        static string OnOff(bool value) => value ? $"<color=#6BFF8A>{Loc.Get("settings.on")}</color>" : $"<color=#FF6B6B>{Loc.Get("settings.off")}</color>";
    }
}

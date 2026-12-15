using System;
using UnityEngine;

namespace ArenaSurvival
{
    // 설정값(볼륨·화면 흔들림·데미지 숫자·성능 표시·전체화면). PlayerPrefs에 저장된다.
    public static class Settings
    {
        public static event Action Changed;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 0.8f);
            set => Set(() => PlayerPrefs.SetFloat("volume", Mathf.Clamp01(value)));
        }

        public static bool ScreenShake
        {
            get => PlayerPrefs.GetInt("shake", 1) == 1;
            set => Set(() => PlayerPrefs.SetInt("shake", value ? 1 : 0));
        }

        public static bool DamageNumbers
        {
            get => PlayerPrefs.GetInt("damageNumbers", 1) == 1;
            set => Set(() => PlayerPrefs.SetInt("damageNumbers", value ? 1 : 0));
        }

        public static bool PerfOverlay
        {
            get => PlayerPrefs.GetInt("perfOverlay", 0) == 1;
            set => Set(() => PlayerPrefs.SetInt("perfOverlay", value ? 1 : 0));
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                // 전체화면은 모니터 해상도 그대로 (작업 표시줄을 뺀 창 크기로 남으면 위아래가 잘린다)
                if (value) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                Changed?.Invoke();
            }
        }

        static void Set(Action write)
        {
            write();
            PlayerPrefs.Save();
            AudioListener.volume = Volume;
            Changed?.Invoke();
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            // 예전 버전에서 전체화면이 모니터보다 작은 해상도로 저장돼 있으면 바로잡는다.
            if (Screen.fullScreen && (Screen.width != Display.main.systemWidth || Screen.height != Display.main.systemHeight))
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }
    }
}

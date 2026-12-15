using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    public enum Sfx { Shoot, Hit, EnemyDie, PlayerHurt, Dash, Pickup, PickupEpic, PickupLegendary, WaveStart, Select, BossRoar, Drop, Coin, Buy }

    // 외부 음원 없이 코드로 짧은 효과음을 만들어 재생한다.
    [RequireComponent(typeof(AudioSource))]
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }
        [SerializeField, Range(0f, 1f)] float volume = 0.5f;
        const int Rate = 44100;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
        AudioSource source;

        void Awake()
        {
            Instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            Settings.Apply();
            clips[Sfx.Shoot] = Tone("shoot", 0.05f, 900f, 500f, 0.25f, square: true);
            clips[Sfx.Hit] = Noise("hit", 0.04f, 0.35f);
            clips[Sfx.EnemyDie] = Tone("die", 0.14f, 420f, 90f, 0.45f, square: true);
            clips[Sfx.PlayerHurt] = Tone("hurt", 0.22f, 220f, 70f, 0.6f, square: true);
            clips[Sfx.Dash] = Noise("dash", 0.12f, 0.35f, fade: true);
            clips[Sfx.Pickup] = Arpeggio("pickup", new[] { 660f, 990f }, 0.06f, 0.4f);
            clips[Sfx.PickupEpic] = Arpeggio("epic", new[] { 523f, 659f, 784f, 1046f }, 0.07f, 0.45f);
            clips[Sfx.PickupLegendary] = Arpeggio("legend", new[] { 523f, 659f, 784f, 1046f, 1318f, 1568f, 2093f }, 0.08f, 0.5f);
            clips[Sfx.WaveStart] = Tone("wave", 0.3f, 300f, 600f, 0.35f, square: false);
            clips[Sfx.Select] = Arpeggio("select", new[] { 880f, 1320f }, 0.05f, 0.35f);
            clips[Sfx.BossRoar] = Tone("roar", 0.8f, 160f, 50f, 0.7f, square: true);
            clips[Sfx.Drop] = Tone("drop", 0.1f, 500f, 250f, 0.35f, square: false);
            clips[Sfx.Coin] = Arpeggio("coin", new[] { 1318f, 1760f }, 0.035f, 0.3f);
            clips[Sfx.Buy] = Arpeggio("buy", new[] { 784f, 988f, 1318f }, 0.05f, 0.4f);
        }

        public static void Play(Sfx sfx, float volumeScale = 1f)
        {
            if (Instance) Instance.PlayInternal(sfx, volumeScale);
        }

        void PlayInternal(Sfx sfx, float volumeScale)
        {
            // 같은 소리가 한 프레임에 여러 번 겹치지 않게 막는다.
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sfx, out float last) && now - last < 0.03f) return;
            lastPlayed[sfx] = now;
            source.PlayOneShot(clips[sfx], volume * volumeScale);
        }

        static AudioClip Tone(string name, float length, float startHz, float endHz, float gain, bool square)
        {
            int samples = Mathf.CeilToInt(length * Rate);
            var data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                phase += Mathf.Lerp(startHz, endHz, t) / Rate;
                float wave = square ? (Mathf.Repeat(phase, 1f) < 0.5f ? 1f : -1f) : Mathf.Sin(phase * Mathf.PI * 2f);
                data[i] = wave * gain * (1f - t) * 0.5f;
            }
            return Clip(name, data);
        }

        static AudioClip Noise(string name, float length, float gain, bool fade = false)
        {
            int samples = Mathf.CeilToInt(length * Rate);
            var data = new float[samples];
            var random = new System.Random(name.GetHashCode());
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float envelope = fade ? Mathf.Sin(t * Mathf.PI) : 1f - t;
                data[i] = ((float)random.NextDouble() * 2f - 1f) * gain * envelope * 0.5f;
            }
            return Clip(name, data);
        }

        static AudioClip Arpeggio(string name, float[] notes, float noteLength, float gain)
        {
            int perNote = Mathf.CeilToInt(noteLength * Rate);
            var data = new float[perNote * notes.Length + perNote * 2];
            for (int n = 0; n < notes.Length; n++)
            {
                // 각 음을 길게 남겨서 화음처럼 겹치게 한다.
                int start = n * perNote;
                int length = data.Length - start;
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / length;
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * notes[n] * i / Rate) * gain * (1f - t) * 0.3f;
                }
            }
            return Clip(name, data);
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

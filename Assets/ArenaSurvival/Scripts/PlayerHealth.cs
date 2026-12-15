using System;
using UnityEngine;

namespace ArenaSurvival
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] renderers;
        [SerializeField] float invincibleTime = 1f;
        float invincibleUntil;
        float blinkUntil;
        bool dead;

        public int Current { get; private set; }
        public int Max { get; private set; }
        public event Action<int, int> HealthChanged;
        public event Action Died;

        public void ResetHealth(int max)
        {
            Max = max;
            Current = max;
            dead = false;
            invincibleUntil = 0f;
            blinkUntil = 0f;
            SetVisible(true);
            HealthChanged?.Invoke(Current, Max);
        }

        // 이어하기: 저장된 체력으로 되돌린다.
        public void SetCurrent(int value)
        {
            Current = Mathf.Clamp(value, 1, Max);
            HealthChanged?.Invoke(Current, Max);
        }

        // 최대 체력이 오르면 체력을 모두 회복한다.
        public void SetMaxAndHeal(int max)
        {
            Max = max;
            Current = max;
            HealthChanged?.Invoke(Current, Max);
        }

        // 전투 중 장비를 바꿔 최대 체력이 달라질 때: 잃은 체력은 그대로 두고 최대치만 바꾼다.
        // (체력 장비를 벗었다 다시 껴서 회복하는 일이 없도록, 늘어난 만큼만 더하고 줄어든 만큼만 뺀다)
        public void ChangeMax(int max)
        {
            if (max == Max) return;
            Current = Mathf.Clamp(Current + (max - Max), 1, max);
            Max = max;
            HealthChanged?.Invoke(Current, Max);
        }

        public void Heal(int amount)
        {
            if (dead) return;
            Current = Mathf.Min(Max, Current + amount);
            HealthChanged?.Invoke(Current, Max);
        }

        // 대시 무적 또는 피격 후 깜빡이는 무적 중인지
        public bool Invincible => !dead && Time.time < invincibleUntil;

        public float Ratio => Max > 0 ? (float)Current / Max : 0f;

        // 대시처럼 깜빡이지 않는 무적
        public void MakeInvincible(float duration)
        {
            invincibleUntil = Mathf.Max(invincibleUntil, Time.time + duration);
        }

        public void TakeDamage(int amount)
        {
            // 피격 후 무적 시간 동안은 추가 피해를 받지 않는다.
            if (dead || Time.time < invincibleUntil) return;
            Current = Mathf.Max(0, Current - amount);
            HealthChanged?.Invoke(Current, Max);
            SoundManager.Play(Sfx.PlayerHurt);
            CameraShake.Shake(0.25f, 0.2f);
            if (Current == 0)
            {
                dead = true;
                SetVisible(true);
                Died?.Invoke();
                return;
            }
            invincibleUntil = Time.time + invincibleTime;
            blinkUntil = invincibleUntil;
        }

        void Update()
        {
            if (dead) return;
            bool blinking = Time.time < blinkUntil;
            SetVisible(!blinking || Mathf.Repeat(Time.time * 10f, 1f) < 0.5f);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in renderers) r.enabled = visible;
        }
    }
}

using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvival
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerHealth health;
        [SerializeField] Transform gun;
        [SerializeField] Transform muzzle;
        [SerializeField] Bullet bulletPrefab;
        [SerializeField] SpriteRenderer bodyRenderer;
        [SerializeField] SpriteLife bodyLife;
        [SerializeField] SpriteRenderer barrelRenderer;
        [SerializeField] float dashSpeed = 18f;
        [SerializeField] float dashTime = 0.15f;
        Rigidbody2D body;
        Camera cam;
        Vector2 move;
        Vector2 aim = Vector2.right;
        Vector2 dashDirection;
        Vector3 startPosition;
        Color bodyColor;
        float nextFireTime;
        float dashUntil;
        float nextDashTime;
        bool active;
        static readonly ProfilerMarker FireMarker = new ProfilerMarker("Arena.Player.Fire");

        // 측정용: 이번 판에 쏜 총알 수
        public int ShotsFired { get; private set; }

        public PlayerHealth Health => health;
        public PlayerStats Stats => stats;
        bool Dashing => Time.time < dashUntil;
        // HUD 대시 게이지: 1이면 사용 가능
        public float DashReady => stats.DashCooldown <= 0f ? 1f : Mathf.Clamp01(1f - (nextDashTime - Time.time) / stats.DashCooldown);

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            cam = Camera.main;
            startPosition = transform.position;
            bodyColor = bodyRenderer.color;
        }

        public void ResetRun(EquipmentBonus bonus)
        {
            Freeze();
            body.position = startPosition;
            transform.position = startPosition;
            gun.localRotation = Quaternion.identity;
            stats.ResetStats(bonus);
            health.ResetHealth(stats.MaxHealth);
            nextDashTime = 0f;
            ShotsFired = 0;
            lifestealMeter = 0f;
        }

        // 흡혈: 준 피해 × 흡혈 비율을 모았다가 1이 되면 체력 1 회복. 체력이 가득이면 모으지 않는다.
        float lifestealMeter;
        public static int LifestealHeals;

        void OnEnable() => EnemyBase.DamagedByPlayer += OnDamagedEnemy;
        void OnDisable() => EnemyBase.DamagedByPlayer -= OnDamagedEnemy;

        void OnDamagedEnemy(int dealt, Vector3 at)
        {
            if (!active || stats.Lifesteal <= 0f || dealt <= 0) return;
            if (health.Current >= health.Max)
            {
                lifestealMeter = 0f;
                return;
            }
            lifestealMeter += dealt * stats.Lifesteal;
            if (lifestealMeter < 1f) return;
            int heal = Mathf.FloorToInt(lifestealMeter);
            lifestealMeter -= heal;
            health.Heal(heal);
            LifestealHeals += heal;
            DamageNumber.ShowHeal(transform.position + Vector3.up * 0.6f, heal);
            Particles.Burst(transform.position, new Color(1f, 0.3f, 0.4f), 5, 2.5f, 0.12f);
        }

        // 전투 중 장비 교체: 업그레이드는 유지하고 장비 효과만 바꾼다.
        public void ChangeEquipment(EquipmentBonus bonus)
        {
            stats.ChangeEquipment(bonus);
            health.ChangeMax(stats.MaxHealth);
        }

        public void ApplyUpgrade(UpgradeData upgrade)
        {
            stats.Apply(upgrade);
            if (upgrade.Type == UpgradeType.MaxHealth) health.SetMaxAndHeal(stats.MaxHealth);
        }

        public void Begin()
        {
            active = true;
            nextFireTime = 0f;
        }

        public void Freeze()
        {
            active = false;
            move = Vector2.zero;
            dashUntil = 0f;
            body.linearVelocity = Vector2.zero;
            bodyRenderer.color = bodyColor;
        }

        void Update()
        {
            if (!active) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            move = Vector2.zero;
            if (keyboard.wKey.isPressed) move.y += 1f;
            if (keyboard.sKey.isPressed) move.y -= 1f;
            if (keyboard.aKey.isPressed) move.x -= 1f;
            if (keyboard.dKey.isPressed) move.x += 1f;
            move = move.normalized;

            // 마우스 화면 좌표를 월드 좌표로 바꿔 총구 방향을 정한다.
            Vector2 mouseWorld = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            Vector2 toMouse = mouseWorld - (Vector2)transform.position;
            if (toMouse.sqrMagnitude > 0.0001f) aim = toMouse.normalized;
            // 바라보는 쪽(오른쪽/왼쪽)은 확실히 반대쪽을 겨눌 때만 바꾼다.
            // 위·아래를 거의 수직으로 겨누면 좌우가 매 프레임 바뀌어 무기가 양손에 번갈아 보이던 문제(두 개처럼 깜빡임)를 막는다.
            if (aim.x > 0.3f) facingRight = true;
            else if (aim.x < -0.3f) facingRight = false;
            if (bodyLife) bodyLife.Face(facingRight ? 1f : -1f);
            float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            gun.rotation = Quaternion.Euler(0f, 0f, angle);
            // 무기는 얼굴이 아니라 손 높이에서, 조준하는 쪽 손에 든다.
            // 왼쪽을 겨누면 그림이 뒤집히지 않게 위아래를 바꾼다. 무기는 항상 몸 앞에 그린다.
            gun.localPosition = new Vector3(facingRight ? HandOffset.x : -HandOffset.x, HandOffset.y, 0f);
            if (barrelRenderer) barrelRenderer.flipY = !facingRight;

            // Space: 이동 방향(없으면 조준 방향)으로 짧게 돌진, 그동안 무적
            if (keyboard.spaceKey.wasPressedThisFrame && Time.time >= nextDashTime)
            {
                dashDirection = move != Vector2.zero ? move : aim;
                dashUntil = Time.time + dashTime;
                nextDashTime = Time.time + stats.DashCooldown;
                health.MakeInvincible(dashTime + 0.1f);
                SoundManager.Play(Sfx.Dash);
                Effects.Puff(transform.position, new Color(0.6f, 0.95f, 1f), 1.4f, 0.25f);
            }
            bodyRenderer.color = Dashing ? new Color(0.55f, 1f, 1f, 0.75f) : bodyColor;

            if (mouse.leftButton.isPressed && Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + stats.FireInterval;
                Fire(angle);
            }
        }

        static readonly Vector2 HandOffset = new Vector2(0.2f, -0.24f);
        bool facingRight = true;

        // 탄 개수만큼 부채꼴로 나눠 쏜다.
        void Fire(float angle)
        {
            using (FireMarker.Auto())
            {
                const float spread = 10f;
                int count = stats.BulletCount;
                for (int i = 0; i < count; i++)
                {
                    float a = angle + (i - (count - 1) / 2f) * spread;
                    var rotation = Quaternion.Euler(0f, 0f, a);
                    var bullet = PoolManager.Get(bulletPrefab, muzzle.position, rotation);
                    bool critical = Random.value < stats.CritChance;
                    bullet.Launch(rotation * Vector2.right, stats.BulletSpeed, stats.Damage, stats.Pierce, critical);
                }
                ShotsFired += count;
                SoundManager.Play(Sfx.Shoot, 0.35f);
            }
        }

        void FixedUpdate()
        {
            UpdateGhost();
            if (!active) return;
            body.linearVelocity = Dashing ? dashDirection * dashSpeed : move * stats.MoveSpeed;
        }

        // 몬스터 통과: 대시 중이거나 피격 후 깜빡이는 무적 시간 동안은 몬스터와 부딪히지 않고 지나간다.
        // (몬스터 사이에 갇혔을 때 대시가 제자리에서 막히던 문제) 장애물·벽은 그대로 막는다.
        // 무적이 끝나면 다시 부딪히므로, 그때 몬스터와 겹쳐 있으면 다시 피해를 받는다.
        readonly HashSet<Collider2D> passing = new HashSet<Collider2D>();
        Collider2D[] ownColliders;
        public bool Ghost { get; private set; }

        void UpdateGhost()
        {
            Ghost = active && health.Invincible;
            if (ownColliders == null) ownColliders = GetComponents<Collider2D>();
            if (Ghost)
            {
                foreach (var enemy in EnemyBase.Live)
                {
                    var other = enemy.BodyCollider;
                    if (!other || !passing.Add(other)) continue;
                    foreach (var own in ownColliders) if (!own.isTrigger) Physics2D.IgnoreCollision(own, other, true);
                }
            }
            else if (passing.Count > 0)
            {
                foreach (var other in passing)
                    if (other) foreach (var own in ownColliders) if (!own.isTrigger) Physics2D.IgnoreCollision(own, other, false);
                passing.Clear();
            }
        }
    }
}

using System.Collections.Generic;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArenaSurvival
{
    // 모든 적의 공통 기능: 체력, 피격 깜빡임·넉백·데미지 숫자, 사망, 접촉 피해, 장비 드롭 확률
    // 풀에서 다시 꺼내 쓰므로 Init에서 이전 판의 상태(체력·색·이벤트 구독·넉백)를 모두 지운다.
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [SerializeField] protected int maxHealth = 3;
        [SerializeField] protected float moveSpeed = 2f;
        [SerializeField] int contactDamage = 1;
        [SerializeField, Range(0f, 1f)] float dropChance = 0.06f;
        [SerializeField] float knockbackResist;
        // 처치하면 떨어뜨리는 골드 (스테이지 배율이 곱해진다)
        [SerializeField] int gold = 1;
        [SerializeField] protected SpriteRenderer bodyRenderer;
        // 처치 이펙트 색 (그림이 흰 바탕 색이라 따로 정한다)
        [SerializeField] Color effectColor = new Color(1f, 0.5f, 0.4f);
        static readonly Color HitFlash = new Color(1f, 0.45f, 0.45f);
        protected Rigidbody2D body;
        protected Transform target;
        protected Color? tint;
        float speedMultiplier = 1f;
        int health;
        int healthMax;
        bool active;
        Color baseColor;
        float flashUntil;
        Vector2 knockback;
        // 장애물 회피·끼임 복구
        float bodyRadius = 0.4f;
        Vector2 lastCheckPosition;
        float nextStuckCheck;
        int stuckChecks;
        Vector2 escapeDirection;
        float escapeUntil;
        static readonly RaycastHit2D[] SteerHits = new RaycastHit2D[6];
        static ContactFilter2D obstacleFilter = new ContactFilter2D { useTriggers = false };
        // 측정용: 끼임 탈출 횟수. 순간이동(위치 옮기기)은 없앴으므로 RelocateCount 는 항상 0 이어야 한다.
        public static int EscapeCount;
        public static int RelocateCount;
        // 측정용: 플레이어와 멀리 떨어져 있는데 0.3초 사이에 반대 방향으로 꺾은 횟수 (왔다 갔다 하는 정도)
        public static int Reversals;
        public static float ChaseSeconds;
        // 측정용: 종류·원인별 (탈출 중 / 길찾기 / 그 외(거리 유지·옆걸음 등))
        public static readonly System.Collections.Generic.Dictionary<string, int> ReversalsBy = new System.Collections.Generic.Dictionary<string, int>();
        string lastMode = "";
        float lastKnockTime = -10f;
        // 비교 테스트용: 실행 인자 -oldpath 면 v1.9 방식(갈래 유지·부드럽게 꺾기 없음)으로 움직인다.
        public static readonly bool OldPath = Environment.CommandLine.Contains("-oldpath");
        Vector2 lastSampleVelocity;
        float nextSample;
        Vector2 pathHeading;

        public event Action<EnemyBase> Died;
        // 플레이어가 실제로 준 피해 (남은 체력을 넘는 초과 피해는 빼고) → 흡혈 계산에 쓴다.
        public static event Action<int, Vector3> DamagedByPlayer;
        public event Action<int, int> HealthChanged;
        public float DropChance => dropChance;
        public int Gold => gold;
        // 플레이어가 처치했는지 (자폭처럼 스스로 사라지면 false → 처치 수·보상 없음)
        public bool KilledByPlayer { get; private set; }
        public virtual bool IsBoss => false;
        public Color BaseColor => effectColor;
        protected bool Active => active && target;
        protected float Speed => moveSpeed * speedMultiplier;
        protected float HealthRatio => healthMax > 0 ? (float)health / healthMax : 0f;

        SpriteLife life;

        // 지금 필드에 나와 있는 몬스터 (플레이어가 대시·피격 무적 중에 몬스터를 통과할 때 쓴다)
        public static readonly List<EnemyBase> Live = new List<EnemyBase>();
        public Collider2D BodyCollider { get; private set; }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            life = GetComponent<SpriteLife>();
            baseColor = bodyRenderer.color;
            BodyCollider = GetComponent<Collider2D>();
            if (BodyCollider) bodyRadius = Mathf.Max(0.2f, BodyCollider.bounds.extents.x * 0.9f);
        }

        void OnEnable() => Live.Add(this);
        void OnDisable() => Live.Remove(this);

        // 웨이브가 오를수록 속도와 체력 배율이 커진다.
        public virtual void Init(Transform target, float speedMultiplier, float healthMultiplier)
        {
            Died = null;
            HealthChanged = null;
            KilledByPlayer = false;
            tint = null;
            flashUntil = 0f;
            knockback = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            bodyRenderer.color = baseColor;
            this.target = target;
            this.speedMultiplier = speedMultiplier;
            SetMaxHealth(Mathf.CeilToInt(maxHealth * healthMultiplier));
            stuckChecks = 0;
            escapeUntil = 0f;
            pathHeading = Vector2.zero;
            smoothVelocity = Vector2.zero;
            rangeMode = RangeMode.Approach;
            lastCheckPosition = body.position;
            nextStuckCheck = Time.time + 2f;
            active = true;
        }

        protected void SetMaxHealth(int value)
        {
            healthMax = Mathf.Max(1, value);
            health = healthMax;
            HealthChanged?.Invoke(health, healthMax);
        }

        public virtual void Freeze()
        {
            active = false;
            knockback = Vector2.zero;
            body.linearVelocity = Vector2.zero;
        }

        void FixedUpdate()
        {
            if (!Active)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            lastMode = "other";
            Move();
            SampleReversal();
            CheckStuck();
            // 끼임 탈출 중에는 옆으로 빠져나가는 속도를 더한다.
            if (Time.time < escapeUntil) body.linearVelocity = escapeDirection * Mathf.Max(Speed, 2f);
            // 넉백: 이동 속도에 더했다가 빠르게 줄인다.
            body.linearVelocity += knockback;
            knockback = Vector2.MoveTowards(knockback, Vector2.zero, 40f * Time.fixedDeltaTime);
        }

        void SampleReversal()
        {
            if (Time.time < nextSample) return;
            nextSample = Time.time + 0.3f;
            Vector2 v = body.linearVelocity;
            bool far = target && Vector2.Distance(body.position, target.position) > 3f;
            if (far && !HoldingStill)
            {
                ChaseSeconds += 0.3f;
                if (v.sqrMagnitude > 0.25f && lastSampleVelocity.sqrMagnitude > 0.25f && Vector2.Dot(v.normalized, lastSampleVelocity.normalized) < -0.5f)
                {
                    Reversals++;
                    string cause = Time.time < lastKnockTime + 0.35f ? "knock" : Time.time < escapeUntil + 0.3f ? "escape" : lastMode;
                    string key = GetType().Name.Replace("Enemy", "") + "/" + cause;
                    ReversalsBy.TryGetValue(key, out int c);
                    ReversalsBy[key] = c + 1;
                }
            }
            lastSampleVelocity = v;
        }

        protected virtual void Update()
        {
            bodyRenderer.color = Time.time < flashUntil ? HitFlash : tint ?? baseColor;
        }

        protected abstract void Move();

        static readonly Collider2D[] Touching = new Collider2D[6];
        bool TouchingObstacle()
        {
            int count = Physics2D.OverlapCircle(body.position, bodyRadius + 0.12f, obstacleFilter, Touching);
            for (int i = 0; i < count; i++)
                if (!Touching[i].attachedRigidbody) return true;
            return false;
        }

        // 원거리 적의 거리 유지: 다가가기 / 맴돌기 / 물러나기를 여유 폭을 두고 바꾼다.
        // 경계선 하나로 정하면 플레이어가 조금만 움직여도 다가갔다 물러났다를 반복한다(왔다 갔다).
        protected enum RangeMode { Approach, Circle, Retreat }
        protected RangeMode rangeMode = RangeMode.Approach;
        protected RangeMode UpdateRangeMode(float distance, float preferred, float slack)
        {
            switch (rangeMode)
            {
                case RangeMode.Approach: if (distance <= preferred) rangeMode = RangeMode.Circle; break;
                case RangeMode.Retreat: if (distance >= preferred) rangeMode = RangeMode.Circle; break;
                default:
                    if (distance > preferred + slack) rangeMode = RangeMode.Approach;
                    else if (distance < preferred - slack) rangeMode = RangeMode.Retreat;
                    break;
            }
            return rangeMode;
        }

        // 방향을 한 번에 꺾지 않고 부드럽게 바꾼다 (원거리 적용)
        // (넉백은 FixedUpdate 에서 따로 더하므로, 넉백이 섞이지 않은 자기 이동 속도만 기억해서 바꾼다)
        Vector2 smoothVelocity;
        protected void SmoothMove(Vector2 desired, float acceleration = 14f)
        {
            smoothVelocity = Vector2.MoveTowards(smoothVelocity, desired, acceleration * Time.fixedDeltaTime);
            body.linearVelocity = smoothVelocity;
        }

        // 원거리 적용: 플레이어까지 쏜 탄이 장애물에 막히지 않는지 (0.25초마다 한 번만 계산)
        float nextSightCheck;
        bool lastSight = true;
        protected bool HasLineOfSight()
        {
            if (!target) return true;
            if (Time.time < nextSightCheck) return lastSight;
            nextSightCheck = Time.time + 0.25f;
            lastSight = Pathfinder.ClearShot(body.position, target.position, 0.2f);
            return lastSight;
        }

        // 일부러 멈춰 있는 중인지 (저격 조준, 돌진 예고, 자폭 대기 등) → 끼임으로 보지 않는다.
        protected virtual bool HoldingStill => false;

        // 플레이어 쪽으로 가려는 거라면 길찾기(Pathfinder)로 장애물을 돌아가는 길을 따른다.
        // 그 밖의 방향(거리 벌리기 등)은 바로 앞 장애물만 표면을 따라 비켜 간다.
        protected Vector2 Steer(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return direction;
            direction.Normalize();
            if (target)
            {
                Vector2 toTarget = ((Vector2)target.position - body.position).normalized;
                if (Vector2.Dot(direction, toTarget) > 0.8f)
                {
                    // 길찾기가 이미 장애물을 피한 방향을 주므로 표면 따라 비키기는 하지 않는다.
                    // 가던 방향을 넘겨서 갈래를 자주 바꾸지 않게 하고, 칸 중심을 향해 꺾이는 것도 부드럽게 섞는다.
                    lastMode = "path";
                    if (OldPath)
                    {
                        var oldPath = Pathfinder.Direction(body.position, target.position, bodyRadius);
                        if (oldPath != Vector2.zero) return oldPath;
                    }
                    else
                    {
                        var path = Pathfinder.Direction(body.position, target.position, bodyRadius, pathHeading);
                        if (path != Vector2.zero)
                        {
                            pathHeading = pathHeading == Vector2.zero ? path : Vector2.Lerp(pathHeading, path, 0.25f).normalized;
                            return pathHeading;
                        }
                    }
                }
            }
            int count = Physics2D.CircleCast(body.position, bodyRadius, direction, obstacleFilter, SteerHits, 1.2f);
            for (int i = 0; i < count; i++)
            {
                var hit = SteerHits[i];
                // 움직이는 몸(자기 자신·다른 적·플레이어)은 피하지 않는다. 고정된 기둥·벽만 돌아간다.
                if (hit.collider.attachedRigidbody) continue;
                Vector2 tangent = Vector2.Perpendicular(hit.normal);
                if (Vector2.Dot(tangent, direction) < 0f) tangent = -tangent;
                return (tangent + hit.normal * 0.25f).normalized;
            }
            return direction;
        }

        // 1초마다 위치를 확인해서, 움직이려는데 거의 제자리라면 걸어서 빠져나오게 한다.
        // 장애물에 파묻혀 있으면 가장 가까운 트인 곳으로, 아니면(다른 적에 막힘) 옆으로 비켜 선다.
        // 순간이동은 하지 않는다. 빠져나온 뒤에는 다시 길찾기를 따라 플레이어에게 온다.
        void CheckStuck()
        {
            if (Time.time < nextStuckCheck) return;
            nextStuckCheck = Time.time + 1f;
            // 플레이어에게 붙어 있어서 못 움직이는 건 끼인 게 아니다.
            bool nearTarget = target && Vector2.Distance(body.position, target.position) < 2f;
            bool stuck = !HoldingStill && !nearTarget && Vector2.Distance(body.position, lastCheckPosition) < 0.2f;
            lastCheckPosition = body.position;
            if (!stuck)
            {
                stuckChecks = 0;
                return;
            }
            // 다른 적들 뒤에 줄 서 있는 것(장애물에 닿지 않음)은 끼인 게 아니다. 옆으로 비키면 오히려 왔다 갔다 하게 된다.
            if (!OldPath && !TouchingObstacle())
            {
                stuckChecks = 0;
                return;
            }
            stuckChecks++;
            EscapeCount++;
            Vector2 open = Pathfinder.NearestOpen(body.position);
            if ((open - body.position).sqrMagnitude > 0.01f)
            {
                escapeDirection = (open - body.position).normalized;
            }
            else
            {
                Vector2 toTarget = target ? ((Vector2)target.position - body.position).normalized : Random.insideUnitCircle.normalized;
                Vector2 side = Vector2.Perpendicular(toTarget);
                if (OldPath) escapeDirection = side * (stuckChecks % 2 == 0 ? -1f : 1f);
                // 길찾기가 가리키던 쪽으로 비킨다 (번갈아 비키면 제자리에서 왔다 갔다 한다). 두 번 넘게 안 되면 그때 반대쪽.
                else escapeDirection = side * ((Vector2.Dot(side, pathHeading) >= 0f) == (stuckChecks <= 2) ? 1f : -1f);
            }
            escapeUntil = Time.time + 0.5f;
        }

        public void TakeDamage(int amount, Vector2 hitDirection = default, bool critical = false)
        {
            if (!active) return;
            DamagedByPlayer?.Invoke(Mathf.Min(amount, health), transform.position);
            health -= amount;
            flashUntil = Time.time + 0.08f;
            knockback += hitDirection * (4f * (1f - knockbackResist));
            lastKnockTime = Time.time;
            SoundManager.Play(Sfx.Hit, 0.5f);
            DamageNumber.Show(transform.position, amount, critical);
            if (life) life.Hit();
            Particles.Burst(transform.position, effectColor, critical ? 6 : 3, 4f, 0.1f);
            HealthChanged?.Invoke(Mathf.Max(health, 0), healthMax);
            OnDamaged();
            if (health > 0) return;
            active = false;
            KilledByPlayer = true;
            SoundManager.Play(Sfx.EnemyDie, IsBoss ? 1f : 0.6f);
            Effects.Puff(transform.position, effectColor, transform.localScale.x * 2.2f);
            Particles.Burst(transform.position, effectColor, IsBoss ? 60 : 14, IsBoss ? 9f : 6f, IsBoss ? 0.22f : 0.15f);
            Died?.Invoke(this);
            Despawn();
        }

        // 자폭 등으로 스스로 사라진다. 처치 수·보상은 없다.
        protected void SelfDestruct()
        {
            if (!active) return;
            active = false;
            KilledByPlayer = false;
            Died?.Invoke(this);
            Despawn();
        }

        // 풀로 돌려보낸다. (웨이브 초기화 때도 사용)
        public void Despawn()
        {
            active = false;
            Died = null;
            HealthChanged = null;
            PoolManager.Release(this);
        }

        protected virtual void OnDamaged() { }

        void OnCollisionStay2D(Collision2D collision)
        {
            if (active && collision.collider.TryGetComponent(out PlayerHealth player))
                player.TakeDamage(contactDamage);
        }
    }
}

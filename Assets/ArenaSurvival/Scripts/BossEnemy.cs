using System.Collections;
using UnityEngine;

namespace ArenaSurvival
{
    public enum BossPattern { Ring, Charge, Spread, Spiral, Summon, Meteor, Nova }

    // 보스: 프리팹마다 정해진 패턴 목록을 차례로 쓰고, 패턴 사이에는 플레이어를 추적한다.
    // 체력이 절반 이하가 되면 2페이즈(더 빠르고 탄이 많아짐)로 바뀐다.
    //   Ring 원형 탄막 / Charge 돌진 / Spread 조준 부채꼴 / Spiral 회전 나선 탄막
    //   Summon 부하 소환 / Meteor 예고 후 운석 낙하 / Nova 천천히 퍼지는 두 겹 고리
    public class BossEnemy : EnemyBase
    {
        enum Mode { Idle, Chase, Charge }

        [SerializeField] Bullet bulletPrefab;
        [SerializeField] float bulletSpeed = 5.5f;
        [SerializeField] float chargeSpeedMultiplier = 5f;
        [SerializeField] BossPattern[] patterns = { BossPattern.Ring, BossPattern.Charge, BossPattern.Spread };
        Mode mode;
        Vector2 chargeDirection;
        bool phaseTwo;
        Coroutine pattern;
        WaveManager waves;

        public override bool IsBoss => true;
        public string BossName { get; private set; } = "BOSS";
        public bool PhaseTwo => phaseTwo;

        public void Setup(string bossName, int health, WaveManager waveManager)
        {
            BossName = bossName;
            waves = waveManager;
            SetMaxHealth(health);
            phaseTwo = false;
            mode = Mode.Idle;
            pattern = StartCoroutine(Pattern());
        }

        public override void Freeze()
        {
            base.Freeze();
            if (pattern != null) StopCoroutine(pattern);
            pattern = null;
        }

        protected override void Move()
        {
            float speed = Speed * (phaseTwo ? 1.3f : 1f);
            body.linearVelocity = mode switch
            {
                Mode.Chase => Steer((Vector2)target.position - body.position) * speed,
                Mode.Charge => chargeDirection * speed * chargeSpeedMultiplier,
                _ => Vector2.zero,
            };
        }

        // 패턴 사용 중(정지 상태)은 끼임으로 보지 않는다.
        protected override bool HoldingStill => mode == Mode.Idle;

        protected override void OnDamaged()
        {
            if (phaseTwo || HealthRatio > 0.5f) return;
            phaseTwo = true;
            tint = new Color(1f, 0.35f, 0.3f);
            SoundManager.Play(Sfx.BossRoar);
            CameraShake.Shake(0.4f, 0.5f);
        }

        IEnumerator Pattern()
        {
            yield return new WaitForSeconds(1f);
            int index = 0;
            while (Active)
            {
                mode = Mode.Chase;
                yield return new WaitForSeconds(phaseTwo ? 1.2f : 2f);
                yield return Run(patterns[index % patterns.Length]);
                index++;
            }
        }

        IEnumerator Run(BossPattern next)
        {
            switch (next)
            {
                case BossPattern.Ring:
                    yield return Telegraph(0.5f);
                    int ring = phaseTwo ? 22 : 14;
                    Ring(ring, 0f, 1f);
                    if (phaseTwo)
                    {
                        yield return new WaitForSeconds(0.35f);
                        Ring(ring, 180f / ring, 1f);
                    }
                    yield return new WaitForSeconds(0.6f);
                    break;

                case BossPattern.Charge:
                    yield return Telegraph(phaseTwo ? 0.5f : 0.75f);
                    chargeDirection = ((Vector2)target.position - body.position).normalized;
                    mode = Mode.Charge;
                    CameraShake.Shake(0.15f, 0.3f);
                    yield return new WaitForSeconds(0.6f);
                    mode = Mode.Idle;
                    yield return new WaitForSeconds(0.5f);
                    break;

                case BossPattern.Spread:
                    mode = Mode.Idle;
                    int volleys = phaseTwo ? 4 : 3;
                    for (int i = 0; i < volleys; i++)
                    {
                        Spread(phaseTwo ? 7 : 5, 12f);
                        yield return new WaitForSeconds(0.35f);
                    }
                    break;

                case BossPattern.Spiral:
                    // 제자리에서 회전하며 두 갈래(2페이즈는 세 갈래) 나선으로 쏜다.
                    yield return Telegraph(0.4f);
                    int arms = phaseTwo ? 3 : 2;
                    float spin = Random.Range(0f, 360f);
                    for (float t = 0f; t < 2.2f; t += 0.09f)
                    {
                        for (int a = 0; a < arms; a++) Shoot(spin + 360f * a / arms, 0.9f);
                        spin += 13f;
                        yield return new WaitForSeconds(0.09f);
                    }
                    break;

                case BossPattern.Summon:
                    // 부하를 주변에 불러낸다. (경고 표시 후 등장)
                    yield return Telegraph(0.6f);
                    int count = phaseTwo ? 4 : 3;
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 offset = Quaternion.Euler(0f, 0f, 360f * i / count) * Vector2.right * 2.5f;
                        waves.SpawnExtra(waves.MinionPrefab, body.position + offset, true);
                    }
                    SoundManager.Play(Sfx.BossRoar, 0.6f);
                    yield return new WaitForSeconds(0.8f);
                    break;

                case BossPattern.Meteor:
                    // 플레이어가 있는 곳과 그 주변에 낙하 지점을 예고하고, 잠시 뒤 떨어뜨린다.
                    mode = Mode.Idle;
                    int strikes = phaseTwo ? 5 : 3;
                    var points = new Vector2[strikes];
                    for (int i = 0; i < strikes; i++)
                    {
                        points[i] = (Vector2)target.position + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 3.5f);
                        Effects.SpawnWarning(points[i], 1.1f, 2.6f);
                    }
                    yield return new WaitForSeconds(1.1f);
                    foreach (var point in points)
                    {
                        Effects.Puff(point, new Color(1f, 0.5f, 0.15f), 3.2f, 0.35f);
                        if (Vector2.Distance(target.position, point) <= 1.3f) target.GetComponent<PlayerHealth>().TakeDamage(1);
                    }
                    CameraShake.Shake(0.35f, 0.3f);
                    SoundManager.Play(Sfx.EnemyDie);
                    yield return new WaitForSeconds(0.4f);
                    break;

                case BossPattern.Nova:
                    // 천천히 퍼지는 두 겹 고리: 틈으로 빠져나가야 한다.
                    yield return Telegraph(0.6f);
                    int novaCount = phaseTwo ? 30 : 24;
                    Ring(novaCount, 0f, 0.55f);
                    yield return new WaitForSeconds(0.45f);
                    Ring(novaCount, 180f / novaCount, 0.55f);
                    yield return new WaitForSeconds(0.6f);
                    break;
            }
        }

        IEnumerator Telegraph(float duration)
        {
            mode = Mode.Idle;
            var restore = tint;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                tint = Mathf.Repeat(t * 10f, 1f) < 0.5f ? new Color(1f, 1f, 0.55f) : restore;
                yield return null;
            }
            tint = phaseTwo ? new Color(1f, 0.35f, 0.3f) : (Color?)null;
        }

        void Ring(int count, float offset, float speedScale)
        {
            for (int i = 0; i < count; i++) Shoot(offset + 360f * i / count, speedScale);
            CameraShake.Shake(0.12f, 0.15f);
        }

        void Spread(int count, float step)
        {
            Vector2 aim = (Vector2)target.position - body.position;
            float center = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++) Shoot(center + (i - (count - 1) / 2f) * step, 1f);
        }

        void Shoot(float angle, float speedScale)
        {
            var rotation = Quaternion.Euler(0f, 0f, angle);
            Vector2 direction = rotation * Vector2.right;
            var bullet = PoolManager.Get(bulletPrefab, body.position + direction * transform.localScale.x * 0.55f, rotation);
            bullet.Launch(direction, bulletSpeed * speedScale * (phaseTwo ? 1.15f : 1f), 1);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (mode == Mode.Charge && !collision.rigidbody)
            {
                mode = Mode.Idle;
                CameraShake.Shake(0.35f, 0.25f);
            }
        }
    }
}

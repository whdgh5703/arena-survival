using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArenaSurvival
{
    // 현재 스테이지의 웨이브를 순서대로 진행한다. 적은 경고 표시 뒤에 풀에서 꺼내 생성한다.
    public class WaveManager : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] Vector2 spawnArea = new Vector2(22f, 11.5f);
        [SerializeField] float minSpawnDistance = 5f;
        [SerializeField] float bannerTime = 1.5f;
        [SerializeField] float clearDelay = 1f;
        [SerializeField] float timeBetweenWaves = 0.5f;
        // 적이 나타나기 전에 그 자리에 경고 표시를 보여주는 시간
        [SerializeField] float spawnWarning = 0.6f;
        readonly List<EnemyBase> alive = new List<EnemyBase>();
        Coroutine routine;
        bool waitingForUpgrade;
        StageData stage;
        WaveData currentWave;
        static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("Arena.Wave.Spawn");

        public StageData Stage => stage;
        public int CurrentWave { get; private set; }
        public int WaveCount => stage ? stage.Waves.Length : 0;
        public bool IsBossWave(int wave) => stage && wave >= 1 && wave <= stage.Waves.Length && stage.Waves[wave - 1].HasBoss;
        // 아직 나오지 않은 적 + 살아 있는 적
        public int Remaining { get; private set; }
        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;
        public event Action<int> RemainingChanged;
        public event Action<EnemyBase> EnemyKilled;
        public event Action<BossEnemy> BossSpawned;
        public event Action AllWavesCleared;
        public event Action UpgradeRequested;

        public void SetStage(StageData value) => stage = value;

        // 장애물에 오래 끼인 적을 옮길 위치로 생성 지점을 쓰게 한다.

        // startIndex: 이어하기일 때 시작할 웨이브(0부터)
        public void Begin(int startIndex = 0)
        {
            ResetRun();
            routine = StartCoroutine(Run(Mathf.Clamp(startIndex, 0, stage.Waves.Length - 1)));
        }

        IEnumerator Run(int startIndex)
        {
            for (int i = startIndex; i < stage.Waves.Length; i++)
            {
                currentWave = stage.Waves[i];
                CurrentWave = i + 1;
                Remaining = currentWave.Count;
                RemainingChanged?.Invoke(Remaining);
                WaveStarted?.Invoke(CurrentWave);
                SoundManager.Play(Sfx.WaveStart);
                yield return new WaitForSeconds(bannerTime);

                if (currentWave.HasBoss) SpawnBoss(currentWave);
                foreach (var prefab in BuildSpawnOrder(currentWave))
                {
                    StartCoroutine(SpawnAfterWarning(prefab, SpawnPoint(), currentWave.speedMultiplier, currentWave.healthMultiplier));
                    yield return new WaitForSeconds(currentWave.spawnInterval);
                }
                while (Remaining > 0) yield return null;

                WaveCleared?.Invoke(CurrentWave);
                if (i < stage.Waves.Length - 1)
                {
                    // "웨이브 클리어"를 잠깐 보여준 뒤 업그레이드 선택을 요청하고, 고를 때까지 기다린다.
                    yield return new WaitForSeconds(clearDelay);
                    waitingForUpgrade = true;
                    UpgradeRequested?.Invoke();
                    while (waitingForUpgrade) yield return null;
                    yield return new WaitForSeconds(timeBetweenWaves);
                }
            }
            routine = null;
            AllWavesCleared?.Invoke();
        }

        List<EnemyBase> BuildSpawnOrder(WaveData wave)
        {
            var order = new List<EnemyBase>();
            foreach (var group in wave.groups)
                for (int i = 0; i < group.count; i++) order.Add(group.prefab);
            // 여러 종류가 섞여서 나오도록 순서를 섞는다.
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        // 경고 표시를 먼저 띄우고, 잠시 뒤 그 자리에 적을 꺼낸다. (갑자기 몸에 붙어 나타나지 않도록)
        IEnumerator SpawnAfterWarning(EnemyBase prefab, Vector2 position, float speedMultiplier, float healthMultiplier)
        {
            Effects.SpawnWarning(position, spawnWarning);
            yield return new WaitForSeconds(spawnWarning);
            Spawn(prefab, position, speedMultiplier, healthMultiplier);
        }

        EnemyBase Spawn(EnemyBase prefab, Vector2 position, float speedMultiplier, float healthMultiplier)
        {
            using (SpawnMarker.Auto())
            {
                var enemy = PoolManager.Get(prefab, position, Quaternion.identity);
                enemy.Init(player, speedMultiplier, healthMultiplier);
                enemy.Died += OnEnemyDied;
                alive.Add(enemy);
                return enemy;
            }
        }

        // 웨이브 목록에 없던 적을 추가로 꺼낸다. (분열체가 갈라질 때, 보스가 부하를 부를 때)
        public void SpawnExtra(EnemyBase prefab, Vector2 position, bool warn)
        {
            if (!prefab || currentWave == null) return;
            Remaining++;
            RemainingChanged?.Invoke(Remaining);
            if (warn) StartCoroutine(SpawnAfterWarning(prefab, ClampToArena(position), currentWave.speedMultiplier, currentWave.healthMultiplier));
            else Spawn(prefab, ClampToArena(position), currentWave.speedMultiplier, currentWave.healthMultiplier);
        }

        // 기본 몬스터 중 하나 (보스 소환용)
        public EnemyBase MinionPrefab => currentWave != null && currentWave.groups.Length > 0 ? currentWave.groups[0].prefab : null;

        Vector2 ClampToArena(Vector2 p)
        {
            Vector2 half = spawnArea * 0.5f;
            return new Vector2(Mathf.Clamp(p.x, -half.x, half.x), Mathf.Clamp(p.y, -half.y, half.y));
        }

        void SpawnBoss(WaveData wave)
        {
            var boss = (BossEnemy)Spawn(wave.boss, new Vector2(0f, spawnArea.y * 0.5f - 1.5f), 1f, 1f);
            boss.Setup(wave.bossName, wave.bossHealth, this);
            SoundManager.Play(Sfx.BossRoar);
            CameraShake.Shake(0.3f, 0.6f);
            BossSpawned?.Invoke(boss);
        }

        void OnEnemyDied(EnemyBase enemy)
        {
            // 분열체는 죽으면서 작은 적 여러 마리로 갈라진다.
            if (enemy is SplitterEnemy splitter && splitter.KilledByPlayer)
                for (int i = 0; i < splitter.ChildCount; i++)
                    SpawnExtra(splitter.ChildPrefab, (Vector2)enemy.transform.position + Random.insideUnitCircle * 0.6f, false);
            alive.Remove(enemy);
            Remaining--;
            RemainingChanged?.Invoke(Remaining);
            EnemyKilled?.Invoke(enemy);
        }

        // 아레나 가장자리 중 플레이어와 충분히 떨어진 지점을 고른다.
        Vector2 SpawnPoint()
        {
            Vector2 half = spawnArea * 0.5f;
            Vector2 point = Vector2.zero;
            for (int attempt = 0; attempt < 15; attempt++)
            {
                float x = Random.Range(-half.x, half.x);
                float y = Random.Range(-half.y, half.y);
                switch (Random.Range(0, 4))
                {
                    case 0: point = new Vector2(-half.x, y); break;
                    case 1: point = new Vector2(half.x, y); break;
                    case 2: point = new Vector2(x, -half.y); break;
                    default: point = new Vector2(x, half.y); break;
                }
                if (Vector2.Distance(point, player.position) >= minSpawnDistance) break;
            }
            return point;
        }

        // 업그레이드를 고른 뒤 다음 웨이브로 진행한다.
        public void Continue() => waitingForUpgrade = false;

        public void Stop()
        {
            waitingForUpgrade = false;
            // 웨이브 진행과 아직 나오지 않은(경고 중인) 적 생성까지 모두 멈춘다.
            StopAllCoroutines();
            routine = null;
            foreach (var enemy in alive)
                if (enemy) enemy.Freeze();
        }

        public void ResetRun()
        {
            Stop();
            foreach (var enemy in alive)
                if (enemy) enemy.Despawn();
            alive.Clear();
            CurrentWave = 0;
            currentWave = null;
            Remaining = 0;
            RemainingChanged?.Invoke(Remaining);
        }
    }
}

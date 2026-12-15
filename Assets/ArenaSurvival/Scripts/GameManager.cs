using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArenaSurvival
{
    // 게임 상태를 전환하고 한 판의 기록·저장을 관리한다.
    // Title → Lobby → Playing ⇄ (Upgrade / Bag / Paused) → Victory / GameOver → Lobby 또는 재시작
    public class GameManager : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] WaveManager waves;
        [SerializeField] UpgradeManager upgrades;
        [SerializeField] InventoryManager inventory;
        [SerializeField] LootManager loot;
        [SerializeField] PickupFeed feed;
        [SerializeField] ShopManager shop;
        [SerializeField] ArenaTheme theme;
        // 스테이지(행성) 목록: 1 초원 → 2 빙하 → 3 화염
        [SerializeField] StageData[] stages;
        readonly List<string> runUpgrades = new List<string>();
        readonly List<ItemInstance> runItems = new List<ItemInstance>();
        // 사망·승리 직후 슬로모션이 도는 동안은 입력을 막는다.
        bool ending;

        public GameState State { get; private set; } = GameState.Title;
        public bool Playing => State == GameState.Playing;
        public int Kills { get; private set; }
        public float PlayTime { get; private set; }
        public bool NewRecord { get; private set; }
        // 지금 화면에 떠 있는 업그레이드 후보 3개
        public UpgradeData[] OfferedUpgrades { get; private set; }
        public IReadOnlyList<ItemInstance> RunItems => runItems;
        public int RunUpgradeCount => runUpgrades.Count;
        public bool CanContinue => SaveSystem.Data.run.active;
        public StageData[] Stages => stages;
        // 로비에서 고른 스테이지, 지금 진행 중인 스테이지
        public int SelectedStage { get; private set; }
        public int CurrentStage { get; private set; }
        public int StagesUnlocked => Mathf.Clamp(SaveSystem.Data.stagesUnlocked, 1, stages.Length);
        public int RunGold => loot.RunGold;
        // 이번 판으로 새 스테이지가 열렸는지 (결과 화면 안내용)
        public bool UnlockedNewStage { get; private set; }
        public event Action StageSelected;
        public event Action<GameState> StateChanged;
        public event Action<int> KillsChanged;

        void OnEnable()
        {
            player.Health.Died += OnPlayerDied;
            waves.AllWavesCleared += OnAllWavesCleared;
            waves.EnemyKilled += OnEnemyKilled;
            waves.UpgradeRequested += OfferUpgrades;
            waves.WaveCleared += OnWaveCleared;
            waves.BossSpawned += OnBossSpawned;
            loot.ItemPicked += runItems.Add;
        }

        void OnDisable()
        {
            player.Health.Died -= OnPlayerDied;
            waves.AllWavesCleared -= OnAllWavesCleared;
            waves.EnemyKilled -= OnEnemyKilled;
            waves.UpgradeRequested -= OfferUpgrades;
            waves.WaveCleared -= OnWaveCleared;
            waves.BossSpawned -= OnBossSpawned;
            loot.ItemPicked -= runItems.Add;
            Time.timeScale = 1f;
        }

        void Start()
        {
            SelectedStage = StagesUnlocked - 1;
            theme.Apply(stages[SelectedStage]);
            player.ResetRun(inventory.GetBonus());
            ChangeState(GameState.Title);
        }

        void Update()
        {
            if (Playing) PlayTime += Time.deltaTime;

            var keyboard = Keyboard.current;
            if (keyboard == null || ending) return;
            switch (State)
            {
                case GameState.Title:
                    if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) OpenLobby();
                    break;
                case GameState.Lobby:
                    if (keyboard.enterKey.wasPressedThisFrame) StartGame();
                    else if (keyboard.escapeKey.wasPressedThisFrame) ReturnToTitle();
                    else if (keyboard.leftArrowKey.wasPressedThisFrame) SelectStage(-1);
                    else if (keyboard.rightArrowKey.wasPressedThisFrame) SelectStage(1);
                    break;
                case GameState.Playing:
                    if (keyboard.tabKey.wasPressedThisFrame) OpenBag();
                    else if (keyboard.escapeKey.wasPressedThisFrame) Pause();
                    break;
                case GameState.Paused:
                    if (keyboard.escapeKey.wasPressedThisFrame) Resume();
                    break;
                case GameState.Bag:
                    if (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame) CloseBag();
                    break;
                case GameState.Upgrade:
                    if (keyboard.digit1Key.wasPressedThisFrame) ChooseUpgrade(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame) ChooseUpgrade(1);
                    else if (keyboard.digit3Key.wasPressedThisFrame) ChooseUpgrade(2);
                    break;
                case GameState.Victory:
                case GameState.GameOver:
                    if (keyboard.rKey.wasPressedThisFrame) StartGame();
                    break;
            }
        }

        // 창이 비활성화되면(다른 프로그램으로 전환) 자동으로 일시정지한다.
        public static bool PauseOnFocusLoss = true;

        void OnApplicationFocus(bool focused)
        {
            if (!focused && PauseOnFocusLoss && Playing && !ending) Pause();
        }

        public void Pause()
        {
            if (!Playing || ending) return;
            player.Freeze();
            Time.timeScale = 0f;
            ChangeState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            player.Begin();
            ChangeState(GameState.Playing);
        }

        // 일시정지 메뉴에서 나가기: 마지막 웨이브 클리어 시점의 중간 저장은 남겨 둔다(CONTINUE 가능).
        public void QuitToTitle()
        {
            if (State != GameState.Paused) return;
            ReturnToTitle();
        }

        // 로비에서 스테이지를 고른다. 아직 열리지 않은 스테이지는 고를 수 없다.
        public void SelectStage(int delta)
        {
            int next = Mathf.Clamp(SelectedStage + delta, 0, StagesUnlocked - 1);
            if (next == SelectedStage) return;
            SelectedStage = next;
            theme.Apply(stages[SelectedStage]);
            SoundManager.Play(Sfx.Select, 0.6f);
            StageSelected?.Invoke();
        }

        public void PreviousStage() => SelectStage(-1);
        public void NextStage() => SelectStage(1);

        // 자동 테스트용: 모든 스테이지를 열고 고른다.
        public void ForceStage(int index)
        {
            SaveSystem.Data.stagesUnlocked = Mathf.Max(SaveSystem.Data.stagesUnlocked, index + 1);
            SelectedStage = Mathf.Clamp(index, 0, stages.Length - 1);
            theme.Apply(stages[SelectedStage]);
            StageSelected?.Invoke();
        }

        public void OpenLobby()
        {
            StopAllCoroutines();
            ending = false;
            Time.timeScale = 1f;
            ClearField();
            player.ResetRun(inventory.GetBonus());
            ChangeState(GameState.Lobby);
        }

        public void ReturnToTitle()
        {
            StopAllCoroutines();
            ending = false;
            Time.timeScale = 1f;
            ClearField();
            ChangeState(GameState.Title);
        }

        // 새 게임: 저장된 진행 상황(이어하기)은 지운다.
        public void StartGame()
        {
            ClearRunSave();
            BeginRun(SelectedStage, 0, null, 0, 0, 0f, 0);
        }

        // 이어하기: 저장된 웨이브부터, 고른 업그레이드와 체력을 되살려 시작한다.
        public void ContinueGame()
        {
            var run = SaveSystem.Data.run;
            if (!run.active) return;
            BeginRun(Mathf.Clamp(run.stage, 0, stages.Length - 1), run.nextWave, run.upgrades, run.health, run.kills, run.playTime, run.gold);
        }

        void BeginRun(int stage, int startWave, List<string> savedUpgrades, int health, int kills, float playTime, int gold)
        {
            CurrentStage = stage;
            SelectedStage = stage;
            waves.SetStage(stages[stage]);
            theme.Apply(stages[stage]);
            loot.GoldMultiplier = stages[stage].GoldMultiplier;
            loot.RunGold = gold;
            UnlockedNewStage = false;
            StopAllCoroutines();
            ending = false;
            Time.timeScale = 1f;
            ClearField();
            runUpgrades.Clear();
            runItems.Clear();
            NewRecord = false;
            Kills = kills;
            PlayTime = playTime;
            KillsChanged?.Invoke(Kills);
            player.ResetRun(inventory.GetBonus());
            if (savedUpgrades != null)
            {
                foreach (var name in savedUpgrades)
                {
                    var upgrade = upgrades.Find(name);
                    if (!upgrade) continue;
                    upgrades.Apply(upgrade);
                    runUpgrades.Add(name);
                }
                if (health > 0) player.Health.SetCurrent(health);
            }
            player.Begin();
            ChangeState(GameState.Playing);
            waves.Begin(startWave);
        }

        // 웨이브 클리어 후: 게임을 멈추고 업그레이드 후보 3개를 보여준다.
        void OfferUpgrades()
        {
            if (!Playing) return;
            OfferedUpgrades = upgrades.Roll(3);
            player.Freeze();
            Time.timeScale = 0f;
            ChangeState(GameState.Upgrade);
        }

        // 카드 클릭 또는 1·2·3 키로 호출된다.
        public void ChooseUpgrade(int index)
        {
            if (State != GameState.Upgrade || index < 0 || index >= OfferedUpgrades.Length) return;
            var upgrade = OfferedUpgrades[index];
            upgrades.Apply(upgrade);
            runUpgrades.Add(upgrade.name);
            SoundManager.Play(Sfx.Select);
            SaveRun();
            Time.timeScale = 1f;
            player.Begin();
            ChangeState(GameState.Playing);
            waves.Continue();
        }

        // 업그레이드를 고를 때마다 진행 상황을 저장해 둔다. (게임을 꺼도 이어하기 가능)
        void SaveRun()
        {
            var run = SaveSystem.Data.run;
            run.active = true;
            run.stage = CurrentStage;
            run.gold = loot.RunGold;
            run.nextWave = waves.CurrentWave;   // CurrentWave는 1부터 → 다음 웨이브의 인덱스와 같다
            run.upgrades = new List<string>(runUpgrades);
            run.health = player.Health.Current;
            run.kills = Kills;
            run.playTime = PlayTime;
            SaveSystem.Save();
        }

        static void ClearRunSave()
        {
            SaveSystem.Data.run = new RunSave();
            SaveSystem.Save();
        }

        // TAB: 게임을 멈추고 가방 창을 연다.
        public void OpenBag()
        {
            if (!Playing) return;
            player.Freeze();
            Time.timeScale = 0f;
            ChangeState(GameState.Bag);
        }

        public void CloseBag()
        {
            if (State != GameState.Bag) return;
            Time.timeScale = 1f;
            player.Begin();
            ChangeState(GameState.Playing);
        }

        // 전투 중 가방에서 장착/해제했을 때: 이번 판 업그레이드는 그대로 두고 장비 효과만 바로 반영한다.
        public void ApplyEquipmentInBattle()
        {
            if (State != GameState.Bag && !Playing) return;
            player.ChangeEquipment(inventory.GetBonus());
        }

        // 전투 중 가방에서 버린 장비는 플레이어 발밑에 떨어진다.
        public void DropFromBag(int index)
        {
            var item = inventory.TakeFromBag(index);
            if (item == null) return;
            loot.Spawn(item, player.transform.position, true);
            SoundManager.Play(Sfx.Drop);
        }

        // 가방에서 여러 개를 한 번에 버린다: 플레이어 둘레에 둥글게 떨어뜨린다.
        public int DropManyFromBag(IEnumerable<int> indices)
        {
            var sorted = new List<int>(indices);
            sorted.Sort((a, b) => b.CompareTo(a));   // 뒤 칸부터 꺼내야 번호가 밀리지 않는다
            int count = 0;
            foreach (int index in sorted)
            {
                var item = inventory.TakeFromBag(index);
                if (item == null) continue;
                float angle = count * 2.4f;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (0.7f + 0.12f * count);
                loot.Spawn(item, (Vector2)player.transform.position + offset, true);
                count++;
            }
            if (count > 0) SoundManager.Play(Sfx.Drop);
            return count;
        }

        void OnEnemyKilled(EnemyBase enemy)
        {
            // 자폭처럼 스스로 사라진 적은 처치 수·보상이 없다.
            if (!Playing || !enemy.KilledByPlayer) return;
            Kills++;
            KillsChanged?.Invoke(Kills);
            loot.RollDrop(enemy);
        }

        // 웨이브가 끝나면 남은 장비를 플레이어 쪽으로 모은다.
        void OnWaveCleared(int wave)
        {
            loot.Vacuum();
            SaveSystem.Save();   // 모은 골드를 저장해 둔다.
        }

        void OnPlayerDied() => StartCoroutine(EndRunRoutine(GameState.GameOver, 1f));
        void OnAllWavesCleared() => StartCoroutine(EndRunRoutine(GameState.Victory, 1.2f));

        // 사망·승리 직후 잠깐 슬로모션을 보여준 뒤 결과 화면으로 넘어간다.
        IEnumerator EndRunRoutine(GameState result, float slowTime)
        {
            if (!Playing || ending) yield break;
            ending = true;
            waves.Stop();
            player.Freeze();
            Time.timeScale = 0.25f;
            yield return new WaitForSecondsRealtime(slowTime);
            Time.timeScale = 1f;
            ending = false;
            EndRun(result);
        }

        void OnBossSpawned(BossEnemy boss) => boss.Died += OnBossDied;

        // 보스 처치: 짧은 슬로모션 + 큰 흔들림
        void OnBossDied(EnemyBase boss)
        {
            CameraShake.Shake(0.6f, 0.6f);
            Effects.Puff(boss.transform.position, boss.BaseColor, 9f, 0.6f);
            StartCoroutine(SlowMotion(0.3f, 0.8f));
        }

        IEnumerator SlowMotion(float scale, float duration)
        {
            if (!Playing || ending) yield break;
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(duration);
            // 그사이 업그레이드 창 등으로 상태가 바뀌었다면 건드리지 않는다.
            if (Playing && !ending) Time.timeScale = 1f;
        }

        void EndRun(GameState result)
        {
            if (!Playing) return;
            waves.Stop();
            player.Freeze();
            DestroyBullets();
            UpdateRecords(result == GameState.Victory);
            ClearRunSave();
            // 판이 끝나면 상점 진열이 바뀐다.
            shop.Restock();
            Wallet.Notify();
            // 결과 화면 뒤로 획득 문구가 비치지 않게 지운다.
            feed.Clear();
            ChangeState(result);
        }

        void UpdateRecords(bool won)
        {
            var save = SaveSystem.Data;
            NewRecord = false;
            if (waves.CurrentWave > save.BestWave(CurrentStage)) { save.SetBestWave(CurrentStage, waves.CurrentWave); NewRecord = true; }
            if (waves.CurrentWave > save.bestWave) save.bestWave = waves.CurrentWave;
            // 스테이지를 클리어하면 다음 행성이 열린다.
            if (won && CurrentStage + 1 < stages.Length && save.stagesUnlocked < CurrentStage + 2)
            {
                save.stagesUnlocked = CurrentStage + 2;
                UnlockedNewStage = true;
            }
            if (Kills > save.bestKills) { save.bestKills = Kills; NewRecord = true; }
            if (won)
            {
                save.clears++;
                if (save.fastestClear <= 0f || PlayTime < save.fastestClear) { save.fastestClear = PlayTime; NewRecord = true; }
            }
            SaveSystem.Save();
        }

        void ClearField()
        {
            waves.ResetRun();
            loot.Clear();
            feed.Clear();
            DestroyBullets();
        }

        static void DestroyBullets()
        {
            foreach (var bullet in FindObjectsByType<Bullet>())
                bullet.Despawn();
        }

        void ChangeState(GameState next)
        {
            State = next;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            StateChanged?.Invoke(next);
        }
    }
}

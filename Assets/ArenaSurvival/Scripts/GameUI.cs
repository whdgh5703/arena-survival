using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArenaSurvival
{
    public class GameUI : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] WaveManager waves;
        [SerializeField] PlayerController player;
        [SerializeField] InventoryManager inventory;
        [SerializeField] InventoryView inventoryView;
        [Header("Panels")]
        [SerializeField] GameObject titlePanel;
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject resultPanel;
        [SerializeField] GameObject upgradePanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] SettingsPanel settingsPanel;
        [Header("Title")]
        [SerializeField] GameObject continueButton;
        [SerializeField] TMP_Text titleRecordText;
        [Header("HUD")]
        [SerializeField] RectTransform healthFill;
        [SerializeField] TMP_Text healthText;
        [SerializeField] RectTransform dashFill;
        [SerializeField] TMP_Text waveText;
        [SerializeField] TMP_Text enemiesText;
        [SerializeField] TMP_Text killsText;
        [SerializeField] TMP_Text bagText;
        [SerializeField] TMP_Text goldText;
        [SerializeField] TMP_Text bannerText;
        [SerializeField] StatsPanel statsPanel;
        [SerializeField] TMP_Text tipText;
        [SerializeField] Image vignette;
        [SerializeField] Texture2D crosshair;
        [Header("Boss")]
        [SerializeField] GameObject bossPanel;
        [SerializeField] TMP_Text bossName;
        [SerializeField] RectTransform bossFill;
        [Header("Upgrade Cards")]
        [SerializeField] Image[] cardStripes;
        [SerializeField] TMP_Text[] cardTitles;
        [SerializeField] Image[] cardIcons;
        [SerializeField] Image resultPlanet;
        [SerializeField] TMP_Text[] cardDescriptions;
        [Header("Result")]
        [SerializeField] TMP_Text resultTitle;
        [SerializeField] TMP_Text resultStats;
        [SerializeField] TMP_Text resultItems;
        Coroutine bannerRoutine;
        Coroutine tipRoutine;
        BossEnemy boss;
        int lastHealth;
        float hurtFlash;

        void OnEnable()
        {
            game.StateChanged += ShowState;
            game.KillsChanged += ShowKills;
            waves.WaveStarted += OnWaveStarted;
            waves.WaveCleared += OnWaveCleared;
            waves.RemainingChanged += ShowRemaining;
            waves.BossSpawned += OnBossSpawned;
            player.Health.HealthChanged += ShowHealth;
            player.Stats.Changed += ShowStats;
            inventory.Changed += ShowBag;
            Loc.Changed += OnLanguageChanged;
            Wallet.Changed += ShowGold;
        }

        void OnDisable()
        {
            game.StateChanged -= ShowState;
            game.KillsChanged -= ShowKills;
            waves.WaveStarted -= OnWaveStarted;
            waves.WaveCleared -= OnWaveCleared;
            waves.RemainingChanged -= ShowRemaining;
            waves.BossSpawned -= OnBossSpawned;
            player.Health.HealthChanged -= ShowHealth;
            player.Stats.Changed -= ShowStats;
            inventory.Changed -= ShowBag;
            Loc.Changed -= OnLanguageChanged;
            Wallet.Changed -= ShowGold;
        }

        void ShowGold() => goldText.text = Loc.Format("hud.gold", game.Playing || game.State == GameState.Upgrade ? game.RunGold : Wallet.Gold);

        // 언어가 바뀌면 지금 보이는 글자를 모두 다시 그린다.
        void OnLanguageChanged()
        {
            ShowHealth(player.Health.Current, player.Health.Max);
            ShowKills(game.Kills);
            ShowRemaining(waves.Remaining);
            ShowStats();
            ShowBag();
            ShowGold();
            if (waves.CurrentWave > 0) waveText.text = Loc.Format("hud.wave", waves.CurrentWave, waves.WaveCount);
            if (boss) bossName.text = Loc.Get("boss." + boss.BossName) + (boss.PhaseTwo ? Loc.Get("boss.enraged") : "");
            if (game.State == GameState.Title) ShowTitle();
            if (game.State == GameState.Upgrade) ShowCards(game.OfferedUpgrades);
            if (game.State == GameState.Victory || game.State == GameState.GameOver) ShowResult(game.State == GameState.Victory);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f11Key.wasPressedThisFrame) Settings.Fullscreen = !Settings.Fullscreen;
            if (!hudPanel.activeSelf)
            {
                vignette.color = Color.clear;
                return;
            }
            dashFill.anchorMax = new Vector2(player.DashReady, 1f);

            // 체력이 낮으면 화면 가장자리가 붉게 맥박친다. 맞을 때도 잠깐 붉어진다.
            float danger = player.Health.Current <= 1 || player.Health.Ratio <= 0.34f
                ? 0.35f + Mathf.Sin(Time.unscaledTime * 6f) * 0.15f : 0f;
            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.unscaledDeltaTime * 1.5f);
            vignette.color = new Color(0.9f, 0.05f, 0.05f, Mathf.Max(danger, hurtFlash));
        }

        void ShowState(GameState state)
        {
            titlePanel.SetActive(state == GameState.Title);
            pausePanel.SetActive(state == GameState.Paused);
            if (state != GameState.Paused && state != GameState.Title) settingsPanel.Close();
            // 전투 중에는 조준점 커서, 메뉴에서는 기본 커서
            if (state == GameState.Playing) Cursor.SetCursor(crosshair, new Vector2(crosshair.width / 2f, crosshair.height / 2f), CursorMode.Auto);
            else Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            bool inRun = state == GameState.Playing || state == GameState.Upgrade || state == GameState.Bag || state == GameState.Paused;
            hudPanel.SetActive(inRun);
            upgradePanel.SetActive(state == GameState.Upgrade);
            if (!inRun) HideBoss();

            if (state == GameState.Lobby) inventoryView.Open(InventoryView.Mode.Lobby);
            else if (state == GameState.Bag) inventoryView.Open(InventoryView.Mode.Battle);
            else inventoryView.Close();

            if (state == GameState.Title) ShowTitle();
            if (state == GameState.Upgrade || state == GameState.Bag || state == GameState.Paused) HideBanner();
            // 메뉴가 열리면 조작 안내는 숨긴다.
            if (state != GameState.Playing && tipRoutine != null)
            {
                StopCoroutine(tipRoutine);
                tipRoutine = null;
                tipText.gameObject.SetActive(false);
            }
            if (state == GameState.Upgrade) ShowCards(game.OfferedUpgrades);
            if (state == GameState.Playing) { ShowBag(); ShowGold(); }

            bool finished = state == GameState.Victory || state == GameState.GameOver;
            resultPanel.SetActive(finished);
            if (finished) ShowResult(state == GameState.Victory);
        }

        void ShowTitle()
        {
            continueButton.SetActive(game.CanContinue);
            // CONTINUE가 없으면 SETTINGS 버튼을 그 자리로 올려 빈 칸이 생기지 않게 한다.
            var settingsButton = (RectTransform)continueButton.transform.parent.Find("SettingsButton");
            if (settingsButton) settingsButton.anchoredPosition = new Vector2(0f, game.CanContinue ? -190f : -115f);
            var save = SaveSystem.Data;
            int unlocked = game.StagesUnlocked;
            titleRecordText.text = save.bestWave > 0
                ? Loc.Format("title.record", unlocked, game.Stages.Length, save.BestWave(unlocked - 1), save.bestKills, save.clears, Wallet.Gold)
                : "";
        }

        void ShowResult(bool won)
        {
            HideBanner();
            resultTitle.text = Loc.Get(won ? "result.victory" : "result.gameOver");
            var planet = game.Stages[game.CurrentStage].Planet;
            resultPlanet.sprite = planet;
            resultPlanet.enabled = planet;
            resultPlanet.color = won ? Color.white : new Color(0.55f, 0.45f, 0.45f);
            resultTitle.color = won ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.35f, 0.35f);
            int seconds = Mathf.FloorToInt(game.PlayTime);
            resultStats.text = $"<size=80%>{Loc.Format("stage.label", game.CurrentStage + 1, Loc.Get(game.Stages[game.CurrentStage].NameKey))}</size>\n" +
                Loc.Format("result.stats", waves.CurrentWave, waves.WaveCount, game.Kills, seconds / 60, seconds % 60) +
                "\n" + Loc.Format("result.gold", game.RunGold) +
                (game.NewRecord ? $"\n<color=#FFD54A>{Loc.Get("result.newRecord")}</color>" : "") +
                (game.UnlockedNewStage ? $"\n<color=#6BD8FF>{Loc.Format("result.unlocked", game.CurrentStage + 2, Loc.Get(game.Stages[game.CurrentStage + 1].NameKey))}</color>" : "");

            // 이번 판에 주운 장비를 등급별로 보여준다.
            var counts = new int[4];
            foreach (var item in game.RunItems) counts[(int)item.grade]++;
            string items = Loc.Format("result.items", game.RunItems.Count);
            for (int g = 3; g >= 0; g--)
            {
                if (counts[g] == 0) continue;
                var grade = (ItemGrade)g;
                items += $"   <color=#{ColorUtility.ToHtmlStringRGB(Grades.Color(grade))}>{Grades.Name(grade)} x{counts[g]}</color>";
            }
            resultItems.text = items;
        }

        void ShowHealth(int current, int max)
        {
            if (current < lastHealth) hurtFlash = 0.45f;
            lastHealth = current;
            healthText.text = Loc.Format("hud.hp", current, max);
            healthFill.anchorMax = new Vector2(max > 0 ? (float)current / max : 0f, 1f);
        }

        void ShowCards(UpgradeData[] offered)
        {
            for (int i = 0; i < cardTitles.Length; i++)
            {
                bool has = i < offered.Length;
                cardTitles[i].transform.parent.gameObject.SetActive(has);
                if (!has) continue;
                cardTitles[i].text = Loc.UpgradeName(offered[i]);
                // 설명 아래에 "지금 → 고른 뒤" 수치를 같이 보여준다. (예: 치명타 5% → 20%)
                string preview = player.Stats.UpgradePreview(offered[i]);
                cardDescriptions[i].text = Loc.UpgradeDesc(offered[i]) + (preview == "" ? "" : "\n\n<size=115%><b>" + preview + "</b></size>");
                cardStripes[i].color = offered[i].Color;
                cardIcons[i].sprite = offered[i].Icon;
                cardIcons[i].enabled = offered[i].Icon;
            }
        }

        void ShowStats() => statsPanel.Show(player.Stats.Values());
        void ShowKills(int kills) => killsText.text = Loc.Format("hud.kills", kills);
        void ShowRemaining(int remaining) => enemiesText.text = Loc.Format("hud.enemies", remaining);

        void ShowBag()
        {
            bagText.text = Loc.Format("hud.bag", inventory.Bag.Count, inventory.Capacity);
            bagText.color = inventory.IsFull ? new Color(1f, 0.45f, 0.4f) : new Color(0.75f, 0.8f, 0.9f);
        }

        void OnBossSpawned(BossEnemy spawned)
        {
            boss = spawned;
            bossName.text = Loc.Get("boss." + boss.BossName);
            bossPanel.SetActive(true);
            bossFill.anchorMax = Vector2.one;
            boss.HealthChanged += ShowBossHealth;
            boss.Died += OnBossDied;
        }

        void ShowBossHealth(int current, int max)
        {
            bossFill.anchorMax = new Vector2(max > 0 ? (float)current / max : 0f, 1f);
            if (boss) bossName.text = Loc.Get("boss." + boss.BossName) + (boss.PhaseTwo ? Loc.Get("boss.enraged") : "");
        }

        void OnBossDied(EnemyBase _)
        {
            HideBoss();
            ShowBanner(Loc.Get("banner.bossDefeated"), new Color(1f, 0.8f, 0.3f));
        }

        void HideBoss()
        {
            if (boss)
            {
                boss.HealthChanged -= ShowBossHealth;
                boss.Died -= OnBossDied;
            }
            boss = null;
            bossPanel.SetActive(false);
        }

        void OnWaveStarted(int wave)
        {
            waveText.text = Loc.Format("hud.wave", wave, waves.WaveCount);
            string message = waves.IsBossWave(wave) ? Loc.Get(wave == waves.WaveCount ? "banner.finalBoss" : "banner.bossWave") : Loc.Format("banner.wave", wave);
            // 첫 웨이브에는 어느 행성인지 함께 알려준다.
            if (wave == 1) message = $"<size=55%>{Loc.Format("stage.label", game.CurrentStage + 1, Loc.Get(game.Stages[game.CurrentStage].NameKey))}</size>\n{message}";
            ShowBanner(message, waves.IsBossWave(wave) ? new Color(1f, 0.4f, 0.35f) : Color.white);
            // 처음 하는 사람을 위해 첫 웨이브에 조작 안내를 띄운다. (아직 기록이 없을 때)
            if (wave == 1 && SaveSystem.Data.bestWave == 0)
            {
                if (tipRoutine != null) StopCoroutine(tipRoutine);
                tipRoutine = StartCoroutine(Tip());
            }
        }

        IEnumerator Tip()
        {
            tipText.gameObject.SetActive(true);
            const float duration = 9f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                var c = tipText.color;
                c.a = t < 0.5f ? t / 0.5f : t > duration - 1f ? duration - t : 1f;
                tipText.color = c;
                yield return null;
            }
            tipText.gameObject.SetActive(false);
            tipRoutine = null;
        }

        void OnWaveCleared(int wave)
        {
            if (wave < waves.WaveCount) ShowBanner(Loc.Get("banner.clear"), new Color(0.5f, 1f, 0.6f));
        }

        void ShowBanner(string message, Color color)
        {
            HideBanner();
            bannerRoutine = StartCoroutine(Banner(message, color));
        }

        void HideBanner()
        {
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = null;
            bannerText.gameObject.SetActive(false);
        }

        // 크게 나타났다가 서서히 사라지는 웨이브 안내 문구
        IEnumerator Banner(string message, Color color)
        {
            bannerText.gameObject.SetActive(true);
            bannerText.text = message;
            const float duration = 1.4f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / duration;
                float scale = Mathf.Lerp(1.4f, 1f, Mathf.Clamp01(p * 4f));
                bannerText.transform.localScale = Vector3.one * scale;
                color.a = p < 0.7f ? 1f : Mathf.InverseLerp(1f, 0.7f, p);
                bannerText.color = color;
                yield return null;
            }
            bannerText.gameObject.SetActive(false);
            bannerRoutine = null;
        }
    }
}

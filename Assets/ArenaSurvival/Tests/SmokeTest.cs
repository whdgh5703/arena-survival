using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ArenaSurvival.Tests
{
    // 실행 인자에 -smoketest 가 있을 때만 동작하는 자동 플레이 테스트. (실제 세이브 대신 smoke_save.json 사용)
    // 가상 키보드·마우스 입력과 공개 메서드 호출로 기능을 하나씩 확인하고 화면을 캡처한다.
    //   -smoketest          : 로비 장착/삭제, 대시, 가방 버리기, 전설 연출, 가방 가득 참, 업그레이드, 결과·기록
    //   -smoketest win      : 체력을 크게 올려 10웨이브(보스 2번)와 승리 화면까지
    //   -smoketest resume1  : 1웨이브 클리어 후 업그레이드를 고르고 종료 (중간 저장)
    //   -smoketest resume2  : 타이틀의 CONTINUE로 이어하기가 되는지 확인
    //   -smoketest bench    : 9웨이브·같은 업그레이드로 40초 전투를 측정 (-nopool 을 붙이면 생성·파괴 방식과 비교)
    public class SmokeTest : MonoBehaviour
    {
        string mode = "";
        string outDir;
        GameManager game;
        WaveManager waves;
        InventoryManager inventory;
        LootManager loot;
        InventoryView view;
        PlayerController player;
        Camera cam;
        int picks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PrepareSave()
        {
            string mode = Mode();
            if (mode == null) return;
            // resume2는 resume1이 남긴 중간 저장을 읽어야 하므로 지우지 않는다.
            if (mode != "resume2") SaveSystem.DeleteFile();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string mode = Mode();
            if (mode == null) return;
            // 테스트 중 창 포커스가 바뀌어도 자동 일시정지가 끼어들지 않게 한다.
            GameManager.PauseOnFocusLoss = false;
            new GameObject("SmokeTest").AddComponent<SmokeTest>().mode = mode;
        }

        // -smoketest 가 없으면 null, 있으면 뒤에 붙은 모드 이름("" 가능)
        static string Mode()
        {
            var args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-smoketest");
            if (index < 0) return null;
            return index + 1 < args.Length && !args[index + 1].StartsWith("-") ? args[index + 1] : "";
        }

        IEnumerator Start()
        {
            // -english: 영어로 한 판을 확인하고 끝나면 원래 언어로 되돌린다.
            var originalLanguage = Loc.Current;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-english") >= 0) Loc.Current = Language.English;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // -stage N : N번째 행성으로 시작 (테스트용으로 모든 행성을 연다)
            var cli = System.Environment.GetCommandLineArgs();
            int stageArg = System.Array.IndexOf(cli, "-stage");
            int stage = stageArg >= 0 && stageArg + 1 < cli.Length && int.TryParse(cli[stageArg + 1], out int parsed) ? parsed - 1 : 0;
            outDir = Path.Combine(Application.dataPath, "..", (mode == "" ? "smoke" : "smoke_" + mode) + (stage > 0 ? "_stage" + (stage + 1) : ""));
            Directory.CreateDirectory(outDir);
            game = FindAnyObjectByType<GameManager>();
            waves = FindAnyObjectByType<WaveManager>();
            inventory = FindAnyObjectByType<InventoryManager>();
            loot = FindAnyObjectByType<LootManager>();
            view = FindAnyObjectByType<InventoryView>(FindObjectsInactive.Include);
            player = FindAnyObjectByType<PlayerController>();
            cam = Camera.main;
            game.StateChanged += s => Log("STATE " + s);
            waves.WaveStarted += w => Log("WAVE START " + w);
            waves.BossSpawned += b => Log($"BOSS SPAWNED {b.BossName}");
            loot.ItemPicked += i => Log($"PICKED {Grades.Name(i.grade)} {i.DisplayName} bag={inventory.Bag.Count}");
            Log($"mode='{mode}' save={SaveSystem.FilePath}");

            yield return new WaitForSeconds(1f);
            Shot("01_title");
            Log($"title state={game.State} canContinue={game.CanContinue}");

            if (mode == "resume2")
            {
                yield return Resume2();
                yield break;
            }
            if (mode == "bench")
            {
                yield return Bench();
                yield break;
            }

            if (stage > 0) game.ForceStage(stage);
            yield return Press(Key.Space);
            Log("after space state=" + game.State + " stage=" + (game.SelectedStage + 1));
            if (mode == "") yield return LobbyTest();

            yield return Press(Key.Enter);
            Log($"battle state={game.State} stats: {player.Stats.Summary()}");
            if (mode == "win") player.Health.ResetHealth(9999);
            yield return new WaitForSeconds(0.6f);
            Shot("03_wave_banner");

            if (mode == "") yield return DashTest();
            if (mode == "") yield return PauseTest();

            Time.timeScale = 2f;
            float start = Time.realtimeSinceStartup;
            bool lifeTested = false, bagTested = false, legendTested = false, fullTested = false, bossShot = false, combatShot = false; bool ghostTested = false;
            while ((game.Playing || game.State == GameState.Upgrade) && Time.realtimeSinceStartup - start < 420f)
            {
                if (game.State == GameState.Upgrade)
                {
                    yield return PickUpgrade();
                    // VITALITY를 고르면 체력이 실제 최대치로 맞춰지므로 승리 테스트에서는 다시 올린다.
                    if (mode == "win") player.Health.ResetHealth(9999);
                    if (mode == "resume1")
                    {
                        var run = SaveSystem.Data.run;
                        Log($"RUN SAVED active={run.active} nextWave={run.nextWave} upgrades={string.Join(",", run.upgrades)} kills={run.kills}");
                        Log("SMOKE DONE");
                        Application.Quit();
                        yield break;
                    }
                    continue;
                }
                if (mode == "" && waves.CurrentWave >= 2 && !bagTested) { bagTested = true; yield return BagTest(); continue; }
                if (mode == "" && waves.CurrentWave >= 2 && !legendTested) { legendTested = true; yield return LegendaryTest(); continue; }
                if (mode == "" && waves.CurrentWave >= 2 && !ghostTested && FindObjectsByType<EnemyBase>().Length >= 2) { ghostTested = true; yield return GhostTest(); continue; }
                if (mode == "" && waves.CurrentWave >= 2 && !lifeTested && FindObjectsByType<EnemyBase>().Length >= 3) { lifeTested = true; yield return LifestealTest(); continue; }
                if (mode == "" && waves.CurrentWave >= 3 && !fullTested) { fullTested = true; yield return BagFullTest(); continue; }
                if (!combatShot && waves.CurrentWave >= 3 && FindObjectsByType<EnemyBase>().Length >= 5) { combatShot = true; Shot("06_combat"); }
                var boss = FindAnyObjectByType<BossEnemy>();
                if (!bossShot && boss && boss.PhaseTwo)
                {
                    bossShot = true;
                    Shot("07_boss");
                }
                Drive();
                yield return null;
            }
            Release();
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
            Shot("08_result");
            var save = SaveSystem.Data;
            Log($"RESULT stage={game.CurrentStage + 1} state={game.State} wave={waves.CurrentWave}/{waves.WaveCount} kills={game.Kills} time={game.PlayTime:0.0} items={game.RunItems.Count} gold+{game.RunGold} wallet={Wallet.Gold} unlocked={SaveSystem.Data.stagesUnlocked} newStage={game.UnlockedNewStage} newRecord={game.NewRecord} escapes={EnemyBase.EscapeCount} relocations={EnemyBase.RelocateCount} reversals={EnemyBase.Reversals} perMin={(EnemyBase.Reversals * 60f / Mathf.Max(1f, EnemyBase.ChaseSeconds)):0.00} by=[{string.Join(",", System.Linq.Enumerable.Select(EnemyBase.ReversalsBy, kv => kv.Key + ":" + kv.Value))}]");
            Log($"SAVE best={save.bestWave} kills={save.bestKills} clears={save.clears} fastest={save.fastestClear:0.0} bag={save.bag.Count} runActive={save.run.active} fileBytes={new FileInfo(SaveSystem.FilePath).Length}");

            yield return Press(Key.R);
            yield return new WaitForSeconds(0.3f);
            Log($"after R state={game.State} wave={waves.CurrentWave} kills={game.Kills} field={loot.FieldCount} stats: {player.Stats.Summary()}");
            Shot("09_restart");
            yield return new WaitForSeconds(0.3f);
            Loc.Current = originalLanguage;
            Log("SMOKE DONE");
            Application.Quit();
        }

        IEnumerator LobbyTest()
        {
            var db = inventory.Database;
            inventory.TryAdd(new ItemInstance(db.Find("HunterBow"), ItemGrade.Rare));
            inventory.TryAdd(new ItemInstance(db.Find("GuardPlate"), ItemGrade.Epic));
            inventory.TryAdd(new ItemInstance(db.Find("HunterBoots"), ItemGrade.Legendary));
            inventory.TryAdd(new ItemInstance(db.Find("GuardHelm"), ItemGrade.Common));
            yield return null;
            Log($"lobby bag={inventory.Bag.Count} before equip: {player.Stats.Preview(inventory.GetBonus())}");
            // 가방 0번을 세 번 장착 → 헌터 활, 가드 판금, 헌터 부츠가 장착된다.
            for (int i = 0; i < 3; i++)
            {
                view.Click(Cell(false, 0));
                view.Primary();
                yield return null;
            }
            Log($"after equip bag={inventory.Bag.Count} weapon={inventory.GetEquipped(EquipSlot.Weapon)?.DisplayName} armor={inventory.GetEquipped(EquipSlot.Armor)?.DisplayName} boots={inventory.GetEquipped(EquipSlot.Boots)?.DisplayName}");
            Log("preview: " + player.Stats.Preview(inventory.GetBonus()));
            // 해제 → 다시 장착
            view.Click(Cell(true, (int)EquipSlot.Boots));
            view.Primary();
            Log($"after unequip boots={inventory.GetEquipped(EquipSlot.Boots)?.DisplayName ?? "none"} bag={inventory.Bag.Count}");
            view.Click(Cell(false, inventory.Bag.Count - 1));
            view.Primary();
            // 삭제: 가드 투구 선택 → DELETE → 확인 창 → 삭제
            view.Click(Cell(false, 0));
            yield return new WaitForSeconds(0.2f);
            view.Secondary();
            yield return new WaitForSeconds(0.3f);
            Shot("02a_lobby_confirm");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.ConfirmDelete();
            yield return new WaitForSeconds(0.2f);
            view.Click(Cell(true, (int)EquipSlot.Boots));
            yield return new WaitForSeconds(0.2f);
            Shot("02b_lobby");
            Log($"after sell bag={inventory.Bag.Count} wallet={Wallet.Gold} saveBag={SaveSystem.Data.bag.Count} saveEquipped={SaveSystem.Data.equipped.FindAll(e => !string.IsNullOrEmpty(e.id)).Count}");
            yield return ShopTest();
        }

        // 상점: 골드를 주고 구매·새로 고침·가방 확장, 장비 화면에서 강화
        IEnumerator ShopTest()
        {
            Wallet.Add(5000, true);
            var shopManager = FindAnyObjectByType<ShopManager>();
            var shopPanel = FindAnyObjectByType<ShopPanel>(FindObjectsInactive.Include);
            view.OpenShop();
            yield return new WaitForSeconds(0.3f);
            Shot("02c_shop");
            yield return new WaitForEndOfFrame();
            yield return null;
            int gold0 = Wallet.Gold, bag0 = inventory.Bag.Count;
            var offer = shopManager.Offers[0];
            string offerName = offer.DisplayName;
            int price = Economy.BuyPrice(offer.grade);
            shopPanel.Buy(0);
            Log($"SHOP buy '{offerName}' price={price} gold {gold0}->{Wallet.Gold} bag {bag0}->{inventory.Bag.Count} slot0Sold={shopManager.Offers[0].data == null}");
            int gold1 = Wallet.Gold;
            shopPanel.Reroll();
            Log($"SHOP reroll gold {gold1}->{Wallet.Gold} newOffer0='{shopManager.Offers[0].DisplayName}'");
            int cap0 = inventory.Capacity, gold2 = Wallet.Gold;
            shopPanel.Expand();
            Log($"SHOP expand capacity {cap0}->{inventory.Capacity} gold {gold2}->{Wallet.Gold}");
            yield return new WaitForSeconds(0.2f);
            Shot("02d_shop_after");
            yield return new WaitForEndOfFrame();
            yield return null;
            shopPanel.Close();
            // 강화: 장착한 무기를 두 번 강화
            view.Click(Cell(true, (int)EquipSlot.Weapon));
            var weapon = inventory.GetEquipped(EquipSlot.Weapon);
            int dmg0 = weapon.Damage, gold3 = Wallet.Gold;
            view.Enhance();
            view.Enhance();
            Log($"ENHANCE {weapon.DisplayName} level={weapon.level} dmg {dmg0}->{weapon.Damage} gold {gold3}->{Wallet.Gold} preview: {player.Stats.Preview(inventory.GetBonus())}");
            yield return new WaitForSeconds(0.2f);
            Shot("02e_enhanced");
            yield return new WaitForEndOfFrame();
            yield return null;
            yield return MultiSellTest();
        }

        bool HasGrade(ItemGrade grade)
        {
            foreach (var item in inventory.Bag) if (item.grade == grade) return true;
            return false;
        }

        // 여러 개 판매: 장비 5개를 넣고 [여러 개 선택] → 일반 모두 + 희귀 1개 체크 → 한 번에 판매
        IEnumerator MultiSellTest()
        {
            var db = inventory.Database;
            int start = inventory.Bag.Count;
            inventory.TryAdd(new ItemInstance(db.Find("HunterHood"), ItemGrade.Common));
            inventory.TryAdd(new ItemInstance(db.Find("GuardHelm"), ItemGrade.Common));
            inventory.TryAdd(new ItemInstance(db.Find("HunterGloves"), ItemGrade.Rare));
            inventory.TryAdd(new ItemInstance(db.Find("GuardPlate"), ItemGrade.Common));
            inventory.TryAdd(new ItemInstance(db.Find("HunterCharm"), ItemGrade.Epic));
            yield return null;
            int bag0 = inventory.Bag.Count, gold0 = Wallet.Gold, commons = 0, expected = 0;
            for (int i = 0; i < inventory.Bag.Count; i++)
                if (inventory.Bag[i].grade == ItemGrade.Common) { commons++; expected += Economy.SellPrice(inventory.Bag[i]); }
            view.ToggleMulti();
            view.Primary();                       // 일반 모두
            view.Click(Cell(false, start + 2));   // 희귀 장갑 추가 체크
            expected += Economy.SellPrice(inventory.Bag[start + 2]);
            view.Click(Cell(false, start + 4));   // 영웅 장신구 체크했다가
            view.Click(Cell(false, start + 4));   // 다시 눌러 해제
            yield return new WaitForSeconds(0.2f);
            Shot("02f_multi_select");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.Secondary();
            yield return new WaitForSeconds(0.2f);
            Shot("02g_multi_confirm");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.ConfirmDelete();
            bool ok = inventory.Bag.Count == bag0 - (commons + 1) && Wallet.Gold == gold0 + expected
                      && HasGrade(ItemGrade.Epic) && !HasGrade(ItemGrade.Common);
            Log($"MULTISELL sold {commons + 1} bag {bag0}->{inventory.Bag.Count} gold {gold0}->{Wallet.Gold} expected +{expected} saveBag={SaveSystem.Data.bag.Count} {(ok ? "OK" : "FAIL")}");
            view.ToggleMulti();
            yield return null;
            yield return SynthTest();
        }

        // 합성: 같은 부위 일반 장비 3개 → 희귀 같은 부위 1개, 강화 단계는 가장 높은 값
        IEnumerator SynthTest()
        {
            var db = inventory.Database;
            inventory.TryAdd(new ItemInstance(db.Find("HunterBoots"), ItemGrade.Common));
            var enhanced = new ItemInstance(db.Find("GuardGreaves"), ItemGrade.Common) { level = 2 };
            inventory.TryAdd(enhanced);
            inventory.TryAdd(new ItemInstance(db.Find("HunterBoots"), ItemGrade.Common));
            inventory.TryAdd(new ItemInstance(db.Find("HunterCharm"), ItemGrade.Rare));   // 등급이 달라 섞이면 안 됨
            yield return null;
            int n = inventory.Bag.Count, bag0 = n;
            view.Synthesize();                     // 여러 개 선택으로 들어간다
            view.Click(Cell(false, n - 4));
            view.Click(Cell(false, n - 3));
            view.Click(Cell(false, n - 1));        // 희귀 1개 섞기 → 합성 불가
            view.Synthesize();
            bool blocked = !ConfirmOpen();
            view.Click(Cell(false, n - 1));        // 희귀 빼고
            view.Click(Cell(false, n - 2));        // 일반 신발 추가
            yield return new WaitForSeconds(0.2f);
            Shot("02h_synth_select");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.Synthesize();
            yield return new WaitForSeconds(0.2f);
            Shot("02i_synth_confirm");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.ConfirmDelete();
            var result = inventory.Bag[inventory.Bag.Count - 1];
            bool ok = blocked && inventory.Bag.Count == bag0 - 2 && result.grade == ItemGrade.Rare
                      && result.data.Slot == EquipSlot.Boots && result.level == 2;
            Log($"SYNTH blockedMixed={blocked} bag {bag0}->{inventory.Bag.Count} result={Grades.Name(result.grade)} {result.DisplayName} slot={result.data.Slot} level={result.level} {(ok ? "OK" : "FAIL")}");
            yield return new WaitForSeconds(0.2f);
            Shot("02j_synth_done");
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        bool ConfirmOpen()
        {
            var dialog = view.transform.Find("ConfirmDialog");
            return dialog && dialog.gameObject.activeSelf;
        }

        IEnumerator DashTest()
        {
            Vector2 before = player.transform.position;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D, Key.Space));
            yield return new WaitForSeconds(0.25f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null;
            Log($"DASH moved={Vector2.Distance(before, player.transform.position):0.00} dashReady={player.DashReady:0.00}");
        }

        IEnumerator PauseTest()
        {
            Release();
            yield return Press(Key.Escape);
            Log($"PAUSE state={game.State} timeScale={Time.timeScale}");
            var settings = FindAnyObjectByType<SettingsPanel>(FindObjectsInactive.Include);
            settings.Open();
            float before = Settings.Volume;
            settings.VolumeDown();
            settings.ToggleNumbers();
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("03b_settings");
            yield return new WaitForEndOfFrame();
            yield return null;
            Log($"SETTINGS volume {before:0.0}->{Settings.Volume:0.0} listener={AudioListener.volume:0.0} damageNumbers={Settings.DamageNumbers}");
            // 언어 전환: 영어로 바꿔 캡처한 뒤 원래대로 되돌린다.
            var before2 = Loc.Current;
            settings.ToggleLanguage();
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("03c_settings_other_language");
            yield return new WaitForEndOfFrame();
            yield return null;
            Log($"LANGUAGE {before2} -> {Loc.Current} resume='{Loc.Get("pause.resume")}'");
            Loc.Current = before2;
            settings.VolumeUp();
            settings.ToggleNumbers();
            settings.Close();
            yield return Press(Key.Escape);
            Log($"RESUME state={game.State} timeScale={Time.timeScale}");
        }

        IEnumerator BagTest()
        {
            Release();
            if (inventory.Bag.Count == 0) inventory.TryAdd(new ItemInstance(inventory.Database.Find("HunterGloves"), ItemGrade.Rare));
            yield return Press(Key.Tab);
            yield return new WaitForSecondsRealtime(0.3f);
            Log($"BAG state={game.State} timeScale={Time.timeScale} bag={inventory.Bag.Count}");
            int field = loot.FieldCount;
            inventory.TryAdd(new ItemInstance(inventory.Database.Find("GuardGreaves"), ItemGrade.Epic));
            view.Sort();
            Log($"SORT first={Grades.Name(inventory.Bag[0].grade)} {inventory.Bag[0].DisplayName}");
            view.Click(Cell(false, 0));
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("04_bag");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.Secondary();
            yield return null;
            Log($"DROP bag={inventory.Bag.Count} field {field}->{loot.FieldCount}");
            // 여러 개 버리기: 2개 더 넣고 [여러 개 선택] → 2개 체크 → 버리기
            inventory.TryAdd(new ItemInstance(inventory.Database.Find("HunterHood"), ItemGrade.Common));
            inventory.TryAdd(new ItemInstance(inventory.Database.Find("GuardHelm"), ItemGrade.Common));
            int bag1 = inventory.Bag.Count, field1 = loot.FieldCount;
            view.ToggleMulti();
            view.Click(Cell(false, bag1 - 1));
            view.Click(Cell(false, bag1 - 2));
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("04b_bag_multi_drop");
            yield return new WaitForEndOfFrame();
            yield return null;
            view.Secondary();
            yield return null;
            bool dropOk = inventory.Bag.Count == bag1 - 2 && loot.FieldCount == field1 + 2;
            Log($"MULTIDROP bag {bag1}->{inventory.Bag.Count} field {field1}->{loot.FieldCount} {(dropOk ? "OK" : "FAIL")}");
            view.ToggleMulti();
            yield return BattleEquipTest();
            yield return Press(Key.Tab);
            Log($"after tab state={game.State} timeScale={Time.timeScale}");
            // 직접 버린 장비는 벗어났다 다시 밟아도, 웨이브 끝 흡수(Vacuum)로도 다시 주워지지 않는다.
            var discarded = new List<DroppedItem>();
            foreach (var d in FindObjectsByType<DroppedItem>()) if (d.Discarded) discarded.Add(d);
            var body = player.GetComponent<Rigidbody2D>();
            int lost = 0;
            foreach (var d in discarded)
            {
                if (!d) { lost++; continue; }
                Vector2 spot = d.transform.position;
                body.position = spot + Vector2.right * 3f;
                yield return new WaitForSeconds(0.25f);
                if (!d) { lost++; continue; }
                body.position = spot;
                yield return new WaitForSeconds(0.35f);
                if (!d) lost++;
            }
            loot.Vacuum();
            yield return new WaitForSeconds(1.6f);
            foreach (var d in discarded) if (!d) lost++;
            Log($"DISCARD stays dropped={discarded.Count} pickedBack={lost} {(discarded.Count > 0 && lost == 0 ? "OK" : "FAIL")}");
        }

        // 전투 중 가방에서 장착: 업그레이드는 유지되고, 장비 효과 차이만큼만 능력치·체력이 바뀌는지
        IEnumerator BattleEquipTest()
        {
            var stats = player.Stats; var hp = player.Health;
            var bonus0 = inventory.GetBonus();
            int max0 = stats.MaxHealth, dmg0 = stats.Damage, cur0 = hp.Current;
            var item = new ItemInstance(inventory.Database.Find("GuardPlate"), ItemGrade.Legendary);
            inventory.TryAdd(item);
            view.Sort();
            int index = 0;
            while (index < inventory.Bag.Count && inventory.Bag[index] != item) index++;
            view.Click(Cell(false, index));
            yield return null;
            view.Primary();
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("04c_bag_equip");
            var bonus1 = inventory.GetBonus();
            bool equipped = inventory.GetEquipped(item.data.Slot) == item;
            int dMax = stats.MaxHealth - max0, dDmg = stats.Damage - dmg0;
            bool ok = equipped && dMax == bonus1.maxHealth - bonus0.maxHealth && dDmg == bonus1.damage - bonus0.damage
                      && hp.Max == stats.MaxHealth && hp.Current == Mathf.Clamp(cur0 + dMax, 1, hp.Max);
            Log($"BATTLE EQUIP {item.DisplayName} equipped={equipped} upgrades={game.RunUpgradeCount} max {max0}->{stats.MaxHealth} (bonus {bonus0.maxHealth}->{bonus1.maxHealth}) dmg {dmg0}->{stats.Damage} (bonus {bonus0.damage}->{bonus1.damage}) hp {cur0}->{hp.Current}/{hp.Max} {(ok ? "OK" : "FAIL")}");
            // 다시 해제하면 원래 값으로 돌아오는지
            view.Click(Cell(true, (int)item.data.Slot));
            yield return null;
            view.Primary();
            yield return null;
            bool back = stats.MaxHealth == max0 + (inventory.GetBonus().maxHealth - bonus0.maxHealth) && stats.Damage == dmg0 + (inventory.GetBonus().damage - bonus0.damage) && hp.Max == stats.MaxHealth;
            Log($"BATTLE UNEQUIP max={stats.MaxHealth} dmg={stats.Damage} hp={hp.Current}/{hp.Max} {(back ? "OK" : "FAIL")}");
        }

        // 몬스터 통과: 몬스터 2마리를 바로 앞에 세워 두고 대시하면 막히지 않고 뒤로 빠져나가는지,
        // 무적이 끝나면 다시 부딪히게(충돌 무시가 풀리게) 되는지
        IEnumerator GhostTest()
        {
            Release();
            yield return new WaitForSeconds(1.2f); // 이전 피격 무적이 끝나길 기다림
            var keys = new[] { new[] { Key.D }, new[] { Key.A }, new[] { Key.W }, new[] { Key.S }, new[] { Key.W, Key.D }, new[] { Key.W, Key.A }, new[] { Key.S, Key.D }, new[] { Key.S, Key.A } };
            Vector2 from = player.transform.position; Vector2 dir = Vector2.zero; Key[] chosen = null;
            foreach (var k in keys)
            {
                var d = Vector2.zero;
                foreach (var key in k) d += key == Key.D ? Vector2.right : key == Key.A ? Vector2.left : key == Key.W ? Vector2.up : Vector2.down;
                d.Normalize();
                bool clear = true;
                foreach (var hit in Physics2D.CircleCastAll(from, 0.4f, d, 3.2f))
                    if (!hit.collider.isTrigger && !hit.collider.GetComponentInParent<EnemyBase>() && !hit.collider.GetComponentInParent<PlayerController>()) { clear = false; break; }
                if (clear) { dir = d; chosen = k; break; }
            }
            if (chosen == null) { Log("GHOST skipped (no clear direction)"); yield break; }
            var blockers = new List<EnemyBase>();
            foreach (var e in FindObjectsByType<EnemyBase>()) if (!(e is BossEnemy) && blockers.Count < 2) blockers.Add(e);
            var side = new Vector2(-dir.y, dir.x);
            for (int i = 0; i < blockers.Count; i++)
            {
                var b = blockers[i].GetComponent<Rigidbody2D>();
                b.position = from + dir * 1.0f + side * (i == 0 ? 0.25f : -0.25f);
                b.linearVelocity = Vector2.zero;
            }
            Physics2D.SyncTransforms();
            var state = new KeyboardState(chosen); state.Set(Key.Space, true);
            InputSystem.QueueStateEvent(Keyboard.current, state);
            yield return new WaitForFixedUpdate();
            bool ghostDuring = player.Ghost;
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            float moved = Vector2.Dot((Vector2)player.transform.position - from, dir);
            Shot("03b_dash_through");
            // 무적(대시 직후 또는 다시 맞아 깜빡임)이 끝날 때까지 기다린 뒤 확인
            float waitUntil = Time.time + 6f;
            while (player.Ghost && Time.time < waitUntil) yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var own = player.GetComponent<Collider2D>();
            bool restored = true;
            foreach (var e in blockers) if (e && e.BodyCollider && Physics2D.GetIgnoreCollision(own, e.BodyCollider)) restored = false;
            bool ok = ghostDuring && moved > 1.6f && restored && !player.Ghost;
            Log($"GHOST dir={dir} moved={moved:0.00} (blockers at 1.0) ghostDuring={ghostDuring} ghostNow={player.Ghost} restoredAfter={restored} {(ok ? "OK" : "FAIL")}");
        }

        IEnumerator LegendaryTest()
        {
            Release();
            var item = new ItemInstance(inventory.Database.Find("GuardAmulet"), ItemGrade.Legendary);
            loot.Spawn(item, player.transform.position, false);
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("05_legendary");
            yield return new WaitForSecondsRealtime(0.3f);
        }

        // 흡혈 (6세트 효과): 세트 규칙 확인 → 흡혈 15%로 바꿔 체력을 깎아 두고 적에게 피해를 주면 (준 피해 × 15%)만큼 회복되는지
        IEnumerator LifestealTest()
        {
            Release();
            var five = new EquipmentBonus(); var six = new EquipmentBonus(); var both = new EquipmentBonus();
            InventoryManager.AddSetBonus(ItemSet.Hunter, 5, ref five);
            InventoryManager.AddSetBonus(ItemSet.Hunter, 6, ref six);
            InventoryManager.AddSetBonus(ItemSet.Guardian, 6, ref both);
            bool upgradeGone = FindAnyObjectByType<UpgradeManager>().Find("Lifesteal") == null;
            Log($"SET LIFESTEAL hunter5={five.lifesteal:0.00} hunter6={six.lifesteal:0.00} guardian6={both.lifesteal:0.00} upgradeRemoved={upgradeGone} {(five.lifesteal == 0f && six.lifesteal > 0f && both.lifesteal > 0f && upgradeGone ? "OK" : "FAIL")}");
            var bonus = inventory.GetBonus();
            bonus.lifesteal = 0.15f;
            player.Stats.ResetStats(bonus);
            var hp = player.Health;
            hp.SetCurrent(Mathf.Max(1, hp.Max - 3));
            int before = hp.Current, healsBefore = PlayerController.LifestealHeals, dealt = 0;
            System.Action<int, Vector3> count = (d, _) => dealt += d;
            EnemyBase.DamagedByPlayer += count;
            foreach (var enemy in FindObjectsByType<EnemyBase>())
                for (int k = 0; k < 4; k++) enemy.TakeDamage(1);
            EnemyBase.DamagedByPlayer -= count;
            yield return new WaitForSeconds(0.2f);
            Shot("05d_lifesteal");
            int expected = Mathf.Min(hp.Max - before, Mathf.FloorToInt(dealt * player.Stats.Lifesteal + 0.0001f));
            int healed = PlayerController.LifestealHeals - healsBefore;
            Log($"LIFESTEAL rate={player.Stats.Lifesteal:0.00} dealt={dealt} hp {before}->{hp.Current}/{hp.Max} healed={healed} expected={expected} {(healed == expected && hp.Current == before + healed ? "OK" : "FAIL")}");
        }

        IEnumerator BagFullTest()
        {
            Release();
            var db = inventory.Database;
            while (!inventory.IsFull) inventory.TryAdd(new ItemInstance(db.RandomItem(), ItemGrade.Common));
            int field = loot.FieldCount;
            loot.Spawn(new ItemInstance(db.Find("HunterCharm"), ItemGrade.Epic), player.transform.position, false);
            yield return new WaitForSeconds(0.5f);
            Shot("05b_bag_full");
            yield return new WaitForEndOfFrame();
            yield return null;
            Log($"BAG FULL bag={inventory.Bag.Count} field {field}->{loot.FieldCount} (item should stay on the field)");
            while (inventory.Bag.Count > 6) inventory.Delete(inventory.Bag.Count - 1);
            yield return new WaitForSeconds(0.3f);
            Log($"after making room bag={inventory.Bag.Count} field={loot.FieldCount} (item should be picked now)");
        }

        IEnumerator PickUpgrade()
        {
            Release();
            yield return new WaitForSecondsRealtime(0.3f);
            if (picks == 0)
            {
                Shot("05c_upgrade");
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            var names = System.Array.ConvertAll(game.OfferedUpgrades, u => u.DisplayName);
            int prefer = System.Array.FindIndex(game.OfferedUpgrades, u => u.Type == UpgradeType.Multishot || u.Type == UpgradeType.Damage);
            int choice = prefer >= 0 ? prefer : picks % 3;
            Key key = choice == 0 ? Key.Digit1 : choice == 1 ? Key.Digit2 : Key.Digit3;
            yield return Press(key);
            picks++;
            Log($"UPGRADE [{string.Join(", ", names)}] chose {choice + 1} -> state={game.State} stats: {player.Stats.Summary()}");
            Time.timeScale = 2f;
        }

        IEnumerator Resume2()
        {
            var run = SaveSystem.Data.run;
            Log($"saved run active={run.active} nextWave={run.nextWave} upgrades={string.Join(",", run.upgrades)} kills={run.kills}");
            var button = GameObject.Find("ContinueButton");
            Log($"continue button visible={(button && button.activeInHierarchy)}");
            game.ContinueGame();
            yield return new WaitForSeconds(0.5f);
            Shot("02_continued");
            Log($"CONTINUED state={game.State} wave={waves.CurrentWave} kills={game.Kills} stats: {player.Stats.Summary()} hp={player.Health.Current}/{player.Health.Max}");
            Log("SMOKE DONE");
            Application.Quit();
        }

        // 강의의 Direct vs Pooled 비교: 같은 웨이브·같은 업그레이드·같은 시간 동안 측정한다.
        IEnumerator Bench()
        {
            // 수직동기화(60Hz)에 걸리면 프레임 시간 차이가 가려지므로 측정 중에는 끈다.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Random.InitState(1234);
            var run = SaveSystem.Data.run;
            run.active = true;
            run.stage = 0;
            run.nextWave = 8;
            run.upgrades = new List<string> { "Multishot", "Multishot", "Multishot", "FireRate", "FireRate" };
            run.health = 0;
            game.ContinueGame();
            player.Health.ResetHealth(99999);
            yield return new WaitForSeconds(3f);   // 웨이브 시작 안내·첫 생성 이후부터 측정
            PoolManager.ResetCounters();
            int shotsBefore = player.ShotsFired;
            int gcBefore = System.GC.CollectionCount(0);
            long allocBefore = System.GC.GetAllocatedBytesForCurrentThread();
            var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var frames = new List<float>();
            long gcTotal = 0;
            int maxEnemies = 0;
            float end = Time.realtimeSinceStartup + 40f;
            bool shot = false;
            while (Time.realtimeSinceStartup < end)
            {
                if (game.State == GameState.Upgrade) game.ChooseUpgrade(0);
                Drive();
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                if (gc.Valid) gcTotal += gc.LastValue;
                maxEnemies = Mathf.Max(maxEnemies, FindObjectsByType<EnemyBase>().Length);
                if (!shot && Time.realtimeSinceStartup > end - 20f) { shot = true; Settings.PerfOverlay = true; Shot("bench_" + (PoolManager.Enabled ? "pooled" : "direct")); }
            }
            Settings.PerfOverlay = false;
            Release();
            frames.Sort();
            float avg = 0f;
            foreach (var f in frames) avg += f;
            avg /= frames.Count;
            string label = PoolManager.Enabled ? "POOLED" : "DIRECT";
            var lines = new List<string>
            {
                $"BENCH {label} frames={frames.Count} avg={avg:0.00}ms p95={frames[(int)(frames.Count * 0.95f)]:0.00}ms p99={frames[(int)(frames.Count * 0.99f)]:0.00}ms max={frames[frames.Count - 1]:0.00}ms",
                $"BENCH {label} gcValid={gc.Valid} gcTotal={gcTotal / 1024f:0.0}KB gcPerFrame={(frames.Count > 0 ? gcTotal / frames.Count : 0)}B gcCollections={System.GC.CollectionCount(0) - gcBefore} managedAlloc={(System.GC.GetAllocatedBytesForCurrentThread() - allocBefore) / 1024f:0}KB shots={player.ShotsFired - shotsBefore} maxEnemies={maxEnemies} wave={waves.CurrentWave}",
            };
            foreach (var stat in PoolManager.Stats())
                lines.Add($"BENCH {label} pool {stat.name}: created={stat.created} reused={stat.reused} active={stat.active} stored={stat.stored}");
            gc.Dispose();
            foreach (var line in lines) Log(line);
            File.WriteAllLines(Path.Combine(outDir, $"bench_{label}.txt"), lines);
            Log("SMOKE DONE");
            Application.Quit();
        }

        ItemCell Cell(bool equip, int index)
        {
            foreach (var cell in FindObjectsByType<ItemCell>(FindObjectsInactive.Include))
                if (cell.IsEquipSlot == equip && cell.Index == index) return cell;
            return null;
        }

        // 가장 가까운 적을 조준해 쏘고, 너무 가까우면 반대로 물러난다.
        void Drive()
        {
            var playerPos = (Vector2)player.transform.position;
            EnemyBase nearest = null;
            float best = float.MaxValue;
            foreach (var enemy in FindObjectsByType<EnemyBase>())
            {
                float d = Vector2.Distance(enemy.transform.position, playerPos);
                if (d < best) { best = d; nearest = enemy; }
            }
            var keys = new KeyboardState();
            var mouse = new MouseState();
            if (nearest)
            {
                Vector2 away = playerPos - (Vector2)nearest.transform.position;
                if (best < 3.5f)
                {
                    // 벽 쪽으로 몰리지 않도록 중앙 방향을 섞는다.
                    away = away.normalized + (-playerPos).normalized * 0.6f;
                    if (away.x > 0.3f) keys.Press(Key.D);
                    if (away.x < -0.3f) keys.Press(Key.A);
                    if (away.y > 0.3f) keys.Press(Key.W);
                    if (away.y < -0.3f) keys.Press(Key.S);
                }
                mouse.position = cam.WorldToScreenPoint(nearest.transform.position);
                mouse = mouse.WithButton(MouseButton.Left, true);
            }
            else
            {
                mouse.position = new Vector2(Screen.width / 2f, Screen.height / 2f);
            }
            InputSystem.QueueStateEvent(Keyboard.current, keys);
            InputSystem.QueueStateEvent(Mouse.current, mouse);
        }

        void Release()
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            InputSystem.QueueStateEvent(Mouse.current, new MouseState());
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null;
        }

        void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
            Log("shot " + name);
        }

        static void Log(string message) => Debug.Log("[SMOKE] " + message);
    }
}

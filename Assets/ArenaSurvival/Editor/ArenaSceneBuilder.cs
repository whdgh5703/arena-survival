using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace ArenaSurvival.Editor
{
    // 메뉴 Arena Survival > Build Game Scene 으로 씬·프리팹·데이터 에셋·UI를 한 번에 만든다.
    // 주의: 실행하면 Game 씬을 새로 만들기 때문에 씬에서 직접 바꾼 내용은 사라진다.
    public static class ArenaSceneBuilder
    {
        const string Root = "Assets/ArenaSurvival";
        const string ScenePath = Root + "/Scenes/Game.unity";
        static readonly Vector2 ArenaSize = new Vector2(24f, 13f);
        static readonly Color White = Color.white;
        static readonly Color Dim = new Color(0.75f, 0.8f, 0.9f);
        static TMP_FontAsset font;
        static Sprite square;
        static Sprite circle;
        static Sprite triangle;
        static Sprite ring;
        static Sprite vignette;
        // Tools/ArtGenerator 로 만든 그림 (UI 9-slice 바탕)
        static Sprite uiPanel;
        static Sprite uiButton;
        static Sprite uiCell;
        static Sprite uiFrame;
        const float UiPpu = 100f;
        static readonly string[] ButtonColors = { "blue", "green", "yellow", "red", "grey" };
        static readonly Dictionary<string, Sprite> buttonSprites = new Dictionary<string, Sprite>();

        [MenuItem("Arena Survival/Build Game Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
            Directory.CreateDirectory(Root + "/Art");
            Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(Root + "/Scenes");
            square = MakeSprite("Square.png", 32, Shape.Square);
            circle = MakeSprite("Circle.png", 64, Shape.Circle);
            triangle = MakeSprite("Triangle.png", 64, Shape.Triangle);
            ring = MakeSprite("Ring.png", 64, Shape.Ring);
            vignette = MakeSprite("Vignette.png", 128, Shape.Vignette);
            var crosshair = MakeCursor("Crosshair.png");
            // Kenney Pixel UI Pack 9-slice (원본 48px·테두리 16px을 2배로 → 테두리 32px)
            uiPanel = Art("UI/ui_panel", UiPpu, 32f);
            uiButton = Art("UI/ui_button", UiPpu, 32f);
            uiCell = Art("UI/ui_cell", UiPpu, 28f);
            uiFrame = Art("UI/ui_frame", UiPpu, 32f);
            foreach (var color in ButtonColors) buttonSprites[color] = Art("UI/btn_" + color, UiPpu, 32f);
            if (!AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"))
                throw new System.InvalidOperationException("Import TMP Essential Resources first.");
            // 한글·영어를 모두 그리는 Noto Sans KR 폰트를 모든 UI의 기본 폰트로 쓴다.
            font = KoreanFont();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CameraShake)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            // 위쪽에 HUD 자리를 남기도록 카메라를 살짝 올리고 넓게 잡는다.
            camera.transform.position = new Vector3(0f, 0.5f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.12f);

            var theme = BuildArena(camera);

            // 프리팹
            var playerBullet = SaveBullet("PlayerBullet", true, Art("Characters/bullet_player", 64), 0.22f, 2f);
            var enemyBullet = SaveBullet("EnemyBullet", false, Art("Characters/bullet_enemy", 64), 0.3f, 5f);
            var sniperBullet = SaveBullet("SniperBullet", false, Art("Characters/bullet_sniper", 96), 0.24f, 3f);
            var stages = CreateStages(enemyBullet, sniperBullet);
            var coin = SaveCoin();
            var droppedItem = SaveDroppedItem();
            var database = CreateItems();
            var puff = SaveFade("Puff", circle, 20);
            var marker = SaveFade("SpawnMarker", ring, -4);
            var damageNumber = SaveDamageNumber();
            var healthOrb = SaveHealthOrb();

            var player = BuildPlayer(playerBullet);
            var lootRoot = new GameObject("Loot").transform;

            new GameObject("SoundManager", typeof(AudioSource)).AddComponent<SoundManager>();
            new GameObject("PoolManager").AddComponent<PoolManager>();
            var effects = new GameObject("Effects").AddComponent<Effects>();
            Ref(effects, "puffPrefab", puff);
            Ref(effects, "markerPrefab", marker);
            Ref(effects, "damageNumberPrefab", damageNumber);

            var waves = new GameObject("WaveManager").AddComponent<WaveManager>();
            Ref(waves, "player", player.transform);

            var upgrades = new GameObject("UpgradeManager").AddComponent<UpgradeManager>();
            RefArray(upgrades, "pool", CreateUpgrades());
            Ref(upgrades, "player", player);

            var inventory = new GameObject("InventoryManager").AddComponent<InventoryManager>();
            Ref(inventory, "database", database);
            var shop = new GameObject("ShopManager").AddComponent<ShopManager>();
            Ref(shop, "inventory", inventory);

            var loot = new GameObject("LootManager").AddComponent<LootManager>();
            var game = new GameObject("GameManager").AddComponent<GameManager>();

            var feed = BuildUI(game, waves, player, inventory, crosshair, shop);

            Ref(loot, "prefab", droppedItem);
            Ref(loot, "healthOrbPrefab", healthOrb);
            Ref(loot, "coinPrefab", coin);
            Ref(loot, "inventory", inventory);
            Ref(loot, "feed", feed);
            Ref(loot, "game", game);
            Ref(loot, "root", lootRoot);
            Ref(loot, "player", player.transform);

            Ref(game, "player", player);
            Ref(game, "waves", waves);
            Ref(game, "upgrades", upgrades);
            Ref(game, "inventory", inventory);
            Ref(game, "loot", loot);
            Ref(game, "feed", feed);
            Ref(game, "shop", shop);
            Ref(game, "theme", theme);
            RefArray(game, "stages", stages);

            var input = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>();
            input.AssignDefaultActions();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Arena Survival";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            AssetDatabase.SaveAssets();
            Debug.Log("Arena Survival: game scene created.");
        }

        // 빌드 메뉴: Builds/ArenaSurvival.exe
        [MenuItem("Arena Survival/Build Windows Player")]
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Builds/ArenaSurvival.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("Arena Survival build: " + report.summary.result);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Build failed");
        }

        // ---------- 데이터 에셋 ----------

        // 업그레이드 6종을 ScriptableObject 에셋으로 만든다.
        static Object[] CreateUpgrades()
        {
            Directory.CreateDirectory(Root + "/Upgrades");
            return new Object[]
            {
                Upgrade("Damage", "POWER SHOT", "Bullet damage +1", UpgradeType.Damage, 1f, new Color(1f, 0.4f, 0.35f)),
                Upgrade("FireRate", "RAPID FIRE", "Fire rate +25%", UpgradeType.FireRate, 0.8f, new Color(1f, 0.8f, 0.3f)),
                Upgrade("MoveSpeed", "SWIFT FEET", "Move speed +15%", UpgradeType.MoveSpeed, 1.15f, new Color(0.4f, 0.9f, 1f)),
                Upgrade("MaxHealth", "VITALITY", "Max HP +1\nand fully heal", UpgradeType.MaxHealth, 1f, new Color(0.4f, 1f, 0.5f)),
                Upgrade("Multishot", "MULTI SHOT", "Fire +1 bullet\nin a spread", UpgradeType.Multishot, 1f, new Color(0.75f, 0.5f, 1f)),
                Upgrade("Pierce", "PIERCING", "Bullets pass through\n+1 more enemy", UpgradeType.Pierce, 1f, new Color(1f, 0.55f, 0.85f)),
                Upgrade("QuickDash", "QUICK DASH", "Dash cooldown -25%", UpgradeType.DashCooldown, 0.75f, new Color(0.5f, 0.95f, 0.95f)),
                Upgrade("Critical", "CRITICAL", "+15% chance to deal\ndouble damage", UpgradeType.CritChance, 0.15f, new Color(1f, 0.9f, 0.4f)),
            };
        }

        static UpgradeData Upgrade(string file, string title, string description, UpgradeType type, float amount, Color color)
        {
            var data = LoadOrCreate<UpgradeData>($"{Root}/Upgrades/{file}.asset");
            var so = new SerializedObject(data);
            so.FindProperty("displayName").stringValue = title;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("type").enumValueIndex = (int)type;
            so.FindProperty("amount").floatValue = amount;
            so.FindProperty("color").colorValue = color;
            so.FindProperty("icon").objectReferenceValue = Art("Upgrades/" + file, 128);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        // 장비 12종(6부위 × 헌터/가디언 세트)과 아이템 데이터베이스를 만든다.
        static ItemDatabase CreateItems()
        {
            Directory.CreateDirectory(Root + "/Items");
            var items = new List<ItemData>
            {
                Item("HunterBow", "Hunter Bow", "BOW", EquipSlot.Weapon, ItemSet.Hunter, 1, 10f, 0f, 0),
                Item("GuardCannon", "Guard Cannon", "CANNON", EquipSlot.Weapon, ItemSet.Guardian, 2, 0f, 0f, 0),
                Item("HunterHood", "Hunter Hood", "HOOD", EquipSlot.Helmet, ItemSet.Hunter, 0, 8f, 4f, 0),
                Item("GuardHelm", "Guard Helm", "HELM", EquipSlot.Helmet, ItemSet.Guardian, 0, 0f, 0f, 1),
                Item("HunterVest", "Hunter Vest", "VEST", EquipSlot.Armor, ItemSet.Hunter, 0, 0f, 6f, 1),
                Item("GuardPlate", "Guard Plate", "PLATE", EquipSlot.Armor, ItemSet.Guardian, 0, 0f, 0f, 2),
                Item("HunterGloves", "Hunter Gloves", "GLOVES", EquipSlot.Gloves, ItemSet.Hunter, 0, 12f, 0f, 0),
                Item("GuardGauntlets", "Guard Gauntlets", "GAUNT", EquipSlot.Gloves, ItemSet.Guardian, 1, 0f, 0f, 0),
                Item("HunterBoots", "Hunter Boots", "BOOTS", EquipSlot.Boots, ItemSet.Hunter, 0, 0f, 10f, 0),
                Item("GuardGreaves", "Guard Greaves", "GREAVE", EquipSlot.Boots, ItemSet.Guardian, 0, 0f, 5f, 1),
                Item("HunterCharm", "Hunter Charm", "CHARM", EquipSlot.Accessory, ItemSet.Hunter, 1, 5f, 0f, 0),
                Item("GuardAmulet", "Guard Amulet", "AMULET", EquipSlot.Accessory, ItemSet.Guardian, 0, 0f, 0f, 2),
            };
            var database = LoadOrCreate<ItemDatabase>($"{Root}/Items/ItemDatabase.asset");
            RefArray(database, "items", items.ToArray());
            EditorUtility.SetDirty(database);
            return database;
        }

        static ItemData Item(string file, string displayName, string shortName, EquipSlot slot, ItemSet set,
            int damage, float fireRate, float moveSpeed, int maxHealth)
        {
            var data = LoadOrCreate<ItemData>($"{Root}/Items/{file}.asset");
            var so = new SerializedObject(data);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("shortName").stringValue = shortName;
            so.FindProperty("slot").enumValueIndex = (int)slot;
            so.FindProperty("set").enumValueIndex = (int)set;
            so.FindProperty("damage").intValue = damage;
            so.FindProperty("fireRatePercent").floatValue = fireRate;
            so.FindProperty("moveSpeedPercent").floatValue = moveSpeed;
            so.FindProperty("maxHealth").intValue = maxHealth;
            so.FindProperty("icon").objectReferenceValue = Art("Items/" + file, 128);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var data = AssetDatabase.LoadAssetAtPath<T>(path);
            if (data) return data;
            data = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        // ---------- 월드 ----------

        // 아레나(바닥·격자·벽)를 만들고, 스테이지마다 색과 지형을 바꾸는 ArenaTheme을 붙인다.
        static ArenaTheme BuildArena(Camera camera)
        {
            var arena = new GameObject("Arena").transform;
            var floor = SpriteObject("Floor", square, arena, Vector2.zero, ArenaSize, new Color(0.13f, 0.15f, 0.21f), -10);
            // 바닥 격자: 움직임이 눈에 잘 보이도록 옅은 선을 깐다.
            var grid = new GameObject("Grid").transform;
            grid.SetParent(arena);
            var lineColor = new Color(1f, 1f, 1f, 0.04f);
            var lines = new List<Object>();
            for (float x = -ArenaSize.x / 2 + 2; x < ArenaSize.x / 2; x += 2)
                lines.Add(SpriteObject("LineV", square, grid, new Vector2(x, 0), new Vector2(0.05f, ArenaSize.y), lineColor, -9).GetComponent<SpriteRenderer>());
            for (float y = -ArenaSize.y / 2 + 2; y < ArenaSize.y / 2; y += 2)
                lines.Add(SpriteObject("LineH", square, grid, new Vector2(0, y), new Vector2(ArenaSize.x, 0.05f), lineColor, -9).GetComponent<SpriteRenderer>());

            var wallColor = new Color(0.32f, 0.36f, 0.48f);
            const float t = 0.5f;
            var walls = new Object[]
            {
                Wall("Wall Top", arena, new Vector2(0, ArenaSize.y / 2 + t / 2), new Vector2(ArenaSize.x + t * 2, t), wallColor),
                Wall("Wall Bottom", arena, new Vector2(0, -ArenaSize.y / 2 - t / 2), new Vector2(ArenaSize.x + t * 2, t), wallColor),
                Wall("Wall Left", arena, new Vector2(-ArenaSize.x / 2 - t / 2, 0), new Vector2(t, ArenaSize.y), wallColor),
                Wall("Wall Right", arena, new Vector2(ArenaSize.x / 2 + t / 2, 0), new Vector2(t, ArenaSize.y), wallColor),
            };
            var obstacles = new GameObject("Obstacles").transform;
            obstacles.SetParent(arena);
            var theme = arena.gameObject.AddComponent<ArenaTheme>();
            Ref(theme, "cam", camera);
            Ref(theme, "floor", floor.GetComponent<SpriteRenderer>());
            RefArray(theme, "gridLines", lines.ToArray());
            RefArray(theme, "walls", walls);
            Ref(theme, "square", square);
            Ref(theme, "obstacleRoot", obstacles);
            Ref(theme, "shadow", Art("World/shadow", 128));
            return theme;
        }

        static SpriteRenderer Wall(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var go = SpriteObject(name, square, parent, position, size, color, -5);
            go.AddComponent<BoxCollider2D>();
            return go.GetComponent<SpriteRenderer>();
        }

        static PlayerController BuildPlayer(Bullet bulletPrefab)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            // 가만히 서 있어도 바닥의 장비를 계속 감지하도록 잠들지 않게 한다.
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            root.AddComponent<CircleCollider2D>().radius = 0.4f;

            var gun = new GameObject("Gun").transform;
            gun.SetParent(root.transform, false);
            gun.localPosition = new Vector3(0.2f, -0.24f, 0f);   // 손 높이 (PlayerController 가 조준 쪽 손으로 옮긴다)
            var barrel = SpriteObject("Barrel", Art("Characters/blaster", 96), gun, new Vector2(0.3f, 0f), new Vector2(0.72f, 0.72f), White, 11);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(gun, false);
            muzzle.localPosition = new Vector3(0.68f, 0f, 0f);
            var visual = SpriteObject("Body", Art("Characters/player", 128), root.transform, Vector2.zero, new Vector2(1.3f, 1.3f), White, 10);
            var bodyLife = visual.AddComponent<SpriteLife>();
            Bool(bodyLife, "flipByMovement", false);   // 주인공은 조준 방향을 본다
            Shadow(root.transform, 1.15f, -0.64f);
            // 몸·총을 한 덩어리로 묶어 나무·적과 위아래 위치로 앞뒤를 정한다.
            root.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 5;

            var stats = root.AddComponent<PlayerStats>();
            var health = root.AddComponent<PlayerHealth>();
            RefArray(health, "renderers", visual.GetComponent<SpriteRenderer>(), barrel.GetComponent<SpriteRenderer>());
            var controller = root.AddComponent<PlayerController>();
            Ref(controller, "stats", stats);
            Ref(controller, "health", health);
            Ref(controller, "gun", gun);
            Ref(controller, "muzzle", muzzle);
            Ref(controller, "bulletPrefab", bulletPrefab);
            Ref(controller, "bodyRenderer", visual.GetComponent<SpriteRenderer>());
            Ref(controller, "bodyLife", bodyLife);
            Ref(controller, "barrelRenderer", barrel.GetComponent<SpriteRenderer>());
            return controller;
        }

        static Bullet SaveBullet(string name, bool fromPlayer, Sprite sprite, float size, float lifetime)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 15;
            // 그림에 빛 번짐 여백이 있어 크게 그리고, 충돌 반경은 예전 크기에 맞춘다.
            const float art = 1.25f;
            go.transform.localScale = new Vector3(size * art, size * art, 1f);
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f / art;
            collider.isTrigger = true;
            var bullet = go.AddComponent<Bullet>();
            Bool(bullet, "fromPlayer", fromPlayer);
            Number(bullet, "lifetime", lifetime);
            return SavePrefab(go).GetComponent<Bullet>();
        }

        static GameObject EnemyBody(string name, Sprite sprite, Color color, float size)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 5;
            go.transform.localScale = new Vector3(size, size, 1f);
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            return go;
        }

        static void EnemyStats(EnemyBase enemy, SpriteRenderer renderer, int health, float speed, float dropChance)
        {
            Ref(enemy, "bodyRenderer", renderer);
            Int(enemy, "maxHealth", health);
            Number(enemy, "moveSpeed", speed);
            Number(enemy, "dropChance", dropChance);
        }

        // 적 하나를 만든다. 원·삼각형은 원형 충돌, 사각형은 사각 충돌. (저장은 Save로)
        static T Enemy<T>(string name, Sprite sprite, Color color, float size, int health, float speed, float drop, int gold) where T : EnemyBase
        {
            // 그림에는 그림자·외곽 여백이 있어 1.3배로 그리고, 충돌 반경은 예전 몸 크기에 맞춘다.
            const float art = 1.3f;
            var go = EnemyBody(name, sprite, White, size * art);
            go.AddComponent<CircleCollider2D>().radius = 0.5f / art;
            go.AddComponent<SpriteLife>();
            Shadow(go.transform, 0.85f, -0.47f);
            var enemy = go.AddComponent<T>();
            EnemyStats(enemy, go.GetComponent<SpriteRenderer>(), health, speed, drop);
            Int(enemy, "gold", gold);
            var so = new SerializedObject(enemy);
            so.FindProperty("effectColor").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            return enemy;
        }

        static Prop[] Props(params (string file, float scale, float radius)[] list)
        {
            var props = new Prop[list.Length];
            for (int i = 0; i < list.Length; i++)
                props[i] = new Prop { sprite = Art("Props/" + list[i].file, 128), scale = list[i].scale, radius = list[i].radius };
            return props;
        }

        // 발밑 그림자: 캐릭터 아래 바닥에 붙는 반투명 타원 (부모 크기에 비례)
        static void Shadow(Transform parent, float width, float y)
        {
            var go = SpriteObject("Shadow", Art("World/shadow", 128), parent, new Vector2(0f, y), new Vector2(width, width), new Color(1f, 1f, 1f, 0.42f), -6);
            go.name = "Shadow";
        }

        static Sprite Monster(string name) => Art("Characters/" + name, 128);
        static Sprite BossArt(string name) => Art("Characters/" + name, 256);

        static T Save<T>(T enemy) where T : EnemyBase => SavePrefab(enemy.gameObject).GetComponent<T>();

        static BossEnemy Boss(string name, Sprite sprite, Color color, Color core, float size, Bullet bullet, float speed, float bulletSpeed, int gold, params BossPattern[] patterns)
        {
            var enemy = Enemy<BossEnemy>(name, sprite, color, size, 200, speed, 1f, gold);
            enemy.GetComponent<Rigidbody2D>().mass = 20f;
            Int(enemy, "contactDamage", 2);
            Number(enemy, "knockbackResist", 1f);
            Number(enemy, "bulletSpeed", bulletSpeed);
            Ref(enemy, "bulletPrefab", bullet);
            var so = new SerializedObject(enemy);
            var list = so.FindProperty("patterns");
            list.arraySize = patterns.Length;
            for (int i = 0; i < patterns.Length; i++) list.GetArrayElementAtIndex(i).enumValueIndex = (int)patterns[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(enemy);
        }

        // 행성 3개: 행성마다 다른 몬스터 3종과 보스 2마리, 맵 색·지형
        static Object[] CreateStages(Bullet enemyBullet, Bullet sniperBullet)
        {
            // 예전 버전의 적 프리팹은 지운다.
            foreach (var old in new[] { "ChaserEnemy", "ShooterEnemy", "ChargerEnemy", "BossEnemy" })
                AssetDatabase.DeleteAsset($"{Root}/Prefabs/{old}.prefab");
            Directory.CreateDirectory(Root + "/Stages");

            // ── 1. 초원 행성 베르단: 슬라임 / 독침 사수 / 딱정벌레
            var slime = Save(Enemy<ChaserEnemy>("Slime", Monster("slime"), new Color(0.45f, 0.9f, 0.4f), 0.75f, 3, 2.4f, 0.05f, 2));
            var spitter = Enemy<ShooterEnemy>("Spitter", Monster("spitter"), new Color(0.85f, 0.85f, 0.3f), 0.8f, 4, 1.8f, 0.1f, 3);
            Ref(spitter, "bulletPrefab", enemyBullet);
            var spitterPrefab = Save(spitter);
            var beetle = Enemy<ChargerEnemy>("Beetle", Monster("beetle"), new Color(0.75f, 0.5f, 0.25f), 0.9f, 5, 2.2f, 0.1f, 3);
            Number(beetle, "knockbackResist", 0.5f);
            var beetlePrefab = Save(beetle);
            var warden = Boss("Boss_Warden", BossArt("boss_warden"), new Color(0.35f, 0.7f, 0.35f), new Color(1f, 0.95f, 0.5f), 2.2f, enemyBullet, 1.7f, 5.5f, 80,
                BossPattern.Ring, BossPattern.Charge, BossPattern.Spread);
            var verdantLord = Boss("Boss_VerdantLord", BossArt("boss_verdant_lord"), new Color(0.2f, 0.55f, 0.25f), new Color(0.8f, 1f, 0.4f), 2.6f, enemyBullet, 1.6f, 5.5f, 200,
                BossPattern.Ring, BossPattern.Summon, BossPattern.Charge, BossPattern.Spread);

            // ── 2. 빙하 행성 글라시아: 얼음 정령 / 저격수 / 분열체(→ 얼음 파편)
            var wisp = Save(Enemy<ChaserEnemy>("IceWisp", Monster("ice_wisp"), new Color(0.6f, 0.85f, 1f), 0.6f, 3, 3.3f, 0.05f, 3));
            var sniper = Enemy<SniperEnemy>("Sniper", Monster("sniper"), new Color(0.85f, 0.95f, 1f), 0.7f, 5, 1.6f, 0.12f, 5);
            Ref(sniper, "bulletPrefab", sniperBullet);
            Ref(sniper, "aimLine", AimLine(sniper.transform));
            var sniperPrefab = Save(sniper);
            var shard = Save(Enemy<ChaserEnemy>("IceShard", Art("Characters/ice_shard", 96), new Color(0.45f, 0.95f, 1f), 0.45f, 1, 3.6f, 0.02f, 2));
            var splitter = Enemy<SplitterEnemy>("Splitter", Monster("splitter"), new Color(0.3f, 0.75f, 0.9f), 1.05f, 8, 1.6f, 0.15f, 5);
            Ref(splitter, "childPrefab", shard);
            Number(splitter, "knockbackResist", 0.6f);
            var splitterPrefab = Save(splitter);
            var sentinel = Boss("Boss_FrostSentinel", BossArt("boss_frost_sentinel"), new Color(0.55f, 0.8f, 1f), new Color(0.9f, 1f, 1f), 2.1f, enemyBullet, 1.5f, 5.8f, 80,
                BossPattern.Spiral, BossPattern.Spread, BossPattern.Nova);
            var titan = Boss("Boss_GlacierTitan", BossArt("boss_glacier_titan"), new Color(0.35f, 0.6f, 0.9f), new Color(0.85f, 0.95f, 1f), 2.8f, enemyBullet, 1.5f, 6f, 200,
                BossPattern.Nova, BossPattern.Summon, BossPattern.Spiral, BossPattern.Charge, BossPattern.Ring);

            // ── 3. 화염 행성 이그니스: 불씨 / 화염 사수(3갈래) / 자폭병
            var ember = Save(Enemy<ChaserEnemy>("Ember", Monster("ember"), new Color(1f, 0.4f, 0.2f), 0.65f, 4, 2.9f, 0.06f, 3));
            var fireShooter = Enemy<ShooterEnemy>("FireShooter", Monster("fire_shooter"), new Color(0.9f, 0.25f, 0.2f), 0.85f, 6, 1.7f, 0.12f, 5);
            Ref(fireShooter, "bulletPrefab", enemyBullet);
            Int(fireShooter, "bulletsPerShot", 3);
            Number(fireShooter, "fireInterval", 2.1f);
            var fireShooterPrefab = Save(fireShooter);
            var bomber = Enemy<BomberEnemy>("Bomber", Monster("bomber"), new Color(1f, 0.65f, 0.15f), 0.8f, 5, 2.7f, 0.12f, 5);
            var bomberPrefab = Save(bomber);
            var golem = Boss("Boss_MagmaGolem", BossArt("boss_magma_golem"), new Color(0.6f, 0.25f, 0.15f), new Color(1f, 0.55f, 0.1f), 2.3f, enemyBullet, 1.4f, 5.8f, 80,
                BossPattern.Meteor, BossPattern.Ring, BossPattern.Charge);
            var infernoKing = Boss("Boss_InfernoKing", BossArt("boss_inferno_king"), new Color(0.85f, 0.15f, 0.1f), new Color(1f, 0.8f, 0.2f), 2.9f, enemyBullet, 1.6f, 6.2f, 200,
                BossPattern.Meteor, BossPattern.Spiral, BossPattern.Summon, BossPattern.Ring, BossPattern.Charge);

            var verdant = Stage("Stage1_Verdant", "stage.1",
                new Color(0.06f, 0.1f, 0.07f), new Color(0.12f, 0.2f, 0.13f), new Color(1f, 1f, 1f, 0.05f), new Color(0.3f, 0.45f, 0.28f),
                new Color(0.3f, 0.4f, 0.25f), Color.clear, 1f,
                new[] { Pillar(-8f, 3.5f, 1f), Pillar(8f, -3.5f, 1f) },
                Waves(slime, spitterPrefab, beetlePrefab, warden, "WARDEN", 160, verdantLord, "VERDANT LORD", 420, 1f, 1f));
            var glacia = Stage("Stage2_Glacia", "stage.2",
                new Color(0.07f, 0.09f, 0.14f), new Color(0.16f, 0.22f, 0.3f), new Color(0.8f, 0.9f, 1f, 0.07f), new Color(0.55f, 0.7f, 0.85f),
                new Color(0.75f, 0.9f, 1f), Color.clear, 1.6f,
                new[] { Pillar(-6f, 3f, 1.2f), Pillar(6f, 3f, 1.2f), Pillar(-6f, -3f, 1.2f), Pillar(6f, -3f, 1.2f) },
                Waves(wisp, sniperPrefab, splitterPrefab, sentinel, "FROST SENTINEL", 320, titan, "GLACIER TITAN", 800, 1.8f, 1.08f));
            var ignis = Stage("Stage3_Ignis", "stage.3",
                new Color(0.1f, 0.05f, 0.04f), new Color(0.2f, 0.1f, 0.08f), new Color(1f, 0.6f, 0.4f, 0.05f), new Color(0.45f, 0.2f, 0.15f),
                new Color(0.35f, 0.2f, 0.18f), new Color(1f, 0.45f, 0.1f, 0.6f), 2.4f,
                new[] { Lava(-5.5f, 0f, 3f, 1.6f), Lava(5.5f, 0f, 3f, 1.6f), Lava(0f, 4f, 2.4f, 1.2f), Lava(0f, -4f, 2.4f, 1.2f), Pillar(-9f, 4f, 1f), Pillar(9f, -4f, 1f) },
                Waves(ember, fireShooterPrefab, bomberPrefab, golem, "MAGMA GOLEM", 520, infernoKing, "INFERNO KING", 1300, 2.8f, 1.15f));
            var rock = Art("World/rock", 128);
            // 맵 소품 (판마다 무작위 배치)
            verdant.ConfigureProps(
                Props(("meadow_tree", 1.25f, 0.3f), ("meadow_tree_dark", 1.25f, 0.3f), ("meadow_pine", 1.3f, 0.28f), ("meadow_tree_autumn", 1.2f, 0.3f), ("meadow_rock", 1.25f, 0.48f)),
                Props(("meadow_rock_brown", 0.85f, 0.33f), ("meadow_stump", 0.8f, 0.3f), ("meadow_rock", 0.75f, 0.3f)),
                Props(("meadow_bush0", 0.7f, 0f), ("meadow_bush1", 0.7f, 0f), ("meadow_bush2", 0.7f, 0f), ("meadow_bush3", 0.7f, 0f), ("meadow_bush4", 0.6f, 0f),
                      ("meadow_bush5", 0.6f, 0f), ("meadow_bush6", 0.65f, 0f), ("meadow_bush7", 0.6f, 0f), ("meadow_flower0", 0.6f, 0f), ("meadow_flower1", 0.6f, 0f),
                      ("meadow_flower2", 0.6f, 0f), ("meadow_flower3", 0.6f, 0f), ("meadow_sprout0", 0.6f, 0f), ("meadow_sprout1", 0.6f, 0f), ("meadow_mushroom", 0.55f, 0f), ("meadow_leaves", 0.6f, 0f)),
                Props(("meadow_tree", 1.15f, 0f), ("meadow_tree_dark", 1.15f, 0f), ("meadow_pine", 1.2f, 0f), ("meadow_bush0", 1f, 0f), ("meadow_bush1", 1f, 0f), ("meadow_tree_autumn", 1.1f, 0f)),
                Props(), 7, 45, 0);
            glacia.ConfigureProps(
                Props(("ice_pine", 1.3f, 0.28f), ("ice_pine_light", 1.3f, 0.28f), ("ice_rock", 1.3f, 0.5f), ("ice_crystal", 1.2f, 0.42f), ("ice_deadtree", 1.2f, 0.3f)),
                Props(("ice_rock_small", 0.8f, 0.32f), ("ice_crystal", 0.7f, 0.28f)),
                Props(("ice_snowpile", 0.7f, 0f), ("ice_snowlump", 0.6f, 0f), ("ice_shards", 0.6f, 0f), ("ice_bush", 0.65f, 0f), ("ice_twig", 0.6f, 0f)),
                Props(("ice_pine", 1.2f, 0f), ("ice_pine_light", 1.2f, 0f), ("ice_rock", 1.1f, 0f), ("ice_snowpile", 1.2f, 0f)),
                Props(), 6, 35, 0);
            ignis.ConfigureProps(
                Props(("fire_rock", 1.3f, 0.5f), ("fire_rock_glow", 1.3f, 0.5f), ("fire_obsidian", 1.2f, 0.42f), ("fire_deadtree", 1.25f, 0.28f), ("fire_deadtree2", 1.25f, 0.28f)),
                Props(("fire_rock_small", 0.85f, 0.32f), ("fire_stump", 0.8f, 0.3f)),
                Props(("fire_bone", 0.8f, 0f), ("fire_skull", 0.7f, 0f), ("fire_crack", 0.8f, 0f), ("fire_crack_small", 0.7f, 0f), ("fire_ash", 0.8f, 0f)),
                Props(("fire_rock", 1.1f, 0f), ("fire_rock_glow", 1.1f, 0f), ("fire_obsidian", 1.1f, 0f), ("fire_deadtree", 1.1f, 0f)),
                Props(("fire_lava0", 1.4f, 0f), ("fire_lava1", 1.6f, 0f), ("fire_lava2", 1.2f, 0f)), 5, 32, 3);
            verdant.ConfigureAmbient(1);
            glacia.ConfigureAmbient(2);
            ignis.ConfigureAmbient(3);
            verdant.ConfigureArt(Art("World/planet_verdant", 256), Art("World/floor_grass", 16, 0f, true), rock, null);
            glacia.ConfigureArt(Art("World/planet_glacia", 256), Art("World/floor_ice", 16, 0f, true), Art("World/ice_pillar", 128), null);
            ignis.ConfigureArt(Art("World/planet_ignis", 256), Art("World/floor_lava", 16, 0f, true), Art("World/rock_dark", 128), Art("World/lava_pool", 128));
            foreach (var stage in new[] { verdant, glacia, ignis }) EditorUtility.SetDirty(stage);
            return new Object[] { verdant, glacia, ignis };
        }

        static Obstacle Pillar(float x, float y, float size) => new Obstacle { position = new Vector2(x, y), size = Vector2.one * size };
        static Obstacle Lava(float x, float y, float w, float h) => new Obstacle { position = new Vector2(x, y), size = new Vector2(w, h), hazard = true };

        // 웨이브 10개: 5웨이브 중간 보스, 10웨이브 최종 보스. 웨이브가 오를수록 수·생성 속도·이동 속도·체력이 오른다.
        static WaveData[] Waves(EnemyBase a, EnemyBase b, EnemyBase c, BossEnemy mid, string midName, int midHealth,
            BossEnemy final, string finalName, int finalHealth, float healthBase, float speedBase)
        {
            var waves = new WaveData[10];
            for (int w = 1; w <= 10; w++)
            {
                var wave = new WaveData
                {
                    speedMultiplier = speedBase * (1f + 0.035f * (w - 1)),
                    healthMultiplier = healthBase * (1f + 0.17f * (w - 1)),
                    spawnInterval = Mathf.Max(0.28f, 0.7f - 0.045f * w),
                };
                if (w == 5)
                {
                    wave.groups = Groups(a, 8, b, 3, c, 2);
                    wave.boss = mid;
                    wave.bossName = midName;
                    wave.bossHealth = midHealth;
                    wave.spawnInterval = 0.8f;
                }
                else if (w == 10)
                {
                    wave.groups = Groups(a, 12, b, 6, c, 4);
                    wave.boss = final;
                    wave.bossName = finalName;
                    wave.bossHealth = finalHealth;
                    wave.spawnInterval = 0.6f;
                }
                else wave.groups = Groups(a, 6 + 2 * w, b, w >= 2 ? w + 1 : 0, c, w >= 3 ? w - 1 : 0);
                waves[w - 1] = wave;
            }
            return waves;
        }

        static SpawnGroup[] Groups(EnemyBase a, int na, EnemyBase b, int nb, EnemyBase c, int nc)
        {
            var list = new List<SpawnGroup> { new SpawnGroup { prefab = a, count = na } };
            if (nb > 0) list.Add(new SpawnGroup { prefab = b, count = nb });
            if (nc > 0) list.Add(new SpawnGroup { prefab = c, count = nc });
            return list.ToArray();
        }

        static StageData Stage(string file, string key, Color background, Color floor, Color grid, Color wall, Color obstacle, Color hazard,
            float gold, Obstacle[] obstacles, WaveData[] waves)
        {
            var stage = LoadOrCreate<StageData>($"{Root}/Stages/{file}.asset");
            stage.Configure(key, background, floor, grid, wall, obstacle, hazard, gold, obstacles, waves);
            EditorUtility.SetDirty(stage);
            return stage;
        }

        // 저격수 조준선 (처음엔 꺼져 있다)
        static LineRenderer AimLine(Transform parent)
        {
            var go = new GameObject("AimLine", typeof(LineRenderer));
            go.transform.SetParent(parent, false);
            var line = go.GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = line.endWidth = 0.05f;
            line.sortingOrder = 12;
            line.sharedMaterial = LineMaterial();
            line.enabled = false;
            return line;
        }

        static Material LineMaterial()
        {
            string path = Root + "/Art/Line.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Coin SaveCoin()
        {
            var go = new GameObject("Coin");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Art("World/coin", 50);
            renderer.sortingOrder = 4;
            var coin = go.AddComponent<Coin>();
            Ref(coin, "sprite", renderer);
            return SavePrefab(go).GetComponent<Coin>();
        }

        static DroppedItem SaveDroppedItem()
        {
            var go = new GameObject("DroppedItem");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;
            var pillar = SpriteObject("Pillar", square, go.transform, new Vector2(0f, 3f), new Vector2(0.35f, 6f), White, 1);
            var glow = SpriteObject("Glow", circle, go.transform, Vector2.zero, Vector2.one, White, 2);
            // 장비 그림은 떨어질 때 정해진다. (DroppedItem.Setup)
            var icon = SpriteObject("Icon", square, go.transform, Vector2.zero, new Vector2(0.62f, 0.62f), White, 3);
            var dropped = go.AddComponent<DroppedItem>();
            Ref(dropped, "icon", icon.GetComponent<SpriteRenderer>());
            Ref(dropped, "glow", glow.GetComponent<SpriteRenderer>());
            Ref(dropped, "pillar", pillar.GetComponent<SpriteRenderer>());
            return SavePrefab(go).GetComponent<DroppedItem>();
        }

        static GameObject SavePrefab(GameObject go)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/Prefabs/{go.name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------- UI ----------

        static PickupFeed BuildUI(GameManager game, WaveManager waves, PlayerController player, InventoryManager inventory, Texture2D crosshair, ShopManager shop)
        {
            var canvas = new GameObject("GameUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            // Expand: 화면 비율이 16:9 가 아니어도(작업 표시줄 등) 1280x720 화면 전체가 항상 보이게 한다.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = canvas.transform;
            var gameUI = canvas.gameObject.AddComponent<GameUI>();
            Ref(gameUI, "game", game);
            Ref(gameUI, "waves", waves);
            Ref(gameUI, "player", player);
            Ref(gameUI, "inventory", inventory);

            Ref(gameUI, "crosshair", crosshair);
            // 체력이 낮을 때 붉어지는 화면 가장자리 (HUD 아래, 월드 위)
            var edge = Stretch(Box("LowHealthVignette", ui, Vector2.zero, Vector2.zero, Color.clear), ui);
            edge.GetComponent<Image>().sprite = vignette;
            Ref(gameUI, "vignette", edge.GetComponent<Image>());
            BuildHud(ui, gameUI);
            var feed = BuildPickupFeed(ui);
            BuildUpgradePanel(ui, gameUI, game);
            var view = BuildInventoryPanel(ui, game, inventory, player, shop);
            Ref(gameUI, "inventoryView", view);
            BuildTitlePanel(ui, gameUI, game);
            BuildResultPanel(ui, gameUI, game);
            var settings = BuildSettingsPanel(ui);
            BuildPausePanel(ui, gameUI, game, settings);
            settings.transform.SetAsLastSibling();
            Ref(gameUI, "settingsPanel", settings);
            // 타이틀의 SETTINGS 버튼은 설정 창을 만든 뒤에 연결한다.
            var titleSettings = ui.Find("TitlePanel/SettingsButton").GetComponent<Button>();
            UnityEventTools.AddPersistentListener(titleSettings.onClick, settings.Open);
            BuildPerfOverlay(ui);
            StyleButtons(ui);
            return feed;
        }

        // 버튼마다 지정한 색에 가장 가까운 Kenney 픽셀 버튼을 입힌다. 밝은 버튼(노랑·회색)은 글자를 어둡게.
        static void StyleButtons(Transform ui)
        {
            foreach (var button in ui.GetComponentsInChildren<Button>(true))
            {
                if (button.name.StartsWith("Card")) continue;   // 업그레이드 카드는 패널 모양 그대로
                var image = button.GetComponent<Image>();
                Color.RGBToHSV(image.color, out float h, out float s, out float v);
                string color = s < 0.45f ? "grey"
                    : h < 0.05f || h > 0.92f ? "red"
                    : h < 0.19f ? "yellow"
                    : h < 0.45f ? "green"
                    : "blue";
                image.sprite = buttonSprites[color];
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.88f, 0.94f, 1f);
                colors.selectedColor = Color.white;
                colors.pressedColor = new Color(0.7f, 0.7f, 0.75f);
                colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.75f);
                button.colors = colors;
                if (color == "yellow" || color == "grey")
                    foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.color = new Color(0.16f, 0.12f, 0.14f);
            }
        }

        static void BuildHud(Transform ui, GameUI gameUI)
        {
            var hud = Stretch(new GameObject("HUD", typeof(RectTransform)), ui);
            // 화면 가장자리를 어둡게 해서 가운데 전투에 시선이 모이게 한다.
            var vignette = Stretch(new GameObject("Vignette", typeof(RectTransform), typeof(Image)), hud.transform);
            vignette.GetComponent<Image>().sprite = Art("UI/vignette", 100);
            vignette.GetComponent<Image>().raycastTarget = false;
            var health = Bar("HealthBar", hud.transform, new Vector2(-470f, 322f), new Vector2(260f, 22f), new Color(0.35f, 0.9f, 0.5f));
            var healthText = Text("HealthText", health.parent, "HP  5 / 5", 16, Vector2.zero, new Vector2(260f, 22f), White);
            var dash = Bar("DashBar", hud.transform, new Vector2(-470f, 302f), new Vector2(260f, 10f), new Color(0.4f, 0.85f, 1f));
            Icon("HeartIcon", hud.transform, Art("UI/icon_heart", 64), new Vector2(-618f, 322f), 34f);
            Icon("DashIcon", hud.transform, Art("UI/icon_bolt", 64), new Vector2(-616f, 302f), 22f);
            var waveText = Text("WaveText", hud.transform, "WAVE  1 / 10", 26, new Vector2(0f, 322f), new Vector2(300f, 40f), White);
            // 오른쪽 위 정보줄: 아이콘 + 왼쪽 정렬 글자
            var enemiesText = HudLine("EnemiesText", hud.transform, Art("Characters/slime", 128), 334f, Dim);
            var killsText = HudLine("KillsText", hud.transform, Art("UI/icon_skull", 64), 310f, Dim);
            var bagText = HudLine("BagText", hud.transform, Art("UI/icon_bag", 64), 286f, Dim);
            var banner = Text("Banner", hud.transform, "WAVE 1", 72, new Vector2(0f, 90f), new Vector2(900f, 120f), White);
            banner.fontStyle = FontStyles.Bold;
            banner.gameObject.SetActive(false);
            var statsPanel = BuildStatsPanel("StatsPanel", hud.transform, new Vector2(-122f, -349f), true);
            Text("Hint", hud.transform, "#hud.hint", 13, new Vector2(505f, -349f), new Vector2(240f, 22f), Dim);
            var tip = Text("Tip", hud.transform, "#hud.tip", 20, new Vector2(0f, -230f), new Vector2(1000f, 60f), new Color(1f, 0.95f, 0.6f));
            tip.gameObject.SetActive(false);
            Ref(gameUI, "tipText", tip);

            // 보스 체력 바
            var bossPanel = new GameObject("BossPanel", typeof(RectTransform));
            Rect(bossPanel, hud.transform, new Vector2(0f, 270f), new Vector2(620f, 50f));
            var bossName = Text("BossName", bossPanel.transform, "BOSS", 18, new Vector2(0f, 12f), new Vector2(600f, 24f), new Color(1f, 0.55f, 0.5f));
            bossName.fontStyle = FontStyles.Bold;
            var bossFill = Bar("BossBar", bossPanel.transform, new Vector2(0f, -10f), new Vector2(600f, 14f), new Color(0.95f, 0.3f, 0.35f));
            bossPanel.SetActive(false);
            hud.SetActive(false);

            Ref(gameUI, "hudPanel", hud);
            Ref(gameUI, "healthFill", health);
            Ref(gameUI, "healthText", healthText);
            Ref(gameUI, "dashFill", dash);
            Ref(gameUI, "waveText", waveText);
            Ref(gameUI, "enemiesText", enemiesText);
            Ref(gameUI, "killsText", killsText);
            Ref(gameUI, "bagText", bagText);
            Ref(gameUI, "goldText", HudLine("GoldText", hud.transform, Art("UI/icon_coin", 64), 262f, new Color(1f, 0.85f, 0.35f)));
            Ref(gameUI, "bannerText", banner);
            Ref(gameUI, "statsPanel", statsPanel);
            Ref(gameUI, "bossPanel", bossPanel);
            Ref(gameUI, "bossName", bossName);
            Ref(gameUI, "bossFill", bossFill);
        }

        // 능력치 8칸 패널. compact 는 전투 HUD 아래쪽 한 줄, 아니면 로비·가방의 큰 상자.
        static readonly string[] StatIcons = { "MaxHealth", "Damage", "FireRate", "MoveSpeed", "Multishot", "Pierce", "Critical", "QuickDash", "Lifesteal" };

        static StatsPanel BuildStatsPanel(string name, Transform parent, Vector2 position, bool compact)
        {
            var root = compact ? new GameObject(name, typeof(RectTransform)) : Box(name, parent, position, new Vector2(1150f, 80f), new Color(0.08f, 0.1f, 0.15f));
            if (compact) Rect(root, parent, position, new Vector2(860f, 22f));
            var panel = root.AddComponent<StatsPanel>();
            var values = new Object[StatsPanel.Count];
            var names = new Object[StatsPanel.Count];
            float step = compact ? 105f : 126f;
            for (int i = 0; i < StatsPanel.Count; i++)
            {
                float x = (i - (StatsPanel.Count - 1) / 2f) * step;
                var icon = Art("Upgrades/" + StatIcons[i], 128);
                if (compact)
                {
                    Icon("Icon" + i, root.transform, icon, new Vector2(x - 44f, 0f), 18f);
                    var value = Text("Value" + i, root.transform, "", 14, new Vector2(x + 10f, 0f), new Vector2(82f, 20f), White);
                    value.alignment = TextAlignmentOptions.Left;
                    value.enableAutoSizing = true;
                    value.fontSizeMin = 10f;
                    value.fontSizeMax = 14f;
                    values[i] = value;
                    names[i] = null;
                }
                else
                {
                    Icon("Icon" + i, root.transform, icon, new Vector2(x - 40f, -12f), 40f);
                    var label = Text("Name" + i, root.transform, "", 13, new Vector2(x + 24f, 0f), new Vector2(80f, 18f), Dim);
                    label.alignment = TextAlignmentOptions.Left;
                    var value = Text("Value" + i, root.transform, "", 21, new Vector2(x + 24f, -22f), new Vector2(80f, 26f), White);
                    value.alignment = TextAlignmentOptions.Left;
                    value.fontStyle = FontStyles.Bold;
                    value.enableAutoSizing = true;
                    value.fontSizeMin = 13f;
                    value.fontSizeMax = 21f;
                    values[i] = value;
                    names[i] = label;
                }
            }
            if (!compact)
            {
                var caption = Text("Caption", root.transform, "", 13, new Vector2(0f, 26f), new Vector2(1100f, 20f), new Color(0.55f, 0.9f, 1f));
                Ref(panel, "caption", caption);
            }
            RefArray(panel, "values", values);
            if (!compact) RefArray(panel, "names", names);
            return panel;
        }

        static TMP_Text HudLine(string name, Transform parent, Sprite icon, float y, Color color)
        {
            Icon(name + "Icon", parent, icon, new Vector2(418f, y), 22f);
            var text = Text(name, parent, "", 17, new Vector2(542f, y), new Vector2(200f, 26f), color);
            text.alignment = TextAlignmentOptions.Left;
            return text;
        }

        static PickupFeed BuildPickupFeed(Transform ui)
        {
            var root = Stretch(new GameObject("PickupFeed", typeof(RectTransform)), ui);
            var flash = Stretch(Box("Flash", root.transform, Vector2.zero, Vector2.zero, Color.clear), root.transform);
            var feedRoot = new GameObject("Lines", typeof(RectTransform));
            Rect(feedRoot, root.transform, new Vector2(0f, -300f), new Vector2(900f, 200f));
            ((RectTransform)feedRoot.transform).pivot = new Vector2(0.5f, 0f);

            // 전설 획득 배너
            var banner = Box("LegendaryBanner", root.transform, new Vector2(0f, 120f), new Vector2(760f, 150f), new Color(0.16f, 0.1f, 0.02f, 0.94f));
            var outline = banner.AddComponent<Outline>();
            outline.effectColor = Grades.Color(ItemGrade.Legendary);
            outline.effectDistance = new Vector2(4f, -4f);
            var group = banner.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var bannerTitle = Text("Title", banner.transform, "#feed.legendary", 46, new Vector2(0f, 28f), new Vector2(740f, 60f), Grades.Color(ItemGrade.Legendary));
            bannerTitle.fontStyle = FontStyles.Bold;
            var bannerName = Text("Name", banner.transform, "", 32, new Vector2(40f, -32f), new Vector2(640f, 50f), White);
            Glow(Icon("IconGlow", banner.transform, uiCell, new Vector2(-300f, 0f), 130f), new Color(1f, 0.75f, 0.2f, 0.5f));
            var legendaryIcon = Icon("Icon", banner.transform, null, new Vector2(-300f, 0f), 112f);
            banner.SetActive(false);
            var particles = new GameObject("Particles", typeof(RectTransform));
            Rect(particles, root.transform, new Vector2(0f, 120f), Vector2.zero);

            var feed = root.AddComponent<PickupFeed>();
            Ref(feed, "feedRoot", feedRoot.transform);
            Ref(feed, "legendaryBanner", group);
            Ref(feed, "legendaryName", bannerName);
            Ref(feed, "legendaryIcon", legendaryIcon);
            Ref(feed, "flash", flash.GetComponent<Image>());
            Ref(feed, "particleRoot", particles.transform);
            Ref(feed, "font", font);
            return feed;
        }

        static void BuildUpgradePanel(Transform ui, GameUI gameUI, GameManager game)
        {
            var upgrade = Stretch(Box("UpgradePanel", ui, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.75f)), ui);
            var upgradeTitle = Text("Title", upgrade.transform, "#upgrade.title", 44, new Vector2(0f, 215f), new Vector2(900f, 60f), White);
            upgradeTitle.fontStyle = FontStyles.Bold;
            Text("Hint", upgrade.transform, "#upgrade.hint", 18, new Vector2(0f, -215f), new Vector2(600f, 28f), Dim);
            var stripes = new Object[3];
            var cardTitles = new Object[3];
            var cardIcons = new Object[3];
            var cardDescriptions = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                var card = new GameObject("Card" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                Rect(card, upgrade.transform, new Vector2((i - 1) * 300f, 0f), new Vector2(260f, 320f));
                Rounded(card.GetComponent<Image>(), uiPanel);
                card.GetComponent<Image>().color = new Color(0.16f, 0.18f, 0.27f);
                var cardButton = card.GetComponent<Button>();
                var colors = cardButton.colors;
                colors.highlightedColor = new Color(1.5f, 1.5f, 1.5f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
                cardButton.colors = colors;
                UnityEventTools.AddIntPersistentListener(cardButton.onClick, game.ChooseUpgrade, i);
                var stripe = Box("Stripe", card.transform, new Vector2(0f, 148f), new Vector2(260f, 24f), White);
                stripes[i] = stripe.GetComponent<Image>();
                Text("Key", card.transform, (i + 1).ToString(), 20, new Vector2(0f, 148f), new Vector2(60f, 24f), new Color(0.05f, 0.05f, 0.1f)).fontStyle = FontStyles.Bold;
                cardIcons[i] = Icon("Icon", card.transform, null, new Vector2(0f, 70f), 120f);
                var cardTitle = Text("Title", card.transform, "UPGRADE", 28, new Vector2(0f, -18f), new Vector2(240f, 44f), White);
                cardTitle.fontStyle = FontStyles.Bold;
                cardTitles[i] = cardTitle;
                var description = Text("Description", card.transform, "", 19, new Vector2(0f, -94f), new Vector2(236f, 124f), Dim);
                description.enableAutoSizing = true;
                description.fontSizeMin = 12f;
                description.fontSizeMax = 19f;
                cardDescriptions[i] = description;
            }
            upgrade.SetActive(false);
            Ref(gameUI, "upgradePanel", upgrade);
            RefArray(gameUI, "cardStripes", stripes);
            RefArray(gameUI, "cardTitles", cardTitles);
            RefArray(gameUI, "cardIcons", cardIcons);
            RefArray(gameUI, "cardDescriptions", cardDescriptions);
        }

        static readonly string[] EmptySlotArt = { "HunterBow", "HunterHood", "HunterVest", "HunterGloves", "HunterBoots", "HunterCharm" };

        static InventoryView BuildInventoryPanel(Transform ui, GameManager game, InventoryManager inventory, PlayerController player, ShopManager shop)
        {
            var panel = Stretch(Box("InventoryPanel", ui, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.07f, 0.985f)), ui);
            panel.GetComponent<Image>().raycastTarget = true;
            var view = panel.AddComponent<InventoryView>();

            // 위쪽 줄: 왼쪽 제목 · 가운데 행성 선택 · 오른쪽 골드
            var header = Text("Header", panel.transform, "LOBBY", 24, new Vector2(-515f, 312f), new Vector2(200f, 60f), White);
            header.fontStyle = FontStyles.Bold;
            header.alignment = TextAlignmentOptions.Left;
            header.enableAutoSizing = true;
            header.fontSizeMin = 16f;
            header.fontSizeMax = 24f;
            var goldBox = Box("GoldBox", panel.transform, new Vector2(515f, 312f), new Vector2(210f, 48f), new Color(0.16f, 0.13f, 0.08f));
            Icon("GoldIcon", goldBox.transform, Art("UI/icon_coin", 64), new Vector2(-78f, 0f), 26f);
            var gold = Text("Gold", goldBox.transform, "", 19, new Vector2(18f, 0f), new Vector2(170f, 32f), new Color(1f, 0.85f, 0.35f));
            gold.enableAutoSizing = true;
            gold.fontSizeMin = 12f;
            gold.fontSizeMax = 19f;
            var subHeader = Text("SubHeader", panel.transform, "", 16, new Vector2(0f, 284f), new Vector2(1100f, 26f), Dim);

            // 장착 칸 6개 (2열 × 3행)
            Text("EquippedLabel", panel.transform, "#inv.equipped", 18, new Vector2(-470f, 238f), new Vector2(220f, 26f), Dim);
            var equipCells = new Object[InventoryManager.SlotCount];
            for (int i = 0; i < equipCells.Length; i++)
            {
                var position = new Vector2(-520f + (i % 2) * 100f, 178f - (i / 2) * 96f);
                var cell = Cell("Equip" + i, panel.transform, view, position, new Vector2(92f, 88f), true, i);
                Ref(cell, "emptyIcon", Art("Items/" + EmptySlotArt[i], 128));
                equipCells[i] = cell;
            }

            // 가방 칸 20개 (5열 × 4행)
            var bagLabel = Text("BagLabel", panel.transform, "BAG  0 / 20", 18, new Vector2(-75f, 238f), new Vector2(230f, 26f), Dim);
            // 가방이 20칸을 넘으면 페이지로 넘겨 본다.
            var pageButtons = new GameObject("PageButtons", typeof(RectTransform));
            Rect(pageButtons, panel.transform, Vector2.zero, Vector2.zero);
            Button("PrevPage", pageButtons.transform, "<", new Vector2(52f, 238f), view.PrevPage, new Vector2(30f, 28f), 18);
            var pageLabel = Text("PageLabel", pageButtons.transform, "1 / 2", 15, new Vector2(92f, 238f), new Vector2(50f, 26f), Dim);
            Button("NextPage", pageButtons.transform, ">", new Vector2(132f, 238f), view.NextPage, new Vector2(30f, 28f), 18);
            var bagCells = new Object[20];
            for (int i = 0; i < bagCells.Length; i++)
            {
                var position = new Vector2(-200f + (i % 5) * 88f, 182f - (i / 5) * 88f);
                bagCells[i] = Cell("Bag" + i, panel.transform, view, position, new Vector2(82f, 82f), false, i);
            }

            // 상세 정보 + 버튼
            Box("DetailBox", panel.transform, new Vector2(410f, 75f), new Vector2(340f, 310f), new Color(0.1f, 0.11f, 0.16f));
            var detailGlow = Glow(Icon("DetailGlow", panel.transform, uiCell, new Vector2(290f, 180f), 90f), White);
            var detailIcon = Icon("DetailIcon", panel.transform, null, new Vector2(290f, 180f), 76f);
            var detailName = Text("DetailName", panel.transform, "", 24, new Vector2(455f, 180f), new Vector2(230f, 70f), White);
            detailName.fontStyle = FontStyles.Bold;
            detailName.alignment = TextAlignmentOptions.Left;
            detailName.enableAutoSizing = true;
            detailName.fontSizeMin = 14f;
            detailName.fontSizeMax = 24f;
            var detailInfo = Text("DetailInfo", panel.transform, "", 17, new Vector2(410f, 38f), new Vector2(310f, 200f), Dim);
            detailInfo.enableAutoSizing = true;
            detailInfo.fontSizeMin = 11f;
            detailInfo.fontSizeMax = 17f;
            Button("SortButton", panel.transform, "#inv.sort", new Vector2(200f, 238f), view.Sort, new Vector2(70f, 30f), 16)
                .GetComponent<Image>().color = new Color(0.3f, 0.33f, 0.45f);
            var multi = Button("MultiButton", panel.transform, "", new Vector2(302f, 238f), view.ToggleMulti, new Vector2(118f, 30f), 14);
            multi.GetComponent<Image>().color = new Color(0.25f, 0.7f, 0.4f);
            // 합성: 같은 등급 3개 → 한 등급 위 1개 (로비 전용)
            var synth = Button("SynthButton", panel.transform, "", new Vector2(424f, 238f), view.Synthesize, new Vector2(110f, 30f), 14);
            synth.GetComponent<Image>().color = new Color(0.65f, 0.4f, 0.9f);
            var primary = Button("PrimaryButton", panel.transform, "", new Vector2(296f, -120f), view.Primary, new Vector2(106f, 48f), 17);
            var enhance = Button("EnhanceButton", panel.transform, "", new Vector2(410f, -120f), view.Enhance, new Vector2(116f, 48f), 17);
            enhance.GetComponent<Image>().color = new Color(0.65f, 0.4f, 0.9f);
            var secondary = Button("SecondaryButton", panel.transform, "", new Vector2(528f, -120f), view.Secondary, new Vector2(112f, 48f), 17);
            secondary.GetComponent<Image>().color = new Color(0.75f, 0.3f, 0.3f);
            // "3개 판매 +67 G" 처럼 긴 글자는 줄바꿈 대신 글자를 줄여 한 줄에 맞춘다.
            foreach (var actionButton in new[] { primary, enhance, secondary })
            {
                var label = actionButton.GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = true;
                label.fontSizeMin = 11f;
                label.fontSizeMax = 17f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            var notice = Text("Notice", panel.transform, "", 16, new Vector2(410f, -157f), new Vector2(340f, 24f), new Color(1f, 0.5f, 0.45f));

            var statsPanel = BuildStatsPanel("StatsPanel", panel.transform, new Vector2(0f, -212f), false);
            var setText = Text("Sets", panel.transform, "", 13, new Vector2(0f, -271f), new Vector2(1150f, 36f), Dim);

            // 로비 전용 버튼 / 전투 중 안내
            var lobbyButtons = new GameObject("LobbyButtons", typeof(RectTransform));
            Rect(lobbyButtons, panel.transform, Vector2.zero, Vector2.zero);
            Button("TitleButton", lobbyButtons.transform, "#inv.title", new Vector2(-330f, -318f), game.ReturnToTitle, new Vector2(180f, 52f), 24);
            Button("ShopButton", lobbyButtons.transform, "#inv.shop", new Vector2(-110f, -318f), view.OpenShop, new Vector2(200f, 52f), 24)
                .GetComponent<Image>().color = new Color(0.85f, 0.6f, 0.15f);
            Button("BattleButton", lobbyButtons.transform, "#inv.battle", new Vector2(200f, -318f), game.StartGame, new Vector2(300f, 52f), 26)
                .GetComponent<Image>().color = new Color(0.25f, 0.7f, 0.4f);
            // 스테이지(행성) 선택 상자: 행성 그림 + 이름·최고 기록, 양옆 화살표
            Box("StageBox", lobbyButtons.transform, new Vector2(0f, 312f), new Vector2(640f, 66f), new Color(0.09f, 0.13f, 0.2f));
            var stageImage = Icon("StagePlanet", lobbyButtons.transform, null, new Vector2(-268f, 312f), 64f);
            var stageText = Text("StageText", lobbyButtons.transform, "", 20, new Vector2(34f, 312f), new Vector2(540f, 58f), new Color(0.55f, 0.9f, 1f));
            stageText.fontStyle = FontStyles.Bold;
            stageText.enableAutoSizing = true;
            stageText.fontSizeMin = 12f;
            stageText.fontSizeMax = 20f;
            Button("StagePrev", lobbyButtons.transform, "<", new Vector2(-352f, 312f), game.PreviousStage, new Vector2(40f, 44f), 22);
            Button("StageNext", lobbyButtons.transform, ">", new Vector2(352f, 312f), game.NextStage, new Vector2(40f, 44f), 22);
            Text("LobbyHint", lobbyButtons.transform, "#inv.lobbyHint", 12, new Vector2(0f, -352f), new Vector2(400f, 16f), Dim);
            var battleHint = Text("BattleHint", panel.transform, "#inv.battleHint", 20, new Vector2(0f, -310f), new Vector2(600f, 30f), Dim).gameObject;

            // 삭제 확인 창
            var confirm = Stretch(Box("ConfirmDialog", panel.transform, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.65f)), panel.transform);
            confirm.GetComponent<Image>().raycastTarget = true;
            var confirmBox = Box("Box", confirm.transform, Vector2.zero, new Vector2(540f, 250f), new Color(0.14f, 0.15f, 0.22f));
            confirmBox.AddComponent<Outline>().effectColor = new Color(1f, 0.45f, 0.4f);
            var confirmText = Text("Message", confirmBox.transform, "", 22, new Vector2(0f, 40f), new Vector2(490f, 130f), White);
            confirmText.enableAutoSizing = true;
            confirmText.fontSizeMin = 14f;
            confirmText.fontSizeMax = 22f;
            var yes = Button("Yes", confirmBox.transform, "", new Vector2(-100f, -78f), view.ConfirmDelete, new Vector2(170f, 50f), 22);
            yes.GetComponent<Image>().color = new Color(0.75f, 0.3f, 0.3f);
            Button("No", confirmBox.transform, "#inv.cancel", new Vector2(100f, -78f), view.CancelDelete, new Vector2(170f, 50f), 22);
            confirm.SetActive(false);

            var shopPanel = BuildShopPanel(panel.transform, shop);
            Ref(view, "game", game);
            Ref(view, "inventory", inventory);
            Ref(view, "shopPanel", shopPanel);
            Ref(view, "goldText", gold);
            Ref(view, "pageLabel", pageLabel);
            Ref(view, "pageButtons", pageButtons);
            Ref(view, "enhanceButton", enhance.GetComponent<Button>());
            Ref(view, "enhanceLabel", enhance.GetComponentInChildren<TMP_Text>());
            Ref(view, "stageText", stageText);
            Ref(view, "stageImage", stageImage);
            Ref(view, "stats", player.Stats);
            RefArray(view, "bagCells", bagCells);
            RefArray(view, "equipCells", equipCells);
            Ref(view, "header", header);
            Ref(view, "subHeader", subHeader);
            Ref(view, "bagLabel", bagLabel);
            Ref(view, "detailName", detailName);
            Ref(view, "detailInfo", detailInfo);
            Ref(view, "detailIcon", detailIcon);
            Ref(view, "detailGlow", detailGlow);
            Ref(view, "statsPanel", statsPanel);
            Ref(view, "multiButton", multi.GetComponent<Button>());
            Ref(view, "multiLabel", multi.GetComponentInChildren<TMP_Text>());
            Ref(view, "synthButton", synth.GetComponent<Button>());
            Ref(view, "synthLabel", synth.GetComponentInChildren<TMP_Text>());
            Ref(view, "confirmYesLabel", yes.GetComponentInChildren<TMP_Text>());
            Ref(view, "setText", setText);
            Ref(view, "noticeText", notice);
            Ref(view, "primaryButton", primary.GetComponent<Button>());
            Ref(view, "primaryLabel", primary.GetComponentInChildren<TMP_Text>());
            Ref(view, "secondaryButton", secondary.GetComponent<Button>());
            Ref(view, "secondaryLabel", secondary.GetComponentInChildren<TMP_Text>());
            Ref(view, "lobbyButtons", lobbyButtons);
            Ref(view, "battleHint", battleHint);
            Ref(view, "confirmDialog", confirm);
            Ref(view, "confirmText", confirmText);
            panel.SetActive(false);
            return view;
        }

        // 상점 화면: 진열 4칸 + 새로 고침 + 가방 확장
        static ShopPanel BuildShopPanel(Transform parent, ShopManager shop)
        {
            var root = Stretch(Box("ShopPanel", parent, Vector2.zero, Vector2.zero, new Color(0.05f, 0.045f, 0.06f, 1f)), parent);
            root.GetComponent<Image>().raycastTarget = true;
            var panel = root.AddComponent<ShopPanel>();
            Text("Title", root.transform, "#shop.title", 40, new Vector2(0f, 312f), new Vector2(600f, 56f), new Color(1f, 0.82f, 0.35f)).fontStyle = FontStyles.Bold;
            var gold = Text("Gold", root.transform, "", 22, new Vector2(0f, 266f), new Vector2(600f, 32f), new Color(1f, 0.85f, 0.35f));
            Text("Hint", root.transform, "#shop.hint", 15, new Vector2(0f, 236f), new Vector2(1100f, 24f), Dim);
            var stripes = new Object[ShopManager.OfferCount];
            var names = new Object[ShopManager.OfferCount];
            var icons = new Object[ShopManager.OfferCount];
            var infos = new Object[ShopManager.OfferCount];
            var buys = new Object[ShopManager.OfferCount];
            var buyLabels = new Object[ShopManager.OfferCount];
            for (int i = 0; i < ShopManager.OfferCount; i++)
            {
                var card = Box("Offer" + i, root.transform, new Vector2(-435f + i * 290f, 30f), new Vector2(260f, 330f), new Color(0.13f, 0.12f, 0.1f));
                stripes[i] = Box("Stripe", card.transform, new Vector2(0f, 155f), new Vector2(260f, 20f), White).GetComponent<Image>();
                var name = Text("Name", card.transform, "", 21, new Vector2(0f, 122f), new Vector2(240f, 44f), White);
                name.fontStyle = FontStyles.Bold;
                name.enableAutoSizing = true;
                name.fontSizeMin = 13f;
                name.fontSizeMax = 21f;
                names[i] = name;
                Glow(Icon("IconGlow", card.transform, uiCell, new Vector2(0f, 58f), 104f), new Color(0.35f, 0.4f, 0.55f, 0.35f));
                icons[i] = Icon("Icon", card.transform, null, new Vector2(0f, 58f), 92f);
                var info = Text("Info", card.transform, "", 16, new Vector2(0f, -40f), new Vector2(236f, 110f), Dim);
                info.enableAutoSizing = true;
                info.fontSizeMin = 11f;
                info.fontSizeMax = 16f;
                infos[i] = info;
                var buy = PlainButton("Buy", card.transform, "", new Vector2(0f, -128f), new Vector2(200f, 46f), 19);
                buy.GetComponent<Image>().color = new Color(0.25f, 0.7f, 0.4f);
                var buyButton = buy.GetComponent<Button>();
                var colors = buyButton.colors;
                colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
                buyButton.colors = colors;
                UnityEventTools.AddIntPersistentListener(buyButton.onClick, panel.Buy, i);
                buys[i] = buyButton;
                buyLabels[i] = buy.GetComponentInChildren<TMP_Text>();
            }
            var notice = Text("Notice", root.transform, "", 18, new Vector2(0f, -170f), new Vector2(900f, 28f), new Color(1f, 0.75f, 0.45f));
            var reroll = Button("Reroll", root.transform, "", new Vector2(-320f, -235f), panel.Reroll, new Vector2(250f, 54f), 20);
            reroll.GetComponent<Image>().color = new Color(0.3f, 0.33f, 0.45f);
            var expand = Button("Expand", root.transform, "", new Vector2(0f, -235f), panel.Expand, new Vector2(300f, 54f), 20);
            expand.GetComponent<Image>().color = new Color(0.85f, 0.6f, 0.15f);
            Button("Close", root.transform, "#shop.close", new Vector2(320f, -235f), panel.Close, new Vector2(200f, 54f), 22);
            var bag = Text("Bag", root.transform, "", 17, new Vector2(0f, -292f), new Vector2(600f, 26f), Dim);
            Ref(panel, "shop", shop);
            Ref(panel, "goldText", gold);
            Ref(panel, "noticeText", notice);
            RefArray(panel, "cardStripes", stripes);
            RefArray(panel, "cardNames", names);
            RefArray(panel, "cardIcons", icons);
            RefArray(panel, "cardInfos", infos);
            RefArray(panel, "buyButtons", buys);
            RefArray(panel, "buyLabels", buyLabels);
            Ref(panel, "rerollLabel", reroll.GetComponentInChildren<TMP_Text>());
            Ref(panel, "expandButton", expand.GetComponent<Button>());
            Ref(panel, "expandLabel", expand.GetComponentInChildren<TMP_Text>());
            Ref(panel, "bagText", bag);
            root.SetActive(false);
            return panel;
        }

        static ItemCell Cell(string name, Transform parent, InventoryView view, Vector2 position, Vector2 size, bool equip, int index)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            Rect(go, parent, position, size);
            Rounded(go.GetComponent<Image>(), uiCell);
            var outline = go.GetComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(3f, -3f);
            outline.enabled = false;
            var icon = Icon("Icon", go.transform, null, new Vector2(0f, size.y * 0.13f), size.y * 0.58f);
            var label = Text("Label", go.transform, "", 12, new Vector2(0f, -size.y * 0.33f), new Vector2(size.x - 6f, size.y * 0.3f), White);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 8f;
            label.fontSizeMax = 12f;
            label.lineSpacing = -18f;
            var badge = Text("Level", go.transform, "", 15, new Vector2(size.x / 2f - 17f, size.y / 2f - 12f), new Vector2(32f, 20f), new Color(1f, 0.95f, 0.5f));
            badge.fontStyle = FontStyles.Bold;
            badge.alignment = TextAlignmentOptions.Right;
            var check = Icon("Check", go.transform, Art("UI/icon_check", 64), new Vector2(-size.x / 2f + 13f, size.y / 2f - 13f), 24f);
            check.enabled = false;
            var cell = go.AddComponent<ItemCell>();
            Ref(cell, "check", check);
            Ref(cell, "view", view);
            Ref(cell, "background", go.GetComponent<Image>());
            Ref(cell, "label", label);
            Ref(cell, "icon", icon);
            Ref(cell, "levelBadge", badge);
            Ref(cell, "outline", outline);
            Bool(cell, "isEquipSlot", equip);
            Int(cell, "index", index);
            return cell;
        }

        static void BuildTitlePanel(Transform ui, GameUI gameUI, GameManager game)
        {
            var title = Stretch(Box("TitlePanel", ui, Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.08f, 1f)), ui);
            var space = Stretch(Box("Space", title.transform, Vector2.zero, Vector2.zero, White), title.transform);
            space.GetComponent<Image>().sprite = Art("UI/bg_space", 100);
            Icon("PlanetVerdant", title.transform, Art("World/planet_verdant", 256), new Vector2(-500f, -190f), 270f);
            Icon("PlanetGlacia", title.transform, Art("World/planet_glacia", 256), new Vector2(520f, 210f), 150f);
            Icon("PlanetIgnis", title.transform, Art("World/planet_ignis", 256), new Vector2(500f, -200f), 200f);
            Icon("Hero", title.transform, Art("Characters/player", 128), new Vector2(-470f, 205f), 110f);
            var logo = Text("Logo", title.transform, "ARENA SURVIVAL", 78, new Vector2(0f, 170f), new Vector2(1000f, 110f), new Color(0.3f, 0.85f, 1f));
            logo.fontStyle = FontStyles.Bold;
            Text("Goal", title.transform, "#title.goal", 26, new Vector2(0f, 92f), new Vector2(900f, 40f), White);
            Text("Controls", title.transform, "#title.controls", 19, new Vector2(0f, 42f), new Vector2(1100f, 30f), Dim);
            Button("StartButton", title.transform, "#title.start", new Vector2(0f, -40f), game.OpenLobby);
            var continueButton = Button("ContinueButton", title.transform, "#title.continue", new Vector2(0f, -115f), game.ContinueGame);
            continueButton.GetComponent<Image>().color = new Color(0.25f, 0.7f, 0.4f);
            PlainButton("SettingsButton", title.transform, "#title.settings", new Vector2(0f, -190f), new Vector2(220f, 50f), 22)
                .GetComponent<Image>().color = new Color(0.3f, 0.33f, 0.45f);
            var record = Text("Record", title.transform, "", 18, new Vector2(0f, -250f), new Vector2(900f, 28f), Dim);
            Text("Hint", title.transform, "#title.hint", 16, new Vector2(0f, -290f), new Vector2(400f, 26f), Dim);
            Ref(gameUI, "titlePanel", title);
            Ref(gameUI, "continueButton", continueButton);
            Ref(gameUI, "titleRecordText", record);
        }

        static void BuildResultPanel(Transform ui, GameUI gameUI, GameManager game)
        {
            var result = Stretch(Box("ResultPanel", ui, Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.08f, 0.8f)), ui);
            Box("Card", result.transform, new Vector2(0f, 10f), new Vector2(780f, 560f), new Color(0.07f, 0.08f, 0.13f, 0.88f));
            var resultTitle = Text("ResultTitle", result.transform, "GAME OVER", 72, new Vector2(0f, 228f), new Vector2(760f, 96f), White);
            resultTitle.fontStyle = FontStyles.Bold;
            // 결과 줄이 많아져도 겹치지 않도록 칸을 넉넉히 잡고 글자 크기를 자동으로 맞춘다.
            var resultStats = Text("ResultStats", result.transform, "", 24, new Vector2(0f, 40f), new Vector2(700f, 260f), White);
            resultStats.enableAutoSizing = true;
            resultStats.fontSizeMin = 14f;
            resultStats.fontSizeMax = 24f;
            resultStats.lineSpacing = 4f;
            var resultPlanet = Icon("Planet", result.transform, null, new Vector2(-520f, 40f), 210f);
            Ref(gameUI, "resultPlanet", resultPlanet);
            var resultItems = Text("ResultItems", result.transform, "", 19, new Vector2(0f, -112f), new Vector2(740f, 30f), Dim);
            Button("RestartButton", result.transform, "#result.restart", new Vector2(-130f, -178f), game.StartGame);
            Button("LobbyButton", result.transform, "#result.lobby", new Vector2(130f, -178f), game.OpenLobby);
            Text("Hint", result.transform, "#result.hint", 16, new Vector2(0f, -238f), new Vector2(700f, 26f), Dim);
            result.SetActive(false);
            Ref(gameUI, "resultPanel", result);
            Ref(gameUI, "resultTitle", resultTitle);
            Ref(gameUI, "resultStats", resultStats);
            Ref(gameUI, "resultItems", resultItems);
        }

        static FadeSprite SaveFade(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            go.AddComponent<FadeSprite>();
            return SavePrefab(go).GetComponent<FadeSprite>();
        }

        static DamageNumber SaveDamageNumber()
        {
            var go = new GameObject("DamageNumber");
            var text = go.AddComponent<TextMeshPro>();
            text.font = font;
            text.fontSize = 4.5f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(3f, 1f);
            text.sortingOrder = 30;
            text.text = "1";
            var number = go.AddComponent<DamageNumber>();
            Ref(number, "text", text);
            return SavePrefab(go).GetComponent<DamageNumber>();
        }

        static HealthOrb SaveHealthOrb()
        {
            var go = new GameObject("HealthOrb");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.8f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Art("World/heart_orb", 44);
            renderer.sortingOrder = 4;
            go.transform.localScale = Vector3.one * 0.45f;
            var orb = go.AddComponent<HealthOrb>();
            Ref(orb, "sprite", renderer);
            return SavePrefab(go).GetComponent<HealthOrb>();
        }

        static SettingsPanel BuildSettingsPanel(Transform ui)
        {
            var root = Stretch(Box("SettingsPanel", ui, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.88f)), ui);
            root.GetComponent<Image>().raycastTarget = true;
            var box = Box("Box", root.transform, Vector2.zero, new Vector2(560f, 560f), new Color(0.12f, 0.13f, 0.19f));
            box.AddComponent<Outline>().effectColor = new Color(0.3f, 0.85f, 1f);
            var panel = root.AddComponent<SettingsPanel>();
            Text("Title", box.transform, "#settings.title", 36, new Vector2(0f, 232f), new Vector2(500f, 50f), White).fontStyle = FontStyles.Bold;
            var language = ToggleRow(box.transform, "Language", 170f, panel.ToggleLanguage);
            var volume = Text("Volume", box.transform, "", 22, new Vector2(-40f, 108f), new Vector2(300f, 40f), White);
            Button("VolumeDown", box.transform, "-", new Vector2(160f, 108f), panel.VolumeDown, new Vector2(56f, 44f), 28);
            Button("VolumeUp", box.transform, "+", new Vector2(225f, 108f), panel.VolumeUp, new Vector2(56f, 44f), 28);
            var shake = ToggleRow(box.transform, "Shake", 46f, panel.ToggleShake);
            var numbers = ToggleRow(box.transform, "Numbers", -16f, panel.ToggleNumbers);
            var perf = ToggleRow(box.transform, "Perf", -78f, panel.TogglePerf);
            var fullscreen = ToggleRow(box.transform, "Fullscreen", -140f, panel.ToggleFullscreen);
            Button("Close", box.transform, "#settings.close", new Vector2(0f, -225f), panel.Close, new Vector2(200f, 48f), 22);
            Ref(panel, "languageText", language);
            Ref(panel, "volumeText", volume);
            Ref(panel, "shakeText", shake);
            Ref(panel, "numbersText", numbers);
            Ref(panel, "perfText", perf);
            Ref(panel, "fullscreenText", fullscreen);
            root.SetActive(false);
            return panel;
        }

        // 클릭하면 켜고 끄는 설정 한 줄 (버튼 전체가 토글)
        static TMP_Text ToggleRow(Transform parent, string name, float y, UnityAction action)
        {
            var row = Button(name, parent, "", new Vector2(0f, y), action, new Vector2(480f, 50f), 22);
            row.GetComponent<Image>().color = new Color(0.2f, 0.22f, 0.3f);
            return row.GetComponentInChildren<TMP_Text>();
        }

        static void BuildPausePanel(Transform ui, GameUI gameUI, GameManager game, SettingsPanel settings)
        {
            var pause = Stretch(Box("PausePanel", ui, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.8f)), ui);
            pause.GetComponent<Image>().raycastTarget = true;
            Text("Title", pause.transform, "#pause.title", 72, new Vector2(0f, 170f), new Vector2(800f, 100f), White).fontStyle = FontStyles.Bold;
            Button("ResumeButton", pause.transform, "#pause.resume", new Vector2(0f, 50f), game.Resume, new Vector2(280f, 60f), 26)
                .GetComponent<Image>().color = new Color(0.25f, 0.7f, 0.4f);
            Button("SettingsButton", pause.transform, "#pause.settings", new Vector2(0f, -25f), settings.Open, new Vector2(280f, 56f), 24)
                .GetComponent<Image>().color = new Color(0.3f, 0.33f, 0.45f);
            Button("QuitButton", pause.transform, "#pause.quit", new Vector2(0f, -100f), game.QuitToTitle, new Vector2(280f, 56f), 24)
                .GetComponent<Image>().color = new Color(0.75f, 0.3f, 0.3f);
            Text("Hint", pause.transform, "#pause.hint", 16, new Vector2(0f, -170f), new Vector2(1000f, 26f), Dim);
            pause.SetActive(false);
            Ref(gameUI, "pausePanel", pause);
        }

        static void BuildPerfOverlay(Transform ui)
        {
            var root = new GameObject("PerfOverlay", typeof(RectTransform));
            Stretch(root, ui);
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(8f, 34f);
            rect.sizeDelta = new Vector2(430f, 150f);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            panel.GetComponent<Image>().raycastTarget = false;
            var text = Text("Text", panel.transform, "", 13, Vector2.zero, new Vector2(415f, 140f), new Color(0.6f, 1f, 0.7f));
            text.alignment = TextAlignmentOptions.TopLeft;
            var overlay = root.AddComponent<PerfOverlay>();
            Ref(overlay, "text", text);
            Ref(overlay, "panel", panel);
            panel.SetActive(false);
        }

        // 마우스 커서용 조준점 텍스처
        static Texture2D MakeCursor(string file)
        {
            string path = $"{Root}/Art/{file}";
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - 15.5f, dy = y - 15.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                bool circleLine = Mathf.Abs(d - 10f) < 1.2f;
                bool cross = (Mathf.Abs(dx) < 1f && Mathf.Abs(dy) > 4f && Mathf.Abs(dy) < 15f) || (Mathf.Abs(dy) < 1f && Mathf.Abs(dx) > 4f && Mathf.Abs(dx) < 15f);
                bool dot = d < 1.5f;
                texture.SetPixel(x, y, circleLine || cross || dot ? new Color(0.6f, 1f, 1f, 1f) : Color.clear);
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Cursor;
            importer.isReadable = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static GameObject PlainButton(string name, Transform parent, string label, Vector2 position, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            Rect(go, parent, position, size);
            Rounded(go.GetComponent<Image>(), uiButton);
            go.GetComponent<Image>().color = new Color(0.2f, 0.55f, 0.85f);
            var text = Text("Label", go.transform, label, fontSize, Vector2.zero, size, Color.white);
            text.fontStyle = FontStyles.Bold;
            return go;
        }

        // Noto Sans KR(SIL OFL)로 TMP 동적 폰트 에셋을 만든다. 게임에 쓰는 글자는 미리 아틀라스에 넣어 두고,
        // 나머지 글자는 실행 중에 필요할 때 만들어진다. TMP 기본 폰트의 대체 폰트로도 등록한다.
        static TMP_FontAsset KoreanFont()
        {
            const string fontPath = Root + "/Fonts/NotoSansKR-Regular.otf";
            const string assetPath = Root + "/Fonts/NotoSansKR SDF.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (!asset)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
                if (!source) throw new System.InvalidOperationException("Missing " + fontPath);
                asset = TMP_FontAsset.CreateFontAsset(source, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                asset.name = "NotoSansKR SDF";
                AssetDatabase.CreateAsset(asset, assetPath);
                asset.material.name = "NotoSansKR SDF Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
                asset.atlasTextures[0].name = "NotoSansKR SDF Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            }
            const string ascii = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·×→";
            asset.TryAddCharacters(ascii + Loc.AllText(), out _);
            // 글자가 많아 아틀라스가 늘어났다면 새 텍스처도 에셋 안에 저장한다.
            foreach (var texture in asset.atlasTextures)
            {
                if (!texture || AssetDatabase.Contains(texture)) continue;
                texture.name = "NotoSansKR SDF Atlas";
                AssetDatabase.AddObjectToAsset(texture, asset);
            }
            EditorUtility.SetDirty(asset);

            var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            liberation.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            liberation.fallbackFontAssetTable.RemoveAll(f => !f);
            if (!liberation.fallbackFontAssetTable.Contains(asset)) liberation.fallbackFontAssetTable.Add(asset);
            EditorUtility.SetDirty(liberation);
            AssetDatabase.SaveAssets();
            return asset;
        }

        // ---------- 도우미 ----------

        enum Shape { Square, Circle, Triangle, Ring, Vignette }

        // 단색 도형 스프라이트(PNG)를 만들어 저장한다.
        static Sprite MakeSprite(string file, int size, Shape shape)
        {
            string path = $"{Root}/Art/{file}";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = 1f;
                var p = new Vector2(x + 0.5f, y + 0.5f);
                if (shape == Shape.Circle) a = Mathf.Clamp01(r - Vector2.Distance(p, new Vector2(r, r)));
                float dist = Vector2.Distance(p, new Vector2(r, r));
                if (shape == Shape.Ring) a = Mathf.Clamp01(r - dist) * Mathf.Clamp01(dist - (r - 7f));
                // 가운데는 투명, 가장자리로 갈수록 진해지는 원형 그라데이션
                if (shape == Shape.Vignette) a = Mathf.Pow(Mathf.Clamp01((dist / r - 0.45f) / 0.55f), 1.6f);
                if (shape == Shape.Triangle)
                {
                    // 오른쪽을 향한 삼각형 (돌진형 적)
                    float halfHeight = r * (1f - p.x / size);
                    a = Mathf.Clamp01(halfHeight - Mathf.Abs(p.y - r) + 0.5f);
                }
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Tools/ArtGenerator 가 만든 PNG를 스프라이트로 가져온다. ppu = 1유닛에 들어갈 픽셀 수.
        // border > 0 이면 9-slice(UI 패널·버튼), tiled 이면 바닥처럼 이어 붙일 수 있게 가져온다.
        static Sprite Art(string file, float ppu, float border = 0f, bool tiled = false)
        {
            string path = $"{Root}/Art/Generated/{file}.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new System.InvalidOperationException("Missing art " + path + " (run Tools/ArtGenerator/generate_art.py)");
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = ppu;
            settings.spriteMeshType = tiled || border > 0f ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteBorder = Vector4.one * border;
            settings.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            // 픽셀아트(Kenney CC0 + 같은 스타일로 찍은 아이콘)라 번지지 않게 최근접 필터를 쓴다.
            settings.filterMode = FilterMode.Point;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Image Icon(string name, Transform parent, Sprite sprite, Vector2 position, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Rect(go, parent, position, new Vector2(size, size));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        // 아이콘 뒤에 까는 픽셀 칸 (등급 색으로 물들인다)
        static Image Glow(Image image, Color color)
        {
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = color;
            return image;
        }

        static void Rounded(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }

        static GameObject SpriteObject(string name, Sprite sprite, Transform parent, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return go;
        }

        static void Rect(GameObject go, Transform parent, Vector2 position, Vector2 size)
        {
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static GameObject Stretch(GameObject go, Transform parent)
        {
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (go.TryGetComponent(out Image image)) image.sprite = null;
            return go;
        }

        static GameObject Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Rect(go, parent, position, size);
            var image = go.GetComponent<Image>();
            Rounded(image, uiPanel);
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        // 왼쪽 기준으로 줄어드는 게이지. 채움(Fill)의 RectTransform을 돌려준다.
        static RectTransform Bar(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var back = Box(name, parent, position, size, new Color(0f, 0f, 0f, 0.55f));
            back.GetComponent<Image>().sprite = null;
            var fill = (RectTransform)Box("Fill", back.transform, Vector2.zero, Vector2.zero, color).transform;
            fill.GetComponent<Image>().sprite = null;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            return fill;
        }

        static TMP_Text Text(string name, Transform parent, string content, float size, Vector2 position, Vector2 bounds, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Rect(go, parent, position, bounds);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = content;
            // "#키" 로 시작하면 번역표의 문구를 쓰고, 언어가 바뀔 때 자동으로 바뀌게 한다.
            if (content.StartsWith("#"))
            {
                string key = content.Substring(1);
                text.text = Loc.Get(key);
                var localized = go.AddComponent<LocalizedText>();
                var so = new SerializedObject(localized);
                so.FindProperty("key").stringValue = key;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static GameObject Button(string name, Transform parent, string label, Vector2 position, UnityAction action,
            Vector2? size = null, float fontSize = 26f)
        {
            var bounds = size ?? new Vector2(220f, 60f);
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            Rect(go, parent, position, bounds);
            Rounded(go.GetComponent<Image>(), uiButton);
            go.GetComponent<Image>().color = new Color(0.2f, 0.55f, 0.85f);
            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            button.colors = colors;
            UnityEventTools.AddPersistentListener(button.onClick, action);
            var text = Text("Label", go.transform, label, fontSize, Vector2.zero, bounds, Color.white);
            text.fontStyle = FontStyles.Bold;
            return go;
        }

        static void Ref(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void RefArray(Object target, string property, params Object[] values)
        {
            var so = new SerializedObject(target);
            var array = so.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Number(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Int(Object target, string property, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Bool(Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

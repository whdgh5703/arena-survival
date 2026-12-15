using System;
using UnityEngine;

namespace ArenaSurvival
{
    // 웨이브에 나오는 적 한 종류와 마릿수
    [Serializable]
    public class SpawnGroup
    {
        public EnemyBase prefab;
        public int count;
    }

    [Serializable]
    public class WaveData
    {
        public SpawnGroup[] groups = new SpawnGroup[0];
        public float spawnInterval = 0.8f;
        public float speedMultiplier = 1f;
        public float healthMultiplier = 1f;
        [Header("Boss")]
        public BossEnemy boss;
        public string bossName = "";
        public int bossHealth;

        public bool HasBoss => boss != null;

        public int Count
        {
            get
            {
                int total = HasBoss ? 1 : 0;
                foreach (var group in groups) total += group.count;
                return total;
            }
        }
    }

    // 맵 위의 지형: 막는 기둥(Wall) 또는 밟으면 피해를 주는 웅덩이(Hazard)
    [Serializable]
    public class Obstacle
    {
        public Vector2 position;
        public Vector2 size = Vector2.one;
        public bool hazard;
    }

    // 맵 소품 하나: 그림, 크기 배율, 발밑 충돌 반경(0 이면 지나갈 수 있는 장식)
    [System.Serializable]
    public class Prop
    {
        public Sprite sprite;
        public float scale = 1f;
        public float radius;
    }

    // 스테이지(행성) 하나: 맵 색·지형·웨이브·보스·골드 배율
    [CreateAssetMenu(menuName = "Arena Survival/Stage", fileName = "Stage")]
    public class StageData : ScriptableObject
    {
        [SerializeField] string nameKey = "stage.1";
        [SerializeField] Color background = new Color(0.07f, 0.08f, 0.12f);
        [SerializeField] Color floor = new Color(0.13f, 0.15f, 0.21f);
        [SerializeField] Color grid = new Color(1f, 1f, 1f, 0.04f);
        [SerializeField] Color wall = new Color(0.32f, 0.36f, 0.48f);
        [SerializeField] Color obstacleColor = new Color(0.4f, 0.45f, 0.55f);
        [SerializeField] Color hazardColor = new Color(1f, 0.4f, 0.1f, 0.6f);
        [SerializeField] float goldMultiplier = 1f;
        [Header("Art")]
        [SerializeField] Sprite planet;
        [SerializeField] Sprite floorSprite;
        [SerializeField] Sprite obstacleSprite;
        [SerializeField] Sprite hazardSprite;
        [SerializeField] Obstacle[] obstacles = new Obstacle[0];
        [SerializeField] WaveData[] waves = new WaveData[0];

        public string NameKey => nameKey;
        public Color Background => background;
        public Color Floor => floor;
        public Color Grid => grid;
        public Color Wall => wall;
        public Color ObstacleColor => obstacleColor;
        public Color HazardColor => hazardColor;
        public float GoldMultiplier => goldMultiplier;
        public Sprite Planet => planet;
        public Sprite FloorSprite => floorSprite;
        public Sprite ObstacleSprite => obstacleSprite;
        public Sprite HazardSprite => hazardSprite;
        public Obstacle[] Obstacles => obstacles;
        public WaveData[] Waves => waves;

        // 씬 생성 에디터 스크립트에서 스테이지 내용을 채울 때 쓴다.
        public void Configure(string nameKey, Color background, Color floor, Color grid, Color wall, Color obstacleColor, Color hazardColor,
            float goldMultiplier, Obstacle[] obstacles, WaveData[] waves)
        {
            this.nameKey = nameKey;
            this.background = background;
            this.floor = floor;
            this.grid = grid;
            this.wall = wall;
            this.obstacleColor = obstacleColor;
            this.hazardColor = hazardColor;
            this.goldMultiplier = goldMultiplier;
            this.obstacles = obstacles;
            this.waves = waves;
        }

        // 행성 분위기 파티클: 0 없음 / 1 꽃가루 / 2 눈 / 3 불티
        [SerializeField] int ambient;
        public int Ambient => ambient;
        public void ConfigureAmbient(int kind) => ambient = kind;

        // 맵 소품: 실행할 때마다 무작위로 배치한다. (ArenaTheme)
        [SerializeField] Prop[] blockers = new Prop[0];      // 큰 나무·바위 (막힘)
        [SerializeField] Prop[] smallBlockers = new Prop[0]; // 옆에 붙는 작은 바위·그루터기 (막힘)
        [SerializeField] Prop[] decor = new Prop[0];         // 풀·꽃·뼈 같은 바닥 장식 (통과)
        [SerializeField] Prop[] border = new Prop[0];        // 벽 바깥을 채우는 배경 소품
        [SerializeField] Prop[] hazards = new Prop[0];       // 용암 웅덩이 (밟으면 피해)
        [SerializeField] int clusterCount = 6;
        [SerializeField] int decorCount = 40;
        [SerializeField] int hazardCount;
        public Prop[] Blockers => blockers;
        public Prop[] SmallBlockers => smallBlockers;
        public Prop[] Decor => decor;
        public Prop[] Border => border;
        public Prop[] Hazards => hazards;
        public int ClusterCount => clusterCount;
        public int DecorCount => decorCount;
        public int HazardCount => hazardCount;

        public void ConfigureProps(Prop[] blockers, Prop[] smallBlockers, Prop[] decor, Prop[] border, Prop[] hazards, int clusters, int decorCount, int hazardCount)
        {
            this.blockers = blockers;
            this.smallBlockers = smallBlockers;
            this.decor = decor;
            this.border = border;
            this.hazards = hazards;
            clusterCount = clusters;
            this.decorCount = decorCount;
            this.hazardCount = hazardCount;
        }

        public void ConfigureArt(Sprite planet, Sprite floorSprite, Sprite obstacleSprite, Sprite hazardSprite)
        {
            this.planet = planet;
            this.floorSprite = floorSprite;
            this.obstacleSprite = obstacleSprite;
            this.hazardSprite = hazardSprite;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaSurvival
{
    // 스테이지에 맞게 맵 색을 바꾸고, 기둥·용암 웅덩이 같은 지형을 깐다.
    public class ArenaTheme : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] SpriteRenderer floor;
        [SerializeField] SpriteRenderer[] gridLines;
        [SerializeField] SpriteRenderer[] walls;
        [SerializeField] Sprite square;
        [SerializeField] Transform obstacleRoot;
        [SerializeField] Vector2 arenaSize = new Vector2(24f, 13f);
        [SerializeField] Sprite shadow;
        ParticleSystem ambient;
        readonly List<GameObject> spawned = new List<GameObject>();

        public void Apply(StageData stage)
        {
            cam.backgroundColor = stage.Background;
            // 바닥: 행성별 무늬 그림을 타일처럼 이어 붙인다. (그림이 없으면 단색)
            if (stage.FloorSprite)
            {
                floor.sprite = stage.FloorSprite;
                floor.drawMode = SpriteDrawMode.Tiled;
                floor.transform.localScale = Vector3.one;
                floor.size = arenaSize;
                floor.color = Color.white;
            }
            else floor.color = stage.Floor;
            // 타일 바닥에는 타일 경계가 있으니 격자선은 숨긴다.
            foreach (var line in gridLines) line.color = stage.FloorSprite ? Color.clear : stage.Grid;
            foreach (var wall in walls) wall.color = stage.Wall;

            foreach (var go in spawned) if (go) Destroy(go);
            spawned.Clear();
            // 위쪽(먼 쪽)에 있는 것부터 그려서 앞뒤가 자연스럽게 겹치게 한다. (나무 뒤로 걸어 들어가기)
            Pathfinder.MarkDirty();   // 장애물이 바뀌었으니 몬스터 길찾기 격자를 다시 만든다
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.up;
            if (stage.Blockers.Length > 0)
            {
                GenerateLayout(stage);
                StartAmbient(stage.Ambient);
                return;
            }
            foreach (var obstacle in stage.Obstacles)
            {
                var go = new GameObject(obstacle.hazard ? "Hazard" : "Pillar", typeof(SpriteRenderer));
                go.transform.SetParent(obstacleRoot, false);
                go.transform.localPosition = obstacle.position;
                var renderer = go.GetComponent<SpriteRenderer>();
                var art = obstacle.hazard ? stage.HazardSprite : stage.ObstacleSprite;
                renderer.sprite = art ? art : square;
                renderer.color = art ? Color.white : obstacle.hazard ? stage.HazardColor : stage.ObstacleColor;
                renderer.sortingOrder = obstacle.hazard ? -8 : -4;
                // 그림 크기(월드 단위)에 맞춰 원하는 크기로 늘린다.
                Vector2 spriteSize = renderer.sprite.bounds.size;
                go.transform.localScale = new Vector3(obstacle.size.x / spriteSize.x, obstacle.size.y / spriteSize.y, 1f);
                if (obstacle.hazard)
                {
                    // 웅덩이는 통과할 수 있지만 서 있으면 피해를 입는다.
                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(spriteSize.x * 0.85f, spriteSize.y * 0.75f);
                    box.isTrigger = true;
                    go.AddComponent<HazardZone>();
                }
                else
                {
                    // 바위·얼음 기둥은 둥글게 막는다. (그림에 그림자 여백이 있어 조금 작게)
                    go.AddComponent<CircleCollider2D>().radius = spriteSize.x * 0.38f;
                    go.transform.localScale *= 1.25f;
                    AddShadow(go.transform, obstacle.size.x * 1.05f, -obstacle.size.y * 0.5f);
                }
                spawned.Add(go);
            }
            StartAmbient(stage.Ambient);
        }

        // ---------------- 무작위 맵 ----------------
        // 실제 게임처럼 "큰 나무 + 옆의 작은 바위 + 주변 풀" 같은 무리를 흩어 놓고,
        // 바닥에는 장식을, 벽 바깥에는 배경 소품을 깐다. 판마다 배치가 바뀐다.
        readonly List<Vector2> blocked = new List<Vector2>();
        System.Random rng;

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
        Prop Pick(Prop[] list) => list[rng.Next(list.Length)];

        void GenerateLayout(StageData stage)
        {
            rng = new System.Random(System.Environment.TickCount);
            blocked.Clear();
            Vector2 half = arenaSize * 0.5f;
            // 무리 중심: 플레이어 시작 자리(가운데)와 적이 나오는 가장자리는 비워 둔다.
            var centers = new List<Vector2>();
            for (int attempt = 0; attempt < 400 && centers.Count < stage.ClusterCount; attempt++)
            {
                var p = new Vector2(Range(-half.x + 2.6f, half.x - 2.6f), Range(-half.y + 2.1f, half.y - 2.3f));
                if (p.magnitude < 3.2f || TooClose(centers, p, 3.6f)) continue;
                centers.Add(p);
            }
            foreach (var c in centers)
            {
                PlaceBlocker(Pick(stage.Blockers), c, true);
                // 절반쯤은 옆에 작은 바위/그루터기를 붙인다. (붙어 있어 사이로 끼지 않는다)
                if (stage.SmallBlockers.Length > 0 && rng.NextDouble() < 0.6)
                {
                    float angle = Range(0f, Mathf.PI * 2f);
                    var q = c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f) * Range(1.1f, 1.35f);
                    if (Mathf.Abs(q.x) < half.x - 1.8f && Mathf.Abs(q.y) < half.y - 1.6f && q.magnitude > 2.6f)
                        PlaceBlocker(Pick(stage.SmallBlockers), q, true);
                }
                // 무리 주변의 풀·꽃
                int around = rng.Next(2, 5);
                for (int i = 0; i < around && stage.Decor.Length > 0; i++)
                {
                    float angle = Range(0f, Mathf.PI * 2f);
                    var q = c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * Range(0.8f, 1.7f);
                    if (!TooClose(blocked, q, 0.7f)) PlaceDecor(Pick(stage.Decor), q, -7, 1f);
                }
            }
            // 용암 웅덩이
            var pools = new List<Vector2>();
            for (int attempt = 0; attempt < 300 && pools.Count < stage.HazardCount && stage.Hazards.Length > 0; attempt++)
            {
                var p = new Vector2(Range(-half.x + 2.5f, half.x - 2.5f), Range(-half.y + 1.8f, half.y - 1.8f));
                if (p.magnitude < 2.6f || TooClose(centers, p, 3f) || TooClose(pools, p, 4.5f)) continue;
                pools.Add(p);
                PlaceHazard(Pick(stage.Hazards), p);
            }
            // 바닥 장식: 막힌 곳과 웅덩이를 피해서 흩뿌린다.
            for (int i = 0, placed = 0; i < stage.DecorCount * 4 && placed < stage.DecorCount && stage.Decor.Length > 0; i++)
            {
                var p = new Vector2(Range(-half.x + 0.5f, half.x - 0.5f), Range(-half.y + 0.5f, half.y - 0.5f));
                if (TooClose(blocked, p, 1f) || TooClose(pools, p, 1.8f)) continue;
                PlaceDecor(Pick(stage.Decor), p, -7, 1f);
                placed++;
            }
            // 벽 바깥: 숲·눈밭·바위 지대가 이어지는 것처럼 빽빽하게 (어둡게 해서 배경으로)
            if (stage.Border.Length > 0)
                for (float y = -half.y - 2.6f; y <= half.y + 2.8f; y += 1.05f)
                    for (float x = -half.x - 3.2f; x <= half.x + 3.2f; x += 1.15f)
                    {
                        var p = new Vector2(x + Range(-0.35f, 0.35f), y + Range(-0.3f, 0.3f));
                        if (Mathf.Abs(p.x) < half.x + 0.75f && Mathf.Abs(p.y) < half.y + 0.75f) continue;
                        if (rng.NextDouble() < 0.2) continue;
                        // 위쪽 띠는 HUD 글자 뒤라서 더 어둡게
                        PlaceDecor(Pick(stage.Border), p, -9, p.y > half.y ? Range(0.3f, 0.38f) : Range(0.5f, 0.62f));
                    }
        }

        static bool TooClose(List<Vector2> points, Vector2 p, float distance)
        {
            foreach (var q in points) if ((q - p).sqrMagnitude < distance * distance) return true;
            return false;
        }

        // 막는 소품: 발밑(뿌리) 위치에 충돌 원을 두고, 그림은 그 위로 세운다.
        void PlaceBlocker(Prop prop, Vector2 basePosition, bool shadowed)
        {
            var root = new GameObject("Prop", typeof(SortingGroup));
            root.transform.SetParent(obstacleRoot, false);
            root.transform.localPosition = basePosition;
            var group = root.GetComponent<SortingGroup>();
            group.sortingOrder = 5;   // 적과 같은 순서 → 위아래 위치로 앞뒤가 정해진다
            float scale = prop.scale * Range(0.9f, 1.1f);
            var art = new GameObject("Art", typeof(SpriteRenderer));
            art.transform.SetParent(root.transform, false);
            var renderer = art.GetComponent<SpriteRenderer>();
            renderer.sprite = prop.sprite;
            renderer.flipX = rng.NextDouble() < 0.5;
            art.transform.localScale = new Vector3(scale, scale, 1f);
            art.transform.localPosition = new Vector3(0f, prop.sprite.bounds.size.y * scale * 0.5f - 0.12f * scale, 0f);
            if (prop.radius > 0f)
            {
                // 판정 = 눈에 보이는 모양: 그림의 실제 크기(여백 제외)에 맞춘 둥근 캡슐.
                // 나무는 줄기부터 잎까지, 바위는 바위 전체가 막힌다. (오목한 곳이 없어 적이 끼지 않는다)
                var shape = art.AddComponent<CapsuleCollider2D>();
                Vector2 visible = VisibleSize(prop.sprite);
                shape.size = new Vector2(visible.x * 0.8f, visible.y * 0.86f);
                shape.offset = VisibleCenter(prop.sprite);
                shape.direction = shape.size.y >= shape.size.x ? CapsuleDirection2D.Vertical : CapsuleDirection2D.Horizontal;
                blocked.Add(basePosition);
            }
            spawned.Add(root);
            if (shadowed)
            {
                var holder = new GameObject("PropShadow");
                holder.transform.SetParent(obstacleRoot, false);
                holder.transform.localPosition = basePosition;
                AddShadow(holder.transform, prop.sprite.bounds.size.x * scale * 0.85f, 0f);
                spawned.Add(holder);
            }
        }

        void PlaceDecor(Prop prop, Vector2 position, int order, float brightness)
        {
            var go = new GameObject("Decor", typeof(SpriteRenderer));
            go.transform.SetParent(obstacleRoot, false);
            float scale = prop.scale * Range(0.85f, 1.1f);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = prop.sprite;
            renderer.flipX = rng.NextDouble() < 0.5;
            renderer.sortingOrder = order;
            renderer.color = new Color(brightness, brightness, brightness * 1.05f, 1f);
            spawned.Add(go);
        }

        void PlaceHazard(Prop prop, Vector2 position)
        {
            var go = new GameObject("Hazard", typeof(SpriteRenderer));
            go.transform.SetParent(obstacleRoot, false);
            go.transform.localPosition = position;
            float scale = prop.scale * Range(0.85f, 1.15f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = prop.sprite;
            renderer.flipX = rng.NextDouble() < 0.5;
            renderer.sortingOrder = -8;
            Vector2 size = prop.sprite.bounds.size;
            // 웅덩이는 타원 모양이라 납작한 캡슐로 (네모 판정은 모서리가 어긋난다)
            var pool = go.AddComponent<CapsuleCollider2D>();
            pool.direction = CapsuleDirection2D.Horizontal;
            pool.size = new Vector2(size.x * 0.86f, size.y * 0.72f);
            pool.isTrigger = true;
            go.AddComponent<HazardZone>();
            spawned.Add(go);
        }

        // 그림에서 투명하지 않은 부분의 크기·중심 (스프라이트 외곽선 메시 기준, 로컬 단위)
        static Vector2 VisibleSize(Sprite sprite)
        {
            var b = VisibleBounds(sprite);
            return b.size;
        }

        static Vector2 VisibleCenter(Sprite sprite) => VisibleBounds(sprite).center;

        static Bounds VisibleBounds(Sprite sprite)
        {
            var vertices = sprite.vertices;
            if (vertices == null || vertices.Length == 0) return sprite.bounds;
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var v in vertices) bounds.Encapsulate(v);
            return bounds;
        }

        // 바위·기둥 발밑 그림자 (부모 크기와 상관없이 월드 크기로 맞춘다)
        void AddShadow(Transform parent, float width, float y)
        {
            if (!shadow) return;
            var go = new GameObject("Shadow", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = shadow;
            renderer.color = new Color(1f, 1f, 1f, 0.4f);
            renderer.sortingOrder = -6;
            Vector3 p = parent.lossyScale;
            Vector2 size = shadow.bounds.size;
            go.transform.localScale = new Vector3(width / size.x / p.x, width * 0.32f / size.y / p.y, 1f);
            go.transform.localPosition = new Vector3(0f, y * 0.85f / p.y, 0f);
        }

        // 행성마다 떠다니는 분위기 파티클: 초원 꽃가루, 빙하 눈, 화염 불티
        void StartAmbient(int kind)
        {
            if (!ambient)
            {
                ambient = Particles.Create("Ambient", 300, 14);
                ambient.transform.SetParent(transform, false);
                var emission = ambient.emission;
                emission.enabled = true;
                var shape = ambient.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                var main = ambient.main;
                main.loop = true;
                main.prewarm = true;
            }
            ambient.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (kind == 0) return;
            var m = ambient.main;
            var e = ambient.emission;
            var sh = ambient.shape;
            var vel = ambient.velocityOverLifetime;
            var noise = ambient.noise;
            var colors = ambient.colorOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // x·y 와 같은 방식(두 값 사이)이어야 한다
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.4f;
            colors.enabled = true;
            Color tint;
            switch (kind)
            {
                case 1:   // 꽃가루: 천천히 떠다니며 반짝
                    tint = new Color(1f, 0.95f, 0.55f);
                    m.startLifetime = 7f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                    e.rateOverTime = 7f;
                    sh.position = Vector3.zero;
                    sh.scale = new Vector3(arenaSize.x, arenaSize.y, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
                    break;
                case 2:   // 눈: 위에서 아래로 비스듬히
                    tint = new Color(0.9f, 0.97f, 1f);
                    m.startLifetime = 8f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
                    e.rateOverTime = 22f;
                    sh.position = new Vector3(1.5f, arenaSize.y / 2f - 0.2f, 0f);
                    sh.scale = new Vector3(arenaSize.x + 4f, 0.2f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.6f, -0.2f);
                    vel.y = new ParticleSystem.MinMaxCurve(-1.9f, -1.2f);
                    break;
                default:  // 불티: 아래에서 위로 올라가며 사라짐
                    tint = new Color(1f, 0.55f, 0.2f);
                    m.startLifetime = 4.5f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
                    e.rateOverTime = 16f;
                    sh.position = new Vector3(0f, -arenaSize.y / 2f, 0f);
                    sh.scale = new Vector3(arenaSize.x, 0.4f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                    vel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
                    break;
            }
            m.startColor = tint;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colors.color = gradient;
            ambient.Play();
        }
    }
}

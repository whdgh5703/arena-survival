# Arena Survival (아레나 서바이벌)

강남대학교 2026학년도 2학기 게임프로그래밍 기말 프로젝트 · 14조 (개인 프로젝트)

행성마다 다른 몬스터와 보스가 기다리는 세 행성의 아레나에서 10웨이브를 버티며 차례로 정복하는 2D 탑다운 슈팅 로그라이크입니다.
웨이브마다 업그레이드를 골라 살아남고, 몬스터가 떨어뜨린 장비와 골드로 로비에서 장비를 사고 강화해 다음 판에 더 강해집니다.

- 엔진: **Unity 6000.6.0f1** (2D, Input System 1.20.0, TextMeshPro)
- 유형: 액션·전투형 (탑다운 슈팅 + 로그라이크 업그레이드 + 장비 수집·강화)

## 조작

| 키 | 동작 |
|---|---|
| WASD | 이동 |
| 마우스 | 조준 |
| 마우스 왼쪽 | 사격 (누르고 있으면 연사) |
| Space | 대시 (짧은 무적, 쿨타임 1.2초) / 타이틀에서 로비로 |
| Tab | 가방 열기·닫기 (게임 일시정지) |
| 1 / 2 / 3 | 업그레이드 카드 선택 |
| ← / → | 로비에서 행성(스테이지) 선택 |
| Enter | 로비에서 전투 시작 |
| R | 결과 화면에서 다시 시작 |
| Esc | 일시정지 메뉴 / 가방 닫기 / 로비에서 타이틀로 |
| F3 | 성능 표시 (프레임 시간·풀 통계) |
| F11 | 전체화면 전환 |

## 게임 흐름

```
타이틀 ─(시작)→ 로비(행성 선택 · 장비 장착/강화/판매 · 상점) ─(전투 시작)→ 전투
   └(이어하기: 중간 저장)                                                │
전투: 웨이브 → 클리어 → 업그레이드 3택 1 (자동 저장) → 다음 웨이브 … 10웨이브 (5·10웨이브 보스)
      Tab: 가방 창 (버린 장비는 바닥에 떨어짐)
결과: 승리(10웨이브 클리어 → 다음 행성 해금) / 게임 오버(체력 0) → 다시 시작 또는 로비
```

## 구현한 기능

- **행성 3개 (스테이지)**: 행성마다 맵 색·지형·몬스터 3종·보스 2마리가 모두 다름. 클리어하면 다음 행성이 열림
  | 행성 | 지형 | 몬스터 | 보스 (5웨이브 / 10웨이브) |
  |---|---|---|---|
  | 1. 초원 행성 베르단 | 바위 2개 | 슬라임(추적) · 독침 사수(원거리) · 딱정벌레(예고 후 돌진) | 감시자 / 들판의 군주 |
  | 2. 빙하 행성 글라시아 | 얼음 기둥 4개 | 얼음 정령(빠른 추적) · 저격수(조준선 예고 후 고속탄) · 분열체(처치하면 파편 2마리로 갈라짐) | 서리 파수꾼 / 빙하 거인 |
  | 3. 화염 행성 이그니스 | 용암 웅덩이(밟으면 피해) · 바위 | 불씨(추적) · 화염 사수(3갈래 탄) · 자폭병(범위 예고 후 폭발) | 용암 골렘 / 이그니스의 왕 |
- **보스 패턴 7종**을 보스마다 다르게 조합: 원형 탄막, 돌진, 조준 부채꼴, 회전 나선 탄막, 부하 소환, 운석 낙하(낙하 지점 예고), 퍼지는 두 겹 고리. 체력 50% 이하 2페이즈(분노)
- **웨이브 10개 × 3행성**: 웨이브·행성이 오를수록 적 수·생성 속도·이동 속도·체력 배율 증가, 적 등장 전 경고 표시
- **몬스터 길찾기** (`Stages/Pathfinder.cs`): 아레나를 0.5칸 격자로 나눠 플레이어 칸에서 모든 칸까지의 거리를 한 번에 계산(흐름장, 다익스트라). 몬스터는 주변 칸 중 거리가 가장 짧은 쪽으로 움직여 장애물을 돌아옴. 앞이 트여 있으면 곧장 오고, 장애물 좌우 갈래를 자주 바꾸지 않도록 가던 쪽을 유지. 장애물에 파묻히면 가장 가까운 트인 곳으로 걸어 나옴(순간이동 없음)
- **원거리 몬스터**: 거리 유지(다가가기·맴돌기·물러나기)에 여유 폭을 두어 왔다 갔다 하지 않음, 장애물에 가려 쏠 수 없으면 쏠 수 있는 곳까지 다가옴
- **장애물 판정**: 나무·바위는 보이는 모양에 맞춘 캡슐 충돌체, 용암은 타원 판정
- **전투**: 이동·마우스 조준·연사, 대시(무적), 피격 깜빡임·무적, 데미지 숫자·치명타·넉백, 화면 흔들림, 효과음(코드로 합성)
- **업그레이드 8종** (ScriptableObject): 공격력, 연사, 이동 속도, 최대 체력(+회복), 멀티샷, 관통, 빠른 대시, 치명타 — 한 판 동안 유지, 카드에 "지금 → 고른 뒤" 값 표시
- **장비**: 6부위 × 2세트(헌터·가디언) = 12종, 등급 4단계(일반 70 / 희귀 22 / 영웅 7 / 전설 1%), 등급별 획득 연출(전설: 배너·번쩍임·파티클)
  - 세트 효과: 헌터 3세트 연사 +15% / 6세트 탄 +1·흡혈 5%, 가디언 3세트 최대 체력 +2 / 6세트 최대 체력 +3·공격 +1·흡혈 5% (흡혈: 준 피해의 5%만큼 체력 회복)
  - **합성**: 로비 [합성] → 같은 등급 3개 → 한 등급 위 1개 (3개가 같은 부위·세트면 유지, 강화 단계는 가장 높은 값, 전설은 불가)
- **골드·상점**: 모든 몬스터가 골드를 떨어뜨림(행성 배율 1 / 1.6 / 2.4배, 보스 80·200G)
  - 장비 구매: 진열 4칸, 한 판이 끝날 때마다 교체, 40G로 새로 고침
  - **강화** +1 ~ +10: 연사·이동 속도 단계마다 +12%, 공격력·체력 2단계마다 +1
  - **판매**: 확인 창 후 골드 받기
  - **가방 확장**: 20칸 → 25 → 30 → 35 → 40칸 (페이지로 넘겨 보기)
- **가방**: 가득 차면 줍지 않음, 전투 중 Tab에서 주운 장비를 바로 장착·해제(능력치 즉시 반영, 이번 판 업그레이드 유지 · 강화·판매는 로비에서만), 직접 버린 장비는 흐리게 바닥에 남고 다시 주워지지 않음, 정렬, 장착 장비와 비교 표시, 칸에 부위·세트 이름 표시
  - **여러 개 선택** ([여러 개 선택] 또는 Ctrl+클릭): 로비에서는 한 번에 판매, 전투 중에는 한 번에 버리기
- **능력치 패널**: 체력·공격·연사(발/초)·이동·탄 수·관통·치명타·대시·흡혈을 로비·가방·HUD에 아이콘과 함께 표시
- **편의**: 일시정지 메뉴(포커스 잃으면 자동 일시정지), 설정(언어·볼륨·흔들림·데미지 숫자·성능 표시·전체화면), 적 등장 예고, 회복 구슬, 저체력 경고, 조준점 커서, 첫 판 조작 안내, 보스 처치·종료 슬로모션
- **한국어 / 영어**: 설정에서 전환(기본 한국어), 번역표(`Save/Loc.cs`), 한글 폰트 Noto Sans KR 포함
- **맵 꾸미기**: 판마다 행성별 나무·바위·소품을 무작위 배치, 벽 밖 테두리 소품, 그림자·흔들림·파편 파티클·날씨 파티클, 캐릭터가 나무 뒤로 지나가는 앞뒤 정렬(y-sort)
- **픽셀아트 그래픽** (Kenney CC0 에셋 + 같은 스타일로 찍은 아이콘): 뱀파이어 서바이버즈·20 Minutes Till Dawn 같은 16px 픽셀 스타일
  - 주인공·몬스터 10종·보스 6종(Tiny Dungeon, 행성마다 색을 바꿈), 행성별 타일 바닥·나무·바위·용암(Roguelike RPG Pack)
  - 패널·버튼(Pixel UI Pack 9-slice), 행성(Planets를 픽셀로 줄임), 픽셀 우주 배경
  - 장비 12종·업그레이드 8종·HUD 아이콘은 같은 팔레트·외곽선으로 16px 직접 제작 → 가방·장착 칸·상세·상점·업그레이드 카드·전설 배너에 표시
  - 피격 시 붉게 번쩍임, 처치 이펙트는 몬스터마다 정한 색
- **저장/불러오기** (JSON, `persistentDataPath/save.json`): 장비·가방·강화 단계·골드·가방 크기·상점 진열·열린 행성·행성별 최고 기록, 전투 중간 저장 → 이어하기

## 성능 최적화 (강의 아레나06 적용)

- **오브젝트 풀링** (`Fx/PoolManager.cs`): 총알·적·이펙트·데미지 숫자를 비활성화해 보관했다가 재사용. 재사용 시 체력·색·넉백·이벤트 구독·수명·관통 수를 초기화
- **Profiler 마커**: `Arena.Wave.Spawn`, `Arena.Player.Fire`, `Arena.Pool.Get/Release` — Profiler Timeline에서 바로 찾을 수 있음
- **성능 표시 (F3)**: 평균·최대 프레임 시간, Batches/Draw Calls/GC Alloc(릴리스 빌드에서 지원되지 않으면 n/a), 풀별 생성·재사용 수
- **비교 측정**: `-smoketest bench` (풀링) vs `-smoketest bench -nopool` (매번 생성·파괴), 같은 웨이브·업그레이드·40초
  → 새로 만든 객체 약 97% 감소, GC 횟수 감소, 평균 프레임 시간은 동일(이 규모에서는 병목 아님). 자세한 표: [Docs/성능측정_풀링비교.md](Docs/성능측정_풀링비교.md)
- 컬링·배칭: 화면 하나에 아레나 전체가 보이는 2D 게임이라 시야 밖 물체가 없고, 그리는 물체 수도 적어 별도 조치는 하지 않음

## 프로젝트 구조

```
Assets/ArenaSurvival/
├─ Scripts/
│  ├─ GameManager.cs        게임 상태 전환, 기록·중간 저장
│  ├─ WaveManager.cs        스테이지의 웨이브 진행, 경고 후 생성, 분열·소환 추가 생성, 보스 등장
│  ├─ Stages/               StageData(행성: 색·지형·웨이브·골드 배율), ArenaTheme(맵 꾸미기·소품 배치), Pathfinder(몬스터 길찾기), HazardZone(용암)
│  ├─ Shop/                 Economy(가격표·지갑), ShopManager(진열·구매·가방 확장), Coin(골드)
│  ├─ PlayerController.cs   이동·조준·사격·대시
│  ├─ PlayerStats.cs        능력치 = 기본 + 장비·세트 + 업그레이드
│  ├─ PlayerHealth.cs       체력, 무적 시간
│  ├─ EnemyBase.cs          적 공통(체력 배율, 피격, 사망, 드롭, 장애물 회피·끼임 복구)
│  ├─ Chaser / Shooter / Charger / Sniper / Splitter / Bomber / BossEnemy(패턴 7종)
│  ├─ UpgradeData / UpgradeManager
│  ├─ Items/                ItemData, ItemGrade(등급 확률·배율), ItemInstance, ItemDatabase,
│  │                        InventoryManager(가방·장착·세트), LootManager(드롭·줍기), DroppedItem
│  ├─ Save/                 SaveSystem(JSON 저장/불러오기), Settings(설정, PlayerPrefs), Loc(한국어/영어 번역표)
│  ├─ UI/                   InventoryView(로비·가방 창), ItemCell, PickupFeed(등급별 획득 연출), SettingsPanel, PerfOverlay
│  ├─ Fx/                   PoolManager(풀링), SoundManager, CameraShake, Effects, FadeSprite, DamageNumber
│  └─ GameUI.cs             타이틀·HUD·보스 바·업그레이드·결과 화면
├─ Editor/ArenaSceneBuilder.cs  씬·프리팹·데이터 에셋·UI를 코드로 생성
├─ Tests/SmokeTest.cs           -smoketest 실행 인자로 켜지는 자동 플레이 테스트
├─ Art/Generated/                Tools/ArtGenerator/kenney_art.py 가 만든 그림 (Characters, Items, Upgrades, World, UI)
├─ Stages/ Items/ Upgrades/ Prefabs/ Scenes/ Art/ Fonts/
Tools/ArtGenerator/              kenney_art.py (Python + Pillow): Kenney 원본(kenney/, 라이선스 포함)을 잘라 색을 바꾸고, 아이콘을 픽셀로 찍어 저장
Docs/                            성능 측정 결과
```

## 실행 / 빌드

1. Unity Hub → 프로젝트 → 추가 → 이 폴더 선택 (에디터 6000.6.0f1)
2. `Assets/ArenaSurvival/Scenes/Game.unity` 열고 ▶ 플레이
3. 빌드: 메뉴 **Arena Survival > Build Windows Player** → `Builds/ArenaSurvival.exe`

> 그림을 다시 만들려면: `pip install pillow` 후 `python Tools/ArtGenerator/kenney_art.py` (같은 코드는 항상 같은 그림을 만듭니다)

> 메뉴 **Arena Survival > Build Game Scene** 은 씬을 처음부터 다시 만듭니다. 씬에서 직접 수정한 내용이 사라지니 주의하세요.

### 자동 테스트

빌드한 exe를 아래처럼 실행하면 가상 입력으로 플레이하며 로그(`[SMOKE]`)와 스크린샷을 남깁니다. 실제 세이브 대신 `smoke_save.json`을 씁니다.

```
ArenaSurvival.exe -smoketest            # 로비 장착/삭제·여러 개 판매·합성, 대시, 가방 버리기(여러 개)·전투 중 장착, 흡혈, 전설 연출, 가방 가득 참, 업그레이드, 결과
ArenaSurvival.exe -smoketest win -stage 2   # N번째 행성 10웨이브 + 보스 2번 + 승리 (-stage 생략 시 1)
ArenaSurvival.exe -smoketest resume1    # 1웨이브 후 중간 저장
ArenaSurvival.exe -smoketest resume2    # CONTINUE 이어하기 확인
ArenaSurvival.exe -smoketest bench      # 성능 측정 (풀링)
ArenaSurvival.exe -smoketest bench -nopool   # 성능 측정 (생성·파괴)
```

## AI·외부 자료

- 코드 작성과 설계 정리에 AI(Claude)의 도움을 받았으며, 각 기능을 직접 확인·수정했습니다.
- 그래픽: [Kenney](https://kenney.nl) 의 CC0(퍼블릭 도메인) 에셋 — Tiny Dungeon, Roguelike RPG Pack, Pixel UI Pack, Planets. 라이선스 원문은 `Tools/ArtGenerator/kenney/License_*.txt`. 장비·업그레이드·HUD 아이콘, 총알, 용암 웅덩이, 얼음 결정·흑요석·뼈·갈라진 틈·눈 더미 같은 맵 소품은 같은 스타일로 직접 제작했습니다. 맵 소품은 판마다 무작위로 배치됩니다(ArenaTheme.GenerateLayout).
- 효과음은 코드로 합성했습니다. (외부 사운드 에셋 없음)
- 폰트: Noto Sans KR (Google / Adobe, SIL Open Font License 1.1, `Assets/ArenaSurvival/Fonts/OFL.txt`), TextMeshPro 기본 폰트 LiberationSans (SIL OFL)

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    public enum Language { Korean, English }

    // 화면에 보이는 모든 문구의 한국어/영어 번역표. 설정에서 언어를 바꾸면 Changed 이벤트로 화면을 다시 그린다.
    // 저장 파일·업그레이드 찾기 등은 에셋 이름(ID)을 쓰므로 언어를 바꿔도 영향이 없다.
    public static class Loc
    {
        public static event Action Changed;

        public static Language Current
        {
            get => (Language)PlayerPrefs.GetInt("language", (int)Language.Korean);
            set
            {
                PlayerPrefs.SetInt("language", (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool Korean => Current == Language.Korean;

        public static string Get(string key)
        {
            if (!Table.TryGetValue(key, out var pair)) return key;
            return Korean ? pair.ko : pair.en;
        }

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        public static string Item(ItemData data) => Table.ContainsKey("item." + data.Id) ? Get("item." + data.Id) : data.DisplayName;
        public static string ItemShort(ItemData data) => Table.ContainsKey("item." + data.Id + ".short") ? Get("item." + data.Id + ".short") : data.ShortName;
        public static string UpgradeName(UpgradeData data) => Table.ContainsKey("up." + data.name) ? Get("up." + data.name) : data.DisplayName;
        public static string UpgradeDesc(UpgradeData data) => Table.ContainsKey("up." + data.name + ".desc") ? Get("up." + data.name + ".desc") : data.Description;
        public static string Grade(ItemGrade grade) => Get("grade." + grade);
        public static string Slot(EquipSlot slot) => Get("slot." + slot);
        public static string Set(ItemSet set) => Get("set." + set);

        // 빌드 전에 폰트 아틀라스에 미리 넣어 둘 글자 (처음 보일 때 끊김 방지)
        public static string AllText()
        {
            var builder = new System.Text.StringBuilder();
            foreach (var pair in Table.Values) builder.Append(pair.ko).Append(pair.en);
            return builder.ToString();
        }

        static readonly Dictionary<string, (string ko, string en)> Table = new Dictionary<string, (string, string)>
        {
            // 타이틀
            ["title.goal"] = ("세 행성을 차례로 정복하세요  -  행성마다 10웨이브와 보스 2마리", "Conquer three planets  -  10 waves and 2 bosses each"),
            ["title.controls"] = ("WASD 이동      마우스 조준      왼쪽 클릭 사격      SPACE 대시      TAB 가방", "WASD  Move      Mouse  Aim      Left Click  Shoot      SPACE  Dash      TAB  Bag"),
            ["title.start"] = ("시작", "START"),
            ["title.continue"] = ("이어하기", "CONTINUE"),
            ["title.settings"] = ("설정", "SETTINGS"),
            ["title.hint"] = ("SPACE  로비로", "SPACE  lobby"),
            ["title.record"] = ("열린 행성 {0}/{1}     최고 웨이브 {2}     최다 처치 {3}     클리어 {4}회     보유 골드 {5} G", "Planets {0}/{1}     Best Wave {2}     Most Kills {3}     Clears {4}     Gold {5} G"),

            // HUD
            ["hud.dash"] = ("대시", "DASH"),
            ["hud.hp"] = ("체력  {0} / {1}", "HP  {0} / {1}"),
            ["hud.wave"] = ("웨이브  {0} / {1}", "WAVE  {0} / {1}"),
            ["hud.enemies"] = ("남은 적  {0}", "ENEMIES  {0}"),
            ["hud.kills"] = ("처치  {0}", "KILLS  {0}"),
            ["hud.bag"] = ("가방  {0} / {1}", "BAG  {0} / {1}"),
            ["hud.hint"] = ("SPACE 대시  TAB 가방  ESC 일시정지", "SPACE dash  TAB bag  ESC pause"),
            ["hud.tip"] = ("WASD 이동     왼쪽 클릭을 누르고 있으면 연사     SPACE 대시(무적)\n장비는 밟으면 자동으로 주워요     TAB 가방     ESC 일시정지",
                           "WASD  move     Hold LEFT CLICK  shoot     SPACE  dash (invincible)\nWalk over items to pick them up     TAB  bag     ESC  pause"),
            ["banner.wave"] = ("웨이브 {0}", "WAVE {0}"),
            ["banner.bossWave"] = ("보스 웨이브", "BOSS WAVE"),
            ["banner.finalBoss"] = ("최종 보스", "FINAL BOSS"),
            ["banner.clear"] = ("웨이브 클리어", "WAVE CLEAR"),
            ["banner.bossDefeated"] = ("보스 처치!", "BOSS DEFEATED"),
            ["boss.enraged"] = ("  - 분노", "  - ENRAGED"),
            ["boss.WARDEN"] = ("감시자", "WARDEN"),
            ["boss.ARENA KING"] = ("아레나의 왕", "ARENA KING"),

            // 능력치 요약
            ["stats.summary"] = ("체력 {0}   공격 {1}   연사 {2:0.0}/초   이동 {3:0.0}   탄 {4}   관통 {5}   치명 {6:0}%   대시 {7:0.0}초",
                                 "HP {0}   DMG {1}   RATE {2:0.0}/s   SPEED {3:0.0}   SHOTS {4}   PIERCE {5}   CRIT {6:0}%   DASH {7:0.0}s"),
            ["stats.preview"] = ("체력 {0}   공격 {1}   연사 {2:0.0}/초   이동 {3:0.0}   탄 {4}", "HP {0}   DMG {1}   RATE {2:0.0}/s   SPEED {3:0.0}   SHOTS {4}"),
            ["stats.next"] = ("다음 판   ", "NEXT RUN   "),
            ["stats.now"] = ("현재   ", "NOW   "),
            ["stats.caption.next"] = ("다음 판 시작 능력치  (장비 반영, 업그레이드 전)", "NEXT RUN START STATS  (equipment, before upgrades)"),
            ["stats.caption.now"] = ("현재 능력치", "CURRENT STATS"),
            ["unit.perSec"] = ("발/초", "/s"),
            ["unit.sec"] = ("초", "s"),
            ["panel.hp"] = ("체력", "HP"),
            ["panel.damage"] = ("공격력", "DAMAGE"),
            ["panel.rate"] = ("연사", "FIRE RATE"),
            ["panel.speed"] = ("이동", "SPEED"),
            ["panel.shots"] = ("탄 수", "SHOTS"),
            ["panel.pierce"] = ("관통", "PIERCE"),
            ["panel.crit"] = ("치명타", "CRIT"),
            ["panel.dash"] = ("대시", "DASH"),
            ["panel.lifesteal"] = ("흡혈", "LIFESTEAL"),
            ["upgrade.critNote"] = ("치명타는 피해 2배", "critical hits deal 2x damage"),

            // 여러 개 판매
            ["inv.multi"] = ("여러 개 선택", "MULTI SELECT"),
            ["inv.multiDone"] = ("선택 끝내기", "DONE"),
            ["inv.selectCommon"] = ("일반 모두", "ALL COMMON"),
            ["inv.clearMarks"] = ("선택 해제", "CLEAR"),
            ["inv.sellMany"] = ("{0}개 판매  +{1} G", "SELL {0}  +{1} G"),
            ["inv.helpMulti"] = ("판매할 장비를 클릭해서 여러 개 고르세요.\n다시 클릭하면 선택이 풀려요.\n(Ctrl + 클릭으로도 고를 수 있어요)\n같은 등급 3개를 고르면 [합성] 가능\n\n<color=#FFD95A>선택 {0}개   ·   합계 +{1} G</color>",
                                 "Click items to mark several for sale.\nClick again to unmark.\n(Ctrl + click also works)\nMark 3 of the same grade to [FUSE]\n\n<color=#FFD95A>{0} marked   ·   total +{1} G</color>"),
            ["inv.confirmSellMany"] = ("장비 {0}개를 판매할까요?\n+{1} G를 받고, 되돌릴 수 없어요.{2}", "Sell {0} items?\nYou get +{1} G. This cannot be undone.{2}"),
            ["inv.rareWarning"] = ("\n<color=#FFB84D>영웅·전설 장비 {0}개 포함</color>", "\n<color=#FFB84D>Includes {0} epic/legendary</color>"),
            ["inv.dropMany"] = ("{0}개 버리기", "DROP {0}"),
            ["inv.droppedMany"] = ("{0}개를 바닥에 버렸어요", "Dropped {0} items"),
            ["inv.helpMultiDrop"] = ("버릴 장비를 클릭해서 여러 개 고르세요.\n다시 클릭하면 선택이 풀려요.\n(Ctrl + 클릭으로도 고를 수 있어요)\n\n<color=#FFD95A>선택 {0}개</color>",
                                     "Click items to mark several to drop.\nClick again to unmark.\n(Ctrl + click also works)\n\n<color=#FFD95A>{0} marked</color>"),
            ["inv.synth"] = ("합성", "FUSE"),
            ["inv.synthReady"] = ("합성하기!", "FUSE!"),
            ["inv.synthStart"] = ("같은 등급 장비 3개를 고르면 합성할 수 있어요", "Pick 3 items of the same grade to fuse them"),
            ["inv.synthNeed"] = ("합성은 같은 등급(전설 제외) 장비 정확히 3개가 필요해요", "Fusing needs exactly 3 items of the same grade (not legendary)"),
            ["inv.confirmSynth"] = ("<color=#{0}>{1}</color> 장비 3개를 합성할까요?\n→ <color=#{2}>{3}</color> 장비 1개 {4}\n재료 3개는 사라지고 되돌릴 수 없어요.",
                                    "Fuse 3 <color=#{0}>{1}</color> items?\n→ 1 <color=#{2}>{3}</color> item {4}\nThe 3 items are used up. This cannot be undone."),
            ["inv.synthSameSlot"] = ("(같은 부위)", "(same slot)"),
            ["inv.synthRandom"] = ("(부위 무작위)", "(random slot)"),
            ["inv.synthDone"] = ("합성 성공!  <color=#{0}>{1}</color>", "Fused!  <color=#{0}>{1}</color>"),
            ["inv.soldMany"] = ("{0}개 판매했어요  +{1} G", "Sold {0} items  +{1} G"),

            // 업그레이드
            ["upgrade.title"] = ("업그레이드를 고르세요", "CHOOSE AN UPGRADE"),
            ["upgrade.hint"] = ("카드를 클릭하거나 1 / 2 / 3 키", "click a card or press 1 / 2 / 3"),
            ["up.Damage"] = ("강한 탄환", "POWER SHOT"),
            ["up.Damage.desc"] = ("탄 피해 +1", "Bullet damage +1"),
            ["up.FireRate"] = ("속사", "RAPID FIRE"),
            ["up.FireRate.desc"] = ("연사 속도 +25%", "Fire rate +25%"),
            ["up.MoveSpeed"] = ("날쌘 발", "SWIFT FEET"),
            ["up.MoveSpeed.desc"] = ("이동 속도 +15%", "Move speed +15%"),
            ["up.MaxHealth"] = ("활력", "VITALITY"),
            ["up.MaxHealth.desc"] = ("최대 체력 +1\n체력 모두 회복", "Max HP +1\nand fully heal"),
            ["up.Multishot"] = ("멀티샷", "MULTI SHOT"),
            ["up.Multishot.desc"] = ("탄 +1발\n부채꼴로 발사", "Fire +1 bullet\nin a spread"),
            ["up.Pierce"] = ("관통", "PIERCING"),
            ["up.Pierce.desc"] = ("탄이 적을\n1명 더 뚫고 지나감", "Bullets pass through\n+1 more enemy"),
            ["up.QuickDash"] = ("빠른 대시", "QUICK DASH"),
            ["up.QuickDash.desc"] = ("대시 쿨타임 -25%", "Dash cooldown -25%"),
            ["up.Critical"] = ("치명타", "CRITICAL"),
            ["up.Critical.desc"] = ("15% 확률로\n피해 2배", "+15% chance to deal\ndouble damage"),

            // 결과
            ["result.victory"] = ("승리", "VICTORY"),
            ["result.gameOver"] = ("게임 오버", "GAME OVER"),
            ["result.stats"] = ("도달 웨이브   {0} / {1}\n처치한 적   {2}\n시간   {3:00}:{4:00}", "Wave Reached   {0} / {1}\nEnemies Killed   {2}\nTime   {3:00}:{4:00}"),
            ["result.newRecord"] = ("신기록!", "NEW RECORD!"),
            ["result.items"] = ("획득 장비   {0}", "Items Found   {0}"),
            ["result.restart"] = ("다시 시작", "RESTART"),
            ["result.lobby"] = ("로비", "LOBBY"),
            ["result.hint"] = ("R 다시 시작  -  장비는 로비에서 바꿀 수 있어요", "press R to restart  -  change equipment in the LOBBY"),

            // 일시정지·설정
            ["pause.title"] = ("일시정지", "PAUSED"),
            ["pause.resume"] = ("계속하기", "RESUME"),
            ["pause.settings"] = ("설정", "SETTINGS"),
            ["pause.quit"] = ("타이틀로 나가기", "QUIT TO TITLE"),
            ["pause.hint"] = ("ESC 계속하기     웨이브를 클리어할 때마다 저장돼요 (타이틀의 이어하기)", "ESC  resume     Progress is saved at each wave clear (CONTINUE on the title screen)"),
            ["settings.title"] = ("설정", "SETTINGS"),
            ["settings.close"] = ("닫기", "CLOSE"),
            ["settings.language"] = ("언어 / LANGUAGE   {0}", "LANGUAGE / 언어   {0}"),
            ["settings.languageName"] = ("한국어", "ENGLISH"),
            ["settings.volume"] = ("음량   {0}%", "VOLUME   {0}%"),
            ["settings.shake"] = ("화면 흔들림   {0}", "SCREEN SHAKE   {0}"),
            ["settings.numbers"] = ("피해 숫자   {0}", "DAMAGE NUMBERS   {0}"),
            ["settings.perf"] = ("성능 표시 (F3)   {0}", "PERFORMANCE (F3)   {0}"),
            ["settings.fullscreen"] = ("전체화면 (F11)   {0}", "FULLSCREEN (F11)   {0}"),
            ["settings.on"] = ("켜짐", "ON"),
            ["settings.off"] = ("꺼짐", "OFF"),

            // 로비·가방
            ["inv.lobbyHeader"] = ("로비  -  장비", "LOBBY  -  EQUIPMENT"),
            ["inv.bagHeader"] = ("가방  (일시정지)", "BAG  (PAUSED)"),
            ["inv.lobbySub"] = ("최고 기록  웨이브 {0}   처치 {1}   클리어 {2}회", "BEST  Wave {0}   Kills {1}   Clears {2}"),
            ["inv.fastest"] = ("   최단 {0}", "   Fastest {0}"),
            ["inv.bagSub"] = ("장착하면 바로 적용돼요 · 버린 장비는 바닥에 떨어져요 (다시 밟으면 주워요)", "Equipping applies right away · dropped items fall on the floor (step on them again to pick up)"),
            ["inv.equipped"] = ("장착 중", "EQUIPPED"),
            ["inv.bag"] = ("가방  {0} / {1}", "BAG  {0} / {1}"),
            ["inv.sort"] = ("정렬", "SORT"),
            ["inv.equip"] = ("장착", "EQUIP"),
            ["inv.unequip"] = ("해제", "UNEQUIP"),
            ["inv.delete"] = ("삭제", "DELETE"),
            ["inv.drop"] = ("버리기", "DROP"),
            ["inv.cancel"] = ("취소", "CANCEL"),
            ["inv.title"] = ("타이틀", "TITLE"),
            ["inv.battle"] = ("전투 시작", "START BATTLE"),
            ["inv.lobbyHint"] = ("← → 행성 선택   ENTER 시작   ESC 타이틀", "← → planet   ENTER start   ESC title"),
            ["inv.battleHint"] = ("TAB / ESC  닫기  (게임 일시정지 중)", "TAB / ESC  close  (game paused)"),
            ["inv.bagFullNotice"] = ("가방이 가득 찼어요 - 먼저 장비를 삭제하세요", "Bag is full - delete an item first"),
            ["inv.confirm"] = ("<color=#{0}>{1}</color>을(를) 영구 삭제할까요?\n되돌릴 수 없어요.", "Delete <color=#{0}>{1}</color> permanently?\nThis cannot be undone."),
            ["inv.helpLobby"] = ("장비를 클릭해서 선택하세요.\n\n가방 장비: 장착 · 강화 · 판매\n장착 장비: 해제 · 강화\n\n여러 개를 한 번에 팔려면\n[여러 개 선택] 또는 Ctrl + 클릭", "Click an item to select it.\n\nBag item: EQUIP · ENHANCE · SELL\nEquipped item: UNEQUIP · ENHANCE\n\nTo sell several at once use\n[MULTI SELECT] or Ctrl + click"),
            ["inv.helpBattle"] = ("장비를 클릭해서 선택하세요.\n\n가방 장비: 장착 (바로 적용) · 버리기\n장착 장비: 해제\n강화·판매는 로비에서\n\n여러 개 버리기: [여러 개 선택] 또는 Ctrl + 클릭", "Click an item to select it.\n\nBag item: EQUIP (applies now) · DROP\nEquipped item: UNEQUIP\nEnhance and sell in the lobby\n\nDrop several: [MULTI SELECT] or Ctrl + click"),
            ["inv.setLine"] = ("{0} 세트  ({1}/6 장착)", "{0} SET  ({1}/6 equipped)"),
            ["inv.vsEquipped"] = ("장착 중인 {0}과 비교", "vs equipped {0}"),
            ["inv.sameStats"] = ("능력치 같음", "same stats"),
            ["inv.setSummary"] = ("{0} 세트 {1}/6   [{2}] [{3}]   {4}", "{0} SET {1}/6   [{2}] [{3}]   {4}"),
            ["set.desc.Hunter"] = ("3세트: 연사 +15%   6세트: 탄 +1, 흡혈 5%", "3: +15% Fire Rate   6: +1 Bullet, 5% Lifesteal"),
            ["set.desc.Guardian"] = ("3세트: 최대 체력 +2   6세트: 최대 체력 +3, 공격 +1, 흡혈 5%", "3: +2 Max HP   6: +3 Max HP, +1 Damage, 5% Lifesteal"),

            // 능력치 줄
            ["stat.damage"] = ("공격력 +{0}", "+{0} Damage"),
            ["stat.fireRate"] = ("연사 속도 +{0:0}%", "+{0:0}% Fire Rate"),
            ["stat.moveSpeed"] = ("이동 속도 +{0:0}%", "+{0:0}% Move Speed"),
            ["stat.maxHealth"] = ("최대 체력 +{0}", "+{0} Max HP"),
            ["diff.damage"] = ("공격", "DMG"),
            ["diff.rate"] = ("연사", "RATE"),
            ["diff.speed"] = ("이동", "SPEED"),
            ["diff.hp"] = ("체력", "HP"),

            // 획득·메시지
            ["feed.legendary"] = ("전설 장비 획득!", "LEGENDARY ITEM!"),
            ["feed.bagFull"] = ("가방이 가득 찼어요 (20/20)  -  TAB을 눌러 장비를 버리세요", "BAG FULL (20/20)  -  press TAB to drop items"),
            ["feed.heal"] = ("체력 +1", "+1 HP"),

            // 스테이지(행성)
            ["stage.1"] = ("초원 행성 베르단", "Verdant, the Meadow Planet"),
            ["stage.2"] = ("빙하 행성 글라시아", "Glacia, the Ice Planet"),
            ["stage.3"] = ("화염 행성 이그니스", "Ignis, the Fire Planet"),
            ["stage.label"] = ("스테이지 {0} · {1}", "STAGE {0} · {1}"),
            ["stage.best"] = ("최고 웨이브 {0} / {1}", "Best wave {0} / {1}"),
            ["stage.locked"] = ("다음 행성은 이 행성을 클리어하면 열려요", "Clear this planet to unlock the next"),
            ["boss.VERDANT LORD"] = ("들판의 군주", "VERDANT LORD"),
            ["boss.FROST SENTINEL"] = ("서리 파수꾼", "FROST SENTINEL"),
            ["boss.GLACIER TITAN"] = ("빙하 거인", "GLACIER TITAN"),
            ["boss.MAGMA GOLEM"] = ("용암 골렘", "MAGMA GOLEM"),
            ["boss.INFERNO KING"] = ("이그니스의 왕", "INFERNO KING"),

            // 골드·상점·강화
            ["gold.have"] = ("보유 골드  {0:N0} G", "GOLD  {0:N0} G"),
            ["hud.gold"] = ("골드  +{0}", "GOLD  +{0}"),
            ["result.gold"] = ("획득 골드   {0} G", "Gold Earned   {0} G"),
            ["result.unlocked"] = ("새 행성이 열렸어요!  스테이지 {0} · {1}", "New planet unlocked!  STAGE {0} · {1}"),
            ["set.full"] = ("{0} 세트", "{0} SET"),
            ["inv.shop"] = ("상점", "SHOP"),
            ["inv.enhance"] = ("강화", "ENHANCE"),
            ["inv.enhanceCost"] = ("강화  {0} G", "ENHANCE  {0} G"),
            ["inv.maxLevel"] = ("최대 강화", "MAX LEVEL"),
            ["inv.enhanced"] = ("강화 성공!  {0}", "Enhanced!  {0}"),
            ["inv.notEnoughGold"] = ("골드가 부족해요", "Not enough gold"),
            ["inv.sell"] = ("판매", "SELL"),
            ["inv.sellPrice"] = ("판매  +{0} G", "SELL  +{0} G"),
            ["inv.sold"] = ("판매했어요  +{0} G", "Sold  +{0} G"),
            ["inv.confirmSell"] = ("<color=#{0}>{1}</color>을(를) 판매할까요?\n+{2} G를 받고, 되돌릴 수 없어요.", "Sell <color=#{0}>{1}</color>?\nYou get +{2} G. This cannot be undone."),
            ["inv.levelLine"] = ("강화 +{0}/{1}", "+{0}/{1}"),
            ["shop.title"] = ("상점", "SHOP"),
            ["shop.hint"] = ("진열은 한 판이 끝날 때마다 바뀌어요   ·   강화와 판매는 장비 화면에서", "Stock changes after every run   ·   enhance and sell from the equipment screen"),
            ["shop.buy"] = ("구매  {0} G", "BUY  {0} G"),
            ["shop.sold"] = ("판매 완료", "SOLD OUT"),
            ["shop.bought"] = ("구매했어요  {0}", "Bought  {0}"),
            ["shop.bagFull"] = ("가방이 가득 찼어요", "Bag is full"),
            ["shop.reroll"] = ("새로 고침  {0} G", "REROLL  {0} G"),
            ["shop.rerolled"] = ("진열을 새로 바꿨어요", "New stock!"),
            ["shop.expand"] = ("가방 +{0}칸  {1} G", "BAG +{0}  {1} G"),
            ["shop.bagMax"] = ("가방 최대 (40칸)", "BAG MAX (40)"),
            ["shop.expanded"] = ("가방이 {0}칸이 됐어요", "Bag is now {0} slots"),
            ["shop.close"] = ("닫기", "CLOSE"),

            // 등급·부위·세트
            ["grade.Common"] = ("일반", "COMMON"),
            ["grade.Rare"] = ("희귀", "RARE"),
            ["grade.Epic"] = ("영웅", "EPIC"),
            ["grade.Legendary"] = ("전설", "LEGENDARY"),
            ["slot.Weapon"] = ("무기", "WEAPON"),
            ["slot.Helmet"] = ("투구", "HELMET"),
            ["slot.Armor"] = ("갑옷", "ARMOR"),
            ["slot.Gloves"] = ("장갑", "GLOVES"),
            ["slot.Boots"] = ("신발", "BOOTS"),
            ["slot.Accessory"] = ("장신구", "ACCESSORY"),
            ["set.Hunter"] = ("헌터", "HUNTER"),
            ["set.Guardian"] = ("가디언", "GUARDIAN"),

            // 장비 이름 (짧은 이름은 칸에 표시)
            ["item.HunterBow"] = ("헌터의 활", "Hunter Bow"), ["item.HunterBow.short"] = ("활", "BOW"),
            ["item.GuardCannon"] = ("수호자의 대포", "Guard Cannon"), ["item.GuardCannon.short"] = ("대포", "CANNON"),
            ["item.HunterHood"] = ("헌터의 두건", "Hunter Hood"), ["item.HunterHood.short"] = ("두건", "HOOD"),
            ["item.GuardHelm"] = ("수호자의 투구", "Guard Helm"), ["item.GuardHelm.short"] = ("투구", "HELM"),
            ["item.HunterVest"] = ("헌터의 조끼", "Hunter Vest"), ["item.HunterVest.short"] = ("조끼", "VEST"),
            ["item.GuardPlate"] = ("수호자의 판금", "Guard Plate"), ["item.GuardPlate.short"] = ("판금", "PLATE"),
            ["item.HunterGloves"] = ("헌터의 장갑", "Hunter Gloves"), ["item.HunterGloves.short"] = ("장갑", "GLOVES"),
            ["item.GuardGauntlets"] = ("수호자의 건틀릿", "Guard Gauntlets"), ["item.GuardGauntlets.short"] = ("건틀릿", "GAUNT"),
            ["item.HunterBoots"] = ("헌터의 장화", "Hunter Boots"), ["item.HunterBoots.short"] = ("장화", "BOOTS"),
            ["item.GuardGreaves"] = ("수호자의 각반", "Guard Greaves"), ["item.GuardGreaves.short"] = ("각반", "GREAVE"),
            ["item.HunterCharm"] = ("헌터의 부적", "Hunter Charm"), ["item.HunterCharm.short"] = ("부적", "CHARM"),
            ["item.GuardAmulet"] = ("수호자의 목걸이", "Guard Amulet"), ["item.GuardAmulet.short"] = ("목걸이", "AMULET"),
        };
    }
}

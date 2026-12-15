"""Arena Survival 픽셀아트 그림 만들기 (Kenney CC0 에셋 기반)

사용법:  python kenney_art.py [출력 폴더]
  출력 폴더 기본값: ../../Assets/ArenaSurvival/Art/Generated
  마지막에 Tools/ArtGenerator/preview_pixel.png 미리보기도 만든다.

원본 (모두 CC0, kenney/ 폴더에 라이선스 포함):
  - Tiny Dungeon        : 주인공·몬스터·보스 (16px)
  - Roguelike RPG Pack  : 바닥 타일, 나무, 바위, 금화
  - Pixel UI Pack       : 9-slice 패널·버튼
  - Planets             : 행성 (픽셀 느낌으로 줄여서 사용)
Kenney 에 없는 것(장비·업그레이드·HUD 아이콘, 총알, 용암 웅덩이)은 같은 팔레트와
같은 외곽선 색으로 16px 픽셀아트를 직접 찍는다.

출력 파일 이름은 이전 그림 생성기(generate_art.py)와 같아서 Unity 씬 생성기는 그대로 쓴다.
픽셀이 흐려지지 않도록 모든 그림은 정수 배로만 키운다(최근접 보간).
"""
import colorsys
import os
import sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'kenney')

# Tiny Dungeon 외곽선 색과 팔레트
OUT_LINE = (63, 38, 49, 255)
P = {
    'w': (244, 244, 244), 'l': (192, 203, 220), 'g': (139, 155, 180), 'd': (82, 96, 124),
    'N': (189, 108, 74), 'n': (130, 66, 50), 't': (232, 166, 112), 's': (246, 202, 159),
    'G': (99, 199, 77), 'h': (38, 120, 70), 'B': (77, 155, 230), 'D': (52, 84, 170), 'c': (143, 211, 255),
    'y': (254, 211, 56), 'Y': (220, 150, 30), 'o': (251, 107, 29), 'r': (232, 59, 59), 'R': (160, 30, 50),
    'p': (168, 132, 243), 'P': (110, 60, 160), 'k': (63, 38, 49),
}


# ---------------- 원본 자르기 ----------------

_tiny = None
_rpg = None


def tiny(index):
    """Tiny Dungeon 타일 (12열, 여백 없음)"""
    global _tiny
    _tiny = _tiny or Image.open(os.path.join(SRC, 'tiny_dungeon.png')).convert('RGBA')
    x, y = index % 12 * 16, index // 12 * 16
    return _tiny.crop((x, y, x + 16, y + 16))


def rpg(col, row):
    """Roguelike RPG Pack 타일 (여백 1px)"""
    global _rpg
    _rpg = _rpg or Image.open(os.path.join(SRC, 'roguelike_rpg.png')).convert('RGBA')
    return _rpg.crop((col * 17, row * 17, col * 17 + 16, row * 17 + 16))


def up(im, scale):
    return im.resize((im.width * scale, im.height * scale), Image.NEAREST)


def save(im, path, scale):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    up(im, scale).save(path)


def recolor(im, hue=None, sat=1.0, val=1.0, shift=None):
    """외곽선은 그대로 두고 몸 색만 바꾼다. hue 를 주면 그 색상으로, shift 를 주면 그만큼 돌린다."""
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r, g, b) == OUT_LINE[:3]:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if hue is not None and s > 0.08:
                h = hue
            elif shift is not None:
                h = (h + shift) % 1.0
            s = min(1.0, s * sat)
            v = min(1.0, v * val)
            r2, g2, b2 = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (int(r2 * 255), int(g2 * 255), int(b2 * 255), a)
    return out


def tint(im, color, val):
    """색을 곱하고 밝기를 낮춘다 (채도가 없는 돌 타일을 물들일 때)"""
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            px[x, y] = (int(r * color[0] / 255 * val * 1.5), int(g * color[1] / 255 * val * 1.5), int(b * color[2] / 255 * val * 1.5), a)
    return out


def outline(im):
    """투명하지 않은 픽셀 둘레에 1px 외곽선 (Tiny Dungeon 과 같은 색)"""
    out = Image.new('RGBA', im.size, (0, 0, 0, 0))
    src = im.load()
    dst = out.load()
    for y in range(im.height):
        for x in range(im.width):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < im.width and 0 <= ny < im.height and src[nx, ny][3]:
                    dst[x, y] = OUT_LINE
                    break
    out.alpha_composite(im)
    return out


def pixels(rows):
    """글자 격자 → 그림. '.' 는 투명. 끝에 1px 외곽선을 두른다. 격자는 14x14 이하 권장."""
    h = len(rows)
    w = max(len(r) for r in rows)
    im = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    ox, oy = (16 - w) // 2, (16 - h) // 2
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != '.':
                im.putpixel((ox + x, oy + y), P[ch] + (255,))
    return outline(im)


# ---------------- 캐릭터 ----------------

def characters(out):
    d = out + '/Characters'
    save(tiny(98), d + '/player.png', 8)
    # 주인공의 무기: 보라 보석 지팡이를 옆으로 눕혀 총구 방향을 향하게 한다.
    staff = tiny(129).rotate(-90)
    save(staff.crop((0, 4, 16, 12)), d + '/blaster.png', 6)

    # 1. 초원 행성: 슬라임 / 덤불 주술사 / 독거미, 보스 외눈 거인 / 슬라임 왕
    save(tiny(108), d + '/slime.png', 8)
    save(recolor(tiny(111), hue=0.30, sat=0.9), d + '/spitter.png', 8)
    save(recolor(tiny(122), hue=0.12, sat=1.2), d + '/beetle.png', 8)
    save(recolor(tiny(109), hue=0.27, sat=0.7), d + '/boss_warden.png', 16)
    king = tiny(108).copy()
    crown = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    for x, y in [(5, 1), (7, 0), (9, 0), (11, 1), (5, 2), (6, 2), (7, 2), (8, 2), (9, 2), (10, 2), (11, 2)]:
        crown.putpixel((x - 0, y), P['y'] + (255,))
    king.alpha_composite(outline(crown))
    save(king, d + '/boss_verdant_lord.png', 16)

    # 2. 빙하 행성: 얼음 유령 / 얼음 마법사(저격) / 서리 쥐(분열) → 얼음 박쥐
    save(recolor(tiny(121), hue=0.53, sat=2.5, val=1.05), d + '/ice_wisp.png', 8)
    save(recolor(tiny(84), hue=0.55, sat=1.1), d + '/sniper.png', 8)
    save(recolor(tiny(124), hue=0.55, sat=1.6, val=1.15), d + '/splitter.png', 8)
    save(recolor(tiny(120), hue=0.52, sat=1.4, val=1.2), d + '/ice_shard.png', 6)
    save(recolor(tiny(96), hue=0.55, sat=1.6, val=1.1), d + '/boss_frost_sentinel.png', 16)
    save(recolor(tiny(109), hue=0.56, sat=1.4, val=1.1), d + '/boss_glacier_titan.png', 16)

    # 3. 화염 행성: 불 박쥐 / 화염 전사 / 폭탄 쥐, 보스 용암 거인 / 불꽃 게 왕
    save(recolor(tiny(120), hue=0.04, sat=1.6, val=1.15), d + '/ember.png', 8)
    save(recolor(tiny(87), shift=-0.05, sat=1.3), d + '/fire_shooter.png', 8)
    save(recolor(tiny(123), hue=0.08, sat=1.5, val=1.1), d + '/bomber.png', 8)
    save(recolor(tiny(109), hue=0.03, sat=1.3), d + '/boss_magma_golem.png', 16)
    save(tiny(110), d + '/boss_inferno_king.png', 16)

    # 총알: 작은 픽셀 구슬
    def orb(core, mid, edge):
        im = Image.new('RGBA', (8, 8), (0, 0, 0, 0))
        dr = ImageDraw.Draw(im)
        dr.ellipse((0, 0, 7, 7), fill=edge + (255,))
        dr.ellipse((1, 1, 6, 6), fill=mid + (255,))
        dr.rectangle((2, 2, 4, 4), fill=core + (255,))
        return im
    save(orb(P['w'], P['c'], P['B']), d + '/bullet_player.png', 8)
    save(orb((255, 240, 160), P['o'], P['R']), d + '/bullet_enemy.png', 8)
    bolt = Image.new('RGBA', (12, 6), (0, 0, 0, 0))
    dr = ImageDraw.Draw(bolt)
    dr.rectangle((0, 2, 11, 3), fill=P['r'] + (255,))
    dr.rectangle((1, 1, 10, 4), outline=P['R'] + (255,))
    dr.rectangle((3, 2, 10, 3), fill=(255, 220, 220, 255))
    save(bolt, d + '/bullet_sniper.png', 8)


# ---------------- 장비 아이콘 (16px 직접 찍기) ----------------

ITEMS = {
    'HunterBow': [
        "...NN.........",
        "..N..l........",
        ".N....l.......",
        ".N.....l......",
        "N.......l.....",
        "N........l..w.",
        "GttttttttttwwW",
        "N........l..w.",
        "N.......l.....",
        ".N.....l......",
        ".N....l.......",
        "..N..l........",
        "...NN.........",
    ],
    'GuardCannon': [
        "..............",
        "...lllllllll..",
        "..lwwwwwwwwwwl",
        "..ggggyggggyDB",
        "..ggggyggggyDB",
        "..ddddYddddYDD",
        "...ddddddddd..",
        "..BB..........",
        ".BDDB.........",
        ".BDyB.........",
        ".BDDB.........",
        "..BB..........",
    ],
    'HunterHood': [
        ".....GG.....",
        "....GGGG....",
        "...GGGGhG...",
        "..GGGkkkGG..",
        "..GGkkkkkG..",
        ".GGkkGkGkhG.",
        ".GGkkkkkkhG.",
        ".GGkkkkkkhG.",
        ".NNNkkkkNNN.",
        "GGGGNNNNGGhh",
        "GGGGGGGGGhhh",
    ],
    'GuardHelm': [
        "......rr....",
        ".....rrR....",
        "...wllyll...",
        "..wlllylll..",
        ".wllllylllg.",
        ".lkkkkkkkkg.",
        ".llllylllgg.",
        ".lllkykklgg.",
        ".llllylllgg.",
        ".lDDDDDDDDg.",
        "..lggggggg..",
    ],
    'HunterVest': [
        "..NN....NN..",
        ".NtN....NtN.",
        "NttNN..NNttN",
        "NtttNGGNtttN",
        "NtGGtNGtGGtN",
        "NtGGtNGtGGtN",
        "NtttNNGNtttN",
        "nnnnnyynnnnn",
        "NtttNNGNtttN",
        "NtttNNGNtttN",
        ".NNNNNNNNNN.",
    ],
    'GuardPlate': [
        "y.lllllllll.y",
        "lwwllDDDllwwl",
        "lwllDBBBDlllg",
        ".lllDByBDllg.",
        ".lllDyyyDllg.",
        ".lllDByBDllg.",
        ".lllDBBBDllg.",
        "..lllDDDllg..",
        "..llllllllg..",
        "...gggggggg..",
    ],
    'HunterGloves': [
        ".tt.tt..tt.tt.",
        ".tt.tt..tt.tt.",
        "tttttt..tttttt",
        "Ntttttt.tttttN",
        "NtttttN.Ntttt.",
        "NtttttN.Nttttt",
        ".NNNNN...NNNNN",
        ".GGGGG...GGGGG",
        ".hhhhh...hhhhh",
    ],
    'GuardGauntlets': [
        ".wl.wl.wl.wl.",
        ".lg.lg.lg.lg.",
        "wllllllllllll",
        "llllllyllllll",
        "lllllyyyllllg",
        "llllllylllllg",
        ".llllllllllg.",
        ".DDDDDDDDDDD.",
        ".ByyyyyyyyyB.",
        "BBBBBBBBBBBBB",
        "DDDDDDDDDDDDD",
    ],
    'HunterBoots': [
        "..GGG..GGG...",
        "..ttN..ttN.w.",
        "..ttN..ttNwww",
        "..ttN..ttN.w.",
        "..ttN..ttN...",
        "..ttN..ttN...",
        ".tttN.tttN...",
        "ttttNttttN...",
        "nnnnnnnnnn...",
    ],
    'GuardGreaves': [
        "..lll...lll..",
        "..lBl...lBl..",
        "..lyl...lyl..",
        "..lBl...lBl..",
        "..wlg...wlg..",
        "..wlg...wlg..",
        "..wlg...wlg..",
        ".wllg..wllg..",
        "wlllg.wlllg..",
        "ggggg.ggggg..",
    ],
    'HunterCharm': [
        "N..........N",
        ".N........N.",
        "..N......N..",
        "...N....N...",
        "....NGGN....",
        "...GGGGhG...",
        "..GGcGGGhG..",
        "...GGGGhG...",
        "....wwww....",
        ".....ww.....",
        ".....ww.....",
        "......w.....",
    ],
    'GuardAmulet': [
        "y..........y",
        ".y........y.",
        "..y......y..",
        "...y....y...",
        "....yyyy....",
        "...yYYYYy...",
        "..yYcBBDYy..",
        "..yYBcBDYy..",
        "..yYBBDDYy..",
        "...yYDDYy...",
        "....yyyy....",
    ],
}

UPGRADES = {
    'Damage': [  # 칼
        "..........ww",
        ".........wlw",
        "........wlw.",
        ".......wlw..",
        "......wlw...",
        ".....wlw....",
        "..y.wlw.....",
        "...ywl......",
        "....yy......",
        "...NyyY.....",
        "..NN..Y.....",
        ".NN.........",
    ],
    'FireRate': [  # 총알 세 발
        "..ww..........",
        "wwwwwwwwYYy...",
        "..ww....YYyy..",
        "..............",
        ".ww...........",
        "wwwwwwwwwYYy..",
        ".ww......YYyy.",
        "..............",
        "..ww..........",
        "wwwwwwwwYYy...",
        "..ww....YYyy..",
    ],
    'MoveSpeed': [  # 날개 장화
        ".....ttN....",
        ".ww..ttN....",
        "wwww.ttN....",
        ".wwwwttN....",
        "..wwwttN....",
        ".....ttN....",
        "....tttN....",
        "..ttttttN...",
        ".tttttttN...",
        ".nnnnnnnn...",
    ],
    'MaxHealth': [  # 하트 + 십자
        ".rr...rr..",
        "rwrr.rrrr.",
        "rrrrrrrrRR",
        "rrrrwwrrrR",
        "rrrrwwrrrR",
        ".rwwwwwwR.",
        "..rrwwrR..",
        "...rwwR...",
        "....rR....",
    ],
    'Multishot': [  # 부채꼴 화살 셋
        "c.....c.....c",
        "cc....c....cc",
        ".cc..ccc..cc.",
        "..l...l...l..",
        "...l..l..l...",
        "....l.l.l....",
        ".....lll.....",
        "......l......",
        "......N......",
        ".....NNN.....",
    ],
    'Pierce': [  # 과녁 두 개를 뚫는 화살
        "...rr.....rr..",
        "..rwwr...rwwr.",
        "..rwwr...rwwr.",
        "ttttttttttttwW",
        "..rwwr...rwwr.",
        "..rwwr...rwwr.",
        "...rr.....rr..",
    ],
    'QuickDash': [  # 번개
        ".....yyyy",
        "....yyyy.",
        "...yyyy..",
        "..yyyy...",
        ".yyyyyyy.",
        "....yyy..",
        "...yyy...",
        "..yyy....",
        ".yy......",
        "yY.......",
    ],
    'Critical': [  # 조준점 + 붉은 점
        ".....ww.....",
        "...wwwwww...",
        "..w..ww..w..",
        ".w...ww...w.",
        ".w..rrrr..w.",
        "wwwwrwwrwwww",
        "wwwwrwwrwwww",
        ".w..rrrr..w.",
        ".w...ww...w.",
        "..w..ww..w..",
        "...wwwwww...",
        ".....ww.....",
    ],
    'Lifesteal': [  # 핏방울 + 작은 하트 (흡혈)
        ".....rr.....",
        ".....rr.....",
        "....rrrr....",
        "...rrrrrr...",
        "..rwrrrrrr..",
        ".rwrrrrrrrR.",
        ".rwrrwwrwwR.",
        "rrrrwwwwwwRR",
        "rrrrwwwwwwRR",
        ".rrrrwwwwRR.",
        "..rrrrwwRR..",
        "...RRRRRR...",
    ],
}

# W = 화살촉 강조(흰색 계열)
P['W'] = (255, 255, 255)

HUD = {
    'icon_heart': UPGRADES['MaxHealth'][:2] + [
        "rrrrrrrrRR", "rrrrrrrrrR", "rrrrrrrrrR", ".rrrrrrrR.", "..rrrrrR..", "...rrrR...", "....rR....",
    ],
    'icon_coin': [
        "..yyyy..", ".yYYYYy.", "yYywwyYy", "yYywyyYy", "yYywyyYy", "yYyyyyYy", ".yYYYYy.", "..yyyy..",
    ],
    'icon_skull': [
        "..wwwwww..", ".wwwwwwww.", "wwwwwwwwww", "wkkwwwwkkw", "wkkwwwwkkw", "wwwwkkwwww", ".wwwwwwww.", "..wkwkwk..", "..wwwwww..",
    ],
    'icon_bag': [
        "...NNNN...", "..N....N..", "..N....N..", ".tttttttt.", "ttttyyttNt", "nnnnyynnnn", "ttttttttNt", "ttttttttNt", ".NNNNNNNN.",
    ],
    'icon_bolt': UPGRADES['QuickDash'],
    'icon_check': [
        "GGGGGGGGGG", "GGGGGGGGwG", "GGGGGGGwwG", "GGGGGGwwGG", "GwGGGwwGGG", "GwwGwwGGGG", "GGwwwGGGGG", "GGGwGGGGGG", "hhhhhhhhhh",
    ],
    'icon_lock': [
        "..llll..", ".l....l.", ".l....l.", "yyyyyyyy", "yYYkkYYy", "yYYkkYYy", "yYYYYYYy", "yyyyyyyy",
    ],
}



def depth_art(out):
    """입체감용: 발밑 그림자(픽셀 타원)와 화면 가장자리를 어둡게 하는 비네트."""
    sh = Image.new('RGBA', (16, 6), (0, 0, 0, 0))
    rows = ["...oooooooooo...", ".oooooooooooooo.", "oooooooooooooooo", "oooooooooooooooo", ".oooooooooooooo.", "...oooooooooo..."]
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == 'o':
                sh.putpixel((x, y), (0, 0, 0, 255))
    save(sh, out + '/World/shadow.png', 8)
    # 비네트: 가운데는 투명, 가장자리로 갈수록 어둡게 (160x90 을 4배 → 계단이 보이는 픽셀 느낌)
    w, h = 160, 90
    v = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    for y in range(h):
        for x in range(w):
            dx = (x + 0.5 - w / 2) / (w / 2)
            dy = (y + 0.5 - h / 2) / (h / 2)
            d = (dx * dx * 0.85 + dy * dy) ** 0.5
            a = max(0.0, min(1.0, (d - 0.62) / 0.6))
            v.putpixel((x, y), (8, 6, 14, int(a * a * 200)))
    save(v, out + '/UI/vignette.png', 4)

def icons(out):
    for name, rows in ITEMS.items():
        save(pixels(rows), out + f'/Items/{name}.png', 8)
    for name, rows in UPGRADES.items():
        save(badge(pixels(rows), name), out + f'/Upgrades/{name}.png', 4)
    for name, rows in HUD.items():
        save(pixels(rows), out + f'/UI/{name}.png', 4)


BADGE = {
    'Damage': 'r', 'FireRate': 'Y', 'MoveSpeed': 'B', 'MaxHealth': 'G',
    'Multishot': 'p', 'Pierce': 'R', 'QuickDash': 'c', 'Critical': 'o', 'Lifesteal': 'P',
}


def badge(icon, name):
    """업그레이드 아이콘: 32px 픽셀 액자 안에 2배로 넣는다."""
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    base = P[BADGE[name]]
    dark = tuple(int(c * 0.45) for c in base)
    dr.rectangle((2, 2, 29, 29), fill=OUT_LINE)
    dr.rectangle((3, 3, 28, 28), fill=base + (255,))
    dr.rectangle((5, 5, 26, 26), fill=dark + (255,))
    for x, y in ((2, 2), (29, 2), (2, 29), (29, 29)):
        im.putpixel((x, y), (0, 0, 0, 0))
    im.alpha_composite(icon.resize((22, 22), Image.NEAREST), (5, 5))
    return im


# ---------------- 월드 ----------------

def floor(tiles, seed, cols=24, rows=16):
    """16px 타일을 아레나 크기(24x16칸)만큼 깐다. 반복 무늬가 보이지 않도록 한 장으로 덮고,
    군데군데 다른 타일이 뭉쳐 있는 얼룩(patch)을 만들어 자연스럽게 한다."""
    import random, math
    rnd = random.Random(seed)
    im = Image.new('RGBA', (cols * 16, rows * 16))
    patches = [(rnd.uniform(0, cols), rnd.uniform(0, rows), rnd.uniform(1.5, 3.5)) for _ in range(7)]
    main, alt = tiles[0][0], tiles[1][0]
    for y in range(rows):
        for x in range(cols):
            blob = max(max(0.0, 1 - math.hypot(x - px, y - py) / r) for px, py, r in patches)
            tile = alt if rnd.random() < 0.12 + 0.7 * blob else main
            im.paste(tile, (x * 16, y * 16))
    return im


def world(out):
    d = out + '/World'
    # 밝은 풀밭은 캐릭터가 묻혀 보여서 어둡게 눌러 쓴다.
    grass = [(recolor(rpg(5, 0), val=0.62, sat=0.85), 10), (recolor(rpg(5, 1), val=0.62, sat=0.85), 4)]
    # 꽃·풀은 바닥에 박지 않고 맵 소품으로 무작위로 흩뿌린다.
    save(floor(grass, 1), d + '/floor_grass.png', 1)
    # 얼음: 회색 돌 바닥에 푸른 빛을 곱해 어둡게 (밝으면 얼음 몬스터가 묻힌다)
    ice = [(tint(rpg(7, 0), (120, 165, 210), 0.62), 10), (tint(rpg(7, 1), (120, 165, 210), 0.58), 4)]
    save(floor(ice, 2), d + '/floor_ice.png', 1)
    # 화염: 무늬가 적은 흙 타일을 검붉게
    lava_ground = [(recolor(rpg(6, 0), hue=0.03, sat=0.9, val=0.42), 10), (recolor(rpg(6, 1), hue=0.03, sat=0.9, val=0.4), 4)]
    save(floor(lava_ground, 3), d + '/floor_lava.png', 1)

    save(rpg(13, 9), d + '/rock.png', 8)                       # 초원: 둥근 나무 (bush)
    save(recolor(rpg(55, 21), hue=0.55, sat=1.4, val=1.15), d + '/ice_pillar.png', 8)
    save(recolor(rpg(54, 19), val=0.6, sat=0.5), d + '/rock_dark.png', 8)
    save(lava_pool(), d + '/lava_pool.png', 8)

    save(rpg(41, 11), d + '/coin.png', 4)
    heart = pixels(HUD['icon_heart'])
    save(heart, d + '/heart_orb.png', 4)

    for name in ('verdant', 'glacia', 'ignis'):
        src = Image.open(os.path.join(SRC, f'planet_{name}.png')).convert('RGBA')
        small = src.resize((64, 64), Image.LANCZOS)
        # 알파를 딱 끊어 픽셀 가장자리로
        small.putalpha(small.getchannel('A').point(lambda a: 255 if a > 110 else 0))
        save(small, d + f'/planet_{name}.png', 4)


def lava_pool():
    im = Image.new('RGBA', (32, 16), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    dr.ellipse((0, 0, 31, 15), fill=(70, 40, 34, 255))
    dr.ellipse((2, 2, 29, 13), fill=P['R'] + (255,))
    dr.ellipse((3, 3, 28, 12), fill=P['o'] + (255,))
    dr.ellipse((8, 5, 22, 10), fill=P['y'] + (255,))
    for x, y in ((6, 6), (24, 8), (14, 4), (19, 11)):
        im.putpixel((x, y), (255, 245, 200, 255))
    dr.rectangle((11, 7, 14, 8), fill=(120, 50, 30, 255))
    return outline(im)



# ---------------- 맵 소품 (행성마다 다른 나무·바위·장식) ----------------

def tall(col, top_row):
    """두 칸짜리(16x32) 큰 나무: 위 칸 + 아래 칸을 붙인다."""
    im = Image.new('RGBA', (16, 32), (0, 0, 0, 0))
    im.alpha_composite(rpg(col, top_row), (0, 0))
    im.alpha_composite(rpg(col, top_row + 1), (0, 16))
    return im


def pad(im, w=None, h=None):
    """외곽선을 두를 자리를 위해 투명 여백 1px 을 둘러 준다."""
    w = w or im.width + 2
    h = h or im.height + 2
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    out.alpha_composite(im, ((w - im.width) // 2, h - im.height - 1))
    return out


def snow_cap(im, depth=2):
    """맨 위 픽셀부터 depth 칸을 하얀 눈으로 덮는다."""
    out = im.copy()
    px = out.load()
    for x in range(out.width):
        n = 0
        for y in range(out.height):
            if px[x, y][3] and px[x, y][:3] != OUT_LINE[:3]:
                px[x, y] = (236, 244, 255, 255) if n == 0 else (200, 222, 245, 255)
                n += 1
                if n >= depth:
                    break
    return out


def glow_spots(im, color, count, seed):
    """바위 틈에서 빛나는 픽셀 (용암 바위)"""
    import random
    rnd = random.Random(seed)
    out = im.copy()
    px = out.load()
    spots = [(x, y) for y in range(out.height) for x in range(out.width) if px[x, y][3] and px[x, y][:3] != OUT_LINE[:3]]
    for x, y in rnd.sample(spots, min(count, len(spots))):
        px[x, y] = color + (255,)
    return out


def pixel_art(rows, palette):
    im = Image.new('RGBA', (max(len(r) for r in rows), len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != '.':
                im.putpixel((x, y), palette[ch] + (255,))
    return im


def lava_blob(w, h, seed):
    """여러 모양의 용암 웅덩이: 타원 몇 개를 겹쳐 울퉁불퉁하게"""
    import random
    rnd = random.Random(seed)
    mask = Image.new('L', (w, h), 0)
    dr = ImageDraw.Draw(mask)
    dr.ellipse((1, 1, w - 2, h - 2), fill=255)
    for _ in range(3):
        cx, cy = rnd.randint(w // 4, w * 3 // 4), rnd.randint(h // 4, h * 3 // 4)
        rx, ry = rnd.randint(w // 6, w // 3), rnd.randint(h // 5, h // 3)
        dr.ellipse((max(0, cx - rx), max(0, cy - ry), min(w - 1, cx + rx), min(h - 1, cy + ry)), fill=255)
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    px, mk = im.load(), mask.load()
    for y in range(h):
        for x in range(w):
            if not mk[x, y]:
                continue
            # 가장자리에서 얼마나 안쪽인지 (가까운 바깥 픽셀까지 거리)
            d = 99
            for r in range(1, 5):
                if any(not (0 <= x + dx < w and 0 <= y + dy < h) or not mk[x + dx, y + dy]
                       for dx, dy in ((r, 0), (-r, 0), (0, r), (0, -r))):
                    d = r
                    break
            px[x, y] = ((70, 40, 34) if d == 1 else P['R'] if d == 2 else P['o'] if d <= 3 else P['y']) + (255,)
    for _ in range(w * h // 60):
        x, y = rnd.randrange(w), rnd.randrange(h)
        if px[x, y][:3] in (P['o'], P['y']):
            px[x, y] = (255, 245, 200, 255)
    return outline(im)


def props(out):
    d = out + '/Props'
    # ----- 초원: 큰 나무·소나무·바위·그루터기 / 덤불·꽃·버섯·풀 -----
    save(outline(pad(tall(13, 10))), d + '/meadow_tree.png', 8)
    save(outline(pad(tall(15, 10))), d + '/meadow_tree_dark.png', 8)
    save(outline(pad(tall(16, 10))), d + '/meadow_pine.png', 8)
    save(outline(pad(tall(14, 10))), d + '/meadow_tree_autumn.png', 8)
    save(outline(pad(rpg(56, 22))), d + '/meadow_rock.png', 8)
    save(outline(pad(rpg(54, 20))), d + '/meadow_rock_brown.png', 8)
    save(outline(pad(rpg(53, 19))), d + '/meadow_stump.png', 8)
    for i, (c, r) in enumerate(((19, 9), (21, 9), (24, 9), (24, 10), (25, 9), (26, 11), (25, 10), (25, 11))):
        save(pad(rpg(c, r)), d + f'/meadow_bush{i}.png', 8)
    for i, c in enumerate((28, 29, 30, 31)):
        save(pad(rpg(c, 9)), d + f'/meadow_flower{i}.png', 8)
    save(pad(rpg(22, 10)), d + '/meadow_sprout0.png', 8)
    save(pad(rpg(22, 11)), d + '/meadow_sprout1.png', 8)
    save(pad(rpg(48, 4)), d + '/meadow_mushroom.png', 8)
    save(pad(rpg(44, 24)), d + '/meadow_leaves.png', 8)

    # ----- 빙하: 눈 덮인 소나무·얼음 바위·얼어붙은 나무·얼음 결정 / 눈 더미·작은 결정 -----
    icy = lambda im: tint(im, (150, 200, 240), 0.95)
    save(outline(snow_cap(recolor(pad(tall(18, 10)), hue=0.5, sat=0.55, val=0.8), 3)), d + '/ice_pine.png', 8)
    save(outline(snow_cap(recolor(pad(tall(16, 10)), hue=0.48, sat=0.45, val=0.75), 3)), d + '/ice_pine_light.png', 8)
    save(outline(snow_cap(icy(pad(rpg(55, 21))), 2)), d + '/ice_rock.png', 8)
    save(outline(snow_cap(icy(pad(rpg(56, 21))), 2)), d + '/ice_rock_small.png', 8)
    save(outline(snow_cap(tint(pad(rpg(27, 10)), (170, 200, 230), 0.9), 1)), d + '/ice_deadtree.png', 8)
    crystal_pal = {'w': (236, 250, 255), 'c': (143, 211, 255), 'B': (77, 155, 230), 'D': (52, 84, 170)}
    crystal = pixel_art([
        "......w.......",
        ".....wc.......",
        ".....wcB...w..",
        "..w..wcB..wc..",
        "..wc.wcBD.wcB.",
        ".wcB.wcBD.wcB.",
        ".wcBDwcBDwcBD.",
        ".wcBDwcBDwcBD.",
        "..cBDwcBDwcB..",
        "..cBD.cBD.cB..",
    ], crystal_pal)
    save(outline(pad(crystal, 16, 16)), d + '/ice_crystal.png', 8)
    small_crystal = pixel_art(["..w...", ".wc.w.", ".wcBc.", "wcBDcB", ".cBDB."], crystal_pal)
    save(outline(pad(small_crystal, 10, 8)), d + '/ice_shards.png', 8)
    snow_pal = {'w': (236, 244, 255), 'l': (200, 222, 245), 'g': (160, 190, 225)}
    save(pad(pixel_art(["...wwww...", ".wwwwwwww.", "wwwwwwllww", "llwwllllgl", ".gglllggg."], snow_pal), 12, 8), d + '/ice_snowpile.png', 8)
    save(pad(pixel_art([".ww..", "wwlw.", "lllgw"], snow_pal), 7, 5), d + '/ice_snowlump.png', 8)
    save(pad(snow_cap(recolor(rpg(21, 9), hue=0.5, sat=0.4, val=0.8), 2)), d + '/ice_bush.png', 8)
    save(pad(tint(rpg(27, 9), (170, 200, 230), 0.9)), d + '/ice_twig.png', 8)

    # ----- 화염: 검은 바위·용암 바위·불탄 나무·흑요석 / 뼈·재·갈라진 틈·불씨 돌 -----
    charcoal = lambda im: recolor(im, val=0.45, sat=0.35)
    save(outline(pad(charcoal(rpg(54, 19)))), d + '/fire_rock.png', 8)
    save(outline(glow_spots(pad(charcoal(rpg(55, 21))), P['o'], 5, 1)), d + '/fire_rock_glow.png', 8)
    save(outline(glow_spots(pad(charcoal(rpg(56, 21))), P['y'], 3, 2)), d + '/fire_rock_small.png', 8)
    save(outline(pad(recolor(rpg(27, 10), val=0.4, sat=0.4))), d + '/fire_deadtree.png', 8)
    save(outline(pad(recolor(rpg(27, 11), val=0.4, sat=0.4))), d + '/fire_deadtree2.png', 8)
    obsidian_pal = {'k': (40, 26, 44), 'p': (80, 50, 90), 'P': (120, 70, 130), 'o': P['o'], 'y': P['y']}
    obsidian = pixel_art([
        ".....P........",
        ".....pP.......",
        "....kpP...P...",
        "....kpP..pP...",
        ".P..kppP.pP...",
        ".pP.kpoP.kpP..",
        "kpP.kpoP.kpP..",
        "kppkkpypPkpoP.",
        "kpokkpypPkpyP.",
        ".kkkkkkkkkkk..",
    ], obsidian_pal)
    save(outline(pad(obsidian, 16, 16)), d + '/fire_obsidian.png', 8)
    bone_pal = {'w': (232, 224, 200), 'l': (180, 168, 140), 'k': (63, 38, 49)}
    save(pad(pixel_art([".ww......ww.", "wwlwwwwwwlww", ".ll......ll."], bone_pal), 14, 6), d + '/fire_bone.png', 8)
    save(pad(pixel_art([".wwww.", "wwwwww", "wkwwkw", "wwlwww", ".wlwl."], bone_pal), 8, 7), d + '/fire_skull.png', 8)
    crack_pal = {'R': P['R'], 'o': P['o'], 'y': P['y']}
    save(pad(pixel_art([
        "R..........R",
        ".Ro.......R.",
        "..Rooo...R..",
        ".....RyoR...",
        "....R..RoR..",
        "...R.....RR.",
    ], crack_pal), 14, 8), d + '/fire_crack.png', 8)
    save(pad(pixel_art(["..R...", ".RoR..", "R..oR.", "....yR"], crack_pal), 8, 6), d + '/fire_crack_small.png', 8)
    ash_pal = {'a': (70, 62, 66), 'b': (96, 86, 88), 'o': P['o']}
    save(pad(pixel_art(["..bbb...", ".abbbba.", "aababoba", ".aaaaaa."], ash_pal), 10, 6), d + '/fire_ash.png', 8)
    save(pad(recolor(rpg(53, 19), val=0.35, sat=0.3)), d + '/fire_stump.png', 8)
    for i, (w, h) in enumerate(((32, 16), (24, 14), (40, 20))):
        save(lava_blob(w, h, 10 + i), d + f'/fire_lava{i}.png', 8)

# ---------------- UI ----------------

def ui(out):
    d = out + '/UI'
    u = os.path.join(SRC, 'ui')
    # 9-slice: 원본 48px (테두리 16px). 2배로 키워 쓴다 → Unity 에서 border 32
    for src, dst in (('space.png', 'ui_panel'), ('space_inlay.png', 'ui_cell'), ('grey.png', 'ui_frame')):
        save(Image.open(os.path.join(u, src)).convert('RGBA'), d + f'/{dst}.png', 2)
    for color in ('blue', 'green', 'yellow', 'red', 'grey'):
        save(Image.open(os.path.join(u, f'btn_{color}.png')).convert('RGBA'), d + f'/btn_{color}.png', 2)
        save(Image.open(os.path.join(u, f'btn_{color}_pressed.png')).convert('RGBA'), d + f'/btn_{color}_pressed.png', 2)
    # 예전 이름(ui_button)도 파란 버튼으로 남긴다.
    save(Image.open(os.path.join(u, 'btn_blue.png')).convert('RGBA'), d + '/ui_button.png', 2)
    space(d)


def space(d):
    """타이틀 배경: 320x180 픽셀 별밭을 4배로"""
    import random
    rnd = random.Random(7)
    w, h = 320, 180
    # 성운: 80x45 저해상도에서 색 단계를 3단으로 끊어 그린 뒤 4배로 키운다 (픽셀 구름)
    import math
    neb = Image.new('RGBA', (80, 45), (14, 12, 28, 255))
    npx = neb.load()
    blobs = ((20, 15, 22, (40, 24, 66)), (60, 32, 24, (22, 32, 68)), (44, 8, 14, (48, 22, 52)), (8, 38, 12, (22, 28, 58)))
    for y in range(45):
        for x in range(80):
            best = 0.0
            col = None
            for cx, cy, r, c in blobs:
                wob = math.sin(x * 0.45 + y * 0.3) * 0.18 + math.sin(y * 0.6 - x * 0.2) * 0.12
                v = 1 - math.hypot((x - cx) / r, (y - cy) / (r * 0.7)) + wob
                if v > best:
                    best, col = v, c
            if col and best > 0:
                step = 0.45 if best < 0.3 else 0.75 if best < 0.6 else 1.0
                base = (14, 12, 28)
                npx[x, y] = tuple(int(base[i] + (col[i] - base[i]) * step) for i in range(3)) + (255,)
    im = neb.resize((w, h), Image.NEAREST)
    px = im.load()
    for _ in range(260):
        x, y = rnd.randrange(w), rnd.randrange(h)
        px[x, y] = rnd.choice([(255, 255, 255), (200, 220, 255), (255, 240, 200), (150, 160, 200)]) + (255,)
    for _ in range(14):  # 반짝이는 큰 별 (+ 모양)
        x, y = rnd.randrange(2, w - 2), rnd.randrange(2, h - 2)
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            px[x + dx, y + dy] = (255, 255, 255, 255) if (dx, dy) == (0, 0) else (170, 190, 255, 255)
    save(im, d + '/bg_space.png', 4)


def preview(root, path):
    import glob
    files = sorted(glob.glob(root + '/*/*.png'))
    files = [f for f in files if 'Props' not in f]
    files = [f for f in files if 'bg_space' not in f and 'floor_' not in f]
    cell = 96
    cols = 12
    rows = (len(files) + cols - 1) // cols
    sheet = Image.new('RGBA', (cols * cell, rows * cell), (34, 32, 52, 255))
    for i, f in enumerate(files):
        im = Image.open(f).convert('RGBA')
        im.thumbnail((cell - 12, cell - 12), Image.NEAREST)
        sheet.alpha_composite(im, ((i % cols) * cell + (cell - im.width) // 2, (i // cols) * cell + (cell - im.height) // 2))
    sheet.save(path)


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', '..', 'Assets', 'ArenaSurvival', 'Art', 'Generated')
    characters(out)
    icons(out)
    depth_art(out)
    world(out)
    props(out)
    ui(out)
    preview(out, os.path.join(HERE, 'preview_pixel.png'))
    print('done')


if __name__ == '__main__':
    main()

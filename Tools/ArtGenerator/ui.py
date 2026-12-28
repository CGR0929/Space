"""버튼·패널·로고·슬라이더·설명서·난이도 카드·배경"""
import os
import random
from pixart import *
import font
import ships
import items
from noise import Noise, step
from space import *

HERE = os.path.dirname(os.path.abspath(__file__))


def hangul():
    d, k = {}, None
    for l in open(HERE + '/hangul.txt', encoding='utf-8').read().split('\n'):
        if l.startswith('@'):
            k = l[1:]
            d[k] = []
        elif l and k:
            d[k].append(l)
    return d


KO = hangul()


def ko(cv, key, cx, y, color, shadow=None, bold=False):
    rows = KO[key]
    w = len(rows[0]) + (1 if bold else 0)
    x0 = int(round(cx - w / 2))
    for pas in (0, 1):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch != '#':
                    continue
                for b in range(2 if bold else 1):
                    if pas == 0 and shadow:
                        cv.set(x0 + i + b + 1, y + j + 1, shadow)
                    elif pas == 1:
                        cv.set(x0 + i + b, y + j, color)
    return w


# ───── 버튼 틀 ─────
THEME = {
    'orange': dict(line=hx('ffa51e'), line2=hx('8c4a08'), rim=hx('0a3040'), mid=hx('041420'), deep=hx('02060c'), dot=hx('ff4a1e'), text=font.FLAME),
    'ice': dict(line=hx('4fd8f4'), line2=hx('0e5a84'), rim=hx('0a3050'), mid=hx('041626'), deep=hx('020810'), dot=hx('4fd8f4'), text=font.ICE),
    'crimson': dict(line=hx('ff4a3c'), line2=hx('7e1018'), rim=hx('3a0a14'), mid=hx('1c050a'), deep=hx('0a0204'), dot=hx('ff8a5a'), text=font.CRIMSON),
}


def octagon_inside(x, y, w, h, c, inset=0):
    """모서리를 비스듬히 깎은 사각형 안쪽인지"""
    x0, y0, x1, y1 = inset, inset, w - 1 - inset, h - 1 - inset
    if x < x0 or y < y0 or x > x1 or y > y1:
        return False
    k = c - inset * .42
    return (x - x0) + (y - y0) >= k and (x1 - x) + (y - y0) >= k and (x - x0) + (y1 - y) >= k and (x1 - x) + (y1 - y) >= k


def frame(cv, w, h, cut, th, x0=0, y0=0, thick=2, seed=0, rim=4):
    for y in range(h):
        for x in range(w):
            if not octagon_inside(x, y, w, h, cut):
                continue
            if not octagon_inside(x, y, w, h, cut, 1):
                c = th['line']
            elif not octagon_inside(x, y, w, h, cut, thick):
                c = th['line2']
            else:
                e = next((i for i in range(1, rim + 1) if not octagon_inside(x, y, w, h, cut, thick + i)), rim + 1)
                if e <= rim:
                    c = mix(th['rim'], th['mid'], (e - 1) / rim)
                else:
                    v = abs((y + .5) / h - .5) * 2
                    c = mix(th['deep'], th['mid'], v ** 2 * .8)
            cv.set(x0 + x, y0 + y, c)
    # 위쪽 테두리의 빛나는 부분
    for x in range(int(w * .2), int(w * .5)):
        cv.set(x0 + x, y0, mix(th['line'], (255, 255, 255, 255), .45))


def button(text, w=132, h=32, theme='orange', size=2, seed=1):
    cv = Canvas(w, h)
    th = THEME[theme]
    frame(cv, w, h, 9, th)
    r = random.Random(sum(map(ord, text)) + seed)
    for _ in range(7):
        x, y = r.randrange(10, w - 10), r.choice((r.randrange(4, 7), r.randrange(h - 8, h - 5)))
        cv.set(x, y, mix(th['dot'], th['deep'], r.uniform(0, .5)))
    font.draw(cv, text, w / 2, (h - 9 * size) // 2, size=size, style=th['text'], glow_r=4, glow_a=.6)
    return cv


def option(text):
    """해상도 목록의 한 줄"""
    cv = Canvas(90, 18)
    frame(cv, 90, 18, 5, THEME['orange'], thick=1, rim=2)
    font.draw(cv, text, 45, 5, glow_r=2, glow_a=.45)
    return cv


def option_back():
    """해상도 목록 뒤 판"""
    cv = Canvas(142, 70)
    frame(cv, 142, 70, 8, THEME['orange'], rim=4)
    return cv


def slider_back():
    w, h = 212, 14
    cv = Canvas(w, h)
    for y in range(h):
        for x in range(w):
            if not octagon_inside(x, y, w, h, 4):
                continue
            if not octagon_inside(x, y, w, h, 4, 1):
                c = hx('a8500c')
            elif not octagon_inside(x, y, w, h, 4, 2):
                c = hx('3a1404')
            else:
                c = hx('160804') if (x - 2) % 6 < 5 and 3 < y < h - 4 else hx('0a0402')
            cv.set(x, y, c)
    return cv


def slider_fill():
    w, h = 212, 14
    cv = Canvas(w, h)
    col = ramp('ffe08a', 'ffb42a', 'ff941a', 'ff7a12', 'f05c0c', 'c8420a')
    for x in range(4, w - 4):
        if (x - 2) % 6 >= 5:
            continue
        for y in range(3, h - 3):
            cv.set(x, y, col[min(5, int((y - 3) / (h - 6) * 6))])
    return cv


def slider_ball():
    n = 24
    cv = Canvas(n, n)
    c = n / 2
    rm = ramp('5a1404', '9c2c08', 'd8500c', 'ff7a14', 'ffb03a', 'ffe49a')
    for y in range(n):
        for x in range(n):
            dx, dy = (x + .5 - c) / 10, (y + .5 - c) / 10
            q = dx * dx + dy * dy
            if q <= 1:
                l = max(0, dx * -.5 + dy * -.6 + math.sqrt(1 - q) * .62)
                cv.set(x, y, rm[min(5, int(l * 6.2))])
    cv.outline(hx('2a0a02'))
    return cv


# ───── 로고 ─────
def logo(s=6):
    """s = 글자 한 칸의 크기 (메뉴 6, 게임 화면 옆 패널 5)"""
    text = 'SPACE'
    w = font.width(text, s, 1)
    W, H = w + 16, 9 * s + 22
    cv = Canvas(W, H)
    m = font.cells(text, s, 1)
    # 바깥 모서리를 깎아 단단한 금속 글자처럼
    for _ in range(2):
        cut = {p for p in m if sum((p[0] + dx, p[1] + dy) not in m for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) >= 2}
        m = m - cut
    ox, oy = 8, 7
    h = 9 * s
    # 빛
    ring = {}
    for (x, y) in m:
        if any((x + a, y + b) not in m for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            for dx in range(-6, 7):
                for dy in range(-6, 7):
                    d = math.hypot(dx, dy)
                    if d <= 6:
                        ring[(x + dx, y + dy)] = max(ring.get((x + dx, y + dy), 0), 1 - d / 7)
    for (x, y), v in ring.items():
        cv.add(ox + x, oy + y + 2, hx('ff3a00'), v * v * .5)
    # 아래로 두께
    for d in range(6, 0, -1):
        c = hx('5a0a06') if d > 4 else hx('8c140a') if d > 1 else hx('b8200c')
        for (x, y) in m:
            cv.set(ox + x, oy + y + d, c)
    grad = ramp('fff2b0', 'ffdc62', 'ffc234', 'ffa81e', 'ff8e14', 'ff760e', 'fb5a0a', 'f0420a', 'dc2c0c', 'c41c10')
    for (x, y) in m:
        k = y / (h - 1)
        c = grad[min(9, int(k * 10))]
        if (x, y - 1) not in m or (x - 1, y) not in m:
            c = hx('fffbe0')
        elif (x, y - 2) not in m or (x - 2, y) not in m:
            c = mix(c, hx('fff2b0'), .55)
        elif (x, y + 1) not in m or (x + 1, y) not in m:
            c = hx('9c1408')
        elif (x, y + 2) not in m or (x + 2, y) not in m:
            c = mix(c, hx('9c1408'), .45)
        elif 4 * s <= y <= 4 * s + 1:
            c = mix(c, hx('fff2b0'), .5)
        cv.set(ox + x, oy + y, c)
    sparkle(cv, ox + w - 5, oy + 3, 7, STAR_WARM)
    return cv


# ───── 전체 화면 패널 (640×360, 버튼과 같은 도트 크기) ─────
PW, PH = 640, 360


def panel(title, seed, style=font.FLAME, size=5, ty=72, rmp=WINE, warm=.8, meteors=3, star=(500, 38)):
    cv = Canvas(PW, PH)
    nebula(cv, rmp, seed, 240, -.04, diag=.42, contrast=1.7)
    stars(cv, seed + 3, 330, 26, 0, warm=warm)
    r = random.Random(seed + 5)
    for _ in range(meteors):
        meteor(cv, r.randrange(40, 500), r.randrange(130, 330), r.randrange(28, 52))
    sparkle(cv, star[0], star[1], 15, STAR_WARM)
    sparkle(cv, 50, 226, 7, STAR_WARM if warm > .5 else STAR_COOL)
    if title:
        font.draw(cv, title, PW / 2, ty, size=size, style=style, glow_r=9, glow_a=.7, grid=True)
    return cv


def setting_panel():
    """설정: 원본에는 슬라이더 이름이 없어 글자를 추가 (BGM, 효과음, 음성, 화면 흔들림)"""
    cv = panel('SETTING', 201, ty=30)
    for i, t in enumerate(SETTING_ROWS):
        font.draw(cv, t, 0, SETTING_TOP + SETTING_STEP * i, size=2, left=145, glow_r=4)
    return cv


# 설정 줄의 위치 (도트). 슬라이더는 글자 아래 29도트에 놓임 (씬에서 같은 값을 씀)
SETTING_ROWS = ('BGM', 'SFX', 'VOICE', 'SHAKE')
SETTING_TOP, SETTING_STEP = 94, 49


def round_text(text, size, style=font.FLAME):
    """플레이 화면 위에 바로 뜨는 ROUND 글자 (배경 투명)"""
    g = 7
    w = font.width(text, size, 1) + g * 2 + 2
    cv = Canvas(w + w % 2, 9 * size + g * 2 + 2)
    font.draw(cv, text, cv.w / 2, g + 1, size=size, style=style, glow_r=g, glow_a=.75, grid=True)
    return cv


def band_fade():
    """양끝으로 갈수록 투명해지는 가로 띠 (ROUND 글자 뒤 띠와 선, 흰색이라 색을 입혀 씀)"""
    cv = Canvas(128, 2)
    for x in range(cv.w):
        a = 1 - abs(x + .5 - cv.w / 2) / (cv.w / 2)
        for y in range(cv.h):
            cv.set(x, y, (255, 255, 255, int(255 * min(1, a * 1.8))))
    return cv


def menu_back():
    cv = Canvas(PW, PH)
    nebula(cv, NAVY, 11, 200, .02, contrast=2.3)
    n = Noise(31, PW, PH, 120, 5)
    cols = (hx('1a1650'), hx('2a2170'), hx('3c2f8c'), hx('2f58b0'))
    for y in range(PH):      # 보랏빛·푸른 성운 띠
        for x in range(PW):
            d = (x / PW * .9 + y / PH * .75 - 1.0)
            v = math.exp(-((d + .32) / .16) ** 2) * n.at(x, y) + .7 * math.exp(-((d - .42) / .14) ** 2) * n.at(x + 180, y + 80)
            k = step(min(.99, v * 1.15), 5, x, y, .9)
            if k:
                cv.blend(x, y, cols[k - 1], .30 + .1 * k)
    stars(cv, 4, 620, 50, 0, warm=.5)
    galaxy(cv, 320, 154, 150, strength=1.12)
    planet(cv, 92, 68, 38, ramp('4a1a06', '8c3a0a', 'c8640e', 'f08c1c', 'ffb43c', 'ffdc84'), 3, bands=1, glow_c=hx('6a2a08'))
    planet(cv, 84, 266, 24, ramp('3a0c06', '7a1c0a', 'b8380c', 'ea5c12', 'ff9430', 'ffd07a'), 8, glow_c=hx('5a1a08'))
    planet(cv, 536, 236, 40, ramp('04142c', '0a2c58', '104c8c', '1a78bc', '3cace0', 'a4e4fa'), 5, bands=1, glow_c=hx('0a3a70'),
           ring=(((50, 56), (59, 68), (70, 72)), .42, (hx('2a6ea0'), hx('5cb4dc'), hx('3a86b4'))))
    for x, y, r, p in ((192, 32, 10, STAR_WARM), (456, 24, 12, STAR_COOL), (500, 92, 10, STAR_WARM), (600, 116, 7, STAR_COOL),
                       (144, 176, 7, STAR_COOL), (444, 320, 9, STAR_WARM), (216, 336, 7, STAR_COOL), (30, 160, 6, STAR_WARM)):
        sparkle(cv, x, y, r, p)
    return cv


def difficulty_panel():
    """난이도 선택 배경"""
    return panel('DIFFICULTY', 233, size=4, ty=26, meteors=2, star=(566, 44))


# 라운드별 스크롤 배경의 색: 바탕, 성운 띠, 별빛(따뜻한 색 비율)
SKIES = {
    1: dict(base=('02030b', '03040e', '050714', '070a1c', '0a0f28', '0f1636'), cloud=('140f34', '1b1548', '241a58', '2c2266'), warm=.5),
    2: dict(base=('010808', '020c0d', '041214', '06191c', '092327', '0d2f33'), cloud=('06282c', '0a3a3c', '0e4a48', '145c54'), warm=.25),
    3: dict(base=('090305', '0d0408', '14060b', '1d0910', '290d16', '38121c'), cloud=('34101e', '481626', '5c1e2a', '70302a'), warm=.8),
    4: dict(base=('050102', '080204', '0e0306', '160408', '20060a', '2e080c'), cloud=('2a060a', '3c080c', '520c0e', '6a1610'), warm=.95),
}


def scroll_map(w=1328, h=440, seed=77, features=True, sky=1):
    """게임 중 스크롤 배경 (가로축이 화면 세로로 흐름, 네 방향 모두 이어짐). sky = 라운드 번호(4는 보스)"""
    th = SKIES[sky]
    cv = Canvas(w, h)
    nebula(cv, ramp(*th['base']), seed, 210, -.02, contrast=1.9)
    if features:
        n = Noise(seed + 50, w, h, 160, 4)
        cloud = [hx(c) for c in th['cloud']]
        amount = 4.2 if sky == 4 else 3.2
        for y in range(h):
            for x in range(w):
                v = max(0, n.at(x, y) - .56) * amount
                k = step(min(.99, v), 5, x, y, .9)
                if k:
                    cv.blend(x, y, cloud[k - 1], .55)
    stars(cv, seed + 1, 1500 if sky < 4 else 1000, 90, 0, warm=th['warm'], wrap=True, bright=.75)
    stars(cv, seed + 2, 0, 0, 16 if features else 12, big=(4, 8), warm=th['warm'], wrap=True)
    if features:
        FEATURES[sky](cv)
    return cv


def _sky1(cv):
    """1라운드: 보랏빛 성운 + 은하 + 푸른 행성"""
    g = Canvas(170, 170)
    galaxy(g, 85, 85, 78, tilt=1.15, squash=.42, seed=9, strength=.62)
    cv.paste(g, 250, 40, .55)
    q = Canvas(90, 90)
    planet(q, 45, 45, 26, ramp('030a18', '06142c', '0a2244', '10345e', '1a4c7c'), 12, bands=1)
    cv.paste(q, 860, 300, .8)
    q = Canvas(60, 60)
    planet(q, 30, 30, 13, ramp('140604', '2a0e06', '44180a', '64280e', '823c16'), 15)
    cv.paste(q, 1130, 90, .85)


def _sky2(cv):
    """2라운드: 청록 성운 + 고리 두른 큰 행성 + 얼음 달"""
    q = Canvas(300, 300)
    planet(q, 150, 150, 66, ramp('02100f', '041e1c', '08322e', '0e4a42', '166458', '248070'), 21, bands=1,
           ring=(((84, 92), (96, 108), (112, 116)), 1.2, (hx('0e3c38'), hx('1a5a50'), hx('124640'))))
    cv.paste(q, 330, 100, .85)
    q = Canvas(80, 80)
    planet(q, 40, 40, 20, ramp('0a1418', '14262c', '223c44', '34565e', '4c747a'), 24)
    cv.paste(q, 900, 60, .8)
    q = Canvas(50, 50)
    planet(q, 25, 25, 10, ramp('1a1206', '32240a', '4e3a10', '6c521a'), 27)
    cv.paste(q, 1120, 330, .85)


def _sky3(cv):
    """3라운드: 붉은 성운 + 용암 행성 + 소행성 지대"""
    q = Canvas(260, 260)
    planet(q, 130, 130, 60, ramp('120305', '260608', '46100a', '70200c', '9c3a10', 'c05a18'), 33, glow_c=hx('5a1408'))
    cv.paste(q, 820, 150, .8)
    r = random.Random(5)
    rocks = ramp('0c0608', '1a0e10', '2c181a', '422626', '5c3834')
    for i in range(46):         # 비스듬한 띠를 따라 흩어진 돌
        t = r.random()
        x = 80 + t * 560 + r.uniform(-30, 30)
        y = 90 + t * 240 + r.gauss(0, 46)
        s = r.choice((3, 3, 4, 5, 6, 8)) if i > 4 else r.uniform(13, 21)
        rock(cv, x, max(24, min(cv.h - 24, y)), s, rocks, 100 + i, .9)


def _sky4(cv):
    """보스: 검붉은 폭풍 + 죽어 가는 붉은 별 + 부서진 잔해"""
    glow(cv, 430, 210, 230, hx('5a0c06'), .55, 1.8, steps=9)
    q = Canvas(220, 220)
    planet(q, 110, 110, 74, ramp('1c0202', '3a0604', '5e0c06', '86180a', 'a82c0e'), 41, light=(-.2, -.2), glow_c=hx('5a0a04'))
    cv.paste(q, 320, 100, .62)
    r = random.Random(8)
    rocks = ramp('080304', '140809', '240e0e', '381614', '50221a')
    for i in range(38):
        s = r.choice((3, 4, 4, 5, 7)) if i > 5 else r.uniform(12, 20)
        rock(cv, r.uniform(720, 1290), r.uniform(26, cv.h - 26), s, rocks, 200 + i, .9)


FEATURES = {1: _sky1, 2: _sky2, 3: _sky3, 4: _sky4}


# ───── 설명서 ─────
def key(cv, x, y, w, h, label):
    for yy in range(h):
        for xx in range(w):
            if (xx in (0, w - 1)) and (yy in (0, h - 1)):
                continue
            e = xx in (0, w - 1) or yy in (0, h - 1)
            c = hx('ffa51e') if e else hx('6a2c08') if yy >= h - 4 else mix(hx('2c1208'), hx('160804'), yy / h)
            cv.set(x + xx, y + yy, c)
    if label in 'UDLR' and len(label) == 1 and label != 'D' or label in ('<', '>', '^', 'v'):
        cx, cy = x + w // 2, y + h // 2 - 2
        for i in range(5):
            for j in range(-i, i + 1):
                dx, dy = {'^': (j, i - 2), 'v': (j, 2 - i), '<': (i - 2, j), '>': (2 - i, j)}[label]
                cv.set(cx + dx, cy + dy, font.FLAME[0][1 + (i // 2)])
    else:
        font.draw(cv, label, x + w / 2, y + (h - 3 - 9) // 2, glow_r=2, glow_a=.4)


def manual():
    """위: 조작 (이동·필살기·일시정지), 아래: 아이템 (총 강화·필살기·목숨)"""
    H = 214
    cv = Canvas(440, H)
    th = THEME['orange']
    box = dict(th, rim=hx('1c0a06'), mid=hx('100504'), deep=hx('080202'))
    cols = ((74, 'MOVE'), (220, 'POWER'), (366, 'PAUSE'))
    for cx, t in cols:
        frame(cv, 138, 134, 9, box, x0=cx - 69, rim=5)
        font.draw(cv, t, cx, 11, size=2, glow_r=4, glow_a=.55)
        for x in range(cx - 48, cx + 49):
            cv.blend(x, 35, th['line'], 1 - abs(x - cx) / 50)
    # 이동: WASD + 방향키
    for lab, dx, dy in (('W', 0, 0), ('A', -20, 20), ('S', 0, 20), ('D', 20, 20)):
        key(cv, 74 - 30 + dx - 10, 46 + dy, 19, 19, lab)
    for lab, dx, dy in (('^', 0, 0), ('<', -20, 20), ('v', 0, 20), ('>', 20, 20)):
        key(cv, 74 + 31 + dx - 9, 46 + dy, 19, 19, lab)
    key(cv, 74 - 58, 89, 50, 17, 'SHIFT')
    font.draw(cv, 'SLOW', 74 + 27, 92, glow_r=2, glow_a=.4)
    font.draw(cv, 'PAD L-STICK / LB', 74, 114, style=font.ICE, glow_r=2, glow_a=.35)
    # 필살기 (번개 아이콘은 Power 오브젝트가 위에 놓임)
    key(cv, 220 - 48, 84, 96, 19, 'SPACE')
    font.draw(cv, 'PAD A', 220, 112, style=font.ICE, glow_r=2, glow_a=.35)
    # 일시정지
    key(cv, 366 - 22, 58, 44, 24, 'ESC')
    font.draw(cv, 'PAD START', 366, 112, style=font.ICE, glow_r=2, glow_a=.35)
    # 아이템 줄
    frame(cv, 430, 66, 9, box, x0=5, y0=H - 66, rim=5)
    for cx, icon, t in ((80, items.capsule(), 'GUN UP'), (220, items.lightning(), 'LASER'), (360, items.heart_item(), 'LIFE +1')):
        cv.paste(icon, cx - icon.w // 2, H - 66 + 24 - icon.h // 2)
        font.draw(cv, t, cx, H - 19, glow_r=3, glow_a=.45)
    return cv


# ───── 난이도 카드 ─────
def card(level):
    name, theme, hearts, ship, sc, desc = (
        ('EASY', 'ice', 4, 'fighter', 1.0, ('easy1', 'easy2')),
        ('NORMAL', 'orange', 3, 'bomber', 1.0, ('normal1', 'normal2')),
        ('HARD', 'crimson', 2, 'boss', .40, ('hard1', 'hard2')))[level]
    w, h = 172, 204
    th = THEME[theme]
    cv = Canvas(w, h)
    frame(cv, w, h, 14, th, rim=7)
    r = random.Random(40 + level)
    for _ in range(46):
        x, y = r.randrange(8, w - 8), r.randrange(8, 112)
        cv.blend(x, y, r.choice(STAR_COOL if level == 0 else STAR_WARM), r.uniform(.2, .8))
    glow(cv, w / 2, 62, 58, th['line'], .42, 1.7, steps=8)
    s = Canvas(120, 120)
    ships.FUNCS[ship](Pen(s, 60, 62, sc))
    s.outline()
    s = s.rot_cw().rot_cw()          # 적은 아래를 향함
    cv.paste(s, w // 2 - 60, 2)
    for x in range(16, w - 16):
        a = 1 - abs(x - w / 2) / (w / 2 - 14)
        cv.blend(x, 117, th['line'], min(1, a * 1.6))
    font.draw(cv, name, w / 2, 126, size=2, style=th['text'], glow_r=5, glow_a=.7)
    life = items.heart(15)           # 시작 목숨 수
    for i in range(hearts):
        cv.paste(life, int(w / 2 - (hearts * 19 - 2) / 2 + i * 19), 149)
    ko(cv, desc[0], w / 2, 169, hx('f4f6ff'))
    ko(cv, desc[1], w / 2, 184, mix(th['line'], (255, 255, 255, 255), .25))
    return cv


# ───── 무기 카드 ─────
# 이름: (테마, 총알 배치 [(x, y, 각도)], 공격력·연사·범위 칸 수(5칸))
WEAPONS = {
    'VULCAN': ('orange', [(dx, y, 0) for y in (24, 52) for dx in (-9, 0, 9)], (3, 3, 2)),
    'GATLING': ('orange', [(dx, 12 + i * 11, 0) for i, dx in enumerate((-7, 8, -4, 6, -8, 5))], (1, 5, 2)),
    'CANNON': ('crimson', [(0, 32, 0)], (5, 1, 3)),
    'SPREAD': ('ice', [(math.sin(math.radians(a)) * r, 88 - math.cos(math.radians(a)) * r, a) for r in (34, 60) for a in (-44, -22, 0, 22, 44)], (4, 2, 5)),
    'HOMING': ('crimson', [(-34, 44, 24), (34, 44, -24), (-26, 20, 40), (26, 20, -40)], (2, 3, 5)),
    'LANCE': ('ice', [(0, 30, 0), (0, 74, 0)], (3, 2, 3)),
}


def weapon_card(name):
    """무기 선택 카드: 총을 쏘는 기체, 이름, 공격력·연사·범위 막대, 한 줄 설명"""
    theme, bullets, stats = WEAPONS[name]
    w, h = 172, 204
    th = THEME[theme]
    cv = Canvas(w, h)
    frame(cv, w, h, 14, th, rim=7)
    r = random.Random(sum(map(ord, name)))
    for _ in range(46):
        x, y = r.randrange(8, w - 8), r.randrange(8, 112)
        cv.blend(x, y, r.choice(STAR_COOL if theme == 'ice' else STAR_WARM), r.uniform(.2, .8))
    glow(cv, w / 2, 46, 52, th['line'], .38, 1.7, steps=8)
    shot = items.shots()[name.title()].rot_cw().rot_cw().rot_cw()      # 위를 향하게
    for dx, y, a in bullets:
        s = turn(shot, a)
        cv.paste(s, int(round(w / 2 + dx - s.w / 2)), int(round(y - s.h / 2)))
    s = Canvas(80, 90)
    ships.FUNCS['player'](Pen(s, 40, 40, .72))
    s.outline()
    s = s.crop(0, 0, 80, 52)
    cv.paste(s, w // 2 - 40, 62)
    for x in range(16, w - 16):
        a = 1 - abs(x - w / 2) / (w / 2 - 14)
        for y in range(114, 121):
            cv.set(x, y, th['deep'])
        cv.blend(x, 117, th['line'], min(1, a * 1.6))
    font.draw(cv, name, w / 2, 123, size=2, style=th['text'], glow_r=5, glow_a=.7)
    for i, (label, n) in enumerate(zip(('POWER', 'SPEED', 'RANGE'), stats)):
        y = 146 + i * 11
        font.draw(cv, label, 0, y, left=22, style=font.ICE, glow_r=0, glow_a=0)
        for k in range(5):
            on = k < n
            for xx in range(13):
                for yy in range(6):
                    e = xx in (0, 12) or yy in (0, 5)
                    c = (hx('ffe08a') if yy < 2 else hx('ff9a1e')) if on and not e else hx('b0500a') if on else hx('2a2e44') if e else hx('10121e')
                    cv.set(72 + k * 16 + xx, y + 1 + yy, c)
    ko(cv, name.lower(), w / 2, 184, hx('f4f6ff'))
    return cv


def turn(cv, angle):
    """그림을 angle도 돌림 (시계 방향, 가장 가까운 도트)"""
    if angle == 0:
        return cv
    n = int(math.hypot(cv.w, cv.h)) + 2
    out = Canvas(n, n)
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    for y in range(n):
        for x in range(n):
            dx, dy = x + .5 - n / 2, y + .5 - n / 2
            u, v = dx * c + dy * s + cv.w / 2, -dx * s + dy * c + cv.h / 2
            if 0 <= u < cv.w and 0 <= v < cv.h:
                p = cv.get(int(u), int(v))
                if p:
                    out.set(x, y, p)
    return out


if __name__ == '__main__':
    import sys
    S = sys.argv[1]
    a = Canvas(560, 330, hx('05060e'))
    y = 4
    for i, (t, w) in enumerate((('START', 132), ('SETTING', 132), ('QUIT', 132), ('MANUAL', 132), ('CLOSE', 132), ('RESUME', 132), ('RETRY', 160), ('MAIN MENU', 160), ('RESOLUTION', 176), ('BACK', 132))):
        a.paste(button(t, w), 4 + (i % 3) * 180, 4 + (i // 3) * 36)
    a.paste(option('1920*1080'), 200, 114)
    a.paste(slider_back(), 4, 154)
    a.paste(slider_fill().crop(0, 0, 130, 14), 4, 154)
    a.paste(slider_ball(), 124, 149)
    a.paste(logo(), 300, 116)
    a.paste(manual(), 4, 176)
    a.save(S + '/pv_ui.png', 3)
    b = Canvas(172 * 3 + 40, 214, hx('0a0205'))
    for i in range(3):
        b.paste(card(i), 10 + i * 182, 5)
    b.save(S + '/pv_cards.png', 3)
    menu_back().save(S + '/pv_menu.png', 5)

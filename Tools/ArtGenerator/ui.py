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
    'violet': dict(line=hx('b478ff'), line2=hx('4e2490'), rim=hx('22104a'), mid=hx('0e0624'), deep=hx('06030f'), dot=hx('c48cff'), text=font.VIOLET),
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


def dot_tip(cv, x0, y0, w, h, box):
    """맞는 자리: 기체 한가운데의 점을 가리키는 그림과 설명"""
    frame(cv, w, h, 9, box, x0=x0, y0=y0, rim=5)
    ship = ships.sprite('player', 0)
    x0 += (w - 213) // 2                # 넓은 칸에서는 그림과 글을 함께 가운데로
    cx, cy = x0 + 36, y0 + h // 2 + 4
    cv.paste(ship, cx - ship.w // 2, cy - ship.h // 2)
    mark = items.hitbox()
    cv.paste(mark, cx - mark.w // 2, cy - mark.h // 2)
    for a in range(0, 360, 6):          # 점을 둘러싼 고리
        if a % 90 not in (0, 6, 84):
            cv.set(int(cx + math.cos(math.radians(a)) * 11), int(cy + math.sin(math.radians(a)) * 11), hx('8af6ff'))
    for k in range(4):
        ko(cv, f'dot{k + 1}', x0 + 134, y0 + h // 2 - 27 + k * 14, hx('ffe2b8') if k < 2 else hx('bfe6ff'))


def save_tip(cv, x0, y0, w, h, box, touch):
    """맞은 직후의 기회: 누를 것과 지켜지는 하트, 설명"""
    frame(cv, w, h, 9, box, x0=x0, y0=y0, rim=5)
    x0 += (w - 213) // 2
    cx, cy = x0 + 36, y0 + h // 2
    pic, life = prompt_touch() if touch else prompt('SPACE', 1), items.heart(17)
    cv.paste(pic, cx - pic.w // 2, cy - (28 if touch else 24))
    cv.paste(life, cx + 4 if touch else cx - life.w // 2, cy + (9 if touch else 6))
    for k in range(4):
        ko(cv, f'save{k + 1}', x0 + 134, y0 + h // 2 - 27 + k * 14, hx('ffe2b8') if k < 2 else hx('bfe6ff'))


def manual(touch=False):
    """위: 조작 (이동·필살기·일시정지), 가운데: 아이템, 아래: 맞는 자리와 맞은 직후의 기회 (한글). touch면 조작을 손가락 그림으로"""
    C, I, T = 106, 48, 66          # 칸 높이: 조작, 아이템, 설명
    H = C + I + T + 8
    cv = Canvas(440, H)
    th = THEME['orange']
    box = dict(th, rim=hx('1c0a06'), mid=hx('100504'), deep=hx('080202'))
    cols = ((74, 'MOVE'), (220, 'POWER'), (366, 'PAUSE'))
    for cx, t in cols:
        frame(cv, 138, C, 9, box, x0=cx - 69, rim=5)
        font.draw(cv, t, cx, 7, size=2, glow_r=4, glow_a=.55)
        for x in range(cx - 48, cx + 49):
            cv.blend(x, 28, th['line'], 1 - abs(x - cx) / 50)
    if touch:
        drag_icon(cv, 74, 52)
        ko(cv, 'touchmove', 74, 77, hx('ffe2b8'))
        ko(cv, 'touchslow', 74, 90, hx('bfe6ff'))
        hand(cv, 224, 63)            # 번개 아이콘은 Power 오브젝트가 위에 놓임
        ko(cv, 'touchlaser', 220, 90, hx('ffe2b8'))
        pause_mark(cv, 366, 48)
        hand(cv, 370, 58)
        ko(cv, 'touchpause', 366, 90, hx('ffe2b8'))
    else:
        # 이동: WASD + 방향키
        for lab, dx, dy in (('W', 0, 0), ('A', -20, 20), ('S', 0, 20), ('D', 20, 20)):
            key(cv, 74 - 30 + dx - 10, 32 + dy, 19, 19, lab)
        for lab, dx, dy in (('^', 0, 0), ('<', -20, 20), ('v', 0, 20), ('>', 20, 20)):
            key(cv, 74 + 31 + dx - 9, 32 + dy, 19, 19, lab)
        key(cv, 74 - 58, 73, 50, 17, 'SHIFT')
        font.draw(cv, 'SLOW', 74 + 27, 76, glow_r=2, glow_a=.4)
        font.draw(cv, 'PAD L-STICK / LB', 74, 92, style=font.ICE, glow_r=2, glow_a=.35)
        # 필살기 (번개 아이콘은 Power 오브젝트가 위에 놓임)
        key(cv, 220 - 48, 71, 96, 19, 'SPACE')
        font.draw(cv, 'PAD A', 220, 92, style=font.ICE, glow_r=2, glow_a=.35)
        # 일시정지
        key(cv, 366 - 22, 48, 44, 24, 'ESC')
        font.draw(cv, 'PAD START', 366, 92, style=font.ICE, glow_r=2, glow_a=.35)
    # 아이템 줄: 그림과 이름, 그 아래 설명 한 줄
    y0 = C + 4
    frame(cv, 430, I, 9, box, x0=5, y0=y0, rim=5)
    item_names(cv, 5, 430, y0 + 18)
    ko(cv, 'tip3', 220, y0 + 33, hx('ffe2b8'))
    # 설명 줄
    y0 += I + 4
    dot_tip(cv, 5, y0, 213, T, box)
    save_tip(cv, 222, y0, 213, T, box, touch)
    return cv


def item_names(cv, x0, w, cy):
    """아이템 그림과 이름을 한 줄에 고르게"""
    row = ((items.capsule(), 'GUN UP'), (turn(items.lightning(), 0, .74), 'LASER'), (turn(items.heart_item(), 0, .86), 'LIFE +1'), (turn(items.coin(), 0, 1.3), 'COIN'))
    sizes = [icon.w + 4 + font.width(t) for icon, t in row]
    gap = (w - sum(sizes)) / (len(row) + 1)
    x = x0 + gap
    for (icon, t), size in zip(row, sizes):
        cv.paste(icon, int(x), cy - icon.h // 2)
        font.draw(cv, t, 0, cy - 5, glow_r=3, glow_a=.45, left=int(x) + icon.w + 4)
        x += size + gap


def prompt(label, size=2):
    """맞은 직후 기체 옆에 뜨는 자판: 지금 눌러야 할 키"""
    w, h = font.width(label + '!', size) + 6 + 5 * size, 9 * size + 6 + 4 * size
    cv = Canvas(w + 2, h + 2)
    for y in range(h + 2):
        for x in range(w + 2):
            if not octagon_inside(x, y, w + 2, h + 2, 1 + size):
                continue
            e = next((i for i in range(2 + size) if not octagon_inside(x, y, w + 2, h + 2, 1 + size, i + 1)), 9)
            c = hx('05060e') if e == 0 else hx('fff0a8') if e <= size else hx('8c3a0a') if y >= h - 2 * size else mix(hx('3c1a0a'), hx('1c0a04'), y / h)
            cv.set(x, y, c)
    font.draw(cv, label + '!', (w + 2) / 2, 3 + size + (1 if size > 1 else 0), size=size, glow_r=0)
    return cv


def prompt_touch():
    """맞은 직후 기체 옆에 뜨는 번개 버튼 (터치용)"""
    core = items.energy().crop(1, 1, 43, 43)
    cv = Canvas(58, 42)
    cv.paste(core, 0, 0)
    font.draw(cv, '!', 50, 8, size=3, glow_r=0)
    cv.outline(hx('05060e'), True)
    return cv


HAND = ("....##......", "...#oo#.....", "...#oo#.....", "...#oo#.....", "...#oo###...", "...#oo#oo##.", ".###oo#oo#o#",
        "#oo#ooooooo#", "#oooooooooo#", ".#ooooooooo#", "..#oooooooo#", "..#ooooooo#.", "...########.")


def hand(cv, x, y, s=2):
    """(x, y)를 손가락 끝으로 짚는 손"""
    for j, row in enumerate(HAND):
        for i, ch in enumerate(row):
            if ch == '.':
                continue
            c = hx('3a1406') if ch == '#' else mix(hx('fff6e6'), hx('ffb878'), j / len(HAND))
            for yy in range(s):
                for xx in range(s):
                    cv.set(x + (i - 5) * s + xx, y + j * s + yy, c)


def drag_icon(cv, x, y, r=20):
    """손가락으로 밀기: 네 방향 화살표 가운데의 손"""
    glow(cv, x, y, r + 8, hx('ffa51e'), .35, 1.6, steps=5)
    for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
        for i in range(6):
            for j in range(-i, i + 1):
                k = r - i
                cv.set(x + dx * k + (j if dx == 0 else 0), y + dy * k + (j if dy == 0 else 0), font.FLAME[0][1 + i // 2])
    hand(cv, x, y - 6)


def pause_mark(cv, x, y, w=5, h=20, gap=4, col='ffb02a'):
    for x0 in (x - gap - w, x + gap):
        for yy in range(h):
            for xx in range(w):
                cv.set(x0 + xx, y - h // 2 + yy, mix(hx('ffe9a8'), hx(col), yy / h))


def pause_button():
    """화면 구석의 일시정지 버튼 (터치용)"""
    cv = Canvas(42, 42)
    frame(cv, 42, 42, 10, THEME['orange'])
    pause_mark(cv, 21, 21)
    return cv


# ───── 세로 화면 (폰) ─────
TW, TH = 480, 840      # 가장 긴 폰과 태블릿까지 덮는 크기. 어떤 폰에서도 보이는 부분은 가운데 360×640


def tall_sky(seed=301, rmp=WINE, warm=.8, meteors=5):
    """세로 화면 패널의 배경. 제목은 따로 얹는다"""
    cv = Canvas(TW, TH)
    nebula(cv, rmp, seed, 240, -.04, diag=.3, contrast=1.7)
    stars(cv, seed + 3, 560, 44, 0, warm=warm)
    r = random.Random(seed + 5)
    for _ in range(meteors):
        meteor(cv, r.randrange(110, 380), r.randrange(160, 760), r.randrange(28, 52))
    for x, y, k in ((372, 132, 13), (92, 420, 7), (396, 566, 8), (150, 704, 6)):
        sparkle(cv, x, y, k, STAR_WARM)
    return cv


def tall_menu():
    """세로 화면 메인 메뉴: 제목과 버튼 사이에 은하"""
    cv = Canvas(TW, TH)
    nebula(cv, NAVY, 11, 220, .02, contrast=2.3)
    n = Noise(31, TW, TH, 130, 5)
    cols = (hx('1a1650'), hx('2a2170'), hx('3c2f8c'), hx('2f58b0'))
    for y in range(TH):
        for x in range(TW):
            d = x / TW * .75 + y / TH * 1.1 - .95
            v = math.exp(-((d + .3) / .17) ** 2) * n.at(x, y) + .7 * math.exp(-((d - .42) / .15) ** 2) * n.at(x + 180, y + 80)
            k = step(min(.99, v * 1.15), 5, x, y, .9)
            if k:
                cv.blend(x, y, cols[k - 1], .30 + .1 * k)
    stars(cv, 4, 900, 70, 0, warm=.5)
    galaxy(cv, 240, 384, 158, strength=1.12)
    planet(cv, 118, 150, 34, ramp('4a1a06', '8c3a0a', 'c8640e', 'f08c1c', 'ffb43c', 'ffdc84'), 3, bands=1, glow_c=hx('6a2a08'))
    planet(cv, 96, 632, 22, ramp('3a0c06', '7a1c0a', 'b8380c', 'ea5c12', 'ff9430', 'ffd07a'), 8, glow_c=hx('5a1a08'))
    planet(cv, 366, 690, 38, ramp('04142c', '0a2c58', '104c8c', '1a78bc', '3cace0', 'a4e4fa'), 5, bands=1, glow_c=hx('0a3a70'),
           ring=(((48, 53), (56, 64), (66, 68)), .42, (hx('2a6ea0'), hx('5cb4dc'), hx('3a86b4'))))
    for x, y, r, p in ((330, 128, 10, STAR_WARM), (398, 226, 8, STAR_COOL), (84, 296, 8, STAR_COOL), (408, 470, 9, STAR_WARM),
                       (150, 742, 7, STAR_COOL), (200, 60, 9, STAR_WARM), (300, 800, 8, STAR_COOL)):
        sparkle(cv, x, y, r, p)
    return cv


def control_guide(touch=False):
    """첫 판에만 나오는 조작 안내: 왼쪽에 그림, 오른쪽에 설명"""
    W, R = 280, 40
    cv = Canvas(W, 34 + R * 3 + 30)
    th = THEME['ice']
    frame(cv, W, cv.h, 10, dict(th, rim=hx('062032'), mid=hx('04121f'), deep=hx('020a14')), rim=5)
    font.draw(cv, 'HOW TO PLAY', W / 2, 9, size=2, style=font.ICE, glow_r=4, glow_a=.5)
    for x in range(12, W - 12):
        for k in range(4):
            cv.blend(x, 32 + (R * k if k < 3 else R * 3), th['line'], (.75 if k in (0, 3) else .28) * (1 - abs(x - W / 2) / (W / 2)))
    cx, text = 48, 178
    for k in range(3):
        y = 32 + R * k + R // 2
        if touch:
            if k == 0:
                drag_icon(cv, cx, y, 17)
            elif k == 1:
                icon = items.energy()
                cv.paste(icon.crop(2, 2, icon.w - 2, icon.h - 2) if icon.h > 38 else icon, cx - 22, y - min(icon.h, 40) // 2)
                hand(cv, cx + 14, y - 2)
            else:
                hand(cv, cx - 13, y - 10)
                hand(cv, cx + 13, y - 10)
        elif k == 0:
            for x, yy, t in ((cx - 7, y - 16, '^'), (cx - 23, y - 1, '<'), (cx - 7, y - 1, 'v'), (cx + 9, y - 1, '>')):
                key(cv, x, yy, 15, 15, t)
        elif k == 1:
            key(cv, cx - 28, y - 9, 56, 18, 'SPACE')
        else:
            key(cv, cx - 28, y - 9, 56, 18, 'SHIFT')
        name = 'guideTouch' if touch else 'guideKey'
        if k == 0:
            ko(cv, name + '1', text, y - 14, hx('ffffff'), shadow=hx('05060e'))
            ko(cv, name + '2', text, y + 2, hx('9ec8e6'), shadow=hx('05060e'))
        else:
            ko(cv, name + str(k + 2), text, y - 6, hx('ffffff'), shadow=hx('05060e'))
    ko(cv, 'guideDot', W / 2, 32 + R * 3 + 8, hx('ffd27a'), shadow=hx('05060e'))
    return cv


def tall_manual():
    """세로 화면 설명서: 손가락 조작 4칸, 아이템 한 줄, 맞는 자리와 맞은 직후의 기회"""
    W, B, I, T = 340, 108, 78, 66
    cv = Canvas(W, B * 2 + I + T * 2 + 24)
    th = THEME['orange']
    box = dict(th, rim=hx('1c0a06'), mid=hx('100504'), deep=hx('080202'))
    for k, (title, key) in enumerate((('MOVE', 'touchmove'), ('SLOW', 'touchslow'), ('LASER', 'touchlaser'), ('PAUSE', 'touchpause'))):
        x0, y0 = k % 2 * 173, k // 2 * (B + 6)
        cx = x0 + 83
        frame(cv, 167, B, 9, box, x0=x0, y0=y0, rim=5)
        font.draw(cv, title, cx, y0 + 7, size=2, glow_r=4, glow_a=.55)
        for x in range(cx - 60, cx + 61):
            cv.blend(x, y0 + 28, th['line'], 1 - abs(x - cx) / 62)
        if k == 0:
            drag_icon(cv, cx, y0 + 59)
        elif k == 1:
            hand(cv, cx - 18, y0 + 50)
            hand(cv, cx + 18, y0 + 50)
            for x in (cx - 18, cx + 18):
                glow(cv, x, y0 + 50, 11, hx('5cc8ff'), .8, 1.4, steps=4)
        elif k == 2:
            icon = turn(items.lightning(), 0, 1.3)
            cv.paste(icon, cx - 4 - icon.w // 2, y0 + 57 - icon.h // 2)
            hand(cv, cx + 9, y0 + 58)
        else:
            pause_mark(cv, cx, y0 + 51, 6, 26, 5)
            hand(cv, cx + 8, y0 + 58)
        ko(cv, key, cx, y0 + 90, hx('ffe2b8') if k != 1 else hx('bfe6ff'))
    y0 = B * 2 + 12
    frame(cv, W, I, 9, box, y0=y0, rim=5)
    big = turn(items.coin(), 0, 1.3)
    for cx, icon, t in ((46, items.capsule(), 'GUN UP'), (129, items.lightning(), 'LASER'), (212, items.heart_item(), 'LIFE +1'), (295, big, 'COIN')):
        cv.paste(icon, cx - icon.w // 2, y0 + 24 - icon.h // 2)
        font.draw(cv, t, cx, y0 + 45, glow_r=3, glow_a=.45)
    ko(cv, 'tip3', W / 2, y0 + 60, hx('ffe2b8'))
    y0 += I + 6
    dot_tip(cv, 0, y0, W, T, box)
    save_tip(cv, 0, y0 + T + 6, W, T, box, True)
    return cv


# ───── 순위표·아이디 입력 ─────
def message(*keys):
    """안내 글: 하얀 한글 한두 줄 (게임에서 색을 입힘)"""
    w = max(len(KO[k][0]) for k in keys) + 4
    cv = Canvas(w + w % 2, 18 * len(keys))
    for i, k in enumerate(keys):
        ko(cv, k, cv.w / 2, 3 + 18 * i, hx('ffffff'), shadow=hx('05060e'))
    return cv


def tile(n, cut, rim, theme='orange'):
    """늘려 쓰는 판 (글자판 단추, 순위표 바탕). 가장자리는 그대로 두고 가운데만 늘어남"""
    cv = Canvas(n, n)
    th = THEME[theme]
    for y in range(n):
        for x in range(n):
            if not octagon_inside(x, y, n, n, cut):
                continue
            e = next((i for i in range(rim + 2) if not octagon_inside(x, y, n, n, cut, i + 1)), rim + 2)
            cv.set(x, y, th['line'] if e == 0 else th['line2'] if e == 1 else mix(th['rim'], th['deep'], min(1, (e - 2) / rim)))
    return cv


def widen(cv, theme):
    """세로로 긴 카드(172×204)를 세로 화면용 가로 카드(340×144)로: 그림은 왼쪽, 글은 오른쪽"""
    th = THEME[theme]
    w, h = 340, 144
    bare = Canvas(cv.w, cv.h)
    frame(bare, cv.w, cv.h, 14, th, rim=7)
    out = Canvas(w, h)
    frame(out, w, h, 14, th, rim=7)

    def lift(x0, y0, x1, y1, tx, ty):
        for y in range(y0, y1):
            for x in range(x0, x1):
                if cv.get(x, y) != bare.get(x, y):
                    out.set(tx + x - x0, ty + y - y0, cv.get(x, y))

    lift(9, 9, 163, 113, 12, 20)
    lift(6, 121, 166, 199, 174, 33)
    for y in range(14, h - 14):
        a = 1 - abs(y - h / 2) / (h / 2 - 12)
        out.blend(171, y, th['line'], min(1, a * 1.6))
    return out


# ───── 난이도 카드 ─────
CARD_THEMES = ('ice', 'orange', 'crimson')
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


# ───── 모드 카드 ─────
def _story_scene(cv, x0, y0, w, h):
    """보스 모함을 향해 날아가는 기체와 지나온 행성들"""
    planet(cv, x0 + 30, y0 + h - 26, 17, ramp('04142c', '0a2c58', '104c8c', '1a78bc', '3cace0', 'a4e4fa'), 5, bands=1, glow_c=hx('0a3a70'))
    planet(cv, x0 + 54, y0 + 26, 10, ramp('3a0c06', '7a1c0a', 'b8380c', 'ea5c12', 'ff9430', 'ffd07a'), 8, glow_c=hx('5a1a08'))
    boss = Canvas(140, 140)
    ships.FUNCS['boss'](Pen(boss, 70, 70, .34), 1.0)
    boss.outline()
    boss = turn(boss, 214)
    cv.paste(boss, x0 + w - 44 - boss.w // 2, y0 + 36 - boss.h // 2)
    # 행성을 지나 모함까지 이어지는 길
    for k in range(13):
        t = k / 12
        px, py = x0 + 44 + t * (w - 126), y0 + h - 18 - t * 54 + math.sin(t * math.pi) * 12
        c = mix(hx('ff7a12'), hx('ffe08a'), t)
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
            cv.set(int(px) + dx, int(py) + dy, c)
    s = Canvas(80, 90)
    ships.FUNCS['player'](Pen(s, 40, 40, .62))
    s.outline()
    s = turn(s, 58)
    cv.paste(s, x0 + w // 2 - 14 - s.w // 2, y0 + h - 30 - s.h // 2)


def _endless_scene(cv, x0, y0, w, h):
    """무한대 모양으로 도는 탄막과 그 아래의 기체"""
    cx, cy = x0 + w / 2, y0 + 44
    glow(cv, cx, cy, 70, hx('8a2cff'), .5, 1.6, steps=8)
    n = 34
    for k in range(n):
        t = (k + .5) / n * math.tau
        d = 1 + math.sin(t) ** 2
        px, py = cx + 72 * math.cos(t) / d, cy + 74 * math.sin(t) * math.cos(t) / d
        c = mix(hx('b478ff'), hx('5cc8ff'), (math.cos(t) + 1) / 2)
        glow(cv, px, py, 7, c, .7, 1.5, steps=3)
        for dy in range(-3, 4):
            for dx in range(-3, 4):
                r = math.hypot(dx, dy)
                if r <= 3.2:
                    cv.set(int(px) + dx, int(py) + dy, hx('ffffff') if r < 1.5 else mix(c, hx('ffffff'), .35) if r < 2.4 else c)
    for sx, name, sc in ((-1, 'drone', .8), (1, 'drone', .8)):
        s = Canvas(60, 60)
        ships.FUNCS[name](Pen(s, 30, 30, sc))
        s.outline()
        if w > 180:
            cv.paste(s.rot_cw().rot_cw(), int(cx + sx * 84) - 30, int(cy) - 48)
    s = Canvas(80, 90)
    ships.FUNCS['player'](Pen(s, 40, 40, .62))
    s.outline()
    s = s.crop(0, 0, 80, 72)
    cv.paste(s, int(cx) - 40, y0 + h - 56)


MODES = {'STORY': ('orange', _story_scene, 'modestory'), 'ENDLESS': ('violet', _endless_scene, 'modeendless')}


def mode_card(name, wide=False):
    """모드 선택 카드 (세로 화면에서는 그림 왼쪽, 글 오른쪽)"""
    theme, scene, key = MODES[name]
    th = THEME[theme]
    w, h = (340, 150) if wide else (220, 204)
    sw, sh = (156, 132) if wide else (202, 118)      # 그림 칸
    cv = Canvas(w, h)
    frame(cv, w, h, 14, th, rim=7)
    pic = Canvas(w, h)
    r = random.Random(sum(map(ord, name)))
    for _ in range(60):
        pic.set(9 + r.randrange(sw), 9 + r.randrange(sh), mix(r.choice(STAR_WARM if theme == 'orange' else STAR_COOL), th['deep'], r.uniform(.1, .7)))
    scene(pic, 9, 9 + (sh - 118) // 2, sw, 118)
    for y in range(9, 9 + sh):
        for x in range(9, 9 + sw):
            c = pic.get(x, y)
            if c and octagon_inside(x, y, w, h, 14, 9):
                cv.blend(x, y, c[:3] + (255,), c[3] / 255)
    if wide:
        for y in range(14, h - 14):
            cv.blend(168, y, th['line'], min(1, (1 - abs(y - h / 2) / (h / 2 - 12)) * 1.6))
        cx, y = 251, 26
    else:
        for x in range(16, w - 16):
            cv.blend(x, 129, th['line'], min(1, (1 - abs(x - w / 2) / (w / 2 - 14)) * 1.6))
        cx, y = w / 2, 137
    font.draw(cv, name, cx, y, size=2, style=th['text'], glow_r=5, glow_a=.7)
    ko(cv, key + '1', cx, y + 27, hx('f4f6ff'))
    ko(cv, key + '2', cx, y + 43, mix(th['line'], (255, 255, 255, 255), .25))
    return cv


# ───── 무기 카드 ─────
# 이름: (테마, 총알 배치 [(x, y, 각도)], 공격력·연사·범위 칸 수(5칸))
def _fan(angles, radii):
    return [(math.sin(math.radians(a)) * r, 88 - math.cos(math.radians(a)) * r, a) for r in radii for a in angles]


# 무기 카드: 색, 등급 I~IV의 총알 배치 [(가로, 세로, 각도, 크기)], 등급별 (공격력, 연사, 범위) 막대 (8칸)
WEAPONS = {
    'VULCAN': ('orange', (
        [(dx, y, 0) for y in (24, 52) for dx in (-9, 0, 9)],
        [(dx, y, 0) for y in (24, 52) for dx in (-9, 0, 9)] + [(s * x, y, s * 14) for s in (-1, 1) for x, y in ((30, 48), (38, 20))],
        [(dx, y, 0) for y in (20, 48) for dx in (-15, -5, 5, 15)] + [(s * x, y, s * 14) for s in (-1, 1) for x, y in ((32, 48), (40, 20))],
        [(dx, y, 0) for y in (20, 48) for dx in (-15, -5, 5, 15)]
        + [(s * x, y, s * a) for s in (-1, 1) for x, y, a in ((30, 50, 12), (37, 22, 12), (44, 58, 24), (56, 32, 24))],
    ), ((3, 3, 2), (4, 3, 3), (5, 4, 3), (6, 4, 4))),
    'GATLING': ('orange', (
        [(dx, 12 + i * 11, 0) for i, dx in enumerate((-7, 8, -4, 6, -8, 5))],
        [(dx, 8 + i * 9, 0) for i, dx in enumerate((-3, 4, -2, 3, -4, 2, -3))],
        [(s * 9 + dx, 8 + i * 9, 0) for s in (-1, 1) for i, dx in enumerate((-2, 3, -3, 2, -2, 3, -2))],
        [(s * x + dx, 6 + i * 9 + (x > 12) * 4, 0) for s in (-1, 1) for x in (7, 20) for i, dx in enumerate((-2, 2, -1, 2, -2, 1, -2))],
    ), ((1, 6, 2), (2, 6, 2), (2, 7, 3), (3, 8, 3))),
    'CANNON': ('crimson', (
        [(0, 32, 0)],
        [(0, 40, 0, 1.4)],
        [(-20, 32, 0, 1.2), (20, 32, 0, 1.2)],
        [(-22, 42, 0, 1.4), (22, 42, 0, 1.4)] + [(sx * 22 + math.sin(math.radians(a)) * 25, 36 - math.cos(math.radians(a)) * 25, a, .5)
                                                 for sx, aa in ((-1, (-110, -70, -30, 10)), (1, (110, 70, 30, -10))) for a in aa],
    ), ((6, 1, 3), (7, 1, 4), (8, 1, 5), (8, 2, 6))),
    'SPREAD': ('ice', (
        _fan((-44, -22, 0, 22, 44), (34, 60)),
        _fan((-51, -34, -17, 0, 17, 34, 51), (38, 64)),
        _fan((-51, -34, -17, 0, 17, 34, 51), (36, 56, 76)),
        _fan((-65, -52, -39, -26, -13, 0, 13, 26, 39, 52, 65), (40, 58, 76)),
    ), ((4, 2, 5), (4, 2, 6), (5, 2, 6), (6, 3, 8))),
    'HOMING': ('crimson', (
        [(-34, 44, 24), (34, 44, -24), (-26, 20, 40), (26, 20, -40)],
        [(s * x, y, -s * a) for s in (-1, 1) for x, y, a in ((32, 50, 20), (46, 34, 34), (24, 20, 42))],
        [(s * x, y, -s * a, 1.15) for s in (-1, 1) for x, y, a in ((32, 52, 20), (48, 36, 34), (26, 20, 42))],
        [(s * x, y, -s * a, 1.1) for s in (-1, 1) for x, y, a in ((28, 54, 14), (46, 46, 28), (60, 28, 40), (38, 22, 40), (16, 16, 30))],
    ), ((2, 3, 6), (3, 3, 6), (4, 3, 7), (5, 4, 8))),
    'LANCE': ('ice', (
        [(0, 30, 0), (0, 74, 0)],
        [(0, 30, 0, 1.7), (0, 78, 0, 1.7)],
        [(s * 13, y, 0, 1.5) for s in (-1, 1) for y in (30, 76)],
        [(s * 12, y, 0, 1.7) for s in (-1, 1) for y in (30, 78)] + [(s * 42, 42, s * 24, 1.3) for s in (-1, 1)],
    ), ((4, 2, 3), (5, 2, 4), (6, 2, 5), (7, 3, 6))),
}
NUMERALS = ('I', 'II', 'III', 'IV')


def weapon_card(name, mark=1):
    """무기 선택 카드: 총을 쏘는 기체, 이름과 등급, 공격력·연사·범위 막대(이번 등급에 오른 칸은 밝게), 한 줄 설명"""
    theme, layouts, table = WEAPONS[name]
    stats, before = table[mark - 1], table[max(0, mark - 2)]
    w, h = 172, 204
    th = THEME[theme]
    cv = Canvas(w, h)
    frame(cv, w, h, 14, th, rim=7)
    r = random.Random(sum(map(ord, name)) + mark)
    for _ in range(46):
        x, y = r.randrange(8, w - 8), r.randrange(8, 112)
        cv.blend(x, y, r.choice(STAR_COOL if theme == 'ice' else STAR_WARM), r.uniform(.2, .8))
    glow(cv, w / 2, 46, 46 + 6 * mark, th['line'], .3 + .08 * mark, 1.7, steps=8)
    shot = items.shots()[name.title()].rot_cw().rot_cw().rot_cw()      # 위를 향하게
    field = Canvas(w, 114)
    for dx, y, a, *size in layouts[mark - 1]:
        s = turn(shot, a, size[0] if size else 1)
        field.paste(s, int(round(w / 2 + dx - s.w / 2)), int(round(y - s.h / 2)))
    cv.paste(field.crop(8, 8, w - 8, 113), 8, 8)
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
    font.draw(cv, f'{name} {NUMERALS[mark - 1]}', w / 2, 123, size=2, style=th['text'], glow_r=5, glow_a=.7)
    for i, (label, n, n0) in enumerate(zip(('POWER', 'SPEED', 'RANGE'), stats, before)):
        y = 146 + i * 11
        font.draw(cv, label, 0, y, left=22, style=font.ICE, glow_r=0, glow_a=0)
        for k in range(8):
            on, gained = k < n, n0 <= k < n
            for xx in range(9):
                for yy in range(6):
                    e = xx in (0, 8) or yy in (0, 5)
                    if gained:
                        c = hx('fff2b0') if e else hx('ffffff') if yy < 2 else hx('ffe27a')
                    elif on:
                        c = hx('b0500a') if e else hx('ffe08a') if yy < 2 else hx('ff9a1e')
                    else:
                        c = hx('2a2e44') if e else hx('10121e')
                    cv.set(70 + k * 10 + xx, y + 1 + yy, c)
    ko(cv, name.lower() + (str(mark) if mark > 1 else ''), w / 2, 184, hx('f4f6ff'))
    return cv


BOOSTS = {'POWER': ('crimson', 'boostpower'), 'SPEED': ('ice', 'boostspeed')}


def boost_card(name):
    """가장 높은 등급에 오른 무기를 더 키우는 카드: 한 발이 굵어지는 공격력, 줄지어 쏟아지는 공격 속도"""
    theme, key = BOOSTS[name]
    th = THEME[theme]
    w, h = 172, 204
    cv = Canvas(w, h)
    frame(cv, w, h, 14, th, rim=7)
    r = random.Random(len(key) + ord(name[0]))
    for _ in range(46):
        cv.blend(r.randrange(8, w - 8), r.randrange(8, 112), r.choice(STAR_COOL if theme == 'ice' else STAR_WARM), r.uniform(.2, .8))
    glow(cv, w / 2, 40, 66, th['line'], .55, 1.7, steps=8)
    shot = items.shots()['Vulcan'].rot_cw().rot_cw().rot_cw()
    field = Canvas(w, 114)
    if name == 'POWER':
        layout = [(0, 34, 3.4)]
    else:
        layout = [(dx, 8 + i * 10 + (abs(dx) > 5) * 5, 1) for dx in (-14, 0, 14) for i in range(6)]
    for dx, y, size in layout:
        s = turn(shot, 0, size)
        field.paste(s, int(round(w / 2 + dx - s.w / 2)), int(round(y - s.h / 2)))
    # 양옆에서 위로 솟는 화살표
    for side in (-1, 1):
        for i in range(3):
            x0, y0 = w / 2 + side * 48, 26 + i * 19
            for d in range(-11, 12):
                for t in range(6):
                    c = mix(th['line'], hx('ffffff'), .75 - i * .3) if t in (1, 2, 3) else mix(th['line'], th['deep'], .55)
                    field.set(int(x0 + d), int(y0 + abs(d) * .8 + t), c)
    cv.paste(field.crop(8, 8, w - 8, 113), 8, 8)
    s = Canvas(80, 90)
    ships.FUNCS['player'](Pen(s, 40, 40, .72))
    s.outline()
    cv.paste(s.crop(0, 0, 80, 52), w // 2 - 40, 62)
    for x in range(16, w - 16):
        for y in range(114, 121):
            cv.set(x, y, th['deep'])
        cv.blend(x, 117, th['line'], min(1, (1 - abs(x - w / 2) / (w / 2 - 14)) * 1.6))
    font.draw(cv, name + ' UP', w / 2, 124, size=2, style=th['text'], glow_r=5, glow_a=.7)
    font.draw(cv, '+15%', w / 2, 150, size=2, style=font.FLAME, glow_r=4, glow_a=.5)
    ko(cv, key, w / 2, 177, hx('f4f6ff'))
    return cv


def boost_plate():
    """카드 아래에 걸치는 판: 고르면 갖게 되는 강화를 글자로 적음 (글자는 게임에서)"""
    cv = Canvas(150, 20)
    frame(cv, 150, 20, 6, THEME['violet'], rim=2)
    return cv


def ribbon(text, theme):
    """카드 위에 걸치는 표시 (UPGRADE / NEW)"""
    w = font.width(text, 2, 1) + 26
    cv = Canvas(w + w % 2, 26)
    frame(cv, cv.w, 26, 7, THEME[theme], rim=2)
    font.draw(cv, text, cv.w / 2, 4, size=2, style=THEME[theme]['text'], glow_r=3, glow_a=.6)
    return cv


def turn(cv, angle, size=1):
    """그림을 angle도 돌리고 size배로 키움 (시계 방향, 가장 가까운 도트)"""
    if angle == 0 and size == 1:
        return cv
    n = int(math.hypot(cv.w, cv.h) * size) + 2
    out = Canvas(n, n)
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    for y in range(n):
        for x in range(n):
            dx, dy = x + .5 - n / 2, y + .5 - n / 2
            u, v = (dx * c + dy * s) / size + cv.w / 2, (-dx * s + dy * c) / size + cv.h / 2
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

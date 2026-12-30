"""무한 모드의 능력: 카드 아이콘, 보조 무기의 탄, 카드 틀"""
import random
from pixart import *
import font
import items
import ships
import ui

LIME = ramp('10300a', '1f5c12', '3a9a1c', '6fd42c', 'b6f56a', 'f0ffd0')
VIOLET = ramp('1c0a3c', '3c1a78', '6a34c0', '9c5cf0', 'cda0ff', 'f4e6ff')
ICE = ramp('0c2a4a', '1a5a8c', '3a96cc', '72ccf0', 'b8f0ff', 'ffffff')
MAGENTA = ramp('3c0630', '7c1060', 'c42090', 'f04cb8', 'ff9adc', 'ffe6f8')
TEAL = ramp('06302a', '0c5c4c', '169a7c', '36d4a8', '98f8d8', 'f0fff8')

N = 48      # 아이콘 크기


def fan(cx, cy, points, r0, r1, turn=0.0):
    """톱니·별 모양의 꼭짓점"""
    out = []
    for i in range(points * 2):
        a = math.radians(turn + i * 180 / points)
        r = r1 if i % 2 == 0 else r0
        out.append((cx + math.sin(a) * r, cy - math.cos(a) * r))
    return out


def ring_poly(cx, cy, r, n=24):
    return [(cx + math.sin(2 * math.pi * i / n) * r, cy - math.cos(2 * math.pi * i / n) * r) for i in range(n)]


# ───── 보조 무기 그리기 (Pen 하나로 카드에서도 게임에서도 같은 모양) ─────
def drone(p, evo=False):
    body, light = (CHAR, FIRE_CYAN) if not evo else (GOLD, FIRE_RED)
    p.flame(0, 7, 5, 9, light)
    p.poly([(3, -1), (12, 3), (12, 8), (4, 6)], body, 'h', .75, .35, edge=0, mirror=True)
    p.poly([(9, -6), (12, -6), (12, 5), (9, 5)], STEEL if not evo else CHAR, 'cyl', .4, .95, edge=0, mirror=True)
    p.poly([(0, -11), (5, -4), (5, 5), (0, 9), (-5, 5), (-5, -4)], body, 'cyl', .4, 1, edge=0)
    p.dot(0, -2, light[1], 3.3)
    p.dot(0, -2, light[3], 2.4)
    p.dot(-.6, -2.6, light[5], 1)


def saw(p, evo=False):
    blade, hub = (WHITE, GOLD) if not evo else (FIRE_RED, GOLD)
    p.poly(fan(0, 0, 10, 12, 18, 6), blade, 'v', .95, .45, edge=0)
    p.poly(ring_poly(0, 0, 11), blade, 'v', .55, .95)
    for i in range(5):
        a = math.radians(i * 72)
        p.dot(math.sin(a) * 8, -math.cos(a) * 8, blade[0], 1.6)
    p.poly(ring_poly(0, 0, 5), hub, 'v', .95, .4, edge=0)
    p.dot(0, 0, CHAR[0], 1.8)


def boomerang(p, evo=False):
    c, edge = (CYAN, WHITE) if not evo else (LIME, WHITE)
    p.poly([(0, -14), (7, -11), (19, 7), (17, 12), (12, 11), (0, -2), (-12, 11), (-17, 12), (-19, 7), (-7, -11)], c, 'v', .98, .4, edge=0, bevel=.15)
    p.line((3, -10), (14, 5), edge[5], width=1.2)
    p.line((-3, -10), (-14, 5), edge[4], width=1.2)
    p.poly([(12, 11), (15, 5), (19, 7), (17, 12)], GOLD, 'v', .9, .5, mirror=True)
    p.dot(0, -8, GOLD[1], 3.6)
    p.dot(0, -8, GOLD[4], 2.3)


def rocket(p, evo=False):
    """위를 향한 로켓"""
    c = RED if not evo else VIOLET
    p.flame(0, 10, 7, 13, FIRE_RED if not evo else FIRE_CYAN)
    p.poly([(3, 3), (9, 10), (9, 14), (3, 11)], c, 'h', .8, .4, edge=0, mirror=True)
    p.poly([(-4.4, -8), (4.4, -8), (4.4, 11), (-4.4, 11)], WHITE, 'cyl', .4, 1, edge=0)
    p.poly([(0, -19), (3.4, -13), (4.4, -8), (-4.4, -8), (-3.4, -13)], c, 'cyl', .4, 1, edge=0)
    p.poly([(-4.4, 0), (4.4, 0), (4.4, 3), (-4.4, 3)], c, 'cyl', .4, .9)
    p.dot(0, -4, BLUE[1], 2.2)
    p.dot(0, -4, BLUE[4], 1.3)


def meteor(p, evo=False):
    """왼쪽 아래로 떨어지는 불덩이 (꼬리는 오른쪽 위)"""
    fire = FIRE_RED if not evo else MAGENTA
    for k, (w, l) in enumerate(((13, 34), (10.5, 28), (8, 22), (5, 16))):
        s = .7071
        tip = (-6 + l * s, 6 - l * s)
        side = (w * s, w * s)
        p.poly([(-6 - side[0], 6 - side[1]), (tip[0] - 1, tip[1] + 1), (-6 + side[0], 6 + side[1])], [fire[k + 1]])
    p.dot(-6, 6, fire[1], 11.6)
    p.dot(-6, 6, fire[3], 10.6)
    p.poly([(-15, 5), (-11, -2), (-4, -3), (2, 1), (3, 8), (-2, 14), (-10, 14)], ramp('2a1410', '4a2418', '70391f', '98542c', 'c07a40', 'e6a868'), 'v', .95, .2, edge=1)
    p.dot(-9, 5, hx('3a1c12'), 2.2)
    p.dot(-2, 9, hx('3a1c12'), 1.6)
    p.dot(-4, 2, fire[4], 1.2)


def mine(p, evo=False):
    c, light = (STEEL, FIRE_RED) if not evo else (GOLD, FIRE_CYAN)
    for i in range(8):
        a = math.radians(i * 45)
        s, k = math.sin(a), -math.cos(a)
        p.line((s * 9, k * 9), (s * 15, k * 15), c[1], width=3.4)
        p.dot(s * 15, k * 15, light[3], 1.9)
    p.poly(ring_poly(0, 0, 11), c, 'v', .98, .25, edge=0)
    p.dot(0, 0, CHAR[0], 5.6)
    p.dot(0, 0, light[2], 4.6)
    p.dot(-.8, -.9, light[4], 2.4)
    p.dot(-1.2, -1.4, light[5], 1)


BOLT = [(2, -20), (11, -20), (5, -6), (12, -6), (-7, 20), (-2, 3), (-10, 3)]


def thunder(p, evo=False):
    c = ICE if not evo else VIOLET
    if evo:
        for dx, s in ((-11, .62), (11, .62)):
            p.poly([(x * s + dx, y * s + 2) for x, y in BOLT], c, 'v', .8, .3, edge=1)
    p.poly(BOLT, c, 'v', .99, .4, edge=1)
    p.path([(3, -18), (-7, 1)], c[5], width=1.1)


def beam(p, evo=False):
    """위성과 내려오는 빛기둥"""
    c = FIRE_CYAN if not evo else FIRE_RED
    w = 5 if not evo else 8
    p.poly([(-w, -8), (w, -8), (w + 2, 20), (-w - 2, 20)], [mix(c[1], c[2], .4)])
    p.poly([(-w * .6, -8), (w * .6, -8), (w * .7, 20), (-w * .7, 20)], [c[3]])
    p.poly([(-w * .25, -8), (w * .25, -8), (w * .3, 20), (-w * .3, 20)], [c[5]])
    p.poly([(7, -17), (19, -19), (19, -11), (7, -13)], BLUE, 'h', .9, .45, edge=0, mirror=True)
    for x in (11, 15):
        p.line((x, -18), (x, -12), BLUE[0], mirror=True)
    p.poly([(-7, -20), (7, -20), (7, -11), (4, -7), (-4, -7), (-7, -11)], GOLD if evo else STEEL, 'cyl', .4, 1, edge=0)
    p.dot(0, -9, c[4], 2.4)


def frost(p, evo=False):
    c = ICE if not evo else FIRE_CYAN
    r = 18 if not evo else 20
    for i in range(6):
        a = math.radians(i * 60)
        s, k = math.sin(a), -math.cos(a)
        p.line((0, 0), (s * r, k * r), c[1], width=5)
    for i in range(6):
        a = math.radians(i * 60)
        s, k = math.sin(a), -math.cos(a)
        p.line((0, 0), (s * r, k * r), c[4], width=2.4)
        for d, l in ((r * .55, 6), (r * .8, 4)):
            for t in (-1, 1):
                b = a + t * math.radians(52)
                p.line((s * d, k * d), (s * d + math.sin(b) * l, k * d - math.cos(b) * l), c[3], width=2)
    p.dot(0, 0, c[5], 3.4)
    if evo:
        for i in range(6):
            a = math.radians(i * 60 + 30)
            p.dot(math.sin(a) * 15, -math.cos(a) * 15, c[5], 1.4)


def blade(p, evo=False):
    """고리 칼날 하나: 초승달 모양 날 (바깥쪽이 위)"""
    c = TEAL if not evo else GOLD
    out = [(math.sin(math.radians(a)) * 15, 4 - math.cos(math.radians(a)) * 15) for a in range(-100, 101, 10)]
    inn = [(math.sin(math.radians(a)) * 11, 8 - math.cos(math.radians(a)) * 10) for a in range(90, -91, -10)]
    p.poly(out + inn, c, 'v', .99, .35, edge=0, bevel=.12)
    p.path([(math.sin(math.radians(a)) * 13.4, 4 - math.cos(math.radians(a)) * 13.4) for a in range(-60, 61, 12)], c[5], width=1.2)
    p.dot(0, 5, CHAR[1], 4.4)
    p.dot(0, 5, c[3], 3)
    p.dot(-.6, 4.4, c[5], 1.2)


def orbit(p, evo=False):
    """카드 그림: 기체를 도는 날들"""
    n = 3 if not evo else 5
    c = TEAL if not evo else GOLD
    for i in range(48):
        a = math.radians(i * 7.5)
        if i % 4 < 3:
            p.dot(math.sin(a) * 15, -math.cos(a) * 15, c[2] if i % 2 else c[3], .9)
    for i in range(n):
        a = i * 360 / n + (0 if not evo else 18)
        r = math.radians(a)
        blade(Pen(p.cv, p.cx + math.sin(r) * 14 * p.s, p.cy - math.cos(r) * 14 * p.s, p.s * (.62 if not evo else .5), a), evo)
    p.poly([(0, -7), (2.4, -1), (6, 4), (6, 6), (-6, 6), (-6, 4), (-2.4, -1)], WHITE, 'cyl', .35, 1, edge=0)
    p.dot(0, 0, FIRE_CYAN[3], 1.5)


def flak(p, evo=False):
    """카드 그림: 앞으로 퍼지는 산탄"""
    fire = FIRE_RED if not evo else MAGENTA
    for a, l, w in ((-34, 21, 4), (34, 21, 4), (-17, 25, 5), (17, 25, 5), (0, 28, 6)):
        s, k = math.sin(math.radians(a)), -math.cos(math.radians(a))
        t = (k * w * .5, -s * w * .5)
        p.poly([(t[0], 8 + t[1]), (s * l * .72 + t[0] * 1.5, 8 + k * l * .72 + t[1] * 1.5), (s * l, 8 + k * l), (s * l * .72 - t[0] * 1.5, 8 + k * l * .72 - t[1] * 1.5), (-t[0], 8 - t[1])], [fire[3]])
        p.poly([(0, 8), (s * l * .7 + t[0] * .6, 8 + k * l * .7 + t[1] * .6), (s * l * .86, 8 + k * l * .86), (s * l * .7 - t[0] * .6, 8 + k * l * .7 - t[1] * .6)], [fire[5]])
    for a, l in ((-42, 17), (42, 17), (-25, 27), (25, 27), (-9, 30), (9, 30)):
        p.dot(math.sin(math.radians(a)) * l, 8 - math.cos(math.radians(a)) * l, fire[4], 1.5)
    p.poly([(-9, 6), (9, 6), (7, 13), (11, 20), (-11, 20), (-7, 13)], STEEL if not evo else GOLD, 'cyl', .3, 1, edge=0)
    p.poly([(-10, 4), (10, 4), (10, 8), (-10, 8)], CHAR, 'cyl', .4, 1, edge=0)
    p.poly([(-7, 13), (7, 13), (7, 15), (-7, 15)], RED, 'cyl', .3, .9)


def pellet(p, evo=False):
    """산탄 한 알 (위를 향함)"""
    fire = FIRE_RED if not evo else MAGENTA
    p.poly([(0, -9), (3.4, -4), (2.6, 3), (0, 11), (-2.6, 3), (-3.4, -4)], fire, 'v', .98, .4, edge=1)
    p.dot(0, -4, fire[5], 1.9)


def hole(p, evo=False):
    """소용돌이치는 검은 구멍"""
    c = VIOLET if not evo else MAGENTA
    arms = 3 if not evo else 4
    for i in range(arms):
        for k in range(26):
            t = k / 25
            a = math.radians(i * 360 / arms + t * 250)
            r = 7 + 13 * t
            v = 4 if t < .3 else 3 if t < .65 else 2
            p.dot(math.sin(a) * r, -math.cos(a) * r, c[v], 3.6 * (1 - t) + .8)
    p.dot(0, 0, c[1], 10)
    p.dot(0, 0, c[4], 8.8)
    p.dot(0, 0, c[5], 7.6)
    p.dot(0, 0, hx('05020c'), 6.6)
    p.path([(-5, -3), (-2, -5.4), (2, -5.4)], c[3], width=1)


WEAPONS = [drone, saw, boomerang, rocket, meteor, mine, thunder, beam, frost, orbit, flak, hole]
SIZES = [1.45, 1.06, 1.1, 1.05, .98, 1.18, .98, .98, 1.02, 1.0, 1.0, 1.05]


# ───── 능력 아이콘 ─────
def bullet_up(cv, cx, cy, size, rmp=GOLD):
    p = Pen(cv, cx, cy, size)
    p.poly([(0, -11), (3.4, -5), (4, 0), (4, 9), (-4, 9), (-4, 0), (-3.4, -5)], rmp, 'cyl', .3, 1, edge=0)
    p.poly([(-4, 5), (4, 5), (4, 9), (-4, 9)], RED, 'cyl', .3, .9, edge=0)


def arrow_up(p, x, y, w, rmp):
    p.poly([(x, y - w), (x + w, y), (x + w * .45, y), (x + w * .45, y + w), (x - w * .45, y + w), (x - w * .45, y), (x - w, y)], rmp, 'v', .95, .4, edge=0)


def icon_power(cv):
    p = Pen(cv, 24, 24)
    p.poly(fan(0, 0, 9, 12, 21), FIRE_RED, 'v', .75, .35, edge=1)
    p.poly(fan(0, 0, 9, 8, 14, 20), FIRE_RED, 'v', .98, .7)
    bullet_up(cv, 24, 24, 1.35)


def icon_rapid(cv):
    p = Pen(cv, 24, 24)
    for i in range(3):
        y = 11 - i * 11
        p.poly([(0, y - 9), (15, y + 3), (15, y + 8), (0, y - 3), (-15, y + 8), (-15, y + 3)], CYAN if i < 2 else WHITE, 'v', .95, .45 + i * .12, edge=0)


def icon_multi(cv):
    for dx, dy, a in ((-12, 3, -20), (12, 3, 20), (0, -2, 0)):
        s = Canvas(48, 48)
        p = Pen(s, 24 + dx, 24 + dy, 1.15, a)
        p.poly([(0, -13), (4, -6), (4.4, 0), (4.4, 10), (-4.4, 10), (-4.4, 0), (-4, -6)], GOLD if dx == 0 else ORANGE, 'cyl', .3, 1, edge=0)
        s.outline()
        cv.paste(s, 0, 0)


def icon_pierce(cv):
    p = Pen(cv, 24, 24, 1, 38)
    p.poly([(-15, -3), (15, -3), (15, 3), (-15, 3)], STEEL, 'v', .98, .3, edge=0)
    p.dot(0, 0, CHAR[0], 6)
    p.poly([(0, -23), (6, -10), (2.4, -11), (2.4, 21), (-2.4, 21), (-2.4, -11), (-6, -10)], FIRE_CYAN, 'cyl', .5, 1, edge=1)


def icon_split(cv):
    p = Pen(cv, 24, 24)
    for i in range(8):
        a = math.radians(i * 45 + 10)
        s, k = math.sin(a), -math.cos(a)
        r = 20 if i % 2 == 0 else 15
        t = (k * 2.8, -s * 2.8)
        p.poly([(s * 8 + t[0], k * 8 + t[1]), (s * r, k * r), (s * 8 - t[0], k * 8 - t[1])], ORANGE, 'flat', .72, edge=1)
        p.dot(s * r, k * r, ORANGE[5], 1.4)
    p.dot(0, 0, ORANGE[2], 7)
    p.dot(0, 0, ORANGE[4], 5)
    p.dot(-1, -1, ORANGE[5], 2.6)


def icon_crit(cv):
    p = Pen(cv, 24, 24)
    for r, c in ((19, RED[2]), (17, RED[4]), (14.6, hx('1a0408'))):
        p.dot(0, 0, c, r)
    for a in range(4):
        s, k = math.sin(a * math.pi / 2), -math.cos(a * math.pi / 2)
        p.line((s * 11, k * 11), (s * 22, k * 22), RED[5], width=3)
    p.poly(fan(0, 0, 4, 4, 12.5), GOLD, 'v', .99, .6, edge=1)
    p.dot(0, 0, GOLD[5], 2)


def icon_acid(cv):
    p = Pen(cv, 24, 24)
    p.poly([(0, -20), (6, -9), (12, 0), (14, 8), (11, 15), (5, 19), (-5, 19), (-11, 15), (-14, 8), (-12, 0), (-6, -9)], LIME, 'v', .98, .3, edge=1)
    for x, y, r in ((-5, 5, 3.4), (5, 9, 2.6), (3, -1, 1.8)):
        p.dot(x, y, LIME[1], r)
        p.dot(x - .6, y - .8, LIME[5], r * .4)
    p.path([(-3, -9), (-9, 2)], LIME[5], width=1.4)


SHIELD = [(0, -20), (16, -14), (15, 2), (9, 13), (0, 20), (-9, 13), (-15, 2), (-16, -14)]


def icon_shield(cv):
    p = Pen(cv, 24, 24)
    p.poly(SHIELD, WHITE, 'v', .95, .4, edge=0)
    p.poly([(x * .78, y * .78) for x, y in SHIELD], BLUE, 'v', .92, .3, edge=1)
    p.poly([(-2.6, -9), (2.6, -9), (2.6, -2.6), (8, -2.6), (8, 2.6), (2.6, 2.6), (2.6, 9), (-2.6, 9), (-2.6, 2.6), (-8, 2.6), (-8, -2.6), (-2.6, -2.6)], CYAN, 'v', .99, .75)


def icon_magnet(cv):
    p = Pen(cv, 24, 26, 1, 0)
    for y in range(-20, 19):
        for x in range(-19, 20):
            d = math.hypot(x, y + 2)
            arc = y <= -2 and 7 <= d <= 16.5
            leg = y > -2 and 7 <= abs(x) <= 16.5 and y <= 13
            if arc or leg:
                tip = y > 6
                rmp = WHITE if tip else RED
                e = abs((d if arc else abs(x)) - 11.7) / 4.8
                p.cv.set(24 + x, 26 + y, rmp[max(0, min(5, int(4.9 - e * 1.6 - (1.3 if x > 0 else 0))))])
    cv.outline()
    for x in (-12, 12):
        for k in (-1, 1):
            p.line((x, 16), (x + k * 3, 20), GOLD[4])
        p.line((x, 16), (x, 21), GOLD[5])


def icon_drift(cv):
    p = Pen(cv, 25, 24, 1, 58)
    for x, l, v in ((-11, 13, 2), (-4, 19, 4), (4, 19, 4), (11, 13, 2)):
        p.poly([(x - 1.4, 6), (x + 1.4, 6), (x, 6 + l)], [CYAN[v]])
    p.poly([(0, -21), (5, -9), (15, 5), (15, 9), (5, 7), (0, 10), (-5, 7), (-15, 9), (-15, 5), (-5, -9)], WHITE, 'h', .95, .45, edge=0)
    p.dot(0, -6, FIRE_CYAN[3], 2.4)


def icon_chain(cv):
    p = Pen(cv, 24, 24)
    for x, y, r, c in ((-9, 9, 13, FIRE_RED), (10, -10, 11, FIRE_RED)):
        p.poly(fan(x, y, 8, r * .62, r), c, 'v', .8, .4, edge=0)
        p.poly(fan(x, y, 8, r * .38, r * .66, 20), c, 'v', .99, .8)
        p.dot(x, y, c[5], r * .26)
    for k in range(4):
        p.dot(-2 + k * 2.6, 2 - k * 2.6, GOLD[4 if k % 2 else 5], 1.5)


def icon_slow(cv):
    p = Pen(cv, 24, 24)
    for i in range(40):
        a = math.radians(i * 9)
        if i % 5 < 3:
            p.dot(math.sin(a) * 20, -math.cos(a) * 20, CYAN[4], 1.1)
    p.poly([(-11, -15), (11, -15), (11, -11), (3, 0), (11, 11), (11, 15), (-11, 15), (-11, 11), (-3, 0), (-11, -11)], ICE, 'cyl', .4, .95, edge=0)
    p.poly([(-7, -9), (7, -9), (1, -1), (-1, -1)], [GOLD[4]])
    p.poly([(0, 5), (7, 11), (-7, 11)], [GOLD[3]])
    p.line((0, -1), (0, 6), GOLD[5], width=1.4)
    for y in (-16, 16):
        p.poly([(-13, y - 2), (13, y - 2), (13, y + 2), (-13, y + 2)], GOLD, 'cyl', .4, .95, edge=0)


def icon_nerve(cv):
    p = Pen(cv, 24, 24)
    p.poly([(0, -11), (9, 5), (9, 9), (0, 5), (-9, 9), (-9, 5)], CYAN, 'v', .98, .45, edge=0)
    for x, y, a in ((-15, -4, 20), (15, 2, -20)):
        s = Pen(cv, 24 + x, 24 + y, 1, a)
        s.poly([(0, 10), (3.6, 3), (2.6, -9), (-2.6, -9), (-3.6, 3)], RED, 'cyl', .4, 1, edge=0)
    for x, y in ((-8, -13), (8, -14), (0, -19)):
        p.poly(fan(x, y, 4, 1.4, 4.6), GOLD, 'v', .99, .7)


def icon_berserk(cv):
    h = items.heart(33)
    cv.paste(h, 24 - h.w // 2, 27 - h.h // 2)
    p = Pen(cv, 24, 24)
    p.path([(1, -7), (-4, 0), (3, 4), (-2, 12), (0, 18)], CHAR[0], width=2.6)
    for x, y, z in ((-12, -12, .8), (12, -12, .8), (0, -15, 1.1)):
        p.poly([(x, y - 9 * z), (x + 5 * z, y), (x + 3 * z, y + 5 * z), (x - 3 * z, y + 5 * z), (x - 5 * z, y)], FIRE_RED, 'v', .6, .99, edge=0)


def icon_repair(cv):
    p = Pen(cv, 24, 24, 1, 42)
    p.poly([(-3, -6), (3, -6), (3.6, 19), (0, 22), (-3.6, 19)], STEEL, 'cyl', .4, 1, edge=0)
    p.poly([(-10, -19), (-4, -21), (-4, -13), (4, -13), (4, -21), (10, -19), (11, -11), (5, -4), (-5, -4), (-11, -11)], STEEL, 'v', .99, .5, edge=0)
    q = Pen(cv, 34, 34)
    q.dot(0, 0, LIME[0], 10)
    q.dot(0, 0, LIME[3], 9)
    q.poly([(-2, -6), (2, -6), (2, -2), (6, -2), (6, 2), (2, 2), (2, 6), (-2, 6), (-2, 2), (-6, 2), (-6, -2), (-2, -2)], [WHITE[5]])


def icon_finisher(cv):
    p = Pen(cv, 24, 24)
    p.poly([(0, -19), (11, -16), (17, -7), (16, 3), (10, 8), (9, 17), (-9, 17), (-10, 8), (-16, 3), (-17, -7), (-11, -16)], WHITE, 'v', .98, .4, edge=0)
    for x in (-7, 7):
        p.poly([(x - 5, -4), (x + 4, -6 if x < 0 else -4), (x + 5, 3), (x - 3, 5)], [RED[1]])
        p.dot(x, 0, RED[4], 2.2)
    p.poly([(0, 4), (3, 9), (-3, 9)], [CHAR[0]])
    for x in (-5, 0, 5):
        p.line((x, 12), (x, 17), CHAR[0], width=1.4)


def icon_heart(cv):
    h = items.heart(35)
    cv.paste(h, 24 - h.w // 2, 25 - h.h // 2)


def icon_charge(cv):
    s = ui.turn(items.lightning(), 0, 1.12)
    cv.paste(s, 24 - s.w // 2, 24 - s.h // 2)


def icon_overload(cv):
    p = Pen(cv, 24, 24)
    arrow_up(p, 0, 4, 15, FIRE_RED)
    arrow_up(p, 0, -5, 11, GOLD)


def icon_overclock(cv):
    p = Pen(cv, 24, 24)
    for r, c in ((20, GOLD[0]), (19, GOLD[3]), (16, GOLD[1]), (15, WHITE[4])):
        p.dot(0, 0, c, r)
    for i in range(12):
        a = math.radians(i * 30)
        p.dot(math.sin(a) * 12.4, -math.cos(a) * 12.4, CHAR[2], 1.1)
    p.line((0, 0), (0, -10), CHAR[0], width=2.6)
    p.line((0, 0), (7, 4), RED[3], width=2.6)
    p.dot(0, 0, RED[3], 2.4)


def icon_bounty(cv):
    c = ui.turn(items.coin(), 0, 2.3)
    cv.paste(c, 24 - c.w // 2, 24 - c.h // 2)


PASSIVES = [icon_power, icon_rapid, icon_multi, icon_pierce, icon_split, icon_crit, icon_acid, icon_shield, icon_magnet,
            icon_drift, icon_chain, icon_slow, icon_nerve, icon_berserk, icon_repair, icon_finisher]
INSTANTS = [icon_heart, icon_charge, icon_overload, icon_overclock, icon_bounty]
HALO = {'tech': hx('ffc24a'), 'blast': hx('ff6a3c'), 'energy': hx('4ccfff'), 'skill': hx('9a7cff'), 'bonus': hx('6ee08c')}


def framed(art, halo, rays=False):
    """아이콘: 옅은 빛 위에 외곽선을 두른 그림"""
    cv = Canvas(N, N)
    if rays:
        for y in range(N):
            for x in range(N):
                dx, dy = x + .5 - N / 2, y + .5 - N / 2
                d = math.hypot(dx, dy)
                if d < 23.5 and int((math.degrees(math.atan2(dy, dx)) + 360 + 7.5) / 15) % 2 == 0:
                    cv.blend(x, y, hx('ffd860'), .75 * (1 - d / 25))
    glow(cv, N / 2, N / 2, 24, halo, .55, 1.5, steps=5)
    s = Canvas(N, N)
    art(s)
    s.outline()
    cv.paste(s, 0, 0)
    return cv


def icons():
    """AbilityId 순서 28개 + 즉시 효과 5개, 그리고 진화한 보조 무기 12개"""
    kinds = ['tech'] * 3 + ['blast'] * 3 + ['energy'] * 3 + ['tech', 'blast', 'energy']
    base = [framed(lambda s, f=f, z=z: f(Pen(s, 24, 24, z)), HALO[k]) for f, z, k in zip(WEAPONS, SIZES, kinds)]
    base += [framed(f, HALO['skill']) for f in PASSIVES] + [framed(f, HALO['bonus']) for f in INSTANTS]
    evolved = [framed(lambda s, f=f, z=z: f(Pen(s, 24, 24, z * .96), True), HALO[k], True) for f, z, k in zip(WEAPONS, SIZES, kinds)]
    return base, evolved


# ───── 게임에서 날아다니는 그림 ─────
def piece(draw, n, size, evo, angle=0.0, outline=True):
    cv = Canvas(n, n)
    draw(Pen(cv, n / 2, n / 2, size, angle), evo)
    if outline:
        cv.outline()
    return cv


def bolt_strip(evo=False):
    """번개 한 토막: 옆으로 늘려 씀 (빛처럼 더해져 그려짐)"""
    c = ICE if not evo else VIOLET
    w, h = 48, 14
    cv = Canvas(w, h)
    r = random.Random(3 + evo)
    ys, y = [], 6.5
    for x in range(w):
        if x % 6 == 0:
            goal = 6.5 if x in (0, 42) else 6.5 + r.uniform(-3.6, 3.6)
        y += (goal - y) * .4
        ys.append(y)
    for x in range(w):
        for yy in range(h):
            d = abs(yy + .5 - ys[x] - .5)
            v = 5 if d < .8 else 4 if d < 1.5 else 3 if d < 2.4 else 2 if d < 3.6 else 1 if d < 5 else -1
            if v >= 0:
                cv.set(x, yy, (*c[v][:3], (90, 90, 150, 215, 245, 255)[v]))
    return cv


def beam_strip(evo=False):
    """빛기둥의 단면: 위아래로 늘려 씀"""
    c = FIRE_CYAN if not evo else FIRE_RED
    w, h = 24, 16
    cv = Canvas(w, h)
    for x in range(w):
        d = abs(x + .5 - w / 2) / (w / 2)
        v = 5 if d < .2 else 4 if d < .36 else 3 if d < .54 else 2 if d < .74 else 1
        a = (0, 70, 130, 200, 235, 255)[v]
        for y in range(h):
            cv.set(x, y, (*c[v][:3], a))
    return cv


def beam_end(evo=False):
    c = FIRE_CYAN if not evo else FIRE_RED
    n = 44
    cv = Canvas(n, n)
    glow(cv, n / 2, n / 2, n / 2, c[3], .8, 1.4, steps=6)
    s = Canvas(n, n)
    p = Pen(s, n / 2, n / 2)
    p.poly(fan(0, 0, 8, 6, 20), [c[4]])
    p.poly(fan(0, 0, 8, 4, 12, 22), [c[5]])
    cv.paste(s, 0, 0, .9)
    return cv


def shard():
    cv = Canvas(15, 7)
    p = Pen(cv, 7.5, 3.5)
    p.poly([(7.4, 0), (0, 3), (-7.4, 0), (0, -3)], ORANGE, 'v', .98, .55, edge=2)
    p.line((-3, 0), (5, 0), ORANGE[5])
    return cv


def bubble():
    """보호막 거품"""
    n = 82
    cv = Canvas(n, n)
    c = n / 2
    for y in range(n):
        for x in range(n):
            dx, dy = x + .5 - c, y + .5 - c
            d = math.hypot(dx, dy)
            if d > 39.5:
                continue
            k = d / 39.5
            if d > 38:
                cv.set(x, y, (*BLUE[4][:3], 210))
            elif d > 36:
                cv.set(x, y, (*BLUE[3][:3], 150))
            else:
                a = int(math.floor((k ** 4) * 5) / 5 * 90)
                if a:
                    cv.set(x, y, (*BLUE[3][:3], a))
            ang = math.degrees(math.atan2(-dy, dx))
            if 31 < d < 34 and 105 < ang < 160:
                cv.set(x, y, (255, 255, 255, 190))
    return cv


def ice_block():
    """얼어붙은 적을 덮는 얼음"""
    n = 48
    cv = Canvas(n, n)
    p = Pen(cv, n / 2, n / 2)
    shape = [(-6, -22), (10, -21), (21, -8), (22, 9), (11, 21), (-9, 22), (-21, 12), (-22, -8)]
    for x, y in p.mask(shape):
        cv.set(x, y, (*ICE[3][:3], 105))
    for a, b in zip(shape, shape[1:] + shape[:1]):
        p.line(a, b, (*ICE[4][:3], 235), width=1.6)
    for a, b in (((-6, -22), (-9, -5)), ((-9, -5), (-22, -8)), ((-9, -5), (3, 6)), ((3, 6), (22, 9)), ((3, 6), (-9, 22)), ((10, -21), (3, 6))):
        p.line(a, b, (*ICE[4][:3], 150))
    for x, y in ((-14, -12), (12, -12), (-4, 12)):
        p.dot(x, y, (255, 255, 255, 235), 1.4)
    return cv


def field_ring():
    """SLOW FIELD: 끊어진 고리"""
    n = 96
    cv = Canvas(n, n)
    c = n / 2
    for y in range(n):
        for x in range(n):
            dx, dy = x + .5 - c, y + .5 - c
            d = math.hypot(dx, dy)
            a = (math.degrees(math.atan2(dy, dx)) + 360) % 360
            if 45 <= d < 46.6 and a % 30 < 21:
                cv.set(x, y, (*CYAN[4][:3], 255))
            elif 42 <= d < 43 and a % 30 < 9:
                cv.set(x, y, (*CYAN[5][:3], 200))
            elif d < 45:
                k = int((d / 45) ** 5 * 4) * 16
                if k:
                    cv.set(x, y, (*CYAN[3][:3], k))
    return cv


def elite_aura():
    """정예 적을 두르는 붉은 가시 고리"""
    n = 84
    cv = Canvas(n, n)
    c = n / 2
    glow(cv, c, c, c, RED[4], .55, 1.2, steps=6)
    p = Pen(cv, c, c)
    for i in range(12):
        a = math.radians(i * 30)
        s, k = math.sin(a), -math.cos(a)
        r = 40 if i % 2 == 0 else 36
        p.poly([(s * 30 + k * 4, k * 30 - s * 4), (s * r, k * r), (s * 30 - k * 4, k * 30 + s * 4)], [RED[4]])
        p.dot(s * (r - 2), k * (r - 2), GOLD[5], .9)
    for y in range(n):
        for x in range(n):
            d = math.hypot(x + .5 - c, y + .5 - c)
            if 28.5 <= d < 31:
                cv.set(x, y, (*(ORANGE[5] if d < 29.6 else RED[4])[:3], 235))
    return cv


def world_art():
    out = {
        'Drone': piece(drone, 34, .92, False), 'Saw': piece(saw, 42, 1, False), 'Boomerang': piece(boomerang, 42, .95, False),
        'Rocket': piece(rocket, 40, .62, False, 90), 'Meteor': piece(meteor, 62, 1.35, False), 'Mine': piece(mine, 36, .86, False),
        'Thunder': bolt_strip(), 'Beam': beam_strip(), 'Frost': ice_block(),
        'Orbit': piece(blade, 36, 1, False), 'Flak': piece(pellet, 24, .9, False, 90), 'Hole': piece(hole, 64, 1.45, False, outline=False),
        'OrbitEvo': piece(blade, 42, 1.2, True), 'FlakEvo': piece(pellet, 28, 1.1, True, 90), 'HoleEvo': piece(hole, 64, 1.45, True, outline=False),
        'Field': field_ring(), 'Elite': elite_aura(), 'Idle': ui.round_text('MOVE!', 1, font.FLAME),
        'DroneEvo': piece(drone, 34, .92, True), 'SawEvo': piece(saw, 42, 1, True), 'BoomerangEvo': piece(boomerang, 42, .95, True),
        'RocketEvo': piece(rocket, 40, .66, True, 90), 'MeteorEvo': piece(meteor, 72, 1.6, True), 'MineEvo': piece(mine, 36, .9, True),
        'ThunderEvo': bolt_strip(True), 'BeamEvo': beam_strip(True), 'FrostEvo': ice_block(),
        'DroneShot': items.bolt(18, 6, FIRE_RED[:1] + GOLD[1:], True), 'DroneShotEvo': items.bolt(24, 7, FIRE_RED, True),
        'Shard': shard(), 'Bubble': bubble(), 'BeamEnd': beam_end(), 'BeamEndEvo': beam_end(True),
    }
    return out


# ───── 카드 틀과 단추 ─────
RARITY = ('ice', 'violet', 'orange', 'crimson')


def card_frame(level, wide=False):
    """희귀도별 카드 틀: 파랑, 보라, 금색, 진화"""
    theme = RARITY[level]
    th = ui.THEME[theme]
    w, h = (320, 136) if wide else (172, 204)
    cv = Canvas(w, h)
    ui.frame(cv, w, h, 14, th, rim=7)
    r = random.Random(40 + level)
    ix, iy = (47, 70) if wide else (86, 59)         # 아이콘 자리 뒤의 빛
    for _ in range(30 + level * 14):
        cv.blend(r.randrange(8, w - 8), r.randrange(8, h - 8), r.choice(ui.STAR_COOL if theme in ('ice', 'violet') else ui.STAR_WARM), r.uniform(.15, .6))
    glow(cv, ix, iy, 44, th['line'], .3 + .08 * level, 1.7, steps=7)
    for k in range(-1, 2, 2):                       # 아이콘 둘레의 모서리 표시
        for j in (-1, 1):
            for t in range(9):
                cv.set(ix + k * 36 - k * t, iy + j * 31, th['line'])
                cv.set(ix + k * 36, iy + j * 31 - j * t, th['line'])
    if level == 3:                                  # 진화: 아이콘 뒤로 퍼지는 빛줄기와 두 번째 테두리
        for y in range(8, h - 8):
            for x in range(8, w - 8):
                dx, dy = x - ix, y - iy
                d = math.hypot(dx, dy)
                if d < 60 and int((math.degrees(math.atan2(dy, dx)) + 367.5) / 15) % 2 == 0:
                    cv.blend(x, y, hx('ffcf50'), .34 * (1 - d / 60))
        for x in range(w):
            for y in range(h):
                if ui.octagon_inside(x, y, w, h, 14, 4) and not ui.octagon_inside(x, y, w, h, 14, 5):
                    cv.set(x, y, hx('ffcf50'))
    # 그림과 글 사이의 금
    if wide:
        for y in range(16, h - 16):
            cv.blend(94, y, th['line'], min(1, (1 - abs(y - h / 2) / (h / 2 - 14)) * 1.4) * .8)
    else:
        for x in range(16, w - 16):
            cv.blend(x, 145, th['line'], min(1, (1 - abs(x - w / 2) / (w / 2 - 14)) * 1.4) * .5)
    return cv


def slot():
    """모은 무기를 놓는 칸 (게임에서 계열 색을 입힘)"""
    n = 28
    cv = Canvas(n, n)
    for y in range(n):
        for x in range(n):
            if not ui.octagon_inside(x, y, n, n, 5):
                continue
            edge = not ui.octagon_inside(x, y, n, n, 5, 1)
            inner = not ui.octagon_inside(x, y, n, n, 5, 2)
            cv.set(x, y, hx('ffffff') if edge else hx('8a8a96') if inner else hx('50505c', 225))
    return cv


def pip():
    n = 9
    cv = Canvas(n, n)
    for y in range(n):
        for x in range(n):
            if ui.octagon_inside(x, y, n, n, 3):
                cv.set(x, y, hx('ffffff') if ui.octagon_inside(x, y, n, n, 3, 1) else hx('9a9aa8'))
    return cv


if __name__ == '__main__':
    import sys
    out = sys.argv[1]
    base, evolved = icons()
    sheet = Canvas(12 * 52 + 4, 4 * 52 + 4, hx('0a0e1c'))
    for i, ic in enumerate(base + evolved):
        sheet.paste(ic, 4 + i % 12 * 52, 4 + i // 12 * 52)
    sheet.save(out + '/pv_icons.png', 3)
    w = Canvas(420, 460, hx('0a0e1c'))
    x = y = 4
    for name, cv in world_art().items():
        if x + cv.w > 416:
            x, y = 4, y + 76
        w.paste(cv, x, y)
        x += cv.w + 4
    w.save(out + '/pv_world.png', 3)
    f = Canvas(4 * 178 + 4, 204 + 140 + 12, hx('0a0205'))
    for i in range(4):
        f.paste(card_frame(i), 4 + i * 178, 4)
    for i in range(2):
        f.paste(card_frame(i * 3, True), 4 + i * 330, 214)
    f.paste(slot(), 668, 214)
    f.paste(pip(), 668, 250)
    f.save(out + '/pv_frames.png', 2)

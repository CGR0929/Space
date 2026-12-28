"""스토리(오프닝 4장)·엔딩(3장) 장면. 게임과 같은 우주선 그림을 크게 그린다. 640×360"""
import random
from pixart import *
from noise import Noise, step
from space import *
from items import boom
from ui import ko, frame, THEME
import ships

W, H = 640, 360


def ship(cv, name, x, y, scale, angle, flame=1.0, dark=0.0, tint=None, amt=0.0, outline=OUT, squash=1.0, cut=None):
    R = int({'player': 40, 'fighter': 40, 'bomber': 42, 'boss': 178}[name] * scale) + 6
    s = Canvas(R * 2, R * 2)
    ships.FUNCS[name](Pen(s, R, R, scale, angle, squash, dark, tint, amt), flame)
    if cut:
        for yy in range(s.h):
            for xx in range(s.w):
                if s.px[yy * s.w + xx] and cut((xx - R) / scale, (yy - R) / scale):
                    s.px[yy * s.w + xx] = None
    if outline:
        s.outline(outline)
    cv.paste(s, int(x - R), int(y - R))


def beam(cv, a, b, w, cols):
    n = int(math.hypot(b[0] - a[0], b[1] - a[1])) + 1
    ux, uy = (b[0] - a[0]) / n, (b[1] - a[1]) / n
    for k, c in enumerate(cols):
        r = w * (1 - k / len(cols))
        for i in range(n * 2):
            x, y = a[0] + ux * i / 2, a[1] + uy * i / 2
            for j in range(int(-r * 2), int(r * 2) + 1):
                cv.set(int(x - uy * j / 2), int(y + ux * j / 2), c)


def caption(*keys, line='orange', bold=True):
    """자막 판. 가로 화면은 한 줄로 그림 위에, 세로 화면은 두 줄로 그림 아래에 놓임"""
    from ui import KO, octagon_inside
    w = max(300 if len(keys) == 1 else 252, max(len(KO[k][0]) for k in keys) + (60 if len(keys) == 1 else 44))
    w += w % 2
    h = 36 if len(keys) == 1 else 30 + 22 * (len(keys) - 1)
    cv = Canvas(w, h)
    th = THEME[line]
    for yy in range(h):
        for xx in range(w):
            if not octagon_inside(xx, yy, w, h, 9):
                continue
            cv.set(xx, yy, th['line'] if not octagon_inside(xx, yy, w, h, 9, 1) else (4, 5, 12, 214))
    y = 11 if len(keys) == 1 else 8
    for k in keys:
        ko(cv, k, w / 2, y, hx('ffffff'), shadow=hx('000000'), bold=bold)
        y += 22
    return cv


def sky(rmp, seed, bias=0.0, diag=0.0, cell=220, contrast=2.0, warm=.4, n=420):
    cv = Canvas(W, H)
    nebula(cv, rmp, seed, cell, bias, diag, contrast=contrast)
    stars(cv, seed, n, 40, 0, warm=warm)
    return cv


CY = (hx('0a86b8'), hx('27d4ea'), hx('a6fbff'), hx('ffffff'))
YE = (hx('b86a0a'), hx('ffb82a'), hx('fff0a0'), hx('ffffff'))
RD = (hx('8a1010'), hx('f03a22'), hx('ffb070'), hx('ffffff'))


def story1():
    cv = sky(NAVY, 21, -.08, contrast=2.2)
    planet(cv, 96, 74, 34, ramp('08202a', '10404c', '1c6a72', '3a9a98', '74c8bc', 'c0ecd8'), 4, bands=1,
           ring=(((44, 48), (50, 57), (59, 61)), -.38, (hx('6a6148'), hx('b0a070'), hx('8a7c58'))), glow_c=hx('0c3a44'))
    r = random.Random(3)
    for x, y, s, nm in ((250, 60, .8, 'fighter'), (196, 128, .75, 'fighter'), (300, 118, .8, 'bomber'), (560, 300, .9, 'bomber'), (610, 236, .8, 'fighter'), (356, 40, .6, 'fighter')):
        ship(cv, nm, x, y, s, 222 + r.uniform(-8, 8))
    beam(cv, (408, 122), (-10, 196), 7, CY)
    beam(cv, (508, 182), (300, 372), 5, YE)
    ship(cv, 'boss', 508, 92, 1.3, 232)
    beam(cv, (178, 212), (332, 134), 3, YE)
    for x, y, k, s in ((70, 184, 1.0, 5), (262, 176, .7, 8), (420, 268, .8, 3), (330, 236, .5, 12), (600, 330, 1.5, 6), (206, 40, .4, 9)):
        b = boom(k, s)
        cv.paste(b, x - b.w // 2, y - b.h // 2)
    ship(cv, 'player', 128, 258, 2.5, 50, 1.5)
    return cv


def story2():
    """발진 게이트 앞의 주인공"""
    cv = sky(NAVY, 33, -.02, contrast=2.0, warm=.2)
    cx, cy = 320, 158
    glow(cv, cx, cy, 230, hx('1440d0'), .75, 1.5, steps=12)
    r = random.Random(5)
    # 방사형 빛
    for i in range(26):
        a = i / 26 * math.tau + r.uniform(-.06, .06)
        l = r.uniform(150, 260)
        for k in range(40, int(l)):
            hw = 4.2 * (1 - k / l)
            for j in range(int(-hw), int(hw) + 1):
                cv.add(int(cx + math.cos(a) * k - math.sin(a) * j), int(cy + math.sin(a) * k + math.cos(a) * j), hx('3a8cff'), .30 * (1 - k / l) + .06)
    # 게이트 고리
    for (r0, r1, cols) in ((132, 170, STEEL),):
        for y in range(int(cy - r1) - 2, int(cy + r1) + 3):
            for x in range(int(cx - r1) - 2, int(cx + r1) + 3):
                dx, dy = x + .5 - cx, y + .5 - cy
                d = math.hypot(dx, dy)
                if not (r0 - 1 <= d <= r1 + 1):
                    continue
                th = (math.degrees(math.atan2(dy, dx)) + 360) % 360
                seg = th % 30
                t = (d - r0) / (r1 - r0)
                wide = seg < 21
                if not wide and not (.22 < t < .78):
                    continue
                e = d < r0 or d > r1
                if e or (wide and (seg < .7 or seg > 20.3)):
                    c = OUT
                elif t < .10:
                    c = hx('aef4ff')
                elif t < .2:
                    c = hx('2aa8e0')
                elif wide and .36 < t < .62 and 4 < seg < 17:
                    c = CYAN[2] if (seg - 4) % 4 < 3 else CYAN[0]
                    if t < .42 and (seg - 4) % 4 < 3:
                        c = CYAN[4]
                else:
                    l = (-dx * .4 - dy * .8) / d * .5 + .5
                    v = (.30 + .45 * l) * (1.12 - abs(t - .5) * .9)
                    c = BLUE_STEEL[max(0, min(5, int(v * 6)))]
                    if wide and abs(t - .28) < .025 or abs(t - .72) < .025:
                        c = BLUE_STEEL[0]
                cv.set(x, y, c)
    for i in range(12):      # 유도등
        a = math.radians(i * 30 + 25.5)
        x, y = cx + math.cos(a) * 151, cy + math.sin(a) * 151
        glow(cv, x, y, 13, hx('ffa030'), .8, 1.6, steps=4)
        for yy in range(-2, 3):
            for xx in range(-2, 3):
                if abs(xx) + abs(yy) < 4:
                    cv.set(int(x) + xx, int(y) + yy, hx('fff0b0') if abs(xx) + abs(yy) < 2 else hx('ffa030'))
    glow(cv, cx, cy, 128, hx('58c8ff'), .95, 1.2, steps=9)
    # 기체 둘레의 흰 빛
    s = Canvas(W, H)
    ships.player(Pen(s, cx, cy + 4, 3.5), 1.3)
    pts = {(i % W, i // W) for i, c in enumerate(s.px) if c}
    for d, col in ((13, hx('2f9cff')), (9, hx('8ae6ff')), (5, hx('ffffff'))):
        ring = set()
        for (x, y) in pts:
            if (x + 1, y) in pts and (x - 1, y) in pts and (x, y + 1) in pts and (x, y - 1) in pts:
                continue
            for yy in range(-d, d + 1):
                for xx in range(-d, d + 1):
                    if xx * xx + yy * yy <= d * d:
                        ring.add((x + xx, y + yy))
        for (x, y) in ring:
            cv.set(x, y, col)
    s.outline()
    cv.paste(s, 0, 0)
    return cv


BLUE_STEEL = ramp('0a1020', '16233c', '263a5c', '3e5a84', '6484ae', 'a4bede')


def fire(cv, x, y, k, seed):
    r = random.Random(seed)
    glow(cv, x, y - 6 * k, 30 * k, hx('ff3a10'), .5, 1.8, steps=5)
    for i in range(int(16 * k)):
        fx, l = x + r.uniform(-9, 9) * k, r.uniform(7, 22) * k
        by = y + 4 * k * math.sqrt(max(0, 1 - ((fx - x) / (10 * k)) ** 2))   # 밑면은 둥글게
        for j in range(int(l)):
            w = (1 - j / l) * 3 * k * min(1, (j + 1.5) / 4)
            c = FIRE_RED[max(1, min(5, int(4.6 - j / l * 4)))]
            for q in range(int(-w), int(w) + 1):
                cv.set(int(fx + q + math.sin(j * .5 + i) * 1.4), int(by - j), c)


def story3():
    """아군이 모두 쓰러진 전장"""
    cv = Canvas(W, H)
    nebula(cv, ramp('04070a', '070c10', '0b1217', '10191f', '162229', '1d2c33'), 51, 200, .05, contrast=2.1)
    stars(cv, 51, 240, 18, 0, warm=.2, bright=.6)
    glow(cv, 320, 168, 190, hx('1a3a48'), .6, 1.6, steps=9)
    grey = hx('10161c')
    r = random.Random(8)
    wreck = [
        (110, 92, 2.4, 118, lambda x, y: x * .8 + y * .5 > 4 + 3 * math.sin(y * .7)),
        (536, 80, 2.5, 250, lambda x, y: -x * .7 + y * .6 > 5 + 3 * math.sin(x * .8)),
        (92, 246, 2.2, 28, lambda x, y: y - x * .4 < -4 + 3 * math.sin(x * .9)),
        (548, 232, 2.6, 160, lambda x, y: x + y * .3 > 5 + 3 * math.sin(y * .8)),
        (250, 52, 1.7, 75, lambda x, y: x > 3 + 2 * math.sin(y)),
        (426, 272, 1.7, 310, lambda x, y: x * .6 - y * .6 > 4 + 2 * math.sin(y)),
    ]
    for x, y, s, a, cut in wreck:
        ship(cv, 'player', x, y, s, a, 0, .30, grey, .62, cut=cut)
    for i in range(70):       # 잔해 조각
        x, y = r.uniform(20, W - 20), r.uniform(14, 300)
        if 235 < x < 405 and 70 < y < 270:
            continue
        s = r.uniform(2, 8)
        a = r.uniform(0, 6.28)
        p = Pen(cv, x, y, s, math.degrees(a), dark=.45)
        p.poly([(-1, -.4), (.2, -.8), (1, 0), (.4, .7), (-.7, .5)], CHAR, 'flat', r.uniform(.3, .75), edge=0)
    for x, y, k, s in ((128, 104, 1.0, 1), (520, 96, 1.1, 2), (112, 262, .9, 3), (560, 250, 1.2, 4), (258, 60, .6, 5), (418, 280, .7, 6)):
        fire(cv, x, y, k, s)
    for i in range(110):      # 떠다니는 불티
        x, y = r.randrange(W), r.randrange(300)
        cv.blend(x, y, r.choice(STAR_WARM), r.uniform(.3, .9))
    ship(cv, 'player', 320, 168, 3.1, 0, .55, .10, hx('182630'), .16)
    return cv


def story4():
    """거대한 적 함대를 향해"""
    cv = Canvas(W, H)
    cols = ramp('2a1030', '4c1a34', '7c2a2c', 'b04a22', 'd8761e', 'f2a430', 'fcd066')
    n = Noise(61, W, H, 150, 4)
    for y in range(H):
        for x in range(W):
            v = .92 - y / H * .78 - abs(x - 320) / 320 * .34 + (n.at(x, y) - .5) * .42
            cv.px[y * W + x] = cols[step(max(0, min(.999, v)), 7, x, y, .9)]
    for rr, c in ((116, 'ffc84e'), (104, 'ffdc78'), (90, 'ffecA8')):   # 해
        for y in range(0, 130):
            for x in range(200, 440):
                if math.hypot(x + .5 - 320, y + .5 - 18) < rr:
                    cv.set(x, y, hx(c))
    stars(cv, 61, 120, 14, 0, warm=.3)
    dark = hx('1c0a22')
    r = random.Random(9)
    for i in range(20):       # 멀리 있는 함대
        side = -1 if i % 2 else 1
        x, y = 320 + side * r.uniform(120, 300), r.uniform(24, 132)
        ship(cv, r.choice(('fighter', 'bomber')), x, y, r.uniform(.35, .62), 180 + r.uniform(-12, 12), 0, 0, dark, .86, outline=dark)
    for x, s in ((128, .62), (512, .62)):
        ship(cv, 'boss', x, 92, s, 180, 0, 0, dark, .86, outline=dark)
    ship(cv, 'boss', 320, 84, 1.12, 180, 0, 0, dark, .84, outline=hx('ffb44a'))
    # 이쪽 기체의 푸른 빛 고리
    cx, cy = 320, 232
    glow(cv, cx, cy, 150, hx('10c8d0'), .62, 1.5, steps=9)
    for rad, c in ((88, 'ffd060'), (94, '2ad8d8'), (78, '8af6f4')):
        for a in range(0, 3600):
            q = math.radians(a / 10)
            if (a // 90) % 5 != 4:
                cv.set(int(cx + math.cos(q) * rad), int(cy + math.sin(q) * rad), hx(c))
    ship(cv, 'player', cx, cy - 8, 3.4, 0, 2.6)
    for i in range(60):
        x, y = cx + r.uniform(-60, 60), cy + r.uniform(40, 130)
        cv.blend(int(x), int(y), hx('a6fbff'), r.uniform(.4, 1))
    return cv


def ending1():
    cv = sky(WINE, 71, .05, contrast=2.2, warm=.8)
    glow(cv, 410, 150, 260, hx('ff5a10'), .62, 1.5, steps=12)
    ship(cv, 'boss', 412, 150, 1.12, 205, .3, .12, hx('ff5a10'), .16)
    for x, y, k, s in ((412, 150, 1.9, 4), (330, 96, 1.1, 7), (498, 92, 1.2, 11), (500, 214, 1.3, 13), (346, 220, .9, 17), (440, 46, .7, 19), (560, 150, .8, 23), (410, 262, .8, 2)):
        b = boom(k, s)
        cv.paste(b, x - b.w // 2, y - b.h // 2)
    r = random.Random(4)
    for i in range(110):
        a, d = r.uniform(0, 6.28), r.uniform(90, 230)
        s = r.uniform(1.5, 5)
        Pen(cv, 412 + math.cos(a) * d, 150 + math.sin(a) * d * .8, s, r.uniform(0, 360)).poly([(-1, -.5), (.6, -.8), (1, .4), (-.5, .8)], r.choice((CHAR, ORANGE, RED)), 'flat', r.uniform(.3, .9))
    ship(cv, 'player', 120, 212, 2.3, -64, 1.7)
    return cv


def ending2():
    """푸른 행성 위로 떠오르는 해"""
    cv = sky(NAVY, 81, .02, contrast=2.0, warm=.35)
    cx, cy, R = 320, 620, 400
    for y in range(H):
        for x in range(W):
            d = math.hypot(x + .5 - cx, y + .5 - cy)
            if R < d < R + 46:
                v = (1 - (d - R) / 46)
                v = math.ceil(v * 7) / 7
                sun = max(0, 1 - abs(x - 320) / 330)
                cv.add(x, y, mix(hx('1a6ad8'), hx('ffb050'), sun ** 2), v * v * .95)
    n = Noise(83, W, H, 90, 5)
    sea = ramp('06142e', '0a2450', '103c7c', '1a5cac', '2f86d4', '6cbcf0')
    land = ramp('08201c', '0e3a2a', '1a5c38', '34864a', '6cb060', 'b0d888')
    for y in range(200, H):
        for x in range(W):
            d = math.hypot(x + .5 - cx, y + .5 - cy)
            if d > R:
                continue
            l = max(0, 1 - (R - d) / 150) * (1 - abs(x - 320) / 520)
            h = n.at(x, y * 2.2)
            rm = land if h > .56 else sea
            c = rm[step(max(0, min(.999, l * .92 + (h - .5) * .5)), 6, x, y, .8)]
            cl = n.at(x * 1.4 + 200, y * 4 + 60)
            if cl > .60:
                c = mix(c, hx('eaf6ff'), min(.8, (cl - .60) * 6) * (.35 + .65 * l))
            if R - d < 2:
                c = hx('c8f4ff')
            cv.set(x, y, c)
    glow(cv, 320, 222, 120, hx('ffb050'), .9, 2.2, steps=9)
    sparkle(cv, 320, 221, 26, STAR_WARM)
    for s, x, y, rr in ((STAR_COOL, 96, 60, 7), (STAR_WARM, 540, 48, 8), (STAR_COOL, 590, 140, 5), (STAR_WARM, 60, 170, 5)):
        sparkle(cv, x, y, rr, s)
    glow(cv, 320, 122, 110, hx('1a5cc0'), .5, 1.6, steps=8)
    ship(cv, 'player', 320, 122, 2.9, 0, 1.3)
    return cv


def ending3():
    """은하를 등지고 집으로"""
    cv = sky(NAVY, 91, .03, contrast=2.2, warm=.5)
    galaxy(cv, 440, 128, 180, tilt=-.2, squash=.40, seed=14, strength=1.05)
    planet(cv, 116, 92, 44, ramp('061a34', '0c3a6c', '1668ac', '2c9ad8', '78cdf4', 'd8f6ff'), 6, glow_c=hx('0a4a90'))
    # 비행 궤적
    for i in range(330):
        t = i / 330
        x, y = 560 - 262 * t, 332 - 150 * t ** .8
        for w in range(-3, 4):
            cv.add(int(x), int(y + w), hx('27c9e4'), (.55 * t ** 1.6) * (1 - abs(w) / 4))
    for x, y, rr, s in ((210, 40, 8, STAR_WARM), (590, 40, 6, STAR_COOL), (40, 230, 6, STAR_WARM), (330, 260, 5, STAR_COOL)):
        sparkle(cv, x, y, rr, s)
    ship(cv, 'player', 268, 172, 1.7, -62, 1.9)
    return cv


ALL = {'story_scene_1': story1, 'story_scene_2': story2, 'story_scene_3': story3, 'story_scene_4': story4,
       'ending_scene_1': ending1, 'ending_scene_2': ending2, 'ending_scene_3': ending3}

CAPTION_LINES = {'story2': 'ice', 'ending2': 'ice'}

if __name__ == '__main__':
    import sys
    for k, f in ALL.items():
        if len(sys.argv) > 2 and k not in sys.argv[2:]:
            continue
        f().save(f'{sys.argv[1]}/pv_{k}.png', 2)

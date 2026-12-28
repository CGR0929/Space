"""배경 요소: 성운, 별, 행성, 은하, 유성"""
import random
from pixart import *
from noise import Noise, step

NAVY = ramp('02020a', '03040f', '060818', '0a0d24', '101434', '181a48', '26215e')
WINE = ramp('050103', '0a0205', '140408', '20060a', '310a0c', '470f0e', '631a10')
STAR_WARM = [hx('ff7a2a'), hx('ffb04a'), hx('ffd890')]
STAR_COOL = [hx('2f7ad8'), hx('6cc0ff'), hx('d8f2ff')]


def nebula(cv, rmp, seed, cell=110, bias=.0, diag=0.0, tile=False, contrast=2.0):
    n1, n2 = Noise(seed, cv.w, cv.h, cell, 5), Noise(seed + 9, cv.w, cv.h, cell * .7, 3)
    k = len(rmp)
    for y in range(cv.h):
        for x in range(cv.w):
            v = n1.at(x, y) * .7 + n2.at(x, y) * .3
            v = (v - .5) * contrast + .28 + bias
            if diag:
                # 왼쪽 아래 → 오른쪽 위로 흐르는 띠
                d = (x / cv.w + y / cv.h - 1.0)
                v += diag * (math.exp(-((d + .10) / .16) ** 2) + .6 * math.exp(-((d - .55) / .12) ** 2) - .35)
            cv.px[y * cv.w + x] = rmp[step(max(0, min(.999, v)), k, x, y, .8)]


def wrap_set(cv, x, y, c, a=1.0, wrap=True):
    if wrap:
        x, y = x % cv.w, y % cv.h
    cv.blend(x, y, c, a)


def sparkle(cv, x, y, r, pal, wrap=False):
    """십자 별빛"""
    for i in range(-r, r + 1):
        a = (1 - abs(i) / (r + 1)) ** 1.3
        c = pal[2] if abs(i) < r * .25 + .6 else pal[1] if abs(i) < r * .6 else pal[0]
        wrap_set(cv, x + i, y, c, a, wrap)
        wrap_set(cv, x, y + i, c, a, wrap)
    if r >= 4:
        for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            wrap_set(cv, x + dx, y + dy, pal[1], .75, wrap)
    wrap_set(cv, x, y, hx('ffffff'), 1, wrap)


def stars(cv, seed, n_small, n_mid, n_big, big=(3, 6), warm=.55, wrap=False, bright=1.0):
    r = random.Random(seed)
    for _ in range(n_small):
        pal = STAR_WARM if r.random() < warm else STAR_COOL
        wrap_set(cv, r.randrange(cv.w), r.randrange(cv.h), r.choice(pal), r.uniform(.25, .8) * bright, wrap)
    for _ in range(n_mid):
        x, y = r.randrange(cv.w), r.randrange(cv.h)
        pal = STAR_WARM if r.random() < warm else STAR_COOL
        for dx, dy, a in ((0, 0, 1), (1, 0, .55), (-1, 0, .55), (0, 1, .55), (0, -1, .55)):
            wrap_set(cv, x + dx, y + dy, pal[2 if a == 1 else 0], a * .85 * bright, wrap)
    for _ in range(n_big):
        sparkle(cv, r.randrange(6, cv.w - 6), r.randrange(6, cv.h - 6), r.randrange(*big), STAR_WARM if r.random() < warm else STAR_COOL, wrap)


def planet(cv, cx, cy, r, rmp, seed, bands=0.0, light=(-.55, -.6), glow_c=None, ring=None):
    if glow_c:
        glow(cv, cx, cy, r * 1.7, glow_c, .35, 2.2, steps=7)
    n = Noise(seed, 256, 256, 60, 4)

    def ring_part(front):
        if not ring:
            return
        rr, tilt, cols = ring
        ca, sa = math.cos(tilt), math.sin(tilt)
        R = rr[-1][1]
        for y in range(int(cy - R), int(cy + R) + 1):
            for x in range(int(cx - R), int(cx + R) + 1):
                dx, dy = x + .5 - cx, y + .5 - cy
                u, v = dx * ca + dy * sa, (-dx * sa + dy * ca) / .28
                d = math.hypot(u, v)
                if (v > 0) != front:
                    continue
                for (a, b), c in zip(rr, cols):
                    if a <= d < b:
                        cv.set(x, y, c)
    ring_part(False)
    k = len(rmp)
    for y in range(int(cy - r) - 1, int(cy + r) + 2):
        for x in range(int(cx - r) - 1, int(cx + r) + 2):
            dx, dy = (x + .5 - cx) / r, (y + .5 - cy) / r
            q = dx * dx + dy * dy
            if q > 1:
                continue
            z = math.sqrt(1 - q)
            l = max(0, dx * light[0] + dy * light[1] + z * .62)
            if bands:
                t = n.at(40 * dx + 128, 220 * dy + 128 + 10 * math.sin(dx * 3))
            else:
                t = n.at(120 * dx / (z + .6) + 128, 120 * dy / (z + .6) + 128)
            v = l * .95 + (t - .5) * (.75 if bands else .6) * (l + .15)
            cv.set(x, y, rmp[step(max(0, min(.999, v)), k, x, y, .5)])
    ring_part(True)


def rock(cv, cx, cy, r, rmp, seed, alpha=1.0):
    """소행성: 울퉁불퉁한 돌덩이. 왼쪽 위에서 빛을 받는다"""
    rnd = random.Random(seed)
    bumps = [(rnd.uniform(.05, .16), k, rnd.uniform(0, 6.28)) for k in (2, 3, 5, 7)]
    n = Noise(seed, 64, 64, 9, 3)
    k = len(rmp)
    for y in range(int(cy - r * 1.4), int(cy + r * 1.4) + 1):
        for x in range(int(cx - r * 1.4), int(cx + r * 1.4) + 1):
            dx, dy = (x + .5 - cx) / r, (y + .5 - cy) / r
            th = math.atan2(dy, dx)
            edge = 1 + sum(a * math.sin(f * th + p) for a, f, p in bumps)
            d = math.hypot(dx, dy) / edge
            if d > 1:
                continue
            z = math.sqrt(max(0, 1 - d * d))
            l = max(0, -.55 * dx - .6 * dy + .6 * z) + (n.at(int(dx * 22 + 32), int(dy * 22 + 32)) - .5) * .9
            cv.blend(x, y, rmp[max(0, min(k - 1, int(l * k)))], alpha)


def galaxy(cv, cx, cy, R, tilt=-.14, squash=.36, seed=5, strength=1.0):
    """나선 은하 (원본 메뉴 배경의 상징)"""
    n = Noise(seed, 512, 512, 26, 3)
    cols = ramp('4a1206', '8c2608', 'd04a0a', 'ff7e14', 'ffb42a', 'ffe06a', 'fffbe0')
    ca, sa = math.cos(tilt), math.sin(tilt)
    for y in range(int(cy - R), int(cy + R) + 1):
        for x in range(int(cx - R), int(cx + R) + 1):
            dx, dy = x + .5 - cx, y + .5 - cy
            u, v = dx * ca + dy * sa, (-dx * sa + dy * ca) / squash
            d = math.hypot(u, v) / R
            if d > 1:
                continue
            th = math.atan2(v, u)
            nv = n.at(x * 5, y * 11)
            arm = .5 + .5 * math.cos(2 * (th - 3.1 * math.log(d + .10)) + (nv - .5) * 1.4)
            core = math.exp(-(d / .20) ** 2) * 1.2
            f = core + (arm ** 1.9) * (1 - d) ** .8 * 1.15 * (.15 + 1.35 * nv) + .16 * (1 - d) ** 1.6
            f *= strength
            if f < .15 + .22 * d:
                continue
            i = step(min(.999, (f - .08) * .98), 7, x, y, .7)
            cv.blend(x, y, cols[i], min(1, .35 + f * 1.2))


def meteor(cv, x, y, l, pal=STAR_WARM, dx=-1.0, dy=.55):
    for i in range(l):
        a = (1 - i / l) ** 1.2
        c = pal[2] if i < l * .15 else pal[1] if i < l * .4 else pal[0]
        cv.blend(int(x - dx * i), int(y - dy * i), c, a)
    cv.set(int(x), int(y), hx('fff6d8'))

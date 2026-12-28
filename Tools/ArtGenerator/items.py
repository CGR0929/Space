"""총알·아이템·레이저·폭발·탄막 구슬. 총알은 앞이 왼쪽(적) 또는 오른쪽(플레이어)."""
import random
from pixart import *


def bolt(w, h, rmp, head_right):
    """플라스마 탄: 앞쪽이 밝고 뒤로 갈수록 가늘어지는 물방울"""
    cv = Canvas(w, h)
    cy = (h - 1) / 2
    for y in range(h):
        for x in range(w):
            u = (x + .5) / w               # 0 = 뒤, 1 = 앞
            half = (h / 2) * (min(1, (u / .72)) ** .75 if u < .72 else math.sqrt(max(0, 1 - ((u - .72) / .28) ** 2)))
            d = abs(y - cy) / max(.01, half)
            if d > 1 or half < .45:
                continue
            v = (1 - d ** 1.6) * (.42 + .58 * min(1, u / .7)) * (1 if u < .86 else .92)
            cv.set(x, y, rmp[max(0, min(5, int(v * 6.2)))])
    return cv if head_right else cv.flip_x()


def orb(n, rmp):
    cv = Canvas(n, n)
    c = n / 2
    R = n / 2 - 2
    for y in range(n):
        for x in range(n):
            d = math.hypot(x + .5 - c, y + .5 - c)
            if d <= R:
                k = d / R
                i = 5 if k < .42 else 4 if k < .62 else 3 if k < .84 else 1
                cv.set(x, y, rmp[i])
            elif d <= R + 1.1:
                cv.set(x, y, (*rmp[0][:3], 255))
            elif d <= R + 2.1:
                cv.set(x, y, (*rmp[3][:3], 90))
    cv.set(int(c - R * .4), int(c - R * .5), (255, 255, 255, 255))
    return cv


def lightning():
    """필살기 번개 아이템"""
    cv = Canvas(30, 38)
    p = Pen(cv, 15, 19)
    pts = [(1, -17), (10, -17), (4.6, -4.5), (11, -4.5), (-6.4, 17), (-2.2, 2), (-10, 2)]
    p.poly(pts, ramp('d8860c', 'f2a516', 'ffc426', 'ffd94a', 'ffee90', 'fffbe0'), 'v', .95, .12)
    # 왼쪽 위 빛
    p.path([(1, -16), (-8.4, 1)], hx('fffbe0'))
    p.path([(2, -16), (-6.6, 1)], hx('fff2a8'))
    p.path([(3.8, -3.6), (9, -3.6)], hx('fff2a8'))
    cv.outline(hx('3a1c00'), True)
    cv.outline(OUT)
    return cv


HEART = ramp('5a0418', 'a00c24', 'd81c34', 'ff3c50', 'ff8078', 'ffd0c0')
HEART_OFF = ramp('0c0f1a', '12162a', '181e34', '1e2640', '242e4c', '2c3858')


def heart(n, on=True, edge=OUT):
    """하트: 두 원 + 아래로 모이는 뾰족한 끝 (n = 가로 도트 수, 홀수). 왼쪽 위가 밝다"""
    w, h = n, int(round(n * .9))
    cv = Canvas(w + 2, h + 2)
    r = n / 4 + .35
    c = (n - 1) / 2
    lx, rx, cy = r - .5, n - .5 - r, r - .4
    rmp = HEART if on else HEART_OFF
    for y in range(h):
        for x in range(w):
            in_lobe = math.hypot(x - lx, y - cy) <= r or math.hypot(x - rx, y - cy) <= r
            k = (y - cy) / (h - 1 - cy)          # 아래 뾰족한 부분
            in_tip = 0 <= k <= 1 and abs(x - c) <= (c + .2) * (1 - k ** 1.35) + .3
            if not (in_lobe or in_tip):
                continue
            d = math.hypot(x - lx * .95, y - cy * .75) / (n * .92)
            cv.set(x + 1, y + 1, rmp[max(0, min(4, int(4.7 - d * 4.6)))])
    if on:      # 반짝이는 점
        s = max(1, n // 11)
        for q in range(s + 1):
            for p in range(s + (1 if q == 0 else 0)):
                cv.set(int(lx * .8) + 1 + p - q // 2, int(cy * .62) + 1 + q, HEART[5])
    cv.outline(edge)
    return cv


def heart_item():
    """목숨 아이템: 큰 하트에 금색 테두리"""
    cv = heart(27)
    o = Canvas(cv.w + 4, cv.h + 4)
    o.paste(cv, 2, 2)
    o.outline(hx('ffb42a'), True)
    o.outline(hx('5a2404'))
    return o


def energy():
    """HUD 필살기 게이지: 금색 테두리 안에 번개가 든 동그란 에너지 코어"""
    n = 44
    cv = Canvas(n, n)
    c = n / 2
    for y in range(n):
        for x in range(n):
            dx, dy = x + .5 - c, y + .5 - c
            d = math.hypot(dx, dy)
            if d > 20.5:
                continue
            if d > 19.4:
                col = OUT
            elif d > 16.4:   # 금속 테
                a = (-dx - dy) / (d * 1.4142)
                col = GOLD[max(0, min(5, int((a * .5 + .5) * 4.6 + .8)))]
            elif d > 15.4:
                col = GOLD[0]
            else:            # 안쪽 구슬
                k = math.hypot(dx + 4, dy + 5) / 21
                col = ramp('fff2a8', 'ffd94a', 'ffb91e', 'f59a10', 'd8760a', 'a65206')[max(0, min(5, int(k * 6.4)))]
            cv.set(x, y, col)
    p = Pen(cv, c, c)
    b = [(1, -11), (6.4, -11), (3, -2.6), (7, -2.6), (-4.2, 11), (-1.4, 1.6), (-6.4, 1.6)]
    p.poly([(x + .8, y + 1) for x, y in b], [hx('8a4204')])
    p.poly(b, [hx('fffbe0')])
    for a in range(0, 360, 60):
        r = math.radians(a + 30)
        cv.set(int(c + math.cos(r) * 18), int(c + math.sin(r) * 18), GOLD[5])
    return cv


def capsule():
    """듀얼샷 아이템: 빨강·파랑 반반 캡슐 + 금속 고리 (원본의 두 색 유지)"""
    w, h = 36, 18
    cv = Canvas(w, h)
    cy = h / 2
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            px, py = x + .5, y + .5 - cy
            r = cy - 1.2
            ex = max(0, (r + 1.5) - px, px - (w - r - 1.5))
            if math.hypot(ex, py) > r:
                continue
            u = py / r
            t = max(0.0, 1 - abs(u + .3) ** 1.4)
            rm = RED if x < w / 2 else BLUE
            cv.set(x, y, rm[max(0, min(5, int(.8 + t * 4.4)))])
    for x in range(15, 21):      # 가운데 고리
        for y in range(1, h - 1):
            u = (y + .5 - cy) / (cy - 1)
            t = max(0.0, 1 - abs(u + .3) ** 1.4)
            cv.set(x, y, OUT if x in (15, 20) else STEEL[max(1, min(5, int(1 + t * 4.6)))])
    # 쌍발 표시: 양쪽에 화살촉
    for sx, x0, col in ((-1, 10, CREAM[5]), (1, 25, CREAM[5])):
        for q in range(3):
            cv.set(x0 - sx * q, 6 + 2 - q, col)
            cv.set(x0 - sx * q, 9 + q, col)
    for x in range(6, 13):
        cv.set(x, 3, RED[5])
    for x in range(23, 30):
        cv.set(x, 3, BLUE[5])
    cv.outline()
    return cv


def laser():
    """필살기 레이저: 왼쪽이 총구. 흰 심지 + 노랑·주황 겹 + 튀는 불꽃"""
    random.seed(7)
    w, h = 712, 96
    cv = Canvas(w, h)
    cy = h / 2
    phase = [random.uniform(0, 6.28) for _ in range(6)]
    cols = [hx('d8430a', 210), hx('ff7a12'), hx('ffb42a'), hx('ffe06a'), hx('fffbe6')]
    for x in range(w):
        k = x // 4 * 4   # 4칸 단위로 끊어 도트 느낌
        wob = 1.6 * math.sin(k * .19 + phase[0]) + 1.2 * math.sin(k * .073 + phase[1]) + random.Random(k).uniform(-1, 1)
        muzzle = max(0.0, 1 - x / 44.0)
        end = 1.0
        radii = [22 + wob, 18 + wob * .8, 13.5 + wob * .5, 9 + wob * .2, 5]
        for r, c in zip(radii, cols):
            r = (r + 18 * muzzle ** 1.5) * end
            if x < 26:
                r *= math.sqrt(max(0, 1 - ((26 - x) / 26) ** 2))
            for y in range(int(cy - r), int(cy + r)):
                cv.set(x, y, c)
    # 심지 안쪽 흐르는 무늬
    for _ in range(26):
        x, y, l = random.randrange(30, w - 60), random.randrange(-7, 7), random.randrange(12, 46)
        for i in range(l):
            cv.set(x + i, int(cy + y), hx('ffffff'))
    # 튀는 불꽃 조각
    for _ in range(150):
        x = random.randrange(4, w - 6)
        d = random.randrange(25, 45)
        y = int(cy + (d if random.random() < .5 else -d))
        s = random.choice((2, 2, 3))
        c = random.choice((hx('ff7a12'), hx('ffb42a'), hx('ffe06a')))
        for b in range(s):
            for a in range(s + random.randrange(0, 4)):
                cv.set(x + a, y + b, c)
    return cv


def boom(k=1.0, seed=4):
    """폭발 (k = 크기 배율)"""
    random.seed(seed)
    n = int(80 * k)
    cv = Canvas(n, n)
    c = n / 2
    lobes = []
    for i in range(15):
        a = i / 15 * math.tau + random.uniform(-.12, .12)
        r = random.uniform(15, 21.5) * k
        lobes.append((c + math.cos(a) * r, c + math.sin(a) * r, random.uniform(6, 11.5) * k))
    cols = ramp('7a0f06', 'c2280a', 'f0560e', 'ff8c1c', 'ffc23a', 'ffee9a', 'fffdf0')

    def layer(grow, col, pull=1.0):
        for y in range(n):
            for x in range(n):
                if any((x + .5 - (c + (lx - c) * pull)) ** 2 + (y + .5 - (c + (ly - c) * pull)) ** 2 <= max(0, lr + grow * k) ** 2 for lx, ly, lr in lobes):
                    cv.set(x, y, col)
    layer(1.6, cols[0])
    layer(0, cols[1])
    layer(-2, cols[2], .92)
    layer(-3.4, cols[3], .78)
    layer(-4.4, cols[4], .58)
    layer(-5, cols[5], .36)
    layer(-5.2, cols[6], .16)
    # 덩어리마다 윗쪽 밝은 면
    for lx, ly, lr in lobes:
        for q in range(int(3 * k)):
            cv.set(int(lx - lr * .3 + q), int(ly - lr * .45), cols[4])
    # 파편과 불티
    for i in range(int(44 * k)):
        a, r = random.uniform(0, math.tau), random.uniform(28, 38) * k
        x, y = int(c + math.cos(a) * r), int(c + math.sin(a) * r)
        s = random.choice((1, 1, 2, 2, 3))
        col = random.choice((cols[1], cols[2], cols[3], cols[4]))
        for b in range(s):
            for q in range(s):
                if cv.get(x + q, y + b) is None:
                    cv.set(x + q, y + b, col)
    return cv


ORB_RED = ramp('5a0818', 'c0102c', 'e8203c', 'ff4a58', 'ffb0a8', 'ffffff')
ORB_VIOLET = ramp('260a5a', '5a1cb8', '7c34e0', 'a45cff', 'dcb8ff', 'ffffff')
BOLT_BLUE = ramp('0a1a6a', '1040b8', '1a78ea', '34b4ff', '9ceaff', 'f4ffff')
BOLT_RED = ramp('5a0808', 'a01010', 'e02a14', 'ff6a1c', 'ffc050', 'fff8dc')
BOLT_GOLD = ramp('8c2a04', 'd8500a', 'ff7e14', 'ffa62c', 'ffdc70', 'fffbe6')


def all_items():
    return {
        'Bullet1': bolt(20, 7, BOLT_GOLD, True),
        'EnemyBullet': bolt(36, 12, BOLT_BLUE, False),
        'SecondBullt': bolt(32, 11, BOLT_RED, False),
        'OrbRed': orb(24, ORB_RED),
        'OrbViolet': orb(18, ORB_VIOLET),
        'Special': lightning(),
        'Heart': heart_item(),
        'Energy': energy(),
        'BossBullet': capsule(),
        'Boom': boom(),
        'Lazer': laser(),
    }


if __name__ == '__main__':
    import sys
    bg = Canvas(330, 150, hx('10121f'))
    it = all_items()
    x = 4
    for k in ('Boom', 'Energy', 'Special', 'BossBullet', 'OrbRed', 'OrbViolet'):
        bg.paste(it[k], x, 4)
        x += it[k].w + 6
    y = 60
    for k in ('Bullet1', 'EnemyBullet', 'SecondBullt'):
        bg.paste(it[k], 100 + 60 * ('Bullet1', 'EnemyBullet', 'SecondBullt').index(k), y)
    l = it['Lazer']
    bg.paste(l.crop(0, 16, 326, 80), 2, 86)
    bg.save(sys.argv[1] + '/pv_items.png', 5)
    import font
    f = Canvas(330, 60, hx('05060c'))
    font.draw(f, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 150, 6)
    font.draw(f, '0123456789 *!-/', 80, 24, style=font.ICE)
    font.draw(f, 'RESOLUTION', 230, 24, style=font.CRIMSON)
    font.draw(f, 'START', 60, 40, size=2)
    f.save(sys.argv[1] + '/pv_font.png', 5)

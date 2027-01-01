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
    """총 강화 아이템: 빨강·파랑 반반 캡슐 (원본의 두 색 유지) + 가운데 금속판의 P 글자"""
    import font
    w, h = 40, 20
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
    for x in range(12, 28):      # 가운데 판
        for y in range(1, h - 1):
            u = (y + .5 - cy) / (cy - 1)
            t = max(0.0, 1 - abs(u + .3) ** 1.4)
            cv.set(x, y, OUT if x in (12, 27) else STEEL[max(0, min(3, int(t * 3.6)))])
    font.draw(cv, 'P', w / 2, 5, glow_r=2, glow_a=.7)
    # 위쪽 화살촉: 강화
    for sx, x0 in ((-1, 7), (1, 32)):
        for q in range(3):
            for yy in (6, 10):
                cv.set(x0 - q, yy + q, CREAM[5])
                cv.set(x0 + q, yy + q, CREAM[5])
    for x in range(6, 11):
        cv.set(x, 3, RED[5])
    for x in range(29, 34):
        cv.set(x, 3, BLUE[5])
    cv.outline()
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
# 금색·노랑·주황은 코인과 내 총알만 쓴다. 적 탄은 빨강·분홍·보라·파랑·하늘·초록
BOLT_RED = ramp('5a0418', 'a80c2c', 'ea1c44', 'ff4a68', 'ffb4c0', 'ffffff')


ORB_PINK = ramp('5a0638', 'c0106e', 'f02c94', 'ff62b8', 'ffc0e2', 'ffffff')
ORB_CYAN = ramp('053a5a', '0a6cb0', '12a0e0', '3cd0f8', 'b0f4ff', 'ffffff')
ORB_GREEN = ramp('064a24', '0c8a3a', '1cc050', '5ce87a', 'c4ffc8', 'ffffff')
ORB_BLUE = ramp('0a1458', '1c34b8', '3058f4', '6c94ff', 'ccdaff', 'ffffff')


def dot(n, rmp):
    """작고 또렷한 탄막용 둥근 탄: 어두운 테두리 + 진한 색 고리 + 하얀 속"""
    cv = Canvas(n, n)
    c = n / 2
    R = n / 2 - 1
    for y in range(n):
        for x in range(n):
            d = math.hypot(x + .5 - c, y + .5 - c)
            if d <= R - 1:
                k = d / (R - 1)
                cv.set(x, y, rmp[5 if k < .5 else 4 if k < .66 else 3 if k < .86 else 2])
            elif d <= R:
                cv.set(x, y, (*rmp[0][:3], 255))
            elif d <= R + .9:
                cv.set(x, y, (*rmp[3][:3], 80))
    return cv


def rice(w, h, rmp):
    """앞뒤가 뾰족한 쌀알 탄"""
    cv = Canvas(w, h)
    for y in range(h):
        for x in range(w):
            u = (x + .5 - w / 2) / (w / 2 - .5)
            half = (h / 2 - .3) * max(0, 1 - abs(u) ** 2.4) ** .6
            d = abs(y + .5 - h / 2)
            if half <= .3 or d > half:
                continue
            k = max(d / half, abs(u) ** 1.6)
            cv.set(x, y, rmp[5 if k < .42 else 4 if k < .6 else 3 if k < .78 else 1])
    return cv


# 내 총알: 금색은 코인만 쓰고, 총알은 은백색과 연두색으로 (한눈에 구분되게)
SHOT_WHITE = ramp('3a4468', '6878a4', '9cb0d8', 'ccdcf6', 'f0f6ff', 'ffffff')
SHOT_LIME = ramp('3a6a04', '6cb010', 'a8ec30', 'ccff70', 'ecffc0', 'ffffff')
SHOT_GREEN = ramp('0a6a34', '12a04a', '2cd868', '78f898', 'd0ffd8', 'ffffff')
SHOT_CYAN = ramp('0a4a8a', '1478c8', '24b4f0', '70e4ff', 'd0faff', 'ffffff')
SHOT_FIRE = ramp('7a1804', 'c83808', 'ff6a10', 'ffa030', 'ffe080', 'ffffff')


def shell():
    """캐논 포탄: 큰 불덩이와 꼬리"""
    cv = bolt(38, 20, SHOT_FIRE, True)
    r = random.Random(5)
    for _ in range(26):
        x = r.randrange(0, 18)
        y = int(10 + r.uniform(-1, 1) * (2 + x * .4))
        cv.set(x, y, SHOT_FIRE[r.choice((1, 2, 3))])
    return cv


def missile():
    """유도탄: 분홍 띠를 두른 작은 미사일 (오른쪽이 앞)"""
    cv = Canvas(24, 11)
    for x in range(7, 23):
        half = 2.6 if x < 17 else 2.6 * math.sqrt(max(0, 1 - ((x - 17) / 6) ** 2))
        for y in range(11):
            d = abs(y - 5)
            if d <= half:
                cv.set(x, y, (WHITE if x < 17 else hx_ramp_pink())[max(0, min(5, int(4.6 - (y - 3) * .8)))])
    for x in (10, 11):
        for y in range(3, 8):
            cv.set(x, y, ORB_PINK[2])
    for i in range(4):          # 꼬리 날개
        for s in (-1, 1):
            cv.set(7 + i, 5 + s * (6 - i) if 0 <= 5 + s * (6 - i) < 11 else 5 + s * 5, ORB_PINK[1])
            cv.set(7 + i, 5 + s * 3, ORB_PINK[2])
    cv.outline()
    for x in range(0, 7):       # 불꽃
        h = int((x / 7) * 2.4)
        for y in range(5 - h, 6 + h):
            cv.set(x, y, SHOT_FIRE[min(5, 2 + x // 2)])
    return cv


def hx_ramp_pink():
    return ORB_PINK


def hitbox():
    """피격 판정 점: 빨간 테두리의 하얀 알갱이"""
    n = 14
    cv = Canvas(n, n)
    for y in range(n):
        for x in range(n):
            d = math.hypot(x + .5 - 7, y + .5 - 7)
            if d <= 3.6:
                cv.set(x, y, (255, 255, 255, 255))
            elif d <= 5.2:
                cv.set(x, y, hx('ff2c50'))
            elif d <= 6.4:
                cv.set(x, y, hx('2a0410', 230))
    return cv


def focus_ring():
    """저속 이동 중 기체를 도는 조준 고리"""
    n = 76
    cv = Canvas(n, n)
    for y in range(n):
        for x in range(n):
            dx, dy = x + .5 - n / 2, y + .5 - n / 2
            d, a = math.hypot(dx, dy), (math.degrees(math.atan2(dy, dx)) + 360) % 90
            if 33 <= d <= 35.2 and 14 < a < 76:
                cv.set(x, y, hx('bff4ff'))
            elif 28 <= d <= 29.4 and int(a / 6) % 2 == 0:
                cv.set(x, y, hx('5cc8ff', 170))
            elif 30 <= d <= 37.4 and (a < 3 or a > 87):
                cv.set(x, y, hx('ffffff'))
    return cv


COIN = ramp('6a3200', 'b46406', 'ee9c10', 'ffc828', 'ffe670', 'fffbe0')
COIN_FACE = ("....#....", "....#....", "...###...", "#########", ".#######.", "..#####..", "..#####..", ".###.###.", ".#.....#.")


def coin(n=17):
    """코인: 두꺼운 테두리와 별이 새겨진 금화. 둥글고 속이 하얀 적 탄과 헷갈리지 않게 어두운 윤곽에 납작한 색"""
    cv = Canvas(n + 2, n + 2)
    c = (n + 2) / 2
    R = n / 2
    for y in range(cv.h):
        for x in range(cv.w):
            dx, dy = x + .5 - c, y + .5 - c
            d = math.hypot(dx, dy)
            if d > R + .9:
                continue
            lit = (-dx - dy) / (max(d, .1) * 1.4142)      # 왼쪽 위가 밝음
            if d > R - .1:
                col = hx('2a1200')
            elif d > R - 2.1:
                col = COIN[5 if lit > .55 else 4 if lit > -.1 else 3 if lit > -.6 else 2]
            elif d > R - 3.1:
                col = COIN[1]
            else:
                col = COIN[2] if dx + dy > 1 else COIN[3]
            cv.set(x, y, col)
    x0 = (cv.w - 9) // 2
    for pas in (0, 1):
        for j, row in enumerate(COIN_FACE):
            for i, ch in enumerate(row):
                if ch == '#':
                    cv.set(x0 + i + (1 - pas), x0 + j + (1 - pas), COIN[1] if pas == 0 else COIN[5] if j < 5 else COIN[4])
    return cv


MEDALS = (ramp('10131f', '1c2236', '2a3350', '3a466a', '4e5c86', '6a78a4'),          # 잠김
          ramp('3a1604', '7a3408', 'b85c18', 'e08a3c', 'f8b878', 'ffe4c4'),          # 동
          ramp('2a3044', '56627e', '8a98b4', 'b8c4da', 'e0e8f4', 'ffffff'),          # 은
          COIN)                                                                      # 금
MEDAL_RIBBON = ((hx('232a44'), hx('343e62')), (hx('a8202c'), hx('f0e8e0')), (hx('1a5cc8'), hx('f0e8e0')), (hx('c81c34'), hx('ffe670')))


def medal(tier, n=19):
    """도전 과제 메달: 리본에 매달린 둥근 메달 (0 잠김, 1 동, 2 은, 3 금)"""
    rmp = MEDALS[tier]
    band, stripe = MEDAL_RIBBON[tier]
    cv = Canvas(n + 4, n + 13)
    c = cv.w / 2
    top = 11
    # 리본: 아래로 갈수록 좁아지는 띠와 가운데 줄
    for y in range(top + 3):
        half = 7.5 - y * .32
        for x in range(cv.w):
            dx = x + .5 - c
            if abs(dx) > half:
                continue
            cv.set(x, y, hx('0b0b14') if abs(dx) > half - 1 or y == 0 else stripe if abs(dx) < 1.6 else band)
    R = n / 2
    cy = top + R + .5
    for y in range(cv.h):
        for x in range(cv.w):
            dx, dy = x + .5 - c, y + .5 - cy
            d = math.hypot(dx, dy)
            if d > R + .9:
                continue
            lit = (-dx - dy) / (max(d, .1) * 1.4142)
            if d > R - .1:
                col = hx('0b0b14')
            elif d > R - 2.1:
                col = rmp[5 if lit > .55 else 4 if lit > -.1 else 3 if lit > -.6 else 2]
            elif d > R - 3.1:
                col = rmp[1]
            else:
                col = rmp[2] if dx + dy > 1 else rmp[3]
            cv.set(x, y, col)
    x0 = int(c - 4.5)
    y0 = int(cy - 4.5)
    for pas in (0, 1):
        for j, row in enumerate(COIN_FACE):
            for i, ch in enumerate(row):
                if ch == '#':
                    cv.set(x0 + i + (1 - pas), y0 + j + (1 - pas), rmp[1] if pas == 0 else rmp[5] if j < 5 else rmp[4])
    return cv


def arrow(w=20, h=26):
    """기체를 넘겨 보는 화살표 (왼쪽을 가리킴. 오른쪽은 뒤집어 씀)"""
    cv = Canvas(w, h)

    def inside(x, y):
        if x < 1 or x > w - 2:
            return False
        return abs(y + .5 - h / 2) <= (x - 1) / (w - 3) * (h / 2 - 1)

    for y in range(h):
        for x in range(w):
            if not inside(x, y):
                continue
            edge = not all(inside(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            cv.set(x, y, hx('3a0a04') if edge else mix(hx('ffd45e'), hx('ff7a12'), y / h))
    return cv


def shard():
    """지워진 탄이 바뀐 점수 조각: 옅은 네 갈래 반짝임 (필살기는 채우지 않음)"""
    n = 11
    cv = Canvas(n, n)
    for k in range(-5, 6):
        a = 1 - abs(k) / 6
        c = mix(hx('8fb4e8'), hx('ffffff'), a)
        cv.set(5 + k, 5, (*c[:3], int(255 * a ** .7)))
        cv.set(5, 5 + k, (*c[:3], int(255 * a ** .7)))
    for dx, dy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        cv.set(5 + dx, 5 + dy, (*hx('cfe0ff')[:3], 200))
    return cv


def marker():
    """화면 아래의 보스 위치 표시: 위로 솟은 붉은 화살촉"""
    w, h = 31, 13
    cv = Canvas(w, h)
    for y in range(h):
        half = 1 + y * 1.1
        for x in range(w):
            d = abs(x - 15)
            if d <= half:
                e = d > half - 1.4 or y >= h - 1
                cv.set(x, y, ORB_RED[4] if e else ORB_RED[2 + (y < 6)])
    return cv


def item_line():
    """아이템 회수선: 플레이 영역 폭의 점선"""
    cv = Canvas(405, 2)
    for x in range(405):
        if (x + 3) % 12 < 7:
            for y in range(2):
                cv.set(x, y, hx('ffffff'))
    return cv


def shots():
    """무기별 총알 (WeaponType 순서와 같은 이름)"""
    return {
        'Vulcan': bolt(20, 7, SHOT_WHITE, True),
        'Gatling': bolt(17, 5, SHOT_LIME, True),
        'Cannon': shell(),
        'Spread': bolt(15, 9, SHOT_GREEN, True),
        'Homing': missile(),
        'Lance': rice(58, 8, SHOT_CYAN),
    }


def danmaku():
    """적 탄막용 탄"""
    return {
        'DotPink': dot(14, ORB_PINK),
        'DotCyan': dot(14, ORB_CYAN),
        'DotGreen': dot(13, ORB_GREEN),
        'DotBlue': dot(13, ORB_BLUE),
        'RiceRed': rice(21, 10, ORB_RED),
        'RiceViolet': rice(21, 10, ORB_VIOLET),
    }


def all_items():
    return {
        'Bullet1': bolt(20, 7, SHOT_WHITE, True),
        'EnemyBullet': bolt(36, 12, BOLT_BLUE, False),
        'SecondBullt': bolt(32, 11, BOLT_RED, False),
        'OrbRed': orb(24, ORB_RED),
        'OrbViolet': orb(18, ORB_VIOLET),
        'Special': lightning(),
        'Heart': heart_item(),
        'Energy': energy(),
        'BossBullet': capsule(),
        'Boom': boom(),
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
    bg.save(sys.argv[1] + '/pv_items.png', 5)
    import font
    f = Canvas(330, 60, hx('05060c'))
    font.draw(f, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 150, 6)
    font.draw(f, '0123456789 *!-/', 80, 24, style=font.ICE)
    font.draw(f, 'RESOLUTION', 230, 24, style=font.CRIMSON)
    font.draw(f, 'START', 60, 40, size=2)
    f.save(sys.argv[1] + '/pv_font.png', 5)

"""작은 도트 그림 라이브러리 (파이썬 기본 라이브러리만 사용).

도형(다각형)을 낮은 해상도 캔버스에 찍고, 계단식 색(램프)으로 칠한 뒤
정수 배로 키워 PNG로 저장한다. 좌표는 오른쪽 +x, 아래 +y.
"""
import math
import struct
import zlib


def hx(s, a=255):
    s = s.lstrip('#')
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def ramp(*cols):
    return [hx(c) for c in cols]


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(4))


# ───── 색 (원본 그림에서 가져온 색 계열) ─────
OUT = hx('0b0b14')
CHAR = ramp('17171f', '262832', '383b47', '4f5361', '6d7282', '969cab')
GOLD = ramp('4a2806', '8a4d0c', 'c87c16', 'eda92e', 'ffd45e', 'fff0b0')
CYAN = ramp('04242e', '085062', '0e8a9c', '27c9d4', '8af6f4', 'f0ffff')
WHITE = ramp('2f3548', '66708c', '98a3bc', 'c6cedd', 'e8edf5', 'ffffff')
BLUE = ramp('081c3a', '0d3a74', '145fae', '2a90e0', '7cc8fa', 'dff4ff')
RED = ramp('30050d', '640b14', '9c151b', 'cf2a22', 'f2563a', 'ffa070')
CREAM = ramp('563824', '94694a', 'c79c6e', 'e6c795', 'f7e6be', 'fffaea')
STEEL = ramp('14151c', '24262f', '3a3d48', '575b68', '7e8390', 'b0b5c0')
ORANGE = ramp('3a0a04', '8c1c06', 'd8430a', 'ff7a12', 'ffb42a', 'fff0a0')
FIRE_RED = ramp('5a0808', 'a81010', 'e82818', 'ff6a28', 'ffc050', 'fff4c0')
FIRE_CYAN = ramp('053a56', '0a6c94', '12a8cc', '3ce0ee', 'b0fcff', 'ffffff')


class Canvas:
    def __init__(self, w, h, fill=None):
        self.w, self.h = w, h
        self.px = [fill] * (w * h)

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[y * self.w + x]
        return None

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y * self.w + x] = c

    def blend(self, x, y, c, a=None):
        """c를 투명도 a(0~1)로 겹쳐 칠함"""
        if not (0 <= x < self.w and 0 <= y < self.h):
            return
        if a is None:
            a = c[3] / 255
        if a <= 0:
            return
        i = y * self.w + x
        d = self.px[i]
        if d is None:
            self.px[i] = (c[0], c[1], c[2], int(255 * min(1, a)))
            return
        da = d[3] / 255
        oa = a + da * (1 - a)
        self.px[i] = tuple(int((c[k] * a + d[k] * da * (1 - a)) / oa) for k in range(3)) + (int(255 * oa),)

    def add(self, x, y, c, a=1.0):
        """빛처럼 더하기"""
        if not (0 <= x < self.w and 0 <= y < self.h) or a <= 0:
            return
        i = y * self.w + x
        d = self.px[i] or (0, 0, 0, 0)
        self.px[i] = tuple(min(255, int(d[k] + c[k] * a)) for k in range(3)) + (max(d[3], int(255 * min(1, a))),)

    # ───── 합성·변환 ─────
    def paste(self, o, x0, y0, alpha=1.0, tint=None, tint_amount=0.0):
        for y in range(o.h):
            for x in range(o.w):
                c = o.px[y * o.w + x]
                if c is None or c[3] == 0:
                    continue
                if tint is not None:
                    c = mix(c, (tint[0], tint[1], tint[2], c[3]), tint_amount)
                a = c[3] / 255 * alpha
                if a >= 0.999:
                    self.set(x0 + x, y0 + y, c)
                else:
                    self.blend(x0 + x, y0 + y, c, a)

    def rot_cw(self):
        o = Canvas(self.h, self.w)
        for y in range(self.h):
            for x in range(self.w):
                o.px[x * o.w + (self.h - 1 - y)] = self.px[y * self.w + x]
        return o

    def rot_ccw(self):
        o = Canvas(self.h, self.w)
        for y in range(self.h):
            for x in range(self.w):
                o.px[(self.w - 1 - x) * o.w + y] = self.px[y * self.w + x]
        return o

    def flip_x(self):
        o = Canvas(self.w, self.h)
        for y in range(self.h):
            o.px[y * self.w:(y + 1) * self.w] = self.px[y * self.w:(y + 1) * self.w][::-1]
        return o

    def bbox(self):
        xs = [i % self.w for i, c in enumerate(self.px) if c and c[3]]
        ys = [i // self.w for i, c in enumerate(self.px) if c and c[3]]
        return (min(xs), min(ys), max(xs) + 1, max(ys) + 1) if xs else (0, 0, 1, 1)

    def crop(self, x0, y0, x1, y1):
        o = Canvas(x1 - x0, y1 - y0)
        for y in range(o.h):
            for x in range(o.w):
                o.px[y * o.w + x] = self.get(x0 + x, y0 + y)
        return o

    def outline(self, color=OUT, diagonal=False):
        """그림 바깥 둘레에 1픽셀 외곽선"""
        n = [(1, 0), (-1, 0), (0, 1), (0, -1)]
        if diagonal:
            n += [(1, 1), (-1, 1), (1, -1), (-1, -1)]
        add = []
        for y in range(self.h):
            for x in range(self.w):
                c = self.px[y * self.w + x]
                if c and c[3] > 200:
                    continue
                if any((self.get(x + dx, y + dy) or (0, 0, 0, 0))[3] > 200 for dx, dy in n):
                    add.append((x, y))
        for x, y in add:
            self.set(x, y, color)

    def save(self, path, scale=1):
        w, h = self.w * scale, self.h * scale
        raw = bytearray()
        for y in range(self.h):
            row = bytearray()
            for x in range(self.w):
                c = self.px[y * self.w + x] or (0, 0, 0, 0)
                row += bytes(c) * scale
            line = b'\x00' + bytes(row)
            raw += line * scale

        def chunk(t, d):
            return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
        with open(path, 'wb') as f:
            f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
                    + chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b''))


# ───── 변환이 적용되는 그리기 (우주선은 앞이 위(-y)를 향하게 그림) ─────
class Pen:
    """로컬 좌표 → 캔버스 좌표. 같은 우주선을 아무 크기·각도로 그릴 수 있다."""

    def __init__(self, cv, cx, cy, scale=1.0, angle=0.0, squash=1.0, dark=0.0, tint=None, tint_amount=0.0):
        self.cv, self.cx, self.cy, self.s = cv, cx, cy, scale
        self.a = math.radians(angle)
        self.squash = squash
        self.dark, self.tint, self.tint_amount = dark, tint, tint_amount

    def tr(self, p):
        x, y = p[0] * self.s * self.squash, p[1] * self.s
        c, s = math.cos(self.a), math.sin(self.a)
        return (self.cx + x * c - y * s, self.cy + x * s + y * c)

    def inv(self, X, Y):
        dx, dy = X - self.cx, Y - self.cy
        c, s = math.cos(self.a), math.sin(self.a)
        return ((dx * c + dy * s) / self.s / self.squash, (-dx * s + dy * c) / self.s)

    def col(self, c):
        if self.dark:
            c = mix(c, (0, 0, 0, c[3]), self.dark)
        if self.tint:
            c = mix(c, (*self.tint[:3], c[3]), self.tint_amount)
        return c

    def mask(self, pts):
        q = [self.tr(p) for p in pts]
        y0 = max(0, int(math.floor(min(p[1] for p in q))))
        y1 = min(self.cv.h - 1, int(math.ceil(max(p[1] for p in q))))
        m = set()
        for y in range(y0, y1 + 1):
            Y = y + 0.5
            xs = []
            for i in range(len(q)):
                (ax, ay), (bx, by) = q[i], q[(i + 1) % len(q)]
                if (ay <= Y) != (by <= Y):
                    xs.append(ax + (Y - ay) * (bx - ax) / (by - ay))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                for x in range(max(0, int(math.ceil(xs[i] - 0.5))), min(self.cv.w - 1, int(math.floor(xs[i + 1] - 0.5))) + 1):
                    m.add((x, y))
        return m

    def poly(self, pts, rmp, shade='flat', t=0.5, t2=None, edge=None, bevel=0.0, light=-0.25, mirror=False):
        """다각형 칠하기.
        shade: flat(t) | v(위→아래 t→t2) | h(중심→바깥 t→t2) | cyl(원통, 가운데 밝음)
        edge : 테두리 램프 번호(어두운 테두리), bevel: 위쪽 모서리 밝게
        """
        if mirror:
            self.poly(pts, rmp, shade, t, t2, edge, bevel, light)
            self.poly([(-x, y) for x, y in pts], rmp, shade, t, t2, edge, bevel, light)
            return
        if t2 is None:
            t2 = t
        m = self.mask(pts)
        if not m:
            return
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        # 원통 음영은 줄마다 실제 폭을 사용
        n = len(rmp)
        spans = {}
        if shade == 'cyl':
            for i in range(81):
                yy = y0 + (y1 - y0) * i / 80
                cr = []
                for k in range(len(pts)):
                    (ax, ay), (bx, by) = pts[k], pts[(k + 1) % len(pts)]
                    if (ay <= yy) != (by <= yy):
                        cr.append(ax + (yy - ay) * (bx - ax) / (by - ay))
                spans[i] = (min(cr), max(cr)) if len(cr) > 1 else None
        for (x, y) in m:
            lx, ly = self.inv(x + 0.5, y + 0.5)
            if shade == 'v':
                v = t + (t2 - t) * ((ly - y0) / (y1 - y0 or 1))
            elif shade == 'h':
                far = max(abs(x0), abs(x1))
                near = 0 if x0 < 0 < x1 else min(abs(x0), abs(x1))
                v = t + (t2 - t) * ((abs(lx) - near) / (far - near or 1))
            elif shade == 'cyl':
                sp = spans[max(0, min(80, int((ly - y0) / (y1 - y0 or 1) * 80)))]
                u = 0.0 if not sp or sp[1] - sp[0] < 1e-6 else (lx - (sp[0] + sp[1]) / 2) / ((sp[1] - sp[0]) / 2)
                v = t + (t2 - t) * max(0.0, 1 - abs(u - light) ** 1.5)
            else:
                v = t
            if bevel:
                if (x, y - 1) not in m or (x - 1, y) not in m:
                    v += bevel
                elif (x, y + 1) not in m or (x + 1, y) not in m:
                    v -= bevel
            if edge is not None and any(q not in m for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))):
                c = rmp[edge] if isinstance(edge, int) else edge
            else:
                c = rmp[max(0, min(n - 1, int(v * n)))]
            self.cv.set(x, y, self.col(c))

    def line(self, a, b, color, mirror=False, width=0.0):
        if mirror:
            self.line(a, b, color, width=width)
            self.line((-a[0], a[1]), (-b[0], b[1]), color, width=width)
            return
        (x0, y0), (x1, y1) = self.tr(a), self.tr(b)
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * 1.5) + 1
        color = self.col(color)
        r = width * self.s / 2
        for i in range(n + 1):
            x, y = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
            if r <= 0.6:
                self.cv.set(int(math.floor(x)), int(math.floor(y)), color)
            else:
                for yy in range(int(y - r), int(y + r) + 1):
                    for xx in range(int(x - r), int(x + r) + 1):
                        if (xx + .5 - x) ** 2 + (yy + .5 - y) ** 2 <= r * r:
                            self.cv.set(xx, yy, color)

    def path(self, pts, color, mirror=False, closed=False, width=0.0):
        for i in range(len(pts) - (0 if closed else 1)):
            self.line(pts[i], pts[(i + 1) % len(pts)], color, mirror, width)

    def dot(self, x, y, color, r=0.0, mirror=False):
        if mirror:
            self.dot(x, y, color, r)
            self.dot(-x, y, color, r)
            return
        X, Y = self.tr((x, y))
        R = r * self.s
        color = self.col(color)
        if R <= 0.7:
            self.cv.set(int(math.floor(X)), int(math.floor(Y)), color)
            return
        for yy in range(int(Y - R) - 1, int(Y + R) + 2):
            for xx in range(int(X - R) - 1, int(X + R) + 2):
                if (xx + .5 - X) ** 2 + (yy + .5 - Y) ** 2 <= R * R:
                    self.cv.set(xx, yy, color)

    def flame(self, x, y, w, l, rmp, mirror=False, seed=0):
        """엔진 불꽃: 겹친 물방울 모양 (뒤쪽 +y로 뻗음)"""
        if mirror:
            self.flame(x, y, w, l, rmp)
            self.flame(-x, y, w, l, rmp)
            return
        for k, (fw, fl, ci) in enumerate(((1.0, 1.0, 1), (0.8, 0.84, 2), (0.58, 0.64, 3), (0.36, 0.42, 4), (0.18, 0.24, 5))):
            hw, L = w / 2 * fw, l * fl
            pts = [(x - hw * 0.72, y), (x - hw, y + L * 0.22), (x - hw * 0.62, y + L * 0.55), (x - hw * 0.2, y + L * 0.85),
                   (x, y + L), (x + hw * 0.2, y + L * 0.85), (x + hw * 0.62, y + L * 0.55), (x + hw, y + L * 0.22), (x + hw * 0.72, y)]
            self.poly(pts, [rmp[ci]])


def glow(cv, cx, cy, r, color, strength=1.0, power=2.0, steps=0, squash=1.0):
    """둥근 빛 (steps를 주면 계단식으로 끊어 도트 느낌)"""
    for y in range(max(0, int(cy - r * squash)), min(cv.h, int(cy + r * squash) + 1)):
        for x in range(max(0, int(cx - r)), min(cv.w, int(cx + r) + 1)):
            d = math.hypot(x + .5 - cx, (y + .5 - cy) / squash) / r
            if d >= 1:
                continue
            v = (1 - d) ** power
            if steps:
                v = math.ceil(v * steps) / steps
            cv.add(x, y, color, v * strength)

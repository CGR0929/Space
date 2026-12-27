"""이어 붙일 수 있는(tileable) 값 노이즈"""
import math
import random


class Noise:
    def __init__(self, seed, w, h, cell, octaves=4, gain=.5):
        """w×h 영역에서 좌우·상하가 이어지는 노이즈. cell = 가장 큰 덩어리의 대략 크기(px)"""
        r = random.Random(seed)
        self.w, self.h = w, h
        self.lay = []
        amp, tot = 1.0, 0.0
        for o in range(octaves):
            nx, ny = max(1, round(w / cell * 2 ** o)), max(1, round(h / cell * 2 ** o))
            self.lay.append((nx, ny, [[r.random() for _ in range(nx)] for _ in range(ny)], amp))
            tot += amp
            amp *= gain
        self.tot = tot

    def at(self, x, y):
        v = 0.0
        for nx, ny, g, a in self.lay:
            fx, fy = (x / self.w * nx) % nx, (y / self.h * ny) % ny
            ix, iy = int(fx), int(fy)
            tx, ty = fx - ix, fy - iy
            tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
            r0, r1 = g[iy], g[(iy + 1) % ny]
            jx = (ix + 1) % nx
            v += a * ((r0[ix] * (1 - tx) + r0[jx] * tx) * (1 - ty) + (r1[ix] * (1 - tx) + r1[jx] * tx) * ty)
        return v / self.tot


BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def step(v, n, x, y, dither=1.0):
    """0~1 값을 n단계 색 번호로 (디더링 포함)"""
    d = ((BAYER[y & 3][x & 3] + .5) / 16 - .5) * dither
    return max(0, min(n - 1, int(math.floor(v * n + d))))

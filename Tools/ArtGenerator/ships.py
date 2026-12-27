"""우주선 디자인. 모두 앞이 위(-y)를 향하고 가운데가 x=0. 단위 = 게임 속 도트 1칸."""
from pixart import *


def player(p, flame=1.0):
    """주인공: 검은 기체 + 금색 테두리 + 청록 조종석 (원본 색 유지, 델타 날개 요격기)"""
    if flame > 0:
        p.flame(5, 20, 7, 14 * flame, FIRE_CYAN, mirror=True)
    # 뒤 꼬리날개
    p.poly([(5, 10), (12, 20), (12, 26), (8, 25), (5, 22)], CHAR, 'v', .55, .25, edge=0, mirror=True)
    p.line((8, 13), (12, 20), GOLD[2], mirror=True)
    # 주 날개
    p.poly([(5, -5), (9, -2), (22, 12), (23, 20), (14, 18), (5, 17)], CHAR, 'h', .72, .3, edge=0, mirror=True)
    p.poly([(9, 3), (17, 11), (17, 15), (9, 14)], CHAR, 'v', .75, .5, mirror=True)
    p.path([(7, -4), (9, -2), (22, 12)], GOLD[3], mirror=True)
    p.path([(7, -3), (9, -1), (21, 12)], GOLD[2], mirror=True)
    p.line((13, 17), (22, 19), GOLD[1], mirror=True)
    # 날개의 금색 별 장식 (원본의 날개 리벳)
    for dx, dy, c in ((0, 0, 5), (1, 0, 3), (-1, 0, 3), (0, 1, 3), (0, -1, 3)):
        p.dot(14.5 + dx, 12.5 + dy, GOLD[c], mirror=True)
    # 날개 끝 기관포
    p.poly([(20, 4), (23, 4), (23, 23), (20, 23)], STEEL, 'cyl', .35, .95, edge=0, mirror=True)
    p.poly([(20, 4), (23, 4), (23, 7), (20, 7)], GOLD, 'v', .8, .5, mirror=True)
    p.dot(21.5, 15, CYAN[4], mirror=True)
    # 엔진
    p.poly([(2, 8), (8.6, 8), (8.6, 21), (2, 21)], STEEL, 'cyl', .25, .8, edge=0, mirror=True)
    p.poly([(2, 17), (9, 17), (9, 19.4), (2, 19.4)], GOLD, 'cyl', .35, .85, mirror=True)
    # 동체
    body = [(0, -32), (1.8, -28), (3.6, -21), (5.4, -11), (6.4, 0), (6.4, 11), (4.6, 17), (2.4, 20)]
    p.poly(body + [(-x, y) for x, y in body[::-1]], CHAR, 'cyl', .12, .82, edge=0)
    # 금색 기수
    nose = [(0, -32), (1.8, -28), (2.8, -24.5)]
    p.poly(nose + [(-x, y) for x, y in nose[::-1]], GOLD, 'cyl', .3, .85)
    # 조종석 (금색 테 + 청록 유리)
    rim = [(1.6, -20), (4, -15), (4.4, -8), (2.4, -3)]
    p.poly(rim + [(-x, y) for x, y in rim[::-1]], GOLD, 'v', .8, .4)
    gl = [(0.8, -18.4), (2.8, -14.6), (3, -8.6), (1.4, -4.6)]
    p.poly(gl + [(-x, y) for x, y in gl[::-1]], CYAN, 'v', .82, .2)
    p.line((-1.5, -15), (-1.8, -11.5), CYAN[5])
    p.dot(-0.6, -16.4, CYAN[5])
    # 등줄기
    p.poly([(-1, 1), (1, 1), (1, 13), (-1, 13)], GOLD, 'v', .72, .4)
    p.path([(4.4, 2), (4.4, 10)], CHAR[0], mirror=True)
    p.dot(3.4, 5, CYAN[3], mirror=True)
    p.dot(3.4, 8, CYAN[2], mirror=True)


def fighter(p, flame=1.0):
    """적 1: 흰 전투기 + 파란 조종석 + 빨간 불꽃"""
    if flame > 0:
        p.flame(0, 19, 9, 15 * flame, FIRE_RED)
    # 날개
    p.poly([(5, -3), (9, -4), (23, 5), (25, 16), (18, 13), (5, 14)], WHITE, 'h', .9, .5, edge=0, mirror=True)
    p.poly([(8, 9), (19, 11), (22, 13.5), (18, 12.6), (8, 12.6)], WHITE, 'flat', .3, mirror=True)
    p.poly([(11, -1), (14, 1), (14, 11), (11, 11)], BLUE, 'v', .7, .4, mirror=True)
    p.line((8, 1), (8, 11), WHITE[2], mirror=True)
    # 날개 끝 포드
    p.poly([(22, -5), (24, -7), (26, -5), (26, 18), (22, 18)], STEEL, 'cyl', .35, .95, edge=0, mirror=True)
    p.poly([(23, -7), (25, -7), (25, -3), (23, -3)], RED, 'v', .9, .55, mirror=True)
    p.line((23, 12), (25, 12), STEEL[0], mirror=True)
    # 앞 보조날개
    p.poly([(3, -18), (9, -13), (9.6, -9), (4, -11)], WHITE, 'v', .8, .45, edge=0, mirror=True)
    # 엔진
    p.poly([(-5, 14), (5, 14), (4, 21), (-4, 21)], STEEL, 'cyl', .2, .8, edge=0)
    p.line((-4, 18), (3, 18), RED[3])
    # 동체
    body = [(0, -29), (2.2, -25), (4.2, -17), (5.6, -4), (6, 8), (5, 16)]
    p.poly(body + [(-x, y) for x, y in body[::-1]], WHITE, 'cyl', .25, 1.0, edge=0)
    # 파란 조종석과 줄무늬
    gl = [(0, -22), (2.2, -18), (2.8, -10), (0, -7)]
    p.poly(gl + [(-x, y) for x, y in gl[::-1]], BLUE, 'v', .95, .2, edge=0)
    p.line((-1, -17), (-1.2, -13), BLUE[5])
    p.poly([(-2, -4), (2, -4), (2, 12), (-2, 12)], BLUE, 'v', .55, .25)
    p.line((-2, -4), (-2, 11), BLUE[4])
    p.line((-5, 4), (-3, 4), WHITE[1])
    p.line((3, 4), (5, 4), WHITE[1])


def bomber(p, flame=1.0):
    """적 2: 빨간 폭격기 + 크림색 날개 + 쌍포"""
    if flame > 0:
        p.flame(5.5, 22, 8, 13 * flame, FIRE_RED, mirror=True)
    # 날개
    p.poly([(7, -9), (13, -7), (28, 9), (31, 23), (21, 20), (7, 20)], RED, 'h', .75, .4, edge=0, mirror=True)
    p.poly([(10, 0), (15, 0), (25, 11), (26.6, 18), (20, 16.6), (10, 16.6)], CREAM, 'h', .92, .5, mirror=True)
    p.line((15, 1), (15, 16), CREAM[2], mirror=True)
    p.line((20.5, 7), (20.5, 16), CREAM[2], mirror=True)
    p.line((10, 16.6), (26, 18.2), RED[0], mirror=True)
    # 쌍포
    p.poly([(13, -15), (17, -15), (17, 5), (13, 5)], STEEL, 'cyl', .3, .95, edge=0, mirror=True)
    p.line((13.4, -11), (16.4, -11), STEEL[0], mirror=True)
    p.poly([(12, -4), (18, -4), (18, 2), (12, 2)], RED, 'cyl', .3, .8, edge=0, mirror=True)
    # 엔진
    p.poly([(2, 12), (9.6, 12), (9, 23), (2.4, 23)], STEEL, 'cyl', .2, .8, edge=0, mirror=True)
    p.line((3, 20), (8.6, 20), ORANGE[3], mirror=True)
    # 동체
    body = [(2, -27), (5.4, -23), (8, -12), (9, 2), (8, 13), (4, 18)]
    p.poly(body + [(-x, y) for x, y in body[::-1]], RED, 'cyl', .22, .85, edge=0)
    p.poly([(-2, -27), (2, -27), (3.6, -24.5), (-3.6, -24.5)], CREAM, 'flat', .8)
    # 조종석 (주황 유리)
    rim = [(3.4, -20), (4.8, -14), (3.4, -9)]
    p.poly(rim + [(-x, y) for x, y in rim[::-1]], RED, 'flat', .05)
    gl = [(2.4, -18.6), (3.6, -14), (2.4, -10.4)]
    p.poly(gl + [(-x, y) for x, y in gl[::-1]], ORANGE, 'v', .95, .5)
    p.line((-1.6, -17), (-2, -14), ORANGE[5])
    # 등 장갑과 배기구
    p.poly([(-4, -5), (4, -5), (5, 9), (0, 12), (-5, 9)], RED, 'v', .72, .5, edge=1)
    p.poly([(-1.4, -3), (1.4, -3), (1.4, 8), (-1.4, 8)], RED, 'flat', .05)
    for y in (-2, 1, 4):
        p.line((-1, y), (1, y), ORANGE[3])
    p.line((6.6, -8), (7.4, 2), RED[4], mirror=True)


def boss(p, flame=1.0):
    """보스: 검은 장갑 모함 + 흰색·빨간색 날개 + 엔진 4기 + 정면 포 2문"""
    if flame > 0:
        p.flame(30, 86, 25, 40 * flame, FIRE_RED, mirror=True)
        p.flame(80, 70, 19, 30 * flame, FIRE_RED, mirror=True)
    # 뒤쪽 날개
    p.poly([(20, 34), (60, 62), (112, 108), (108, 116), (92, 112), (56, 96), (20, 84)], CHAR, 'h', .6, .25, edge=0, mirror=True)
    p.poly([(30, 50), (62, 72), (98, 104), (92, 106), (58, 88), (30, 74)], RED, 'h', .7, .35, edge=0, mirror=True)
    p.path([(24, 38), (60, 64), (110, 109)], WHITE[3], mirror=True, width=1.6)
    # 주 날개
    p.poly([(22, -34), (46, -30), (106, 32), (117, 62), (112, 74), (98, 66), (60, 52), (22, 46)], CHAR, 'h', .62, .3, edge=0, mirror=True)
    p.poly([(30, -26), (45, -23), (100, 33), (110, 60), (104, 62), (92, 40), (42, -8), (30, -8)], WHITE, 'h', .92, .5, edge=0, mirror=True)
    p.poly([(38, 0), (90, 48), (98, 60), (90, 58), (38, 20)], RED, 'h', .8, .42, edge=0, mirror=True)
    p.poly([(30, 22), (40, 25), (84, 55), (62, 49), (30, 38)], CHAR, 'h', .75, .45, edge=0, mirror=True)
    # 날개 패널 선·창
    for a, b in (((50, -18), (44, -8)), ((64, -4), (57, 6)), ((78, 10), (70, 18)), ((91, 24), (82, 30))):
        p.line(a, b, WHITE[1], mirror=True, width=1.2)
    for x, y in ((52, 16), (61, 24), (70, 32), (79, 40)):
        p.poly([(x, y), (x + 4, y + 3), (x + 4, y + 6), (x, y + 3)], ORANGE, 'flat', .72, mirror=True)
    p.path([(108, 44), (116, 62), (112, 72)], RED[4], mirror=True, width=1.4)
    # 정면 포 (발사 위치 x=±74)
    p.poly([(68, -58), (80, -58), (82, 26), (66, 26)], STEEL, 'cyl', .2, .9, edge=0, mirror=True)
    p.poly([(65, -30), (83, -30), (84, 0), (64, 0)], RED, 'cyl', .25, .85, edge=0, mirror=True)
    p.poly([(65, -20), (83, -20), (83.4, -12), (64.6, -12)], WHITE, 'cyl', .35, 1.0, edge=0, mirror=True)
    p.poly([(70, -84), (78, -84), (79, -56), (69, -56)], STEEL, 'cyl', .3, .98, edge=0, mirror=True)
    p.poly([(68, -84), (80, -84), (80, -77), (68, -77)], CHAR, 'cyl', .2, .9, edge=0, mirror=True)
    p.poly([(71.5, -86), (76.5, -86), (76.5, -82), (71.5, -82)], ORANGE, 'flat', .75, mirror=True)
    for y in (-70, -64):
        p.line((70, y), (78, y), STEEL[0], mirror=True)
    # 바깥 엔진
    p.poly([(72, 24), (88, 24), (91, 36), (89, 72), (71, 72), (69, 36)], STEEL, 'cyl', .2, .85, edge=0, mirror=True)
    p.poly([(70, 38), (90.4, 38), (90, 52), (70, 52)], RED, 'cyl', .25, .85, edge=0, mirror=True)
    p.poly([(70.4, 60), (89.6, 60), (89, 66), (71, 66)], WHITE, 'cyl', .35, .95, mirror=True)
    # 안쪽 엔진
    p.poly([(20, 24), (40, 24), (44, 40), (42, 88), (18, 88), (17, 40)], STEEL, 'cyl', .18, .85, edge=0, mirror=True)
    p.poly([(18, 40), (43.6, 40), (43, 62), (18, 62)], RED, 'cyl', .22, .85, edge=0, mirror=True)
    p.poly([(18, 70), (42.6, 70), (42.4, 77), (18, 77)], WHITE, 'cyl', .35, .98, mirror=True)
    p.line((20, 82), (41, 82), ORANGE[3], mirror=True, width=1.2)
    for x in (24, 30, 36):
        p.line((x, 44), (x, 58), RED[1], mirror=True)
    # 앞 송곳니
    p.poly([(10, -92), (20, -70), (27, -86), (24, -110), (17, -121), (15, -104)], CHAR, 'v', .7, .4, edge=0, mirror=True)
    p.poly([(18, -112), (22, -106), (23.4, -92), (20, -80)], RED, 'v', .85, .45, mirror=True)
    # 동체
    hull = [(0, -106), (9, -98), (17, -78), (24, -48), (30, -8), (31, 34), (25, 66), (15, 88), (6, 95)]
    p.poly(hull + [(-x, y) for x, y in hull[::-1]], CHAR, 'cyl', .1, .72, edge=0)
    # 겹친 장갑판
    p.poly([(12, -76), (20, -52), (26, -14), (19, -20), (12, -46)], CHAR, 'v', .78, .55, edge=0, mirror=True)
    p.poly([(16, -6), (27, 2), (28, 32), (18, 46), (14, 26)], CHAR, 'v', .72, .45, edge=0, mirror=True)
    p.poly([(12, 44), (21, 54), (15, 80), (8, 84)], CHAR, 'v', .7, .4, edge=0, mirror=True)
    p.path([(13, -74), (21, -50), (27, -12)], WHITE[3], mirror=True, width=1.4)
    p.poly([(18, 4), (25, 9), (25, 14), (18, 9)], RED, 'flat', .62, mirror=True)
    p.poly([(18, 13), (25, 18), (25, 23), (18, 18)], RED, 'flat', .62, mirror=True)
    for y in (58, 64, 70):
        p.line((11, y), (16, y + 2), ORANGE[3], mirror=True)
    # 조종석: 흰 테 + 검은 유리 (원본의 특징)
    rim = [(5, -74), (12, -60), (14, -42), (9, -26)]
    p.poly(rim + [(-x, y) for x, y in rim[::-1]], WHITE, 'v', 1.0, .55, edge=0)
    gl = [(3.4, -70.5), (9.4, -58.6), (11, -42.4), (6.8, -29)]
    p.poly(gl + [(-x, y) for x, y in gl[::-1]], CHAR, 'v', .32, .02, edge=0)
    p.poly([(-7, -56), (-3, -64), (-2, -60), (-6, -48)], BLUE, 'v', .75, .5)
    p.line((7, -50), (6, -40), CHAR[2])
    # 붉은 눈
    p.poly([(3, -46), (8, -51), (8, -47), (4, -43)], FIRE_RED, 'flat', .55, mirror=True)
    p.dot(5.6, -47, FIRE_RED[5], mirror=True)
    # 기수 포구 (탄막이 나가는 곳)
    p.poly([(-7, -104), (7, -104), (8, -86), (-8, -86)], STEEL, 'cyl', .2, .9, edge=0)
    p.dot(0, -95, OUT, 5.4)
    p.dot(0, -95, FIRE_RED[2], 4.2)
    p.dot(0, -95, FIRE_RED[4], 2.6)
    p.dot(0, -95, FIRE_RED[5], 1.2)
    # 원자로 코어
    p.dot(0, 14, OUT, 12)
    p.dot(0, 14, STEEL[3], 11)
    p.dot(0, 14, OUT, 9)
    for r, c in ((8.4, 1), (7, 2), (5.2, 3), (3.4, 4), (1.8, 5)):
        p.dot(0, 14, FIRE_RED[c], r)
    for a in range(0, 360, 45):
        s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
        p.dot(c * 10.2, 14 + s * 10.2, STEEL[5])
    p.poly([(-3, 32), (3, 32), (3, 86), (-3, 86)], CHAR, 'v', .85, .5, edge=0)
    p.line((0, 36), (0, 80), RED[3], width=1.2)


SIZES = {'player': (56, 76), 'fighter': (60, 72), 'bomber': (70, 72), 'boss': (244, 260)}
FUNCS = {'player': player, 'fighter': fighter, 'bomber': bomber, 'boss': boss}


def sprite(name, flame=1.0):
    """외곽선까지 그린 스프라이트 (앞이 위)"""
    w, h = SIZES[name]
    cv = Canvas(w, h)
    FUNCS[name](Pen(cv, w / 2, h / 2), flame)
    cv.outline()
    return cv


if __name__ == '__main__':
    import sys
    out = sys.argv[1]
    for n in FUNCS:
        s = sprite(n)
        print(n, s.bbox(), s.w, s.h)
        bg = Canvas(s.w, s.h, hx('10121f'))
        bg.paste(s, 0, 0)
        bg.save(f'{out}/pv_{n}.png', 12 if n != 'boss' else 4)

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


GREEN = ramp('04241c', '0a4a30', '128048', '2cc464', '86f08c', 'e6ffd8')
VIOLET = ramp('1c0834', '3a1268', '6420a8', '9a3ce0', 'cc86ff', 'f4e0ff')
OLIVE = ramp('1a1a12', '30301e', '4c4a2a', '6e6a3a', '96904e', 'c8c07c')


def drone(p, flame=1.0):
    """편대형: 초록 소형 드론. 외눈 렌즈 + 앞으로 굽은 집게 날개"""
    if flame > 0:
        p.flame(0, 9, 6, 9 * flame, FIRE_CYAN)
    p.poly([(3, -3), (9, -6), (14, -2), (15, 5), (12, 11), (11, 4), (7, 2), (3, 6)], GREEN, 'h', .8, .4, edge=0, mirror=True)
    p.path([(9, -5), (13, -2), (14, 4)], GREEN[4], mirror=True)
    p.poly([(12, -9), (14, -7), (14, -1), (11, -2)], STEEL, 'v', .9, .5, edge=0, mirror=True)
    p.poly([(-3, 5), (3, 5), (2, 10), (-2, 10)], STEEL, 'cyl', .2, .8, edge=0)
    body = [(0, -12), (3.4, -9), (5.6, -3), (5.4, 3), (3, 7)]
    p.poly(body + [(-x, y) for x, y in body[::-1]], GREEN, 'cyl', .3, .95, edge=0)
    p.dot(0, -4, OUT, 3.6)
    p.dot(0, -4, FIRE_RED[2], 2.7)
    p.dot(0, -4, FIRE_RED[4], 1.6)
    p.dot(-.8, -5, FIRE_RED[5])
    p.line((-2, 3), (2, 3), GREEN[1])


def charger(p, flame=1.0):
    """돌진형: 보라색 창 모양 기체. 뾰족한 충각 + 커다란 엔진"""
    if flame > 0:
        p.flame(0, 22, 13, 22 * flame, FIRE_CYAN)
        p.flame(9, 18, 5, 11 * flame, FIRE_CYAN, mirror=True)
    # 뒤로 젖힌 칼날 날개
    p.poly([(5, -4), (10, 2), (20, 20), (21, 28), (15, 24), (9, 18), (5, 16)], VIOLET, 'h', .8, .35, edge=0, mirror=True)
    p.path([(8, 0), (19, 20), (20, 26)], VIOLET[4], mirror=True)
    p.poly([(7, 6), (12, 13), (13, 19), (7, 15)], CHAR, 'v', .6, .3, mirror=True)
    p.poly([(6, -16), (9, -12), (11, 0), (6, 2)], CHAR, 'v', .75, .35, edge=0, mirror=True)
    p.line((7.6, -11), (9, -2), WHITE[3], mirror=True)
    # 엔진
    p.poly([(7, 10), (11.4, 10), (11, 20), (7.4, 20)], STEEL, 'cyl', .25, .85, edge=0, mirror=True)
    p.poly([(-6, 12), (6, 12), (7, 23), (-7, 23)], STEEL, 'cyl', .2, .9, edge=0)
    p.line((-6, 19), (6, 19), CYAN[3])
    # 동체
    body = [(0, -26), (2.6, -20), (5, -10), (6.4, 2), (6, 12), (4, 17)]
    p.poly(body + [(-x, y) for x, y in body[::-1]], VIOLET, 'cyl', .22, .92, edge=0)
    # 충각
    ram = [(0, -37), (1.4, -31), (3.4, -23), (2.4, -19)]
    p.poly(ram + [(-x, y) for x, y in ram[::-1]], WHITE, 'cyl', .4, 1.0, edge=0)
    p.line((0, -35), (0, -24), WHITE[5])
    # 조종석
    gl = [(0, -15), (2.6, -10), (2.8, -4), (0, -1)]
    p.poly(gl + [(-x, y) for x, y in gl[::-1]], ORANGE, 'v', .95, .4, edge=0)
    p.line((-1, -11), (-1.2, -7), ORANGE[5])
    for y in (3, 6, 9):
        p.line((-2, y), (2, y), VIOLET[1])
    p.dot(4.4, 6, CYAN[4], mirror=True)


def heavy(p, flame=1.0):
    """중장갑형: 넓고 두꺼운 포함. 올리브색 장갑판 + 정면 포 3문"""
    if flame > 0:
        p.flame(14, 35, 10, 16 * flame, FIRE_RED, mirror=True)
        p.flame(27, 31, 8, 12 * flame, FIRE_RED, mirror=True)
    # 바깥 장갑
    p.poly([(16, -24), (30, -26), (42, -14), (46, 6), (42, 26), (32, 32), (16, 30)], OLIVE, 'h', .85, .4, edge=0, mirror=True)
    p.poly([(22, -20), (30, -21), (38, -11), (41, 5), (38, 21), (31, 26), (22, 25)], OLIVE, 'v', .95, .55, edge=1, mirror=True)
    p.line((24, -4), (40, -4), OLIVE[1], mirror=True)
    p.line((24, 12), (40, 12), OLIVE[1], mirror=True)
    p.path([(30, -25), (41, -13), (45, 5)], OLIVE[5], mirror=True)
    # 위험 표시 줄무늬
    for i in range(4):
        p.poly([(24 + i * 4, 0), (26 + i * 4, 0), (24 + i * 4, 8), (22 + i * 4, 8)], ORANGE, 'flat', .7, mirror=True)
    # 바깥 포
    p.poly([(28, -40), (34, -40), (35, -18), (27, -18)], STEEL, 'cyl', .25, .95, edge=0, mirror=True)
    p.poly([(27, -42), (35, -42), (35, -37), (27, -37)], CHAR, 'cyl', .3, .95, edge=0, mirror=True)
    p.line((29, -30), (33, -30), STEEL[0], mirror=True)
    # 엔진
    p.poly([(8, 22), (20, 22), (19, 36), (9, 36)], STEEL, 'cyl', .2, .85, edge=0, mirror=True)
    p.poly([(23, 24), (31, 24), (30, 33), (24, 33)], STEEL, 'cyl', .2, .8, edge=0, mirror=True)
    p.line((9, 32), (19, 32), ORANGE[3], mirror=True)
    # 동체
    hull = [(6, -34), (12, -28), (17, -12), (18, 10), (14, 26), (6, 31)]
    p.poly(hull + [(-x, y) for x, y in hull[::-1]], CHAR, 'cyl', .25, .95, edge=0)
    p.poly([(9, -22), (14, -10), (15, 8), (10, 12)], OLIVE, 'v', .85, .5, edge=0, mirror=True)
    for x, y in ((12, -9), (13, 5)):
        p.dot(x, y, OLIVE[5], mirror=True)
    # 가운데 주포
    p.poly([(-5, -46), (5, -46), (6, -24), (-6, -24)], STEEL, 'cyl', .2, .98, edge=0)
    p.poly([(-7, -49), (7, -49), (7, -42), (-7, -42)], CHAR, 'cyl', .3, 1.0, edge=0)
    p.dot(0, -46, FIRE_RED[2], 2.6)
    p.dot(0, -46, FIRE_RED[4], 1.4)
    # 함교 (빨간 눈금 창)
    p.poly([(-7, -18), (7, -18), (8, -7), (-8, -7)], CHAR, 'v', .3, .1, edge=0)
    p.poly([(-6, -15), (6, -15), (6.6, -11), (-6.6, -11)], FIRE_RED, 'h', .8, .4)
    p.line((-4, -14), (-1, -14), FIRE_RED[5])
    # 원자로
    p.dot(0, 7, OUT, 7)
    p.dot(0, 7, STEEL[4], 6)
    p.dot(0, 7, OUT, 4.8)
    p.dot(0, 7, ORANGE[2], 4)
    p.dot(0, 7, ORANGE[4], 2.6)
    p.dot(-.8, 6, ORANGE[5], 1)
    p.line((-7, 20), (7, 20), CHAR[1])
    p.line((-6, 23), (6, 23), ORANGE[2])


def _sym(p, pts, *a, **k):
    """가운데(x=0)에서 좌우로 이어지는 도형"""
    p.poly(pts + [(-x, y) for x, y in pts[::-1]], *a, **k)


def _eye(p, y, r, rmp):
    """중간 보스의 원자로 눈"""
    p.dot(0, y, OUT, r + 3)
    p.dot(0, y, STEEL[4], r + 2)
    p.dot(0, y, OUT, r + .6)
    for k, i in ((1, 1), (.8, 2), (.6, 3), (.38, 4), (.18, 5)):
        p.dot(0, y, rmp[i], r * k)
    for a in range(0, 360, 60):
        p.dot(math.sin(math.radians(a)) * (r + 1.6), y + math.cos(math.radians(a)) * (r + 1.6), STEEL[5])


def scarlet(p, flame=1.0):
    """1라운드 중간 보스: 앞으로 굽은 뿔 날개의 돌격함 (빨강)"""
    if flame > 0:
        p.flame(10, 38, 10, 18 * flame, FIRE_RED, mirror=True)
        p.flame(26, 34, 8, 13 * flame, FIRE_RED, mirror=True)
    # 앞으로 굽은 뿔 날개
    p.poly([(14, -4), (34, -2), (50, -18), (54, -42), (60, -20), (58, 8), (44, 28), (16, 32)], CHAR, 'h', .7, .35, edge=0, mirror=True)
    p.poly([(20, 2), (36, 4), (52, -12), (55, -30), (56, -8), (50, 8), (40, 20), (20, 25)], RED, 'h', .85, .45, edge=0, mirror=True)
    p.path([(16, -4), (34, -3), (50, -19), (54, -40)], WHITE[3], mirror=True, width=1.3)
    p.line((30, 8), (30, 21), RED[1], mirror=True)
    p.line((42, 0), (42, 17), RED[1], mirror=True)
    for x, y in ((25, 12), (36, 10), (47, 2)):
        p.dot(x, y, ORANGE[4], 1.4, mirror=True)
    # 날개 밑동 포
    p.poly([(22, -28), (29, -28), (30, 2), (21, 2)], STEEL, 'cyl', .25, .95, edge=0, mirror=True)
    p.poly([(21, -31), (30, -31), (30, -26), (21, -26)], CHAR, 'cyl', .3, .95, edge=0, mirror=True)
    p.line((23, -14), (28, -14), STEEL[0], mirror=True)
    # 엔진
    for x0, x1, y in ((4, 17, 39), (21, 31, 35)):
        p.poly([(x0, 22), (x1, 22), (x1 - 1, y), (x0 + 1, y)], STEEL, 'cyl', .2, .85, edge=0, mirror=True)
        p.line((x0 + 1, y - 4), (x1 - 1, y - 4), ORANGE[3], mirror=True)
    # 동체
    _sym(p, [(0, -50), (5, -42), (11, -24), (16, -2), (17, 20), (12, 32), (4, 37)], CHAR, 'cyl', .15, .9, edge=0)
    p.poly([(4, -38), (10, -22), (14, -4), (8, -2), (4, -14)], RED, 'v', .85, .5, edge=0, mirror=True)
    p.path([(5, -41), (11, -23), (16, -2)], WHITE[3], mirror=True)
    _sym(p, [(1.5, -47), (4, -40), (3, -34)], WHITE, 'cyl', .4, 1.0, edge=0)
    p.poly([(10, 18), (15, 14), (15, 24), (10, 29)], RED, 'flat', .6, mirror=True)
    _eye(p, 6, 8, FIRE_RED)
    p.line((-5, 24), (5, 24), ORANGE[3])
    p.line((-4, 28), (4, 28), ORANGE[2])


def violet(p, flame=1.0):
    """2라운드 중간 보스: 고리를 두른 원반함 (보라)"""
    if flame > 0:
        p.flame(8, 40, 9, 16 * flame, FIRE_CYAN, mirror=True)
        p.flame(33, 30, 8, 13 * flame, FIRE_CYAN, mirror=True)
    # 바깥 고리 (네 조각)
    for a0, a1 in ((12, 78), (102, 168)):
        outer = [(math.sin(math.radians(a)) * 53, -math.cos(math.radians(a)) * 44) for a in range(a0, a1 + 1, 6)]
        inner = [(math.sin(math.radians(a)) * 41, -math.cos(math.radians(a)) * 33) for a in range(a1, a0 - 1, -6)]
        p.poly(outer + inner, CHAR, 'h', .8, .4, edge=0, mirror=True)
        o2 = [(math.sin(math.radians(a)) * 50, -math.cos(math.radians(a)) * 41.5) for a in range(a0 + 6, a1 - 5, 6)]
        i2 = [(math.sin(math.radians(a)) * 45, -math.cos(math.radians(a)) * 37) for a in range(a1 - 6, a0 + 5, -6)]
        p.poly(o2 + i2, VIOLET, 'h', .9, .5, mirror=True)
        p.path(outer, WHITE[3], mirror=True)
    # 고리 사이의 포대
    p.poly([(44, -7), (57, -7), (59, 0), (57, 8), (44, 8)], STEEL, 'v', .9, .4, edge=0, mirror=True)
    p.dot(52, 0, CYAN[3], 2.6, mirror=True)
    p.dot(52, 0, CYAN[5], 1.2, mirror=True)
    # 이어 주는 팔
    p.poly([(14, -6), (44, -4), (44, 5), (14, 9)], CHAR, 'v', .85, .45, edge=0, mirror=True)
    p.line((18, 1), (42, 0), VIOLET[3], mirror=True, width=1.4)
    p.poly([(12, -30), (18, -36), (30, -30), (22, -16), (14, -14)], VIOLET, 'v', .85, .45, edge=0, mirror=True)
    p.poly([(12, 16), (22, 18), (28, 30), (18, 36), (10, 30)], VIOLET, 'v', .7, .35, edge=0, mirror=True)
    # 엔진
    p.poly([(3, 26), (14, 26), (13, 41), (4, 41)], STEEL, 'cyl', .2, .85, edge=0, mirror=True)
    p.line((4, 37), (13, 37), CYAN[3], mirror=True)
    # 원반 동체
    ring = [(math.sin(math.radians(a)) * 24, 1 - math.cos(math.radians(a)) * 27) for a in range(0, 181, 10)]
    _sym(p, ring, CHAR, 'cyl', .2, .92, edge=0)
    ring = [(math.sin(math.radians(a)) * 19, 1 - math.cos(math.radians(a)) * 22) for a in range(0, 181, 10)]
    _sym(p, ring, VIOLET, 'cyl', .3, .85, edge=0)
    for a in range(20, 180, 28):
        s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
        p.line((s * 13, 1 - c * 15), (s * 19, 1 - c * 22), CHAR[1], mirror=True)
    _sym(p, [(0, -46), (4, -40), (6, -24), (3, -20)], STEEL, 'cyl', .3, 1.0, edge=0)
    p.dot(0, -42, CYAN[4], 1.4)
    _eye(p, 1, 9, FIRE_CYAN)


def golden(p, flame=1.0):
    """3라운드 중간 보스: 포 네 문을 단 중장갑 요새함 (금색)"""
    if flame > 0:
        for x, y, w, l in ((8, 44, 9, 18), (24, 42, 9, 15), (42, 36, 8, 12)):
            p.flame(x, y, w, l * flame, FIRE_RED, mirror=True)
    # 옆 장갑 블록
    p.poly([(18, -26), (44, -30), (58, -14), (60, 14), (50, 32), (18, 36)], CHAR, 'h', .75, .35, edge=0, mirror=True)
    p.poly([(24, -21), (43, -24), (53, -12), (55, 12), (47, 26), (24, 30)], GOLD, 'h', .8, .35, edge=0, mirror=True)
    p.poly([(29, -14), (42, -16), (48, -8), (49, 8), (43, 18), (29, 21)], CHAR, 'v', .8, .45, edge=0, mirror=True)
    p.path([(20, -26), (44, -29), (57, -14), (59, 12)], WHITE[4], mirror=True)
    for i in range(4):
        p.poly([(31 + i * 4, 1), (33 + i * 4, 1), (31 + i * 4, 9), (29 + i * 4, 9)], ORANGE, 'flat', .72, mirror=True)
    # 긴 포 네 문
    for x, top in ((26, -46), (48, -38)):
        p.poly([(x - 3.5, top), (x + 3.5, top), (x + 4.5, -10), (x - 4.5, -10)], STEEL, 'cyl', .25, .98, edge=0, mirror=True)
        p.poly([(x - 5, top - 3), (x + 5, top - 3), (x + 5, top + 3), (x - 5, top + 3)], CHAR, 'cyl', .3, 1.0, edge=0, mirror=True)
        p.dot(x, top - 1, FIRE_RED[3], 1.6, mirror=True)
        p.poly([(x - 5, -20), (x + 5, -20), (x + 5, -14), (x - 5, -14)], GOLD, 'cyl', .4, .9, mirror=True)
    # 엔진
    for x0, x1, y in ((3, 14, 45), (18, 30, 43), (37, 47, 37)):
        p.poly([(x0, 26), (x1, 26), (x1 - 1, y), (x0 + 1, y)], STEEL, 'cyl', .2, .85, edge=0, mirror=True)
        p.line((x0 + 1, y - 4), (x1 - 1, y - 4), ORANGE[3], mirror=True)
    # 동체
    _sym(p, [(0, -44), (8, -40), (15, -22), (20, 4), (19, 28), (12, 38), (4, 42)], CHAR, 'cyl', .15, .95, edge=0)
    p.poly([(5, -35), (12, -22), (16, 0), (10, 2), (5, -10)], GOLD, 'v', .85, .4, edge=0, mirror=True)
    p.path([(8, -39), (15, -22), (20, 4)], WHITE[4], mirror=True)
    # 함교
    _sym(p, [(0, -34), (4, -31), (5, -21), (3, -17)], CHAR, 'v', .3, .05, edge=0)
    p.poly([(-4, -28), (4, -28), (4.6, -24), (-4.6, -24)], FIRE_RED, 'h', .85, .4)
    p.poly([(11, 14), (17, 10), (17, 24), (11, 30)], GOLD, 'flat', .55, mirror=True)
    _eye(p, 8, 8.5, ORANGE)
    for y in (26, 30, 34):
        p.line((-6, y), (6, y), GOLD[2])


VIOLET = ramp('1a0a3a', '3a1878', '5a2cb8', '8a54e8', 'c4a0ff', 'f0e4ff')
FIRE_VIOLET = ramp('2a0a5a', '5a1cb8', '8a44f0', 'b884ff', 'e4ccff', 'ffffff')


def _both(pts):
    """오른쪽 절반의 윤곽을 좌우 대칭인 다각형으로"""
    return pts + [(-x, y) for x, y in pts[::-1]]


def striker(p, flame=1.0):
    """스트라이커: 붉은 쐐기형 기체 + 흰 날개판 + 앞으로 뻗은 쌍포 (연사형)"""
    if flame > 0:
        p.flame(4.6, 21, 6, 16 * flame, FIRE_RED, mirror=True)
    # 뒤 안정날개
    p.poly([(4, 12), (10, 22), (10, 27), (6, 25), (4, 22)], RED, 'v', .5, .25, edge=0, mirror=True)
    p.line((7, 15), (10, 22), WHITE[3], mirror=True)
    # 앞으로 젖힌 주 날개
    p.poly([(5, 2), (10, 0), (20, -8), (23, -6), (22, 10), (15, 17), (5, 17)], RED, 'h', .75, .35, edge=0, mirror=True)
    p.poly([(9, 5), (18, -3), (19.5, 8), (14, 14), (9, 14)], WHITE, 'h', .9, .5, mirror=True)
    p.path([(10, 0), (20, -8)], WHITE[4], mirror=True)
    p.line((9, 10), (19, 6), RED[3], mirror=True)
    # 날개 끝 쌍포
    p.poly([(19.6, -21), (22.6, -21), (22.6, 12), (19.6, 12)], STEEL, 'cyl', .35, .95, edge=0, mirror=True)
    p.poly([(19.6, -21), (22.6, -21), (22.6, -17), (19.6, -17)], ORANGE, 'v', .8, .5, mirror=True)
    p.dot(21, 2, ORANGE[4], mirror=True)
    p.dot(21, 6, ORANGE[3], mirror=True)
    # 엔진
    p.poly([(1.6, 9), (7.8, 9), (7.8, 22), (1.6, 22)], STEEL, 'cyl', .25, .8, edge=0, mirror=True)
    p.poly([(1.6, 18), (8.2, 18), (8.2, 20.4), (1.6, 20.4)], ORANGE, 'cyl', .35, .85, mirror=True)
    # 가는 쐐기 동체
    p.poly(_both([(0, -33), (1.4, -29), (3, -20), (4.6, -8), (5.4, 4), (5, 14), (3, 19)]), RED, 'cyl', .18, .88, edge=0)
    p.poly(_both([(0, -33), (1.4, -29), (2.3, -25)]), WHITE, 'cyl', .3, .9)
    # 조종석
    p.poly(_both([(1.5, -20.4), (3.6, -15), (3.8, -8), (2, -3.4)]), WHITE, 'v', .8, .4)
    p.poly(_both([(0.8, -19), (2.6, -15), (2.8, -8), (1.2, -4.6)]), CYAN, 'v', .85, .2)
    p.line((-1.3, -15.5), (-1.5, -11.5), CYAN[5])
    p.dot(-0.5, -17, CYAN[5])
    # 등 줄무늬
    p.poly([(-1, 0), (1, 0), (1, 14), (-1, 14)], WHITE, 'v', .75, .4)
    p.dot(3.2, 5, ORANGE[4], mirror=True)
    p.dot(3.2, 8, ORANGE[3], mirror=True)


def guardian(p, flame=1.0):
    """가디언: 푸른 장갑 기체 + 넓은 방패 날개 + 금색 테 (방어형)"""
    if flame > 0:
        p.flame(6.2, 21, 8, 13 * flame, FIRE_CYAN, mirror=True)
    # 방패 날개
    p.poly([(6, -8), (14, -11), (22, -5), (25, 7), (24, 19), (16, 23), (6, 19)], BLUE, 'h', .72, .3, edge=0, mirror=True)
    p.poly([(10, -4), (15, -6.5), (20, -2), (22, 7), (21, 15), (15, 18), (10, 15)], STEEL, 'h', .85, .45, mirror=True)
    p.path([(14, -11), (22, -5), (25, 7), (24, 19)], GOLD[3], mirror=True)
    p.path([(14, -10), (21, -4.6), (24, 7), (23, 18)], GOLD[2], mirror=True)
    p.line((16, 22), (24, 19), GOLD[1], mirror=True)
    # 방패 문양 (청록 보석)
    p.poly([(15.5, 1), (18.6, 5.4), (15.5, 11), (12.4, 5.4)], CYAN, 'v', .88, .25, mirror=True)
    p.dot(14.6, 4, CYAN[5], mirror=True)
    # 엔진
    p.poly([(2.4, 8), (10, 8), (10, 22), (2.4, 22)], STEEL, 'cyl', .25, .8, edge=0, mirror=True)
    p.poly([(2.4, 17), (10.4, 17), (10.4, 19.6), (2.4, 19.6)], GOLD, 'cyl', .35, .85, mirror=True)
    # 굵은 동체
    p.poly(_both([(0, -29), (3, -26), (6, -17), (7.6, -6), (8, 6), (7, 15), (4, 20)]), BLUE, 'cyl', .15, .85, edge=0)
    # 금색 기수 띠
    p.poly(_both([(0, -29), (3, -26), (4.4, -22)]), GOLD, 'cyl', .3, .85)
    # 조종석
    p.poly(_both([(1.8, -19.6), (4.4, -14), (4.6, -7), (2.4, -2)]), GOLD, 'v', .8, .4)
    p.poly(_both([(1, -18), (3.4, -14), (3.6, -7.4), (1.6, -3.4)]), CYAN, 'v', .85, .2)
    p.line((-1.7, -14.4), (-2, -10), CYAN[5])
    p.dot(-0.7, -16, CYAN[5])
    # 등 장갑판
    p.poly([(-3, 1), (3, 1), (4, 12), (0, 15.4), (-4, 12)], STEEL, 'v', .78, .45, edge=1)
    p.dot(0, 7, CYAN[4])
    p.dot(0, 4, CYAN[3])
    p.line((6, -4), (6.6, 6), BLUE[4], mirror=True)


def phantom(p, flame=1.0):
    """팬텀: 검보라 스텔스 전익기 + 보라 유리 + 가는 실루엣 (회피형)"""
    if flame > 0:
        p.flame(3.8, 20, 5, 16 * flame, FIRE_VIOLET, mirror=True)
    # 뒤로 크게 젖힌 전익
    p.poly([(3, -14), (8, -8), (24, 14), (24, 19), (18, 17), (12, 21), (3, 17)], CHAR, 'h', .6, .22, edge=0, mirror=True)
    p.poly([(6, -3), (19, 13), (14, 14.4), (6, 10)], VIOLET, 'h', .72, .35, mirror=True)
    p.path([(8, -8), (24, 14)], VIOLET[4], mirror=True)
    p.path([(8, -7), (23, 14)], VIOLET[2], mirror=True)
    p.line((13, 19.6), (23, 18.6), VIOLET[2], mirror=True)
    p.dot(23.5, 16.5, VIOLET[5], mirror=True)
    # 꼬리 지느러미
    p.poly([(3, 14), (9, 24), (7, 27.4), (3, 22)], CHAR, 'v', .5, .25, edge=0, mirror=True)
    p.line((5, 17), (8, 23), VIOLET[3], mirror=True)
    # 엔진
    p.poly([(1.4, 9), (6.4, 9), (6.4, 21), (1.4, 21)], STEEL, 'cyl', .25, .8, edge=0, mirror=True)
    p.poly([(1.4, 17), (6.8, 17), (6.8, 19.2), (1.4, 19.2)], VIOLET, 'cyl', .4, .9, mirror=True)
    # 바늘 같은 동체
    p.poly(_both([(0, -35), (1.2, -30), (2.6, -20), (4, -8), (4.6, 4), (4, 14), (2.4, 19)]), CHAR, 'cyl', .12, .8, edge=0)
    p.poly(_both([(0, -35), (1.2, -30), (1.9, -26)]), VIOLET, 'cyl', .35, .9)
    # 조종석
    p.poly(_both([(1.3, -21), (3.2, -15), (3.4, -9), (1.8, -4.4)]), VIOLET, 'v', .55, .3)
    p.poly(_both([(0.7, -19.4), (2.3, -15), (2.5, -9.4), (1.1, -5.6)]), VIOLET, 'v', .95, .55)
    p.line((-1.2, -15.6), (-1.3, -12), VIOLET[5])
    # 등줄기
    p.poly([(-0.8, 0), (0.8, 0), (0.8, 13), (-0.8, 13)], VIOLET, 'v', .7, .4)
    p.dot(2.8, 4, VIOLET[4], mirror=True)
    p.dot(2.8, 7, VIOLET[3], mirror=True)


SIZES = {'scarlet': (136, 128), 'violet': (136, 128), 'golden': (136, 140), 'player': (56, 76), 'striker': (56, 78), 'guardian': (60, 72), 'phantom': (56, 80), 'fighter': (60, 72), 'bomber': (70, 72), 'boss': (244, 260),
         'drone': (36, 44), 'charger': (50, 96), 'heavy': (100, 108)}
FUNCS = {'player': player, 'striker': striker, 'guardian': guardian, 'phantom': phantom, 'fighter': fighter, 'bomber': bomber, 'boss': boss,
         'drone': drone, 'charger': charger, 'heavy': heavy,
         'scarlet': scarlet, 'violet': violet, 'golden': golden}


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
        bg.save(f'{out}/pv_{n}.png', 12 if n not in ('boss', 'heavy') else 4 if n == 'boss' else 8)

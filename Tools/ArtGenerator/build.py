"""게임 그림 전체를 다시 그려 Assets/Sprites 에 내보낸다.

    python build.py            전부
    python build.py ships ui   일부 (ships items ui panels mobile abilities hangar maps story web)

· 게임 속 물체는 1 월드 유닛 = 45도트, ×4 확대본(회전해도 도트가 뭉개지지 않게 밉맵 사용)
· 화면 UI는 1도트 = 캔버스 4픽셀(2560×1440 기준), 원래 크기 그대로 + Point 필터
· .meta 는 GUID·스프라이트 ID를 유지한 채 영역·크기 설정만 고쳐서 씬/프리팹 연결이 끊기지 않는다.
"""
import os
import re
import sys
import uuid
import ships
import items
import ui
import abilities
import scenes
import font
from pixart import hx

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SPR = ROOT + '/Assets/Sprites/'
DENSITY = 45.0


def set_key(t, key, val):
    return re.sub(rf'(?m)^(\s*(?:- )?{key}: ).*$', lambda m: m.group(1) + str(val), t)


def write_meta(path, w, h, ppu, world, keep=None, wrap=None, mip=True):
    m = path + '.meta'
    t = open(m, encoding='utf-8').read().replace('\r\n', '\n')
    t = set_key(t, 'spritePixelsToUnits', f'{ppu:.6g}')
    t = set_key(t, 'filterMode', 1 if world else 0)
    t = set_key(t, 'enableMipMap', 1 if world and mip and not wrap else 0)
    t = set_key(t, 'textureCompression', 2 if world else 0)
    if wrap:
        t = set_key(set_key(set_key(t, 'wrapU', 0), 'wrapV', 0), 'maxTextureSize', 4096)
    mode = re.search(r'spriteMode: (\d)', t).group(1)
    if mode == '2':
        head, rest = t.split('    sprites:\n', 1)
        i = rest.index('\n    outline: []')
        body, tail = rest[:i + 1], rest[i + 1:]
        entries = ['    - serializedVersion: 2\n      name:' + e for e in body.split('    - serializedVersion: 2\n      name:')[1:]]
        pick = entries[0]
        if keep:
            pick = next(e for e in entries if e.split('name:', 1)[1].split('\n')[0].strip() == keep)
        pick = re.sub(r'x: [\d.]+\n(\s+)y: [\d.]+\n\s+width: [\d.]+\n\s+height: [\d.]+',
                      lambda q: f'x: 0\n{q.group(1)}y: 0\n{q.group(1)}width: {w}\n{q.group(1)}height: {h}', pick, count=1)
        # 이전 그림의 윤곽·충돌 모양은 비워서 새 그림으로 다시 만들게 함
        pick = re.sub(r'(?m)^      (outline|physicsShape|vertices|edges|weights|bones):(?: \[\])?\n(?:      -.*\n|        .*\n)*',
                      lambda q: f'      {q.group(1)}: []\n', pick)
        pick = re.sub(r'(?m)^      indices: .*$', '      indices: ', pick)
        t = head + '    sprites:\n' + pick + tail
    open(m, 'w', encoding='utf-8', newline='\n').write(t)


def new_meta(path, template):
    """새 그림의 .meta 를 비슷한 그림의 설정으로 만든다"""
    if os.path.exists(path + '.meta'):
        return
    t = open(template + '.meta', encoding='utf-8').read().replace('\r\n', '\n')
    t = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid5(uuid.NAMESPACE_URL, os.path.basename(path)).hex, t, count=1)
    old = re.search(r'second: (.*)', t).group(1)
    oid = re.search(r'213: (-?\d+)', t).group(1)
    name = os.path.splitext(os.path.basename(path))[0] + '_0'
    nid = str(uuid.uuid5(uuid.NAMESPACE_URL, name).int >> 66)
    t = t.replace(old, name).replace(oid, nid)
    t = re.sub(r'spriteID: \w{20,}', 'spriteID: ' + uuid.uuid5(uuid.NAMESPACE_DNS, name).hex, t)
    open(path + '.meta', 'w', encoding='utf-8', newline='\n').write(t)


def trim4(cv):
    """×4 확대 후에도 블록 압축(4×4)이 도트와 맞도록 여백만 정리"""
    x0, y0, x1, y1 = cv.bbox()
    return cv.crop(x0, y0, x1, y1)


def center_crop(cv):
    """회전 중심(캔버스 중앙)을 유지하면서 여백 제거"""
    x0, y0, x1, y1 = cv.bbox()
    mx = min(x0, cv.w - x1)
    my = min(y0, cv.h - y1)
    return cv.crop(mx, my, cv.w - mx, cv.h - my)


def world(name, cv, scale, density=DENSITY, up=4, keep=None):
    """scale = 프리팹 크기 배율. 화면에서 1유닛 = density 도트가 되도록 PPU 계산"""
    p = SPR + name
    cv.save(p, up)
    write_meta(p, cv.w * up, cv.h * up, density * up * scale, True, keep)
    print(f'{name:28s} {cv.w}x{cv.h} dots -> {cv.w / density:.2f}x{cv.h / density:.2f} units')


def flat(name, cv, template=None):
    """화면에 고정된 그림: 원래 크기 + Point"""
    p = SPR + name
    cv.save(p, 1)
    if template:
        new_meta(p, SPR + template)
    write_meta(p, cv.w, cv.h, 100, False)
    print(f'{name:28s} {cv.w}x{cv.h}')


def smooth(name, cv, template=None):
    """버튼처럼 크기가 변하는 UI: ×4 확대본 + 부드러운 필터 (중간 크기에서도 도트가 고르게 보임)"""
    p = SPR + name
    cv.save(p, 4)
    if template:
        new_meta(p, SPR + template)
    write_meta(p, cv.w * 4, cv.h * 4, 100, True, mip=False)
    print(f'{name:28s} {cv.w}x{cv.h} (x4)')


def do_ships():
    # 플레이어는 오른쪽(+x), 적은 왼쪽(-x)을 보는 그림. 프리팹이 90도 돌려서 위/아래를 향한다.
    world('InGame/Player.png', center_crop(ships.sprite('player', .75).rot_cw()), .3124315)
    world('InGame/Enemy1.png', center_crop(ships.sprite('fighter', 1).rot_ccw()), .14171904)
    world('InGame/Enemy2.png', center_crop(ships.sprite('bomber', 1).rot_ccw()), .2149)
    world('InGame/Boss.png', center_crop(ships.sprite('boss', 1).rot_ccw()), .55)
    for name, ship in (('EnemySwarm', 'drone'), ('EnemyCharger', 'charger'), ('EnemyHeavy', 'heavy'),
                       ('MidBoss1', 'scarlet'), ('MidBoss2', 'violet'), ('MidBoss3', 'golden')):
        new_meta(SPR + f'InGame/{name}.png', SPR + 'InGame/Enemy1.png')
        world(f'InGame/{name}.png', center_crop(ships.sprite(ship, 1).rot_ccw()), .2)
    # 격납고에서 고르는 기체 (주인공과 같은 크기)
    for name in ('Striker', 'Guardian', 'Phantom'):
        new_meta(SPR + f'InGame/Ship{name}.png', SPR + 'InGame/Player.png')
        world(f'InGame/Ship{name}.png', center_crop(ships.sprite(name.lower(), .75).rot_cw()), .3124315)


def do_items():
    it = items.all_items()
    world('InGame/Bullet1.png', it['Bullet1'], .09306491)
    world('InGame/EnemyBullet.png', it['EnemyBullet'], .1666)
    world('InGame/SecondBullt.png', it['SecondBullt'], .11967102)
    world('InGame/BossBullet.png', it['BossBullet'], .1666)
    world('InGame/Special.png', it['Special'], .1212)
    world('InGame/Boom.png', it['Boom'], .8535)
    world('FX/OrbRed.png', it['OrbRed'], .46)
    world('FX/OrbViolet.png', it['OrbViolet'], .34)
    # 적 탄막용 탄, 무기별 총알, 피격 판정 표시
    for name, cv in items.danmaku().items():
        new_meta(SPR + f'FX/{name}.png', SPR + 'FX/OrbViolet.png')
        world(f'FX/{name}.png', cv, .26)
    for name, cv in items.shots().items():
        if name == 'Vulcan':
            continue             # 기본 무기는 Bullet1.png
        new_meta(SPR + f'InGame/Shot{name}.png', SPR + 'InGame/Bullet1.png')
        world(f'InGame/Shot{name}.png', cv, .1)
    for name, cv in (('Hitbox', items.hitbox()), ('FocusRing', items.focus_ring()), ('Gem', items.coin()), ('Shard', items.shard()), ('BossMarker', items.marker()), ('ItemLine', items.item_line())):
        new_meta(SPR + f'FX/{name}.png', SPR + 'FX/OrbViolet.png')
        world(f'FX/{name}.png', cv, 1)
    # 맞은 직후 기체 옆에 뜨는 버튼 (키보드·패드·터치)
    for name, cv in (('PromptKey', ui.prompt('SPACE')), ('PromptPad', ui.prompt('A')), ('PromptTouch', ui.prompt_touch())):
        new_meta(SPR + f'FX/{name}.png', SPR + 'FX/OrbViolet.png')
        world(f'FX/{name}.png', cv, 1)
    smooth('InGame/Energy.png', it['Energy'])
    new_meta(SPR + 'InGame/Heart.png', SPR + 'InGame/Special.png')
    world('InGame/Heart.png', it['Heart'], .1212)
    smooth('InGame/HeartFull.png', items.heart(17), 'InGame/Energy.png')
    smooth('InGame/HeartEmpty.png', items.heart(17, False, hx('46547c')), 'InGame/Energy.png')


def do_ui():
    for f, text, w in (('START', 'START', 132), ('SETTING', 'SETTING', 132), ('Quit', 'QUIT', 132), ('Manual', 'MANUAL', 132),
                       ('ClOSED', 'CLOSE', 132), ('RESUME', 'RESUME', 132), ('RETRY', 'RETRY', 160),
                       ('MainMenuButton', 'MAIN MENU', 160), ('Resolution', 'RESOLUTION', 176)):
        smooth(f'Button/{f}.png', ui.button(text, w))
    smooth('Button/BACK.png', ui.button('BACK', 132), 'Button/START.png')
    for f, text in (('1280X720', '1280*720'), ('1980X1080', '1920*1080'), ('2560X1440', '2560*1440')):
        smooth(f'Button/{f}_Emphasis.png', ui.option(text))
    flat('Button/Slider1.png', ui.slider_fill())
    flat('Button/Slider2.png', ui.slider_back())
    flat('Button/OptionBack.png', ui.option_back(), 'Button/START.png')
    smooth('Button/Ball.png', ui.slider_ball())
    smooth('InGame/Space.png', ui.logo())
    flat('InGame/SpaceSmall.png', ui.logo(5), 'InGame/Space.png')
    flat('Back/Manual12 1.png', ui.manual())
    flat('Back/ManualTouch.png', ui.manual(touch=True), 'Back/Manual12 1.png')
    for i, n in enumerate(('Easy', 'Normal', 'Hard')):
        c = ui.card(i)
        smooth(f'Button/Difficulty{n}.png', c, 'Button/START.png')
        smooth(f'Button/Difficulty{n}Wide.png', ui.widen(c, ui.CARD_THEMES[i]), 'Button/START.png')
    for n in ui.WEAPONS:
        for mark in range(1, 5):
            c = ui.weapon_card(n, mark)
            smooth(f'Button/Weapon{n.title()}{mark}.png', c, 'Button/START.png')
            smooth(f'Button/Weapon{n.title()}{mark}Wide.png', ui.widen(c, ui.WEAPONS[n][0]), 'Button/START.png')
    smooth('Button/RibbonUpgrade.png', ui.ribbon('UPGRADE', 'orange'), 'Button/START.png')
    smooth('Button/RibbonNew.png', ui.ribbon('NEW', 'ice'), 'Button/START.png')
    smooth('Button/RibbonBoost.png', ui.ribbon('BOOST', 'orange'), 'Button/START.png')
    smooth('Button/BoostPlate.png', ui.boost_plate(), 'Button/START.png')
    for n, (theme, _) in ui.BOOSTS.items():
        c = ui.boost_card(n)
        smooth(f'Button/Boost{n.title()}.png', c, 'Button/START.png')
        smooth(f'Button/Boost{n.title()}Wide.png', ui.widen(c, theme), 'Button/START.png')
    # 연습 모드: 메뉴 버튼과 라운드 고르기
    smooth('Button/PRACTICE.png', ui.button('PRACTICE', 148), 'Button/START.png')
    for n in (1, 2, 3):
        smooth(f'Button/PracticeRound{n}.png', ui.button(f'ROUND {n}', 160), 'Button/START.png')
    smooth('Button/PracticeBoss.png', ui.button('BOSS', 160, theme='crimson'), 'Button/START.png')
    # 순위표와 아이디 입력
    smooth('Button/RANKING.png', ui.button('RANKING', 148), 'Button/START.png')
    smooth('Button/OK.png', ui.button('OK', 132), 'Button/START.png')
    smooth('Button/SKIP.png', ui.button('SKIP', 132), 'Button/START.png')
    smooth('Button/ChangeId.png', ui.button('CHANGE ID', 160), 'Button/START.png')
    smooth('Button/PastSeason.png', ui.button('PAST SEASON', 200), 'Button/START.png')
    smooth('Button/ThisSeason.png', ui.button('THIS SEASON', 200), 'Button/START.png')
    # 모드 선택 (스토리·무한)
    for n in ui.MODES:
        smooth(f'Button/Mode{n.title()}.png', ui.mode_card(n), 'Button/START.png')
        smooth(f'Button/Mode{n.title()}Wide.png', ui.mode_card(n, wide=True), 'Button/START.png')
    # 무한 모드의 WAVE 글자와 숫자 (보스 웨이브는 붉은색)
    for suffix, style in (('', font.FLAME), ('Boss', font.CRIMSON)):
        smooth(f'UI/Wave{suffix}.png', ui.round_text('WAVE', 3, style), 'Button/START.png')
        for d in '0123456789':
            smooth(f'UI/Wave{suffix}{d}.png', ui.round_text(d, 3, style), 'Button/START.png')
    # 클리어 등급 설명
    for name, key in (('Head', 'gradehead'), ('Base', 'grade1'), ('Hits', 'grade2'), ('Spells', 'grade3'), ('Retries', 'grade4'), ('Graze', 'grade5'), ('Total', 'grade6'),
                      ('Next', 'gradenext'), ('TipHits', 'gradehits'), ('TipSpells', 'gradespell'), ('TipRetries', 'graderetry'), ('TipPerfect', 'gradeperfect')):
        smooth(f'UI/Grade{name}.png', ui.message(key), 'Button/START.png')
    smooth('UI/Key.png', ui.tile(24, 5, 3), 'Button/START.png')
    smooth('UI/Box.png', ui.tile(40, 9, 5), 'Button/START.png')
    for name, keys in (('IdGuide', ('idguide1', 'idguide2')), ('IdShort', ('idshort1',)), ('IdChecking', ('idcheck1',)), ('IdTaken', ('idtaken1', 'idtaken2')),
                       ('RankLoading', ('rankload1',)), ('RankEmpty', ('rankempty1', 'rankempty2')), ('RankNotReady', ('ranksoon1', 'ranksoon2')),
                       ('RankOffline', ('rankoff1', 'rankoff2'))):
        smooth(f'UI/Message{name}.png', ui.message(*keys), 'Button/START.png')
    smooth('UI/WeaponTitle.png', ui.round_text('SELECT WEAPON', 3, font.ICE), 'Button/START.png')


def do_panels():
    flat('Back/SETTINGBACK.png', ui.setting_panel())
    flat('Back/MenualBack.png', ui.panel('MANUAL', 211, ty=22))
    flat('Back/Practice.png', ui.panel('PRACTICE', 217, ty=40), 'Back/Paused.png')
    flat('Back/Paused.png', ui.panel('PAUSED', 221))
    flat('Back/Ranking.png', ui.panel('RANKING', 263, size=4, ty=20, meteors=2, star=(600, 60)), 'Back/Paused.png')
    flat('Back/PlayerId.png', ui.panel('PLAYER ID', 269, ty=24, star=(566, 44)), 'Back/Paused.png')
    flat('Back/GameOVER.png', ui.panel('GAME OVER', 251, style=font.CRIMSON, ty=46))
    flat('Back/Clear.png', ui.panel('CLEAR', 241, size=7, ty=48))
    flat('Back/DifficultyBack.png', ui.difficulty_panel(), 'Back/SETTINGBACK.png')
    flat('Back/ModeBack.png', ui.panel('SELECT MODE', 277, size=4, ty=26, meteors=2, star=(586, 44)), 'Back/SETTINGBACK.png')
    for i in (1, 2, 3):
        smooth(f'Back/Round{i}.png', ui.round_text(f'ROUND {i}', 4))
    smooth('Back/BOSS 1.png', ui.round_text('BOSS', 6, font.CRIMSON))
    smooth('Back/RoundClear.png', ui.round_text('ROUND CLEAR', 3, font.ICE), 'Button/START.png')
    smooth('Back/Endless.png', ui.round_text('ENDLESS', 4, font.VIOLET), 'Button/START.png')
    smooth('Back/WaveClear.png', ui.round_text('WAVE CLEAR', 3, font.ICE), 'Button/START.png')
    smooth('UI/BandFade.png', ui.band_fade(), 'Button/START.png')
    flat('Back/MainMenu.png', ui.menu_back())


def do_mobile():
    """세로 화면(폰)과 터치 조작에만 쓰는 그림"""
    flat('Back/TallSky.png', ui.tall_sky(), 'Back/SETTINGBACK.png')
    flat('Back/TallMenu.png', ui.tall_menu(), 'Back/SETTINGBACK.png')
    flat('Back/ManualTall.png', ui.tall_manual(), 'Back/SETTINGBACK.png')
    for text, size, style in (('SETTING', 6, font.FLAME), ('PAUSED', 7, font.FLAME), ('GAME OVER', 5, font.CRIMSON), ('CLEAR', 8, font.FLAME),
                              ('DIFFICULTY', 5, font.FLAME), ('PRACTICE', 6, font.FLAME), ('MANUAL', 6, font.FLAME), ('RANKING', 6, font.FLAME), ('PLAYER ID', 5, font.FLAME), ('SELECT MODE', 4, font.FLAME)):
        smooth(f"UI/Title{text.title().replace(' ', '')}.png", ui.round_text(text, size, style), 'Button/START.png')
    for text in ui.SETTING_ROWS:
        smooth(f'UI/Label{text.title()}.png', ui.round_text(text, 3), 'Button/START.png')
    smooth('UI/PauseButton.png', ui.pause_button(), 'Button/START.png')
    smooth('UI/SkipButton.png', ui.button('SKIP', 92, 30), 'Button/START.png')
    smooth('UI/GuideTouch.png', ui.control_guide(True), 'Button/START.png')
    smooth('UI/GuideKeys.png', ui.control_guide(False), 'Button/START.png')


def do_abilities():
    """무한 모드의 능력 카드와 보조 무기"""
    base, evolved = abilities.icons()
    keys = ['Drone', 'Saw', 'Boomerang', 'Rocket', 'Meteor', 'Mine', 'Thunder', 'Beam', 'Frost', 'Orbit', 'Flak', 'Hole',
            'Power', 'Rapid', 'Multi', 'Pierce', 'Split', 'Crit', 'Acid', 'Shield', 'Magnet',
            'Drift', 'Chain', 'Slow', 'Nerve', 'Berserk', 'Repair', 'Finisher',
            'Heart', 'Charge', 'Overload', 'Overclock', 'Bounty']
    for k, icon in zip(keys, base):
        smooth(f'Ability/Icon{k}.png', icon, 'Button/START.png')
        smooth(f'Ability/Text{k}.png', ui.message(f'ab{k}1', f'ab{k}2'), 'Button/START.png')
    for k, icon in zip(keys, evolved):
        smooth(f'Ability/Icon{k}Evo.png', icon, 'Button/START.png')
        smooth(f'Ability/Text{k}Evo.png', ui.message(f'ev{k}1', f'ev{k}2'), 'Button/START.png')
    for i, k in enumerate(('Blue', 'Violet', 'Gold', 'Evolve')):
        smooth(f'Ability/Card{k}.png', abilities.card_frame(i), 'Button/START.png')
        smooth(f'Ability/Card{k}Wide.png', abilities.card_frame(i, True), 'Button/START.png')
    for k in ('Set', 'Evolve', 'Aim'):
        smooth(f'Ability/Tip{k}.png', ui.message(f'abTip{k}'), 'Button/START.png')
    smooth('Ability/Slot.png', abilities.slot(), 'Button/START.png')
    smooth('Ability/Pip.png', abilities.pip(), 'Button/START.png')
    smooth('Ability/TitleLevel.png', ui.round_text('LEVEL UP!', 3, font.ICE), 'Button/START.png')
    smooth('Ability/TitleReward.png', ui.round_text('BOSS REWARD', 3, font.FLAME), 'Button/START.png')
    for k, cv in abilities.world_art().items():
        new_meta(SPR + f'Ability/Shot{k}.png', SPR + 'FX/OrbViolet.png')
        world(f'Ability/Shot{k}.png', cv, 1)


def do_hangar():
    """격납고: 메뉴 버튼, 바탕, 크레딧과 메달"""
    smooth('Button/HANGAR.png', ui.button('HANGAR', 148), 'Button/START.png')
    smooth('Button/MEDALS.png', ui.button('MEDALS', 148), 'Button/START.png')
    flat('Back/Hangar.png', ui.panel('HANGAR', 283, size=4, ty=20, meteors=2, star=(600, 60)), 'Back/Paused.png')
    smooth('UI/TitleHangar.png', ui.round_text('HANGAR', 6), 'Button/START.png')
    smooth('UI/Credit.png', items.coin(23), 'Button/START.png')
    smooth('UI/Arrow.png', items.arrow(), 'Button/START.png')
    for i, k in enumerate(('Locked', 'Bronze', 'Silver', 'Gold')):
        smooth(f'UI/Medal{k}.png', items.medal(i), 'Button/START.png')
    # 메인 메뉴에서 반짝이는 별과 별똥별 (MenuAmbience)
    import space
    from pixart import Canvas
    twinkle = Canvas(17, 17)
    space.sparkle(twinkle, 8, 8, 7, space.STAR_WARM)
    smooth('UI/Twinkle.png', twinkle, 'Button/START.png')
    streak = Canvas(44, 26)
    space.meteor(streak, 1, 23, 40)
    smooth('UI/Meteor.png', streak, 'Button/START.png')


def do_maps():
    cv = ui.scroll_map()
    p = SPR + 'Back/Map.png'
    cv.save(p, 2)
    write_meta(p, cv.w * 2, cv.h * 2, 100, True, wrap=True)
    print('Back/Map.png', cv.w, cv.h)
    # 2·3라운드와 보스전 배경 (1라운드는 Map.png)
    for sky, n in ((2, 'MapRound2'), (3, 'MapRound3'), (4, 'MapBoss')):
        c = ui.scroll_map(seed=77 + sky * 31, sky=sky)
        q = SPR + f'Back/{n}.png'
        c.save(q, 2)
        new_meta(q, p)
        write_meta(q, c.w * 2, c.h * 2, 100, True, wrap=True)
        print(f'Back/{n}.png', c.w, c.h)
    for n, s in (('Map1', 177), ('Map2', 277)):
        c = ui.scroll_map(664, 220, s, features=False)
        c.save(SPR + f'Back/{n}.png', 2)
        write_meta(SPR + f'Back/{n}.png', c.w * 2, c.h * 2, 100, True, wrap=True)


def do_story():
    for k, f in scenes.ALL.items():
        flat(f'Story/{k}.png', f())
    for k in [f'story{i}' for i in range(1, 5)] + [f'ending{i}' for i in range(1, 4)]:
        line = scenes.CAPTION_LINES.get(k, 'orange')
        flat(f'Story/caption_{k}.png', scenes.caption(k, line=line), 'Story/story_scene_1.png')
        flat(f'Story/caption_{k}_tall.png', scenes.caption(k + 'a', k + 'b', line=line), 'Story/story_scene_1.png')


def do_web():
    """웹에서 게임을 불러오는 동안 보여 주는 그림 (게임 밖의 HTML이 쓰므로 Unity 설정 파일은 건드리지 않음)"""
    out = ROOT + '/Assets/WebGLTemplates/Space/'
    # 불꽃이 다른 두 장을 같은 크기로 잘라, 겹쳐 놓고 번갈아 보이게 함
    frames = [ships.sprite('player', f) for f in (.55, 1.0)]   # 앞이 위
    boxes = [f.bbox() for f in frames]
    box = (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    for i, f in enumerate(frames):
        f.crop(*box).save(out + f'ship{i + 1}.png', 4)
    foe = ships.sprite('fighter', 1).rot_cw().rot_cw()   # 아래를 봄
    foe.crop(*foe.bbox()).save(out + 'foe.png', 4)
    ui.logo().save(out + 'logo.png', 2)
    print('web', box[2] - box[0], box[3] - box[1])


if __name__ == '__main__':
    todo = sys.argv[1:] or ['ships', 'items', 'ui', 'panels', 'mobile', 'abilities', 'hangar', 'maps', 'story', 'web']
    for k in todo:
        globals()['do_' + k]()

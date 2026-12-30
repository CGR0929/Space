"""무한 모드 순위표 API (Vercel Python 함수, 표준 라이브러리만 사용).

  GET  /api/endless?season=3&id=KIM   상위 순위와 KIM의 순위
  GET  /api/endless?check=KIM         이미 순위에 있는 아이디인지 (모든 시즌)
  POST /api/endless                   {"d": "<아래 내용을 적은 JSON 글자열>", "s": "<d의 서명>"}
      {"op": "start", "season": 3}                                판을 시작하며 번호표(run)를 받음
      {"op": "mark", "run": …, "n": 1, "wave": 2, "score": …}     웨이브를 넘길 때마다 지금까지의 진행
      {"op": "end", "run": …, "n": 9, "id": "KIM", …}             판이 끝남. 여기서만 순위표에 올라간다

조작한 기록을 막는 방법 (게임은 각자의 기기에서 돌아가므로, 게임이 보낸 값을 그대로 믿지 않는다)
  - 번호표와 시각은 서버가 정한다. 번호표 하나로는 한 번만 올릴 수 있다.
  - 서버의 시계로 잰 시간 안에 갈 수 있는 웨이브인지, 그 웨이브에서 나올 수 있는 점수인지 본다.
  - 진행은 늘 앞으로만 가야 하고, 맞은 횟수와 되찾은 하트가 하트 수와 맞아야 한다.
  - 게임의 시계가 서버보다 계속 느리거나 빠르면 속도를 바꾼 것으로 본다.
  - 게임과 나눠 가진 열쇠(KEY)로 서명한 것만 받는다. 저장소에는 열쇠를 올리지 않는다 (Tools/ranking_key.py).
거절한 기록은 까닭과 함께 space:v1:flagged 목록에 남고, space:v1:banned 집합에 넣은 아이디는 올릴 수 없다.

욕설이 들어간 아이디는 보여 줄 때만 별표로 가린다 (mask). 저장소에는 원래 아이디로 남는다.

규칙이 크게 바뀌면 시즌을 올려 순위표를 새로 시작한다. 지난 시즌의 기록은 지우지 않고 볼 수만 있으며,
season이 없는 요청(예전 버전의 게임)은 1시즌을 쓴다.

점수는 Upstash Redis(REST)에 저장하고, 아이디마다 가장 높은 점수와 그때의 웨이브·플레이 시간만 남긴다.
점수가 같으면 플레이 시간이 짧은 쪽이 위다. 그래서 점수 뒤에 시간으로 만든 끝수를 붙여 저장한다 (ranked).
저장소 주소와 비밀번호는 Vercel에서 Redis를 프로젝트에 연결하면 환경 변수로 들어온다. 코드에는 적지 않는다.
아직 연결하지 않았으면 503을 돌려주고, 게임은 "준비 중"으로 표시한다.
"""
import hashlib
import hmac
import json
import os
import re
import secrets
import time
import urllib.request
from http.server import BaseHTTPRequestHandler
from urllib.parse import parse_qs, urlparse

ID = re.compile(r'[A-Z0-9]{2,10}')
TOP = 20                 # 보여 줄 순위 수
MAX_WAVE = 999
MAX_POSTS = 400          # 한 곳에서 10분 동안 보낼 수 있는 횟수 (웨이브마다 한 번이고, 여럿이 같은 인터넷을 쓰기도 함)
PREFIX = 'space:v1:'
SEASON = 3               # 지금 기록을 받는 시즌
KEY = ''                 # 게임과 나눠 가진 열쇠 (16진수). 웹 빌드가 올릴 파일에만 채워 넣는다
RUN = re.compile(r'[0-9a-f]{24}')
RUN_LIFE = 24 * 3600     # 번호표가 살아 있는 시간 (초). 연결이 끊겨 못 올린 기록도 이 안에는 올릴 수 있음
FLAGS_KEPT = 300
TIMES = 10 ** 6          # 점수 뒤의 끝수에 적을 수 있는 플레이 시간 (초)

# 정상 플레이의 한계. 봇이 낸 가장 좋은 기록(웨이브마다 9초, 점수는 400 × 웨이브²)보다 훨씬 넉넉하게 잡음
SPEED = 1.0              # 시험할 때만 바꿈: 게임을 몇 배로 빨리 돌리는지
WAVE_TIME = 6.0          # 한 웨이브에 평균 이만큼은 걸림 (초)
WAVE_STEP = 2.0          # 이어진 두 웨이브 사이의 가장 짧은 시간
MIN_MARKS = 0.25         # 지나온 웨이브 가운데 이만큼은 진행이 와 있어야 함 (연결이 나쁜 폰에서는 조금 빠질 수 있음)
LATE_START = 3           # 번호표는 이 웨이브까지만 받을 수 있음 (시작할 때 연결이 잠깐 끊겨도 되게)
HEARTS = 3
# 시즌마다 점수를 적는 곳. 2시즌: 능력 카드와 보조 무기가 생긴 뒤, 3시즌: 적이 강해지고 새 능력이 생긴 뒤
RUNS = PREFIX + 'run:'
BOARDS = {1: PREFIX + 'endless', 2: PREFIX + 'endless:s2', 3: PREFIX + 'endless:s3'}


# 가릴 말. 반복한 글자(FUUCK)와 숫자로 바꾼 글자(SH1T)도 찾는다
HIDDEN = PREFIX + 'hidden'      # 목록에 없어도 가릴 아이디 (직접 넣음)
# 아이디 어디에 있어도 가림
BAD_ANYWHERE = ('FUCK FUCC SHIT(?!A) BITCH NIGGA NIGGER CUNT PUSSY PENIS VAGINA WHORE SLUT ASSHOLE BASTARD FAGGOT RETARD DILDO HITLER '
                'SIBAL SHIBAL CIBAL SIPAL SSIBAR JOTBOB JOTBAP JOTGAT JOTNA JOTMAN BYUNGSIN BYEONGSIN BYENGSIN BUNGSIN '
                'GAESEKI GAESEKKI GAESAEKI GAESAEKKI GAESAKI SAEKKI MICHINNOM MICHINNYEO MICHINNYUN JIRAL NEUGEUM '
                'TLQKF QUDTLS WHWRKX WHWQKQ ROTORL WLFKF SMRMAK SEKS SEXX').split()
# 다른 말 속에도 흔히 들어 있어 (SHINIGAMI, COCKPIT, GRASS), 앞뒤에 숫자만 있을 때 가림
BAD_ALONE = 'NIGA NIGAS NIGER FUK FCK FCKU ASS TITS BOOB BOOBS COCK DICK RAPE RAPIST PORN SEX SEXY CUM FAG NAZI NAZIS KKK JAJI BOJI WKWL QHWL'.split()
LOOKS_LIKE = str.maketrans('01345678', 'OIEASGTB')


class NotReady(Exception):
    """저장소가 아직 연결되지 않음"""


class BadRequest(Exception):
    pass


def redis(*commands):
    """여러 명령을 한 번에 보내고 결과를 순서대로 돌려받음"""
    url = os.environ.get('KV_REST_API_URL') or os.environ.get('UPSTASH_REDIS_REST_URL')
    token = os.environ.get('KV_REST_API_TOKEN') or os.environ.get('UPSTASH_REDIS_REST_TOKEN')
    if not url or not token:
        raise NotReady
    request = urllib.request.Request(url.rstrip('/') + '/pipeline', json.dumps(commands).encode(), {
        'Authorization': 'Bearer ' + token, 'Content-Type': 'application/json'})
    with urllib.request.urlopen(request, timeout=6) as response:
        results = json.loads(response.read())
    for r in results:
        if 'error' in r:
            raise RuntimeError(r['error'])
    return [r.get('result') for r in results]


def clean_id(value):
    value = str(value or '').strip().upper()
    if not ID.fullmatch(value):
        raise BadRequest('bad id')
    return value


def loosely(word):
    """같은 글자를 더 길게 이어 써도 맞는 정규식"""
    letters, rest = re.fullmatch(r'([A-Z]+)(.*)', word).groups()
    return ''.join(f'{m[1]}{{{len(m[0])},}}' for m in re.finditer(r'(.)\1*', letters)) + rest


BAD = re.compile('|'.join(map(loosely, BAD_ANYWHERE)))
BAD_WHOLE = re.compile(r'\d*(' + '|'.join(map(loosely, BAD_ALONE)) + r')\d*')


def mask(player, hidden=()):
    """욕설이 들어간 아이디에서 그 부분을 첫 글자만 남기고 별표로 가림"""
    if player in hidden:
        return player[0] + '*' * (len(player) - 1)
    for text in (player, player.translate(LOOKS_LIKE)):
        whole = BAD_WHOLE.fullmatch(text)
        for start, end in [whole.span(1)] if whole else [m.span() for m in BAD.finditer(text)]:
            # 숫자뿐인 아이디(455)는 글자로 읽지 않음
            if re.search('[A-Z]', player[start:end]):
                player = player[:start + 1] + '*' * (end - start - 1) + player[end:]
    return player


def board_of(season):
    """시즌 번호 → 점수를 적는 곳"""
    try:
        return BOARDS[int(season)]
    except (KeyError, TypeError, ValueError):
        raise BadRequest('bad season')


def waves_of(board):
    return board + ':wave'


def ranked(score, seconds):
    """순위를 매기는 값: 점수에, 빨리 끝낼수록 커지는 끝수를 더함 (점수가 같으면 플레이 시간이 짧은 쪽이 위)"""
    return score + 1 - min(max(seconds, 1), TIMES - 1) / TIMES


def entry(player, value, wave):
    score, rest = divmod(float(value), 1)
    # 끝수가 없으면 시간을 재기 전 시즌의 기록
    return {'id': player, 'score': int(score), 'wave': int(wave or 0), 'time': round((1 - rest) * TIMES) if rest else 0}


def standing(board, player):
    """그 아이디의 점수와 순위 (점수와 시간이 다 같으면 같은 순위). 기록이 없으면 None"""
    score, total = redis(['ZSCORE', board, player], ['ZCARD', board])
    if score is None:
        return None, total
    above, wave = redis(['ZCOUNT', board, f'({score}', '+inf'], ['HGET', waves_of(board), player])
    return dict(entry(player, score, wave), place=above + 1), total


def ranking(board, player):
    flat, hidden = redis(['ZREVRANGE', board, 0, TOP - 1, 'WITHSCORES'], ['SMEMBERS', HIDDEN])
    ids, scores = flat[::2], flat[1::2]
    waves = redis(['HMGET', waves_of(board), *ids])[0] if ids else []
    top = [entry(*row) for row in zip(ids, scores, waves)]
    for k, e in enumerate(top):
        e['place'] = top[k - 1]['place'] if k and all(top[k - 1][name] == e[name] for name in ('score', 'time')) else k + 1
    me, total = standing(board, player) if player else (None, redis(['ZCARD', board])[0])
    # 가린 뒤에도 게임이 내 줄을 알아볼 수 있게 표시해 둠
    for e in top:
        if e['id'] == player:
            e['mine'] = True
        e['id'] = mask(e['id'], hidden)
    if me:
        me['id'] = mask(player, hidden)
    return {'top': top, 'me': me, 'total': total}


def whole(data, name, low, high):
    """정해진 범위의 정수만"""
    value = data.get(name)
    if type(value) is not int or not low <= value <= high:
        raise BadRequest('bad ' + name)
    return value


def opened(envelope):
    """서명을 확인하고 내용을 꺼냄"""
    key = os.environ.get('RANKING_KEY') or KEY
    if not key:
        raise NotReady
    text, sign = envelope.get('d'), envelope.get('s')
    if not isinstance(text, str) or not isinstance(sign, str):
        raise BadRequest('old version')
    if not hmac.compare_digest(hmac.new(bytes.fromhex(key), text.encode(), hashlib.sha256).hexdigest(), sign.lower()):
        raise BadRequest('bad sign')
    try:
        data = json.loads(text)
    except ValueError:
        raise BadRequest('bad body')
    if not isinstance(data, dict):
        raise BadRequest('bad body')
    return data


def most_score(wave):
    """그 웨이브까지 얻을 수 있는 점수의 한계"""
    return 5000 + 3000 * wave + 800 * wave * wave


def most_kills(wave):
    return 40 + sum(12 * min(7, 3 + w // 5) for w in range(1, wave + 1))


def start_run(data, now):
    if data.get('season') != SEASON:
        raise BadRequest('bad season')
    wave = whole(data, 'wave', 1, LATE_START)
    played = whole(data, 'played', 0, 10**9)
    run = secrets.token_hex(12)
    redis(['HSET', RUNS + run, 't0', now, 't', now, 'n', 0, 'first', wave, 'wave', wave, 'score', 0, 'kills', 0, 'hits', 0,
           'healed', 0, 'clock', 0, 'played0', played, 'played', played, 'marks', 0, 'slow', 0], ['EXPIRE', RUNS + run, RUN_LIFE])
    return 200, {'run': run}


def problem(was, data, now, final):
    """지난번에 알린 진행에서 여기까지 올 수 있는지. 문제가 없으면 None"""
    if data['n'] <= was['n']:
        return 'replayed'
    if any(data[k] < was[k] for k in ('wave', 'score', 'kills', 'hits', 'healed', 'clock', 'played')):
        return 'went back'
    total, step = (now - was['t0']) / 1000 * SPEED, (now - was['t']) / 1000 * SPEED
    if (data['wave'] - was['first']) * WAVE_TIME > total + 10:
        return 'too fast'
    if (data['wave'] - was['wave']) * WAVE_STEP > step + 4:
        return 'skipped waves'
    if data['score'] > most_score(data['wave']):
        return 'score too high'
    if data['score'] - was['score'] > most_score(data['wave'] + 1) - most_score(was['wave']) + 10_000:
        return 'score jumped'
    if data['kills'] > most_kills(data['wave'] + 1):
        return 'too many kills'
    lost = data['hits'] - data['healed']
    if not 0 <= lost <= (HEARTS if final else HEARTS - 1):
        return 'hearts do not add up'
    if data['clock'] / 1000 > (now - was['t0']) / 1000 * 1.06 + 6:
        return 'clock too fast'
    # 실제로 싸운 시간: 지난 시간보다 길 수 없고, 넘긴 웨이브 수에 비해 너무 짧을 수도 없음 (카드를 고르는 동안은 빠지므로 절반까지 봐줌)
    played = (data['played'] - was['played0']) / 1000
    if played > total * 1.06 + 6 or played + 10 < (data['wave'] - was['first']) * WAVE_TIME / 2:
        return 'play time does not add up'
    return None


def report(data, now):
    """진행을 확인하고, 판이 끝났으면 순위표에 올림"""
    final = data.get('op') == 'end'
    run = data.get('run')
    if not isinstance(run, str) or not RUN.fullmatch(run):
        raise BadRequest('bad run')
    for name, high in (('n', 10**6), ('score', 10**9), ('kills', 10**6), ('hits', 10**5), ('healed', 10**5), ('clock', 10**9), ('played', 10**9)):
        whole(data, name, 0, high)
    whole(data, 'wave', 1, MAX_WAVE)
    player = clean_id(data.get('id')) if final else ''

    flat, = redis(['HGETALL', RUNS + run])
    was = dict(zip(flat[::2], flat[1::2])) if flat else None
    if not was:
        raise BadRequest('no such run')
    why, done = was.pop('bad', ''), was.pop('done', '')
    was = {k: int(v) for k, v in was.items()}
    if done:
        # 답을 못 받아 다시 보낸 것이면 같은 답을, 한 번 쓴 번호표로 다른 기록을 올리려는 것이면 거절
        if final and done == f'{player} {data["score"]} {data["wave"]} {data["played"]}':
            return add(BOARDS[SEASON], player, data)
        raise BadRequest('used run')

    if not why:
        why = str(data.get('flag') or '')[:40] or problem(was, data, now, final) or ''
    # 게임의 시계가 서버보다 뚜렷이 느리게 간 구간을 셈 (폰을 잠깐 재운 한두 번은 괜찮음)
    step = now - was['t']
    slow = step > 8000 and data['clock'] - was['clock'] < step * 0.75 - 3000

    if not final:
        fields = dict({k: data[k] for k in ('n', 'wave', 'score', 'kills', 'hits', 'healed', 'clock', 'played')}, t=now, marks=was['marks'] + 1, slow=was['slow'] + slow)
        if why:
            fields['bad'] = why
        redis(['HSET', RUNS + run, *(x for f in fields.items() for x in f)])
        return 200, {}

    if not why and was['slow'] >= 4 and was['slow'] * 2 > was['marks']:
        why = 'clock too slow'
    waves = data['wave'] - was['first']
    if not why and waves > 5 and was['marks'] < waves * MIN_MARKS:
        why = 'progress missing'
    if not why and redis(['SISMEMBER', PREFIX + 'banned', player])[0]:
        why = 'banned'
    if not redis(['HSETNX', RUNS + run, 'done', 'refused' if why else f'{player} {data["score"]} {data["wave"]} {data["played"]}'])[0]:
        raise BadRequest('used run')
    note = why or ('look: never hit' if data['wave'] >= 15 and data['hits'] == 0 else '')
    if note:
        text = json.dumps({'why': note, 'listed': not why, 'at': now // 1000, 'id': player, **{k: data[k] for k in ('score', 'wave', 'kills', 'hits', 'healed')},
                           'seconds': (now - was['t0']) // 1000, 'played': data['played'] // 1000})
        redis(['LPUSH', PREFIX + 'flagged', text], ['LTRIM', PREFIX + 'flagged', 0, FLAGS_KEPT - 1])
    if why:
        return 403, {'error': 'refused'}      # 무엇이 걸렸는지는 알려 주지 않음
    return add(BOARDS[SEASON], player, data)


def add(board, player, data):
    changed, = redis(['ZADD', board, 'GT', 'CH', ranked(data['score'], data['played'] // 1000), player])
    if changed:
        redis(['HSET', waves_of(board), player, data['wave']])
    me, total = standing(board, player)
    return 200, {'me': me, 'total': total, 'improved': bool(changed)}


def submit(envelope, address):
    data = opened(envelope)
    if data.get('op') not in ('start', 'mark', 'end'):
        raise BadRequest('bad op')
    limit = PREFIX + 'posts:' + address
    count, _ = redis(['INCR', limit], ['EXPIRE', limit, 600, 'NX'])
    if count > MAX_POSTS:
        return 429, {'error': 'too many'}
    now = int(time.time() * 1000)
    return start_run(data, now) if data['op'] == 'start' else report(data, now)


class handler(BaseHTTPRequestHandler):
    def reply(self, status, body=None):
        data = json.dumps(body or {}).encode()
        self.send_response(status)
        self.send_header('Content-Type', 'application/json; charset=utf-8')
        self.send_header('Content-Length', str(len(data)))
        self.send_header('Cache-Control', 'no-store')
        # PC 프로그램과 다른 주소에 올린 웹 버전에서도 쓸 수 있게
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Access-Control-Allow-Methods', 'GET, POST, OPTIONS')
        self.send_header('Access-Control-Allow-Headers', 'Content-Type')
        self.end_headers()
        self.wfile.write(data)

    def answer(self, work):
        try:
            status, body = work()
        except BadRequest as e:
            status, body = 400, {'error': str(e)}
        except NotReady:
            status, body = 503, {'error': 'not ready'}
        except Exception as e:
            print('scores failed:', type(e).__name__)     # 자세한 내용은 돌려주지 않음
            status, body = 502, {'error': 'storage'}
        self.reply(status, body)

    def do_OPTIONS(self):
        self.reply(200)

    def do_GET(self):
        query = {k: v[0] for k, v in parse_qs(urlparse(self.path).query).items()}

        def work():
            if 'check' in query:
                player = clean_id(query['check'])
                found = redis(*(['ZSCORE', board, player] for board in BOARDS.values()))
                return 200, {'id': player, 'taken': any(score is not None for score in found)}
            player = clean_id(query['id']) if query.get('id') else None
            return 200, ranking(board_of(query.get('season', 1)), player)
        self.answer(work)

    def do_POST(self):
        def work():
            length = int(self.headers.get('Content-Length') or 0)
            if not 0 < length <= 1000:
                raise BadRequest('bad body')
            try:
                data = json.loads(self.rfile.read(length))
            except ValueError:
                raise BadRequest('bad body')
            if not isinstance(data, dict):
                raise BadRequest('bad body')
            address = (self.headers.get('x-forwarded-for') or self.client_address[0]).split(',')[0].strip()
            return submit(data, address)
        self.answer(work)

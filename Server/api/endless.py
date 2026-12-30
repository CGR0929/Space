"""무한 모드 순위표 API (Vercel Python 함수, 표준 라이브러리만 사용).

  GET  /api/endless?season=2&id=KIM   상위 순위와 KIM의 순위
  GET  /api/endless?check=KIM         이미 순위에 있는 아이디인지 (모든 시즌)
  POST /api/endless                   {"id": "KIM", "score": 12340, "wave": 7, "season": 2}

규칙이 크게 바뀌면 시즌을 올려 순위표를 새로 시작한다. 지난 시즌의 기록은 지우지 않고 그대로 두며,
season이 없는 요청(예전 버전의 게임)은 1시즌을 쓴다.

점수는 Upstash Redis(REST)에 저장하고, 아이디마다 가장 높은 점수와 그때의 웨이브만 남긴다.
저장소 주소와 비밀번호는 Vercel에서 Redis를 프로젝트에 연결하면 환경 변수로 들어온다. 코드에는 적지 않는다.
아직 연결하지 않았으면 503을 돌려주고, 게임은 "준비 중"으로 표시한다.
"""
import json
import os
import re
import urllib.request
from http.server import BaseHTTPRequestHandler
from urllib.parse import parse_qs, urlparse

ID = re.compile(r'[A-Z0-9]{2,10}')
TOP = 20                 # 보여 줄 순위 수
MAX_WAVE = 999
PER_WAVE = 60_000        # 웨이브 하나에서 얻을 수 있는 점수보다 넉넉하게. 이보다 많으면 정상 플레이가 아니므로 받지 않음
MAX_POSTS = 40           # 한 곳에서 10분 동안 올릴 수 있는 횟수
PREFIX = 'space:v1:'
# 시즌마다 점수를 적는 곳. 2시즌: 능력 카드와 보조 무기가 생긴 뒤
BOARDS = {1: PREFIX + 'endless', 2: PREFIX + 'endless:s2'}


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


def board_of(season):
    """시즌 번호 → 점수를 적는 곳"""
    try:
        return BOARDS[int(season)]
    except (KeyError, TypeError, ValueError):
        raise BadRequest('bad season')


def waves_of(board):
    return board + ':wave'


def entry(player, score, wave):
    return {'id': player, 'score': int(float(score)), 'wave': int(wave or 0)}


def standing(board, player):
    """그 아이디의 점수와 순위 (점수가 같으면 같은 순위). 기록이 없으면 None"""
    score, total = redis(['ZSCORE', board, player], ['ZCARD', board])
    if score is None:
        return None, total
    above, wave = redis(['ZCOUNT', board, f'({score}', '+inf'], ['HGET', waves_of(board), player])
    return dict(entry(player, score, wave), place=above + 1), total


def ranking(board, player):
    flat, = redis(['ZREVRANGE', board, 0, TOP - 1, 'WITHSCORES'])
    ids, scores = flat[::2], flat[1::2]
    waves = redis(['HMGET', waves_of(board), *ids])[0] if ids else []
    top = [entry(*row) for row in zip(ids, scores, waves)]
    for k, e in enumerate(top):
        e['place'] = top[k - 1]['place'] if k and top[k - 1]['score'] == e['score'] else k + 1
    me, total = standing(board, player) if player else (None, redis(['ZCARD', board])[0])
    return {'top': top, 'me': me, 'total': total}


def submit(data, address):
    player, score, wave = clean_id(data.get('id')), data.get('score'), data.get('wave')
    board = board_of(data.get('season', 1))
    if type(wave) is not int or not 1 <= wave <= MAX_WAVE:
        raise BadRequest('bad wave')
    if type(score) is not int or not 0 < score <= PER_WAVE * wave:
        raise BadRequest('bad score')

    limit = PREFIX + 'posts:' + address
    count, _ = redis(['INCR', limit], ['EXPIRE', limit, 600, 'NX'])
    if count > MAX_POSTS:
        return 429, {'error': 'too many'}

    changed, = redis(['ZADD', board, 'GT', 'CH', score, player])
    if changed:
        redis(['HSET', waves_of(board), player, wave])
    me, total = standing(board, player)
    return 200, {'me': me, 'total': total, 'improved': bool(changed)}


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

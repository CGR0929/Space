"""순위표 API (Vercel Python 함수, 표준 라이브러리만 사용).

  GET  /api/scores?level=normal&id=KIM   그 난이도의 상위 순위와 KIM의 순위
  GET  /api/scores?check=KIM             이미 순위에 있는 아이디인지
  POST /api/scores                       {"id": "KIM", "level": "normal", "score": 12340, "stage": 4, "grade": ""}

점수는 Upstash Redis(REST)에 난이도별로 저장하고, 아이디마다 가장 높은 점수만 남긴다.
저장소 주소와 비밀번호는 Vercel에서 Redis를 프로젝트에 연결하면 환경 변수로 들어온다. 코드에는 적지 않는다.
아직 연결하지 않았으면 503을 돌려주고, 게임은 "준비 중"으로 표시한다.
"""
import json
import os
import re
import urllib.request
from http.server import BaseHTTPRequestHandler
from urllib.parse import parse_qs, urlparse

LEVELS = ('easy', 'normal', 'hard')
ID = re.compile(r'[A-Z0-9]{2,10}')
GRADES = ('', 'S', 'A', 'B', 'C', 'D')
TOP = 20                 # 보여 줄 순위 수
MAX_SCORE = 2_000_000    # 정상 플레이로는 나올 수 없는 점수는 받지 않음
MAX_POSTS = 40           # 한 곳에서 10분 동안 올릴 수 있는 횟수
PREFIX = 'space:v1:'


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


def clean_level(value):
    if value not in LEVELS:
        raise BadRequest('bad level')
    return value


def board(level):
    return PREFIX + level


def info(level):
    return PREFIX + level + ':info'


def entry(player, score, detail):
    """detail은 "도달한 곳|등급" (4 = 보스까지, 5 = 클리어)"""
    stage, _, grade = (detail or '').partition('|')
    return {'id': player, 'score': int(float(score)), 'stage': int(stage) if stage.isdigit() else 0, 'grade': grade}


def standing(level, player):
    """그 아이디의 점수와 순위 (점수가 같으면 같은 순위). 기록이 없으면 None"""
    score, total = redis(['ZSCORE', board(level), player], ['ZCARD', board(level)])
    if score is None:
        return None, total
    above, detail = redis(['ZCOUNT', board(level), f'({score}', '+inf'], ['HGET', info(level), player])
    return dict(entry(player, score, detail), place=above + 1), total


def ranking(level, player):
    flat, = redis(['ZREVRANGE', board(level), 0, TOP - 1, 'WITHSCORES'])
    ids, scores = flat[::2], flat[1::2]
    details = redis(['HMGET', info(level), *ids])[0] if ids else []
    top = [entry(i, s, d) for i, s, d in zip(ids, scores, details)]
    for k, e in enumerate(top):
        e['place'] = top[k - 1]['place'] if k and top[k - 1]['score'] == e['score'] else k + 1
    me, total = standing(level, player) if player else (None, redis(['ZCARD', board(level)])[0])
    return {'level': level, 'top': top, 'me': me, 'total': total}


def submit(data, address):
    player, level = clean_id(data.get('id')), clean_level(data.get('level'))
    score, stage, grade = data.get('score'), data.get('stage', 0), data.get('grade', '')
    if type(score) is not int or not 0 < score <= MAX_SCORE:
        raise BadRequest('bad score')
    if type(stage) is not int or not 0 <= stage <= 5 or grade not in GRADES:
        raise BadRequest('bad detail')

    limit = PREFIX + 'posts:' + address
    count, _ = redis(['INCR', limit], ['EXPIRE', limit, 600, 'NX'])
    if count > MAX_POSTS:
        return 429, {'error': 'too many'}

    changed, = redis(['ZADD', board(level), 'GT', 'CH', score, player])
    if changed:
        redis(['HSET', info(level), player, f'{stage}|{grade}'])
    me, total = standing(level, player)
    return 200, {'level': level, 'me': me, 'total': total, 'improved': bool(changed)}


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
                found = redis(*(['ZSCORE', board(level), player] for level in LEVELS))
                return 200, {'id': player, 'taken': any(s is not None for s in found)}
            player = clean_id(query['id']) if query.get('id') else None
            return 200, ranking(clean_level(query.get('level')), player)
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

"""순위표 API를 이 PC에서 확인한다: 가짜 Redis(메모리)를 띄우고 api/scores.py를 그대로 실행.

    python Server/test_scores.py            확인만 하고 끝
    python Server/test_scores.py serve 8791 게임에서 접속해 볼 수 있게 계속 실행
"""
import json
import os
import sys
import threading
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'api'))
import scores


class FakeRedis(BaseHTTPRequestHandler):
    """api가 쓰는 명령만 흉내 냄"""
    zsets, hashes, counters = {}, {}, {}
    lock = threading.Lock()

    def run(self, name, *a):
        z = self.zsets.setdefault(a[0], {})
        h = self.hashes.setdefault(a[0], {})
        if name == 'ZADD':
            assert a[1:3] == ('GT', 'CH')
            score, member = float(a[3]), a[4]
            if member in z and z[member] >= score:
                return 0
            z[member] = score
            return 1
        if name == 'ZSCORE':
            return f'{z[a[1]]:g}' if a[1] in z and z[a[1]] < 1e5 else str(int(z[a[1]])) if a[1] in z else None
        if name == 'ZCARD':
            return len(z)
        if name == 'ZCOUNT':
            assert a[1][0] == '(' and a[2] == '+inf'
            return sum(s > float(a[1][1:]) for s in z.values())
        if name == 'ZREVRANGE':
            rows = sorted(z.items(), key=lambda r: (r[1], r[0]), reverse=True)[int(a[1]):int(a[2]) + 1]
            return [x for m, s in rows for x in (m, str(int(s)))]
        if name == 'HSET':
            h[a[1]] = a[2]
            return 1
        if name == 'HGET':
            return h.get(a[1])
        if name == 'HMGET':
            return [h.get(k) for k in a[1:]]
        if name == 'INCR':
            self.counters[a[0]] = self.counters.get(a[0], 0) + 1
            return self.counters[a[0]]
        if name == 'EXPIRE':
            return 1
        raise AssertionError('unknown command ' + name)

    def do_POST(self):
        commands = json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        assert self.path == '/pipeline' and self.headers['Authorization'] == 'Bearer test'
        with self.lock:
            data = json.dumps([{'result': self.run(*c)} for c in commands]).encode()
        self.send_response(200)
        self.send_header('Content-Length', str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def log_message(self, *args):
        pass


class Api(scores.handler):
    def do_GET(self):
        # 게임의 "준비 중" 화면 확인용 주소
        if self.path.startswith('/notready'):
            return self.reply(503, {'error': 'not ready'})
        super().do_GET()

    def log_message(self, *args):
        pass


class Server(ThreadingHTTPServer):
    daemon_threads = True
    request_queue_size = 64


def start(handler, port=0):
    server = Server(('127.0.0.1', port), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return f'http://127.0.0.1:{server.server_address[1]}'


def call(url, body=None, raw=None):
    data = raw if raw is not None else json.dumps(body).encode() if body is not None else None
    try:
        with urllib.request.urlopen(urllib.request.Request(url, data, {'Content-Type': 'text/plain'}), timeout=5) as r:
            return r.status, json.loads(r.read()), r.headers
    except urllib.error.HTTPError as e:
        return e.code, json.loads(e.read()), e.headers


def check(name, ok, detail=''):
    print('OK  ' if ok else 'FAIL', name, '' if ok else detail)
    if not ok:
        check.failed = True


check.failed = False


def tests(api):
    for k in ('KV_REST_API_URL', 'KV_REST_API_TOKEN'):
        os.environ.pop(k, None)
    check('storage not connected -> 503', call(api + '?level=easy')[0] == 503)
    os.environ['KV_REST_API_URL'], os.environ['KV_REST_API_TOKEN'] = store, 'test'

    s, r, h = call(api + '?level=normal')
    check('empty board', s == 200 and r == {'level': 'normal', 'top': [], 'me': None, 'total': 0}, r)
    check('CORS for the PC version', h['Access-Control-Allow-Origin'] == '*')

    post = lambda i, score, level='normal', stage=2, grade='': call(api, {'id': i, 'level': level, 'score': score, 'stage': stage, 'grade': grade})
    s, r, _ = post('kim', 5000)
    check('first score is first place, id in capitals', s == 200 and r['me'] == {'id': 'KIM', 'score': 5000, 'stage': 2, 'grade': '', 'place': 1} and r['improved'], r)
    post('LEE', 125280, stage=5, grade='S')
    s, r, _ = post('KIM', 3000, stage=1)
    check('lower score does not replace', r['me']['score'] == 5000 and r['me']['stage'] == 2 and not r['improved'] and r['me']['place'] == 2 and r['total'] == 2, r)
    s, r, _ = post('KIM', 200000, stage=5, grade='A')
    check('higher score replaces and takes the lead', r['me'] == {'id': 'KIM', 'score': 200000, 'stage': 5, 'grade': 'A', 'place': 1}, r)
    post('PARK', 125280)
    s, r, _ = call(api + '?level=normal&id=PARK')
    check('same score shares the place', [(e['id'], e['place']) for e in r['top']][0] == ('KIM', 1) and {e['place'] for e in r['top'][1:]} == {2} and r['me']['place'] == 2, r)
    for k in range(30):
        call(api, {'id': f'BOT{k}', 'level': 'normal', 'score': 1000 + k, 'stage': 1})
    s, r, _ = call(api + '?level=normal&id=BOT0')
    check('top 20 and my place below it', len(r['top']) == 20 and r['me']['place'] == 33 and r['total'] == 33, (len(r['top']), r['me'], r['total']))
    check('levels are separate', call(api + '?level=hard')[1]['total'] == 0)
    check('id check', call(api + '?check=lee')[1]['taken'] and not call(api + '?check=NOBODY')[1]['taken'])

    FakeRedis.counters.clear()
    bad = [dict(id='A'), dict(id='ELEVENCHARS'), dict(id='<B>'), dict(id='한글'), dict(level='x'), dict(score=0), dict(score=-5), dict(score=1.5),
           dict(score='9'), dict(score=True), dict(score=scores.MAX_SCORE + 1), dict(stage=9), dict(grade='Z')]
    good = dict(id='BAD', level='easy', score=10, stage=1, grade='')
    results = [call(api, dict(good, **b))[0] for b in bad]
    check('bad values are refused', set(results) == {400}, list(zip(bad, results)))
    check('bad bodies are refused', {call(api, raw=b)[0] for b in (b'', b'{', b'[]', b'"x"', b'x' * 2000)} == {400})
    check('nothing bad was stored', call(api + '?level=easy')[1]['total'] == 0)
    codes = [call(api, dict(good, id='SPAM'))[0] for _ in range(scores.MAX_POSTS + 1)]
    check('too many posts are refused', codes[-1] == 429 and set(codes[:-1]) == {200}, codes)

    os.environ['KV_REST_API_URL'] = 'http://127.0.0.1:9'
    s, r, _ = call(api + '?level=easy')
    check('storage down -> 502 without details', s == 502 and r == {'error': 'storage'}, (s, r))
    os.environ['KV_REST_API_URL'] = store
    for d in (FakeRedis.zsets, FakeRedis.hashes, FakeRedis.counters):
        d.clear()


store = start(FakeRedis)
if __name__ == '__main__':
    if sys.argv[1:2] == ['serve']:
        os.environ['KV_REST_API_URL'], os.environ['KV_REST_API_TOKEN'] = store, 'test'
        scores.MAX_POSTS = 10 ** 6
        api = start(Api, int(sys.argv[2]))
        for i, (name, score, stage, grade) in enumerate((('MINJUN', 184200, 5, 'S'), ('SEOYEON', 152730, 5, 'A'), ('SPACE99', 131060, 5, 'B'), ('ACE', 98410, 4, ''),
                                                        ('NOVA', 77300, 4, ''), ('JIHO', 61250, 3, ''), ('STAR7', 40980, 3, ''), ('LUNA', 22140, 2, ''),
                                                        ('KIM', 14370, 2, ''), ('BLUE', 9020, 1, ''), ('TEN', 5210, 1, ''))):
            for level in scores.LEVELS[:2]:
                call(api + '/api/scores', dict(id=name, level=level, score=score if level == 'normal' else score // 2, stage=stage, grade=grade))
        print('ready', api + '/api/scores', flush=True)
        threading.Event().wait()
    tests(start(Api) + '/api/scores')
    print('FAILED' if check.failed else 'ALL OK')
    sys.exit(check.failed)

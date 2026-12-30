"""순위표 API를 이 PC에서 확인한다: 가짜 Redis(메모리)를 띄우고 api/endless.py를 그대로 실행.

    python Server/test_endless.py            확인만 하고 끝
    python Server/test_endless.py serve 8791 게임에서 접속해 볼 수 있게 계속 실행 (진행 확인은 느슨하게)
    python Server/test_endless.py strict 8791 4  진짜 규칙 그대로. 게임을 4배속으로 돌려 정상 플레이가 걸리지 않는지 볼 때
"""
import hashlib
import hmac
import json
import os
import sys
import threading
import time
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'api'))
import endless


class FakeRedis(BaseHTTPRequestHandler):
    """api가 쓰는 명령만 흉내 냄"""
    zsets, hashes, counters, lists, sets = {}, {}, {}, {}, {}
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
            return f'{z[a[1]]:.17g}' if a[1] in z else None
        if name == 'ZCARD':
            return len(z)
        if name == 'ZCOUNT':
            assert a[1][0] == '(' and a[2] == '+inf'
            return sum(s > float(a[1][1:]) for s in z.values())
        if name == 'ZREVRANGE':
            rows = sorted(z.items(), key=lambda r: (r[1], r[0]), reverse=True)[int(a[1]):int(a[2]) + 1]
            return [x for m, s in rows for x in (m, f'{s:.17g}')]
        if name == 'HSET':
            assert len(a) % 2 == 1
            h.update({str(k): str(v) for k, v in zip(a[1::2], a[2::2])})
            return 1
        if name == 'HSETNX':
            return 0 if a[1] in h else h.update({a[1]: str(a[2])}) or 1
        if name == 'HGETALL':
            return [x for row in h.items() for x in row]
        if name == 'SMEMBERS':
            return sorted(self.sets.get(a[0], ()))
        if name == 'SISMEMBER':
            return int(a[1] in self.sets.get(a[0], ()))
        if name == 'LPUSH':
            self.lists.setdefault(a[0], []).insert(0, a[1])
            return 1
        if name == 'LTRIM':
            self.lists[a[0]] = self.lists[a[0]][int(a[1]):int(a[2]) + 1]
            return 'OK'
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


class Api(endless.handler):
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


class Clock:
    """서버의 시계를 마음대로 돌림"""
    ahead = 0.0

    @staticmethod
    def time():
        return time.time() + Clock.ahead


TEST_KEY = '00112233445566778899aabbccddeeff'


def signed(data, key=TEST_KEY):
    text = json.dumps(data)
    return {'d': text, 's': hmac.new(bytes.fromhex(key), text.encode(), hashlib.sha256).hexdigest()}


class Run:
    """게임이 하는 대로 한 판을 알림"""
    def __init__(self, api, wave=1):
        self.api, self.n, self.clock, self.played = api, 0, 0, 0
        self.was = dict(wave=wave, score=0, kills=0, hits=0, healed=0)
        self.status, reply, _ = call(api, signed({'op': 'start', 'season': 3, 'wave': wave, 'played': 0}))
        self.run = reply.get('run')

    def send(self, op, seconds=11.0, clock=None, played=None, **data):
        """seconds: 서버의 시계로 지난 시간, clock: 게임의 시계로 지난 시간, played: 그중 싸운 시간"""
        Clock.ahead += seconds
        self.played += int((min(seconds, 10) if played is None else played) * 1000)
        self.clock += int((seconds if clock is None else clock) * 1000)
        self.n += 1
        self.was.update(data)
        return call(self.api, signed(dict(self.was, op=op, run=self.run, n=self.n, clock=self.clock, played=self.played)))

    def play(self, player, score, wave, **data):
        """웨이브마다 알리며 wave까지 간 뒤 끝냄"""
        for w in range(self.was['wave'] + 1, wave + 1):
            self.send('mark', wave=w, score=max(self.was['score'], int(score * (w / wave) ** 2 * 0.9)), kills=w * 8)
        return self.send('end', id=player, score=score, **data)


def flagged():
    rows = FakeRedis.lists.get('space:v1:flagged', [])
    return json.loads(rows[0])['why'] if rows else None


def tests(api):
    endless.time = Clock
    for k in ('KV_REST_API_URL', 'KV_REST_API_TOKEN', 'RANKING_KEY'):
        os.environ.pop(k, None)
    check('storage not connected -> 503', call(api)[0] == 503)
    os.environ['KV_REST_API_URL'], os.environ['KV_REST_API_TOKEN'] = store, 'test'
    check('no key on the server -> 503', call(api, signed({'op': 'start', 'season': 3, 'wave': 1}))[0] == 503)
    os.environ['RANKING_KEY'] = TEST_KEY
    check('score and time come back as they were', all(endless.entry('A', f'{endless.ranked(s, t):.17g}', 1) == {'id': 'A', 'score': s, 'wave': 1, 'time': t}
                                                       for s in (1, 999, 184200, 87654321, 999999999) for t in (1, 59, 754, 86399, 999999)))
    now3 = '?season=3'

    s, r, h = call(api + now3)
    check('empty board', s == 200 and r == {'top': [], 'me': None, 'total': 0}, r)
    check('CORS for the PC version', h['Access-Control-Allow-Origin'] == '*')

    # ───── 정상 플레이 ─────
    post = lambda i, score, wave=4, **k: Run(api).play(i, score, wave, **k)
    s, r, _ = post('kim', 5000)
    check('first score is first place, id in capitals', s == 200 and r['me'] == {'id': 'KIM', 'score': 5000, 'wave': 4, 'time': 40, 'place': 1} and r['improved'], r)
    post('LEE', 85280, wave=14)
    s, r, _ = post('KIM', 3000, wave=9)
    check('lower score does not replace', r['me']['score'] == 5000 and r['me']['wave'] == 4 and not r['improved'] and r['me']['place'] == 2 and r['total'] == 2, r)
    s, r, _ = post('KIM', 200000, wave=21, hits=4, healed=3)
    check('higher score replaces and takes the lead', r['me'] == {'id': 'KIM', 'score': 200000, 'wave': 21, 'time': 210, 'place': 1}, r)
    post('PARK', 85280, wave=14)
    s, r, _ = call(api + now3 + '&id=PARK')
    check('same score and time share the place', [(e['id'], e['place']) for e in r['top']][0] == ('KIM', 1) and {e['place'] for e in r['top'][1:]} == {2} and r['me']['place'] == 2, r)
    s, r, _ = post('CHOI', 85280, wave=12)
    order = [(e['id'], e['place'], e['time']) for e in call(api + now3)[1]['top']]
    check('same score in less time is ahead', order[:2] == [('KIM', 1, 210), ('CHOI', 2, 120)] and [o[1:] for o in order[2:]] == [(3, 140), (3, 140)], order)
    s, r, _ = post('PARK', 85280, wave=11)
    check('the same score again, only faster, counts', r['improved'] and r['me']['place'] == 2 and r['me']['time'] == 110, r)
    s, r, _ = post('PARK', 85280, wave=13)
    check('and slower does not', not r['improved'] and r['me']['time'] == 110 and r['me']['wave'] == 11, r)
    for k in range(30):
        post(f'BOT{k}', 1000 + k, wave=1)
    s, r, _ = call(api + now3 + '&id=BOT0')
    check('top 20 and my place below it', len(r['top']) == 20 and r['me']['place'] == 34 and r['total'] == 34, (len(r['top']), r['me'], r['total']))
    check('id check', call(api + '?check=lee')[1]['taken'] and not call(api + '?check=NOBODY')[1]['taken'])
    check('nobody was flagged', flagged() is None, flagged())

    s, r, _ = post('ACE', 640000, wave=40, hits=9, healed=7)
    check('a very good game is fine', s == 200 and r['me']['place'] == 1, r)
    s, r, _ = post('CLEAN', 90000, wave=16)
    check('never hit: listed, but noted to look at', s == 200 and flagged() == 'look: never hit', (s, flagged()))
    late = Run(api, wave=3)
    check('a ticket may come a little late', late.status == 200 and late.play('LATE', 9000, 5)[0] == 200)
    check('but not in the middle of a game', Run(api, wave=4).status == 400)
    paused = Run(api)
    paused.send('mark', wave=2, score=900)
    paused.send('mark', seconds=1500, wave=3, score=1500)
    check('a long pause is fine', paused.play('PAUSE', 6000, 5)[0] == 200)
    asleep = Run(api)
    asleep.send('mark', wave=2, score=900)
    asleep.send('mark', seconds=600, clock=9, wave=3, score=1500)
    check('a phone that slept once is fine', asleep.play('SLEEP', 6000, 6)[0] == 200)
    lost = Run(api)
    lost.send('mark', wave=2, score=900)
    lost.send('mark', seconds=40, wave=5, score=6000)
    lost.send('mark', wave=6, score=9000)
    check('a few lost reports are fine', lost.send('end', id='LOST', score=9900)[0] == 200)

    # ───── 다시 보내기 ─────
    again = Run(api)
    s, first, _ = again.play('TWICE', 7000, 4)
    again.n -= 1
    s, r, _ = again.send('end', seconds=60, clock=0, played=0)
    check('sending the same end again is harmless', s == 200 and r['me'] == first['me'], (s, r))
    check('a used ticket takes no other score', again.send('end', score=9000)[0] == 400 and again.send('mark', wave=5)[0] == 400)

    # ───── 조작 ─────
    def refused(name, why, run_it):
        FakeRedis.lists.clear()
        status = run_it(Run(api))[0]
        stored = call(api + now3 + '&id=HACK')[1]['me']
        check(name, status == 403 and stored is None and flagged() == why, (status, stored, flagged()))

    refused('a made up score right after the start', 'score too high', lambda x: x.send('end', id='HACK', score=999999))
    refused('a made up wave', 'too fast', lambda x: x.send('end', id='HACK', wave=30, score=300000))
    refused('waves faster than anyone can play', 'too fast', lambda x: [x.send('mark', seconds=3, wave=w, score=w * 500) for w in range(2, 16)] and x.send('end', id='HACK'))
    refused('waiting first and then jumping', 'skipped waves', lambda x: [x.send('mark', seconds=300, wave=2, score=900), x.send('mark', seconds=1, wave=20, score=9000)] and x.send('end', id='HACK'))
    refused('a sudden pile of points', 'score jumped', lambda x: [x.send('mark', wave=w, score=w * 500) for w in range(2, 16)] and x.send('end', id='HACK', score=200000))
    refused('more kills than there are enemies', 'too many kills', lambda x: x.play('HACK', 9000, 5, kills=5000))
    refused('a score that goes down', 'went back', lambda x: [x.send('mark', wave=2, score=2000), x.send('mark', wave=3, score=1000)] and x.send('end', id='HACK'))
    refused('more hits than hearts', 'hearts do not add up', lambda x: x.play('HACK', 9000, 5, hits=9, healed=2))
    refused('alive without hearts', 'hearts do not add up', lambda x: [x.send('mark', wave=2, hits=3), x.send('mark', wave=3)] and x.send('end', id='HACK'))
    refused('the game slowed down', 'clock too slow', lambda x: [x.send('mark', seconds=30, clock=10, wave=w, score=w * 400) for w in range(2, 12)] and x.send('end', id='HACK'))
    refused('the game clock sped up', 'clock too fast', lambda x: [x.send('mark', seconds=10, clock=20, wave=w, score=w * 400) for w in range(2, 6)] and x.send('end', id='HACK'))
    refused('more play time than time', 'play time does not add up', lambda x: [x.send('mark', seconds=10, played=20, wave=w, score=w * 400) for w in range(2, 6)] and x.send('end', id='HACK'))
    refused('play time cut short to win a tie', 'play time does not add up', lambda x: [x.send('mark', played=1, wave=w, score=w * 400) for w in range(2, 16)] and x.send('end', id='HACK'))
    refused('no progress reports', 'progress missing', lambda x: x.send('end', seconds=600, played=300, id='HACK', wave=12, score=9000) if x.send('mark', seconds=1, wave=1) else None)
    refused('the game noticed tampering', 'memory', lambda x: x.play('HACK', 9000, 5, flag='memory'))
    FakeRedis.sets['space:v1:banned'] = {'HACK'}
    refused('a banned id', 'banned', lambda x: x.play('HACK', 9000, 5))
    FakeRedis.sets.clear()
    bad = Run(api)
    bad.send('mark', seconds=1, wave=9, score=9000)
    check('one impossible report spoils the whole game', bad.play('HACK', 40000, 12)[0] == 403)

    before = call(api + now3)[1]['total']
    start_it = {'op': 'start', 'season': 3, 'wave': 1, 'played': 0}
    ok = signed(start_it)
    check('unsigned or wrongly signed messages are refused', {call(api, b)[0] for b in (
        start_it, {'id': 'HACK', 'score': 10, 'wave': 1}, {'id': 'HACK', 'score': 10, 'wave': 1, 'season': 3}, signed(start_it, key='ff' * 16),
        dict(ok, d=ok['d'].replace('1', '2')), dict(ok, s=''), dict(ok, s=None), {'s': ok['s']})} == {400})
    check('the old seasons take no more scores', call(api, signed(dict(start_it, season=2)))[0] == 400 and call(api, signed({'op': 'start'}))[0] == 400)
    x = Run(api)
    good = dict(op='end', run=x.run, n=1, id='BAD', score=10, wave=1, kills=0, hits=0, healed=0, clock=0, played=0)
    bads = [dict(id='A'), dict(id='ELEVENCHARS'), dict(id='<B>'), dict(id='한글'), dict(score=-5), dict(score=1.5), dict(score='9'), dict(score=True), dict(wave=0),
            dict(wave=endless.MAX_WAVE + 1), dict(wave='3'), dict(wave=None), dict(run='0' * 24), dict(run='x'), dict(run=None), dict(run='../../x'), dict(op='x'), dict(n=None), dict(hits=-1), dict(clock='1'), dict(played=None), dict(played=-1)]
    results = [call(api, signed(dict(good, **b)))[0] for b in bads]
    check('bad values are refused', set(results) == {400}, list(zip(bads, results)))
    check('bad bodies are refused', {call(api, raw=b)[0] for b in (b'', b'{', b'[]', b'"x"', b'x' * 2000)} == {400})
    check('unknown seasons are refused', {call(api + '?season=' + x)[0] for x in ('0', '4', 'x')} == {400})
    check('nothing bad was stored', call(api + now3)[1]['total'] == before)

    # ───── 지난 시즌 ─────
    FakeRedis.zsets['space:v1:endless:s2'] = {'OLDKING': 5000.0}
    check('the old season can still be read', call(api + '?season=2')[1]['top'] == [{'id': 'OLDKING', 'score': 5000, 'wave': 0, 'time': 0, 'place': 1}])
    check('an id from any season counts as taken', call(api + '?check=OLDKING')[1]['taken'])

    # ───── 욕설 아이디 가리기 ─────
    masked = {'NIGA': 'N***', 'NIGGA77': 'N****77', 'N1GA': 'N***', 'FUCK': 'F***', 'FUUCKYOU': 'F****YOU', 'SH1T': 'S***', 'XXFUCKXX': 'XXF***XX',
              'JOTBOB': 'J*****', 'SSIBAL': 'S*****', 'S1BAL2': 'S****2', 'TLQKF': 'T****', '12SEX34': '12S**34', 'ASS': 'A**', 'A55': 'A**'}
    check('swear words are masked', {k: endless.mask(k) for k in masked} == masked, {k: endless.mask(k) for k in masked})
    clean = ('CGR UGIZZANG PSW SOM OUO JCM FD 0929 BONGSIK MINJUN SPACE99 SHINIGAMI ONIGAWARA NIIGATA COCKPIT CLASSIC GRASS PASSION ESSEX MORISHITA '
             'SHITAKE GRAPE DICKENS NAZIR CUMULUS 455 1818 80085 SIB SEKI JOTAKU ACE KIM7 PEACOCK').split()
    check('ordinary ids are left alone', all(endless.mask(k) == k for k in clean), [k for k in clean if endless.mask(k) != k])
    old = 'space:v1:endless:s2'
    FakeRedis.zsets[old].update(FUCK=9000.0, SOM=7000.0)
    FakeRedis.sets['space:v1:hidden'] = {'SOM'}
    r = call(api + '?season=2&id=FUCK')[1]
    check('the list hides them, and still marks my own row', [(e['id'], e.get('mine')) for e in r['top']] == [('F***', True), ('S**', None), ('OLDKING', None)] and r['me']['id'] == 'F***', r)
    check('nobody else is told which row it is', not any('mine' in e for e in call(api + '?season=2&id=OLDKING')[1]['top'][:2]))
    check('the storage keeps the real id', 'FUCK' in FakeRedis.zsets[old])
    del FakeRedis.zsets[old]['FUCK'], FakeRedis.zsets[old]['SOM'], FakeRedis.sets['space:v1:hidden']

    FakeRedis.counters.clear()
    codes = [call(api, ok)[0] for _ in range(endless.MAX_POSTS + 1)]
    check('too many posts are refused', codes[-1] == 429 and set(codes[:-1]) == {200}, codes[-3:])

    os.environ['KV_REST_API_URL'] = 'http://127.0.0.1:9'
    s, r, _ = call(api)
    check('storage down -> 502 without details', s == 502 and r == {'error': 'storage'}, (s, r))
    os.environ['KV_REST_API_URL'] = store


store = start(FakeRedis)
if __name__ == '__main__':
    if sys.argv[1:2] in (['serve'], ['strict']):
        os.environ['KV_REST_API_URL'], os.environ['KV_REST_API_TOKEN'] = store, 'test'
        endless.MAX_POSTS = 10 ** 6
        key = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ranking.key')
        os.environ['RANKING_KEY'] = open(key).read().strip() if os.path.exists(key) else TEST_KEY
        if sys.argv[1] == 'serve':
            endless.problem = lambda *a: None       # 시험에서는 점수와 웨이브를 바로 바꾸므로 확인하지 않음
            endless.MIN_MARKS = 0
        else:
            endless.SPEED = float(sys.argv[3])
        api = start(Api, int(sys.argv[2]))
        board = 'space:v1:endless:s3'
        FakeRedis.zsets[board], FakeRedis.hashes[board + ':wave'] = {}, {}
        for name, score, wave, seconds in (('MINJUN', 184200, 27, 754), ('SEOYEON', 152730, 24, 598), ('SPACE99', 131060, 21, 3725), ('ACE', 98410, 17, 402), ('NOVA', 77300, 14, 351),
                                           ('JIHO', 61250, 12, 286), ('STAR7', 40980, 9, 214), ('LUNA', 22140, 6, 133), ('KIM', 14370, 5, 108), ('BLUE', 9020, 3, 71), ('TEN', 5210, 2, 44)):
            FakeRedis.zsets[board][name] = endless.ranked(score, seconds)
            FakeRedis.hashes[board + ':wave'][name] = str(wave)
        for old, rows in (('', (('OLDKING', 347140, 30), ('PSW', 71710, 15))),    # 지난 시즌: 시간이 없고, 욕설 아이디는 가려져야 함
                          (':s2', (('NIGA', 12082830, 345), ('OLDKING', 7364100, 240), ('SOM', 920130, 60), ('FUCKYOU', 119140, 18)))):
            FakeRedis.zsets['space:v1:endless' + old] = {name: float(score) for name, score, _ in rows}
            FakeRedis.hashes['space:v1:endless' + old + ':wave'] = {name: str(wave) for name, _, wave in rows}
        print('ready', api + '/api/endless', flush=True)
        seen = 0
        while True:                                                               # 걸린 기록은 바로 보여 줌
            time.sleep(1)
            rows = FakeRedis.lists.get('space:v1:flagged', [])
            for row in rows[:len(rows) - seen][::-1]:
                print('FLAGGED', row, flush=True)
            seen = len(rows)
    tests(start(Api) + '/api/endless')
    print('FAILED' if check.failed else 'ALL OK')
    sys.exit(check.failed)

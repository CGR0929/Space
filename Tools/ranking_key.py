"""순위표 서버와 게임이 나눠 가질 열쇠를 만든다. 이미 있으면 그대로 두고, 게임 쪽 파일만 없으면 다시 만든다.

    python Tools/ranking_key.py

만드는 파일은 둘 다 저장소에 올리지 않는다 (.gitignore).
  Server/ranking.key                              웹 빌드(BuildWeb)가 올릴 서버 파일에 채워 넣음
  Assets/Scripts/Ranking/RankingKey.Local.cs      게임이 서명할 때 씀

열쇠를 바꾸면 예전에 나눠 준 EXE와 웹 버전은 기록을 올릴 수 없으니, server 파일을 잃어버리지 않게 보관할 것.
열쇠가 새어 나갔을 때는 두 파일을 지우고 다시 실행한 뒤 EXE와 웹을 새로 빌드한다.
"""
import os
import secrets

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SERVER = os.path.join(ROOT, 'Server', 'ranking.key')
CLIENT = os.path.join(ROOT, 'Assets', 'Scripts', 'Ranking', 'RankingKey.Local.cs')


def row(data):
    return ', '.join(f'0x{b:02x}' for b in data)


if not os.path.exists(SERVER):
    with open(SERVER, 'w') as f:
        f.write(secrets.token_hex(32))
    print('made', SERVER)

key = bytes.fromhex(open(SERVER).read().strip())
if not os.path.exists(CLIENT) or os.path.getmtime(CLIENT) < os.path.getmtime(SERVER):
    pad = secrets.token_bytes(41)
    mixed = bytes(k ^ pad[(i * 7 + 3) % len(pad)] for i, k in enumerate(key))
    with open(CLIENT, 'w', encoding='utf-8') as f:
        f.write('// Tools/ranking_key.py가 만든 파일. 저장소에 올리지 않는다\n'
                'public static partial class RankingKey\n{\n'
                '    static partial void Load(ref byte[] a, ref byte[] b)\n    {\n'
                f'        a = new byte[] {{ {row(mixed)} }};\n        b = new byte[] {{ {row(pad)} }};\n    }}\n}}\n')
    print('made', CLIENT)
print('key ready')

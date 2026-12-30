# 순위표 서버

무한 모드의 온라인 순위표다. `api/endless.py` 하나로 되어 있고, 웹 빌드(`Space → Build Web`)가 게임과 함께 `Builds/SpaceWeb/api`에 넣는다.

점수가 높은 순서이고, 점수가 같으면 플레이 시간(일시정지와 카드 고르는 시간은 뺌)이 짧은 쪽이 위다.
저장소에는 점수 뒤에 시간으로 만든 끝수를 붙여 적으므로 `184200.999246`처럼 보인다. (754초)

지난 시즌의 기록은 지우지 않는다. 게임의 순위표에서 PAST SEASON을 누르면 볼 수 있고, 새로 올릴 수는 없다.
(시즌마다 적는 곳: 1시즌 `space:v1:endless`, 2시즌 `space:v1:endless:s2`, 3시즌 `space:v1:endless:s3`)

욕설이 들어간 아이디는 순위표에서 별표로 가려진다. 가릴 말은 `api/endless.py`의 `BAD_ANYWHERE`와 `BAD_ALONE`에 있다.

## 조작한 기록을 막는 방법

게임은 각자의 기기에서 돌아가므로 게임이 보낸 점수를 그대로 믿지 않는다.

1. 판을 시작할 때 서버가 번호표를 주고, 웨이브를 넘길 때마다 진행을 받는다. 번호표 하나로는 한 번만 올릴 수 있다.
2. 서버의 시계로, 그 시간에 갈 수 있는 웨이브인지와 그 웨이브에서 나올 수 있는 점수인지 본다.
3. 맞은 횟수와 되찾은 하트가 하트 수와 맞는지, 게임의 시계가 느려지거나 빨라지지 않았는지 본다.
4. 게임 안에서는 `FairPlay.cs`가 점수와 하트를 고치는 것, 끝나지 않는 무적, 속도 조작을 지켜본다.
5. 보내는 내용에는 게임과 서버만 아는 열쇠로 서명한다.

자동으로 피해 주는 프로그램(봇)은 점수를 고치지 않으므로 따로 막는다.

- 스크립트가 지어낸 키와 터치는 게임에 전달하지 않는다 (`index.html`, `PageGuard.jslib`).
- 게임의 메모리를 페이지의 다른 스크립트가 찾을 수 없게 감춘다.
- 그래도 메모리를 읽어 탄을 피하는 기록은 `BulletDrift.cs`가 알아내 순위표에 올리지 않는다. (`flagged`에 `autoplay`로 남음)

어떻게 알아내는지는 이 저장소에 적혀 있으므로, 순위표를 지키려면 저장소를 비공개로 두는 편이 좋다.

게임 파일을 뜯어고칠 수 있는 사람을 완전히 막을 수는 없다. 그런 기록은 아래 방법으로 지운다.

## 열쇠

`python Tools/ranking_key.py`가 만든다. `Server/ranking.key`와 `RankingKey.Local.cs`는 저장소에 올라가지 않으니 따로 보관한다.
다른 PC에서 빌드하려면 `Server/ranking.key`를 옮긴 뒤 같은 명령을 다시 실행한다. 열쇠를 바꾸면 전에 나눠 준 EXE는 기록을 올릴 수 없다.

## 기록 확인하고 지우기

Vercel의 Storage에서 Redis를 열고, Upstash의 CLI 화면에 적는다. (아이디가 `KIM`일 때)

| 하고 싶은 일 | 명령 |
| --- | --- |
| 거절했거나 눈여겨볼 기록 보기 | `LRANGE space:v1:flagged 0 20` |
| 순위표에서 지우기 | `ZREM space:v1:endless:s3 KIM` |
| 가려진 아이디의 원래 이름 보기 | `ZREVRANGE space:v1:endless:s3 0 19 WITHSCORES` |
| 목록에 없는 욕설 아이디 가리기 | `SADD space:v1:hidden KIM` |
| 가린 것 풀기 | `SREM space:v1:hidden KIM` |
| 더 올리지 못하게 막기 | `SADD space:v1:banned KIM` |
| 막은 것 풀기 | `SREM space:v1:banned KIM` |

`flagged`의 `listed`가 `true`면 순위표에는 올라간 기록이다. 한 번도 맞지 않고 15웨이브를 넘긴 것처럼, 정말 잘한 것일 수도 있어 지켜볼 기록만 이렇게 남는다.

## 확인

`python Server/test_endless.py`는 가짜 저장소를 띄워 정상 기록과 여러 가지 조작을 보내 본다.

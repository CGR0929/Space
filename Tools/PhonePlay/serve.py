"""웹 버전(Builds/SpaceWeb)을 같은 와이파이에 있는 폰에서 열 수 있게 하는 작은 서버.
PlayOnPhone.bat이 실행한다. 이 창을 닫으면 멈춘다."""
import functools
import http.server
import os
import socket
import sys

PORT = 8080
FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Builds', 'SpaceWeb')


class Handler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {
        **http.server.SimpleHTTPRequestHandler.extensions_map,
        '.unityweb': 'application/octet-stream',
        '.webmanifest': 'application/manifest+json',
    }

    def end_headers(self):
        # 새로 빌드하면 폰에서도 바로 새 버전이 열리게
        self.send_header('Cache-Control', 'no-cache')
        super().end_headers()

    def log_message(self, *args):
        pass


class Server(http.server.ThreadingHTTPServer):
    # 브라우저는 여러 파일을 한꺼번에 받으므로, 기본값(5)이면 일부 연결이 거절됨
    request_queue_size = 128


def address():
    """공유기에서 받은 이 PC의 주소 (실제로 보내는 것은 없음)"""
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as s:
        try:
            s.connect(('192.168.0.1', 9))
            return s.getsockname()[0]
        except OSError:
            return '127.0.0.1'


def main():
    host = sys.argv[1] if len(sys.argv) > 1 else '0.0.0.0'
    folder = os.path.abspath(FOLDER)
    if not os.path.exists(os.path.join(folder, 'index.html')):
        print('웹 버전이 없습니다:', folder)
        print('Unity 메뉴의 Space > Build Web (Mobile)로 먼저 만들어 주세요.')
        return
    server = Server((host, PORT), functools.partial(Handler, directory=folder))
    print()
    print('  폰을 이 PC와 같은 와이파이에 연결하고, 폰 브라우저에서 이 주소를 여세요.')
    print()
    print(f'      http://{address()}:{PORT}')
    print()
    print('  방화벽 창이 뜨면 "개인 네트워크"를 허용해야 폰에서 열립니다.')
    print('  그만하려면 이 창을 닫으세요.')
    server.serve_forever()


main()

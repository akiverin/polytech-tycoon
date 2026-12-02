"""Local WebGL preview and avatar review server. Uses only Python's standard library."""
import argparse
from datetime import datetime, timezone
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
import re
from urllib.parse import urlsplit
from uuid import uuid4

WEB_ROOT = Path(__file__).resolve().parents[1]
INBOX = WEB_ROOT.parents[1] / '.studioigor' / 'boards' / 'avatar-reviews'
BOARD = 'Polytech Tycoon · Лица кампуса'
AVATAR_IDS = {f'pt-{index:02}' for index in range(1,21)}


class PreviewHandler(SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Cache-Control', 'no-cache')
        super().end_headers()

    def reply(self, status, message):
        body = json.dumps(message, ensure_ascii=False).encode('utf-8')
        self.send_response(status)
        self.send_header('Content-Type', 'application/json; charset=utf-8')
        self.send_header('Content-Length', str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        if urlsplit(self.path).path != '/avatar-review/feedback':
            return self.reply(404, {'error': 'Unknown endpoint'})
        host = self.headers.get('Host', '')
        if self.headers.get('Origin') not in ('http://' + host, 'https://' + host):
            return self.reply(403, {'error': 'Invalid origin'})
        if self.headers.get_content_type() != 'application/json':
            return self.reply(415, {'error': 'JSON expected'})
        length = self.headers.get('Content-Length', '')
        if not re.fullmatch(r'[0-9]{1,5}', length) or not 1 <= int(length) <= 8192:
            return self.reply(413, {'error': 'Invalid length'})
        try:
            note = json.loads(self.rfile.read(int(length)))
        except (ValueError, UnicodeError):
            return self.reply(400, {'error': 'Malformed JSON'})
        if not isinstance(note, dict) or note.get('board') != BOARD:
            return self.reply(400, {'error': 'Unknown board'})
        votes = note.get('reactions')
        comment = note.get('comment')
        if (not isinstance(votes, dict) or not isinstance(comment, str) or len(comment) > 1600
                or any(i not in AVATAR_IDS or vote not in ('like','dislike') for i,vote in votes.items())
                or not (votes or comment.strip())):
            return self.reply(400, {'error': 'Invalid review'})
        now = datetime.now(timezone.utc)
        name = f'{now:%Y%m%dT%H%M%SZ}-{uuid4().hex[:8]}.json'
        review = {'board': BOARD, 'reactions': votes, 'comment': comment, 'submittedAt': now.isoformat()}
        INBOX.mkdir(parents=True, exist_ok=True)
        (INBOX / name).write_text(json.dumps(review, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
        return self.reply(201, {'saved': True})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--bind', default='127.0.0.1')
    parser.add_argument('--port', default=8775, type=int)
    args = parser.parse_args()
    handler = partial(PreviewHandler, directory=WEB_ROOT)
    with ThreadingHTTPServer((args.bind, args.port), handler) as server:
        print(f'Polytech preview on {args.bind}:{args.port}', flush=True)
        server.serve_forever()


if __name__ == '__main__':
    main()

"""Loopback-only RomM home fixture. Only serve public portal assets, never the project root."""
import argparse
import json
import re
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlsplit

PORTAL = Path(__file__).resolve().parents[1] / "portal"
LIBRARY = (PORTAL / "ui/library.js").read_text(encoding="utf-8")
CATALOG, _ = json.JSONDecoder().raw_decode(LIBRARY.split("const known=", 1)[1])
ITEMS = [dict(id=g["id"], name=g["title"], fs_name=g["filename"], has_file_on_disk=True)
         for g in CATALOG]
MOCK = {
    "/api/users/me": {"id": 1, "username": "Trainer"},
    "/api/roms": {"items": ITEMS, "total": len(ITEMS)},
    "/api/collections": [{"is_favorite": True, "rom_ids": [14]}],
    "/api/saves": [{"rom_id": 14, "updated_at": "2025-01-01T12:00:00Z"}],
}
TYPES = {".js": "text/javascript", ".css": "text/css", ".svg": "image/svg+xml",
         ".png": "image/png", ".html": "text/html; charset=utf-8"}
PAGE = """<!doctype html><html lang="ko"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Pokemon Cloud · 로컬 미리보기</title>
<script>
const theme=new URLSearchParams(location.search).get('theme');
if (['day','night'].includes(theme)) Date.prototype.getHours=()=>theme==='day'?10:21;
document.addEventListener('click',e=>{
 const a=e.composedPath().find(el=>el.tagName==='A');
 if(a && (a.origin!==location.origin || !a.pathname.startsWith('/pokemon-cloud/'))){
   e.preventDefault();alert('로컬 홈 미리보기입니다. 실제 이동과 다운로드는 꺼져 있습니다.');
 }
},true);
</script><script defer src="/pokemon-cloud/portal.js"></script>
<script defer src="/pokemon-cloud/ui/library.js"></script><body></body></html>"""


class Preview(BaseHTTPRequestHandler):
    def do_GET(self):
        path = urlsplit(self.path).path
        if path == "/":
            return self.reply(PAGE.encode(), TYPES[".html"])
        if path in MOCK:
            return self.reply(json.dumps(MOCK[path]).encode(), "application/json")
        if path == "/pokemon-cloud/":
            path += "index.html"
        if re.fullmatch(r"/pokemon-cloud/(?:index\.html|portal\.js|ui/[a-zA-Z0-9_-]+\.(?:css|js|png|svg))", path):
            file = (PORTAL / path[len("/pokemon-cloud/"):]).resolve()
            if file.is_relative_to(PORTAL) and file.is_file():
                return self.reply(file.read_bytes(), TYPES[file.suffix])
        self.send_error(404)

    def reply(self, payload, kind):
        self.send_response(200)
        self.send_header("Content-Type", kind)
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=8765)
    port = parser.parse_args().port
    with ThreadingHTTPServer(("127.0.0.1", port), Preview) as server:
        print(f"http://127.0.0.1:{port}/?theme=day   http://127.0.0.1:{port}/?theme=night", flush=True)
        server.serve_forever()

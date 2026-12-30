import json
import tempfile
import threading
import unittest
from pathlib import Path
from urllib.error import HTTPError
from urllib.request import build_opener, ProxyHandler

from tools.configure import configure, tailnet
from tools.preview import Preview, ThreadingHTTPServer


class ToolsTest(unittest.TestCase):
    def test_render_local_only(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            for item in ("gateway.conf.in", "compose.yaml.in"):
                (root / item).write_bytes((Path(__file__).resolve().parents[1] / item).read_bytes())
            configure(root, "100.64.0.10")
            self.assertIn("listen 100.64.0.10:18981", (root / "gateway.conf").read_text())
            with self.assertRaises(SystemExit):
                configure(root, "100.64.0.11")
            self.assertEqual((root / ".local/server-ip.txt").read_text().strip(), "100.64.0.10")
        for invalid in ("127.0.0.1", "0.0.0.0", "192.168.1.1", "100.64.0.1;"):
            with self.assertRaises(ValueError):
                tailnet(invalid)

    def test_fixture(self):
        with ThreadingHTTPServer(("127.0.0.1", 0), Preview) as srv:
            thread = threading.Thread(target=srv.serve_forever, daemon=True)
            thread.start()
            try:
                base = "http://127.0.0.1:%s" % srv.server_port
                client = build_opener(ProxyHandler({}))
                def get(path):
                    with client.open(base + path, timeout=3) as res:
                        return res.read()
                for theme in ("day", "night"):
                    self.assertIn(b"library.js", get("/?theme=" + theme))
                self.assertIn(b"allowedPath", get("/pokemon-cloud/ui/library.js?v=17"))
                data = json.loads(get("/api/roms?limit=50"))
                self.assertEqual(len(data["items"]), 20)
                for path in ("/.env", "/pokemon-cloud/../.local/server-ip.txt", "/launcher/games.json", "/api/private"):
                    with self.assertRaises(HTTPError) as err:
                        get(path)
                    self.assertEqual(err.exception.code, 404)
            finally:
                srv.shutdown()
                thread.join()

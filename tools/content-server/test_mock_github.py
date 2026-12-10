#!/usr/bin/env python3
"""
Test local de l'espace admin statique SANS vrai jeton ni accès à GitHub : imite les quelques routes de l'API GitHub
utilisées par la page (dépôt, contenus, refs, blobs, arbres, commits) sur un dossier local qui joue le rôle de la branche.

    python tools/content-server/test_mock_github.py <dossier du site> [port API=8790] [port site=8791]
Puis ouvrir  http://localhost:8791/admin/?api=http://localhost:8790
Jeton accepté par cette imitation : « test-token » (tout autre jeton est refusé, comme un jeton faux sur GitHub).
"""
import base64
import hashlib
import json
import sys
import threading
from functools import partial
from http.server import BaseHTTPRequestHandler, SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

SITE = Path(sys.argv[1]).resolve()
API_PORT = int(sys.argv[2]) if len(sys.argv) > 2 else 8790
SITE_PORT = int(sys.argv[3]) if len(sys.argv) > 3 else 8791
blobs, trees, commits = {}, {}, {}
state = {"head": "c0", "n": 0}
commits["c0"] = {"sha": "c0", "tree": {"sha": "t0"}, "message": "départ"}
trees["t0"] = None  # None = l'état du dossier


def new_id(p):
    state["n"] += 1
    return f"{p}{state['n']}"


class Api(BaseHTTPRequestHandler):
    def log_message(self, fmt, *a):
        sys.stderr.write("[API] " + fmt % a + "\n")

    def reply(self, code, obj=None, raw=None):
        body = raw if raw is not None else json.dumps(obj).encode()
        self.send_response(code)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_OPTIONS(self):
        self.send_response(204)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, PATCH, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Authorization, Content-Type, Accept, X-GitHub-Api-Version")
        self.end_headers()

    def auth(self):
        return self.headers.get("Authorization") == "Bearer test-token"

    def body(self):
        return json.loads(self.rfile.read(int(self.headers.get("Content-Length") or 0)) or b"{}")

    def do_GET(self):
        p = self.path.split("?")[0]
        parts = p.strip("/").split("/")
        if self.headers.get("Authorization") and not self.auth():
            return self.reply(401, {"message": "Bad credentials"})
        if len(parts) == 3 and parts[0] == "repos":
            return self.reply(200, {"full_name": "/".join(parts[1:]), "permissions": {"push": self.auth(), "pull": True}})
        if parts[3:4] == ["contents"]:
            f = SITE / "/".join(parts[4:])
            return self.reply(200, raw=f.read_bytes()) if f.is_file() else self.reply(404, {"message": "Not Found"})
        if parts[3:6] == ["git", "ref", "heads"]:
            return self.reply(200, {"object": {"sha": state["head"]}})
        if parts[3:5] == ["git", "commits"]:
            return self.reply(200, commits[parts[5]])
        return self.reply(404, {"message": "Not Found"})

    def do_POST(self):
        if not self.auth():
            return self.reply(401 if self.headers.get("Authorization") else 404, {"message": "Requires authentication"})
        parts = self.path.strip("/").split("/")
        b = self.body()
        if parts[3:5] == ["git", "blobs"]:
            data = base64.b64decode(b["content"])
            sha = hashlib.sha1(data).hexdigest()
            blobs[sha] = data
            return self.reply(201, {"sha": sha})
        if parts[3:5] == ["git", "trees"]:
            t = new_id("t")
            trees[t] = {"base": b["base_tree"], "entries": b["tree"]}
            return self.reply(201, {"sha": t})
        if parts[3:5] == ["git", "commits"]:
            c = new_id("c")
            commits[c] = {"sha": c, "tree": {"sha": b["tree"]}, "message": b["message"], "parents": b["parents"]}
            return self.reply(201, {"sha": c})
        return self.reply(404, {"message": "Not Found"})

    def do_PATCH(self):
        if not self.auth():
            return self.reply(404, {"message": "Not Found"})
        b = self.body()
        c = commits[b["sha"]]
        if c["parents"][0] != state["head"]:
            return self.reply(422, {"message": "Update is not a fast forward"})
        for e in trees[c["tree"]["sha"]]["entries"]:  # applique le commit au dossier
            f = SITE / e["path"]
            if e["sha"] is None:
                f.unlink(missing_ok=True)
            else:
                f.parent.mkdir(parents=True, exist_ok=True)
                f.write_bytes(blobs[e["sha"]])
        state["head"] = b["sha"]
        print(f"[API] commit appliqué : {c['message']}", flush=True)
        return self.reply(200, {"object": {"sha": b["sha"]}})


site = ThreadingHTTPServer(("127.0.0.1", SITE_PORT), partial(SimpleHTTPRequestHandler, directory=str(SITE)))
threading.Thread(target=site.serve_forever, daemon=True).start()
print(f"[LOOMA] Site : http://localhost:{SITE_PORT}/admin/?api=http://localhost:{API_PORT}", flush=True)
ThreadingHTTPServer(("127.0.0.1", API_PORT), Api).serve_forever()

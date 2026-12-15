#!/usr/bin/env python3
"""
Serveur de contenu LOOMA + espace admin (préparé, à lancer en local ; pas encore en ligne).

Le jeu télécharge   GET /content/manifest.json   puis les fichiers qui ont changé (niveaux JSON, musiques),
sans republier l'application sur les stores. L'espace admin (http://localhost:8780/admin) permet de modifier un
niveau, de remplacer une musique et de revenir en arrière ; chaque publication augmente la version du manifeste.

Lancer :
    set LOOMA_ADMIN_TOKEN=un-mot-de-passe-long        (PowerShell : $env:LOOMA_ADMIN_TOKEN="...")
    python tools/content-server/server.py
Sans LOOMA_ADMIN_TOKEN, le serveur fonctionne en lecture seule (le jeu peut lire, personne ne peut publier).

Aucune dépendance : Python 3.10+ uniquement.
"""
import hashlib
import hmac
import json
import os
import re
import shutil
import sys
import time
from http import HTTPStatus
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlparse, parse_qs

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
BASE_LEVELS = REPO / "Assets" / "LOOMA" / "Resources" / "LoomaLevels"
CONTENT = Path(os.environ.get("LOOMA_CONTENT_DIR", HERE / "content"))
ADMIN_PAGE = HERE / "admin" / "index.html"
TOKEN = os.environ.get("LOOMA_ADMIN_TOKEN", "")
PORT = int(os.environ.get("LOOMA_PORT", "8780"))
MAX_BODY = 25 * 1024 * 1024

UNIVERSES = ["stony", "dimerss", "wild_jungle", "coral_kingdom", "frozen_highlands", "mangrove_world",
             "amberfen", "moonlit_lake", "deep_blue", "forgotten_waters", "skyfall_springs"]
AUDIO_SLOTS = ["music_main_theme", "music_chemin_de_la_repentance"] + ["music_" + u for u in UNIVERSES] + [
    "jingle_discovery", "jingle_level_complete", "jingle_universe_complete", "jingle_character_found", "jingle_medal"]
AUDIO_EXT = {"mp3": "audio/mpeg", "ogg": "audio/ogg", "wav": "audio/wav"}
LEVEL_ID = re.compile(r"^(%s)_0[1-6]$" % "|".join(UNIVERSES))
SAFE_PATH = re.compile(r"^(levels/[a-z_]+_0[1-6]\.json|audio/[a-z_0-9]+\.(mp3|ogg|wav))$")


# ---------------------------------------------------------------------------- manifeste

def manifest_path() -> Path:
    return CONTENT / "manifest.json"


def load_manifest() -> dict:
    try:
        return json.loads(manifest_path().read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {"version": 0, "updated": None, "files": [], "removed": [], "history": []}


def save_manifest(m: dict) -> None:
    CONTENT.mkdir(parents=True, exist_ok=True)
    tmp = manifest_path().with_suffix(".tmp")
    tmp.write_text(json.dumps(m, indent=2, ensure_ascii=False), encoding="utf-8")
    tmp.replace(manifest_path())


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 16), b""):
            h.update(chunk)
    return h.hexdigest()


def publish(rel: str, note: str, removed: bool = False) -> dict:
    """Met le manifeste à jour après l'écriture (ou la suppression) d'un fichier publié."""
    m = load_manifest()
    m["version"] = int(m.get("version", 0)) + 1
    m["updated"] = time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())
    m["files"] = [f for f in m.get("files", []) if f["path"] != rel]
    m["removed"] = [r for r in m.get("removed", []) if r != rel]
    if removed:
        m["removed"].append(rel)
    else:
        p = CONTENT / rel
        m["files"].append({"path": rel, "sha256": sha256(p), "size": p.stat().st_size, "version": m["version"]})
    m.setdefault("history", []).insert(0, {"version": m["version"], "date": m["updated"], "path": rel,
                                           "action": "retour à l'original" if removed else "publication", "note": note[:200]})
    m["history"] = m["history"][:200]
    save_manifest(m)
    return m


def backup(rel: str) -> None:
    """Garde l'ancienne version d'un fichier publié (content/_versions) pour pouvoir revenir en arrière à la main."""
    src = CONTENT / rel
    if src.exists():
        dst = CONTENT / "_versions" / f"{time.strftime('%Y%m%d-%H%M%S')}_{rel.replace('/', '_')}"
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)


# ---------------------------------------------------------------------------- niveaux

def base_level(level_id: str):
    p = BASE_LEVELS / f"{level_id}.json"
    return json.loads(p.read_text(encoding="utf-8")) if p.exists() else None


def current_level(level_id: str):
    p = CONTENT / "levels" / f"{level_id}.json"
    if p.exists():
        return json.loads(p.read_text(encoding="utf-8")), True
    return base_level(level_id), False


def validate_level(level_id: str, d) -> list:
    """Contrôles avant publication : le jeu doit pouvoir lire le niveau sans planter."""
    errors = []
    if not isinstance(d, dict):
        return ["Le niveau doit être un objet JSON."]
    if d.get("id") != level_id:
        errors.append(f"« id » doit valoir « {level_id} ».")
    if d.get("universe") not in UNIVERSES:
        errors.append("« universe » inconnu.")
    if not isinstance(d.get("number"), int) or not 1 <= d["number"] <= 6:
        errors.append("« number » doit être un entier de 1 à 6.")
    if not isinstance(d.get("scene"), str) or not d["scene"]:
        errors.append("« scene » manquant (nom de la scène Unity, à ne pas changer).")
    base = base_level(level_id)
    if base and d.get("scene") != base.get("scene"):
        errors.append("« scene » ne doit pas être modifié : la scène existe dans l'application installée.")
    for key in ("title", "universeName", "mainDiscovery", "completeText"):
        v = d.get(key)
        if v is not None and not (isinstance(v, dict) and all(isinstance(v.get(l, ""), str) for l in ("fr", "en", "es"))):
            errors.append(f"« {key} » doit contenir fr, en et es.")
    sp = d.get("species", [])
    if not (isinstance(sp, list) and all(isinstance(s, str) and s for s in sp)) or len(sp) > 8:
        errors.append("« species » doit être une liste de 0 à 8 noms d'espèces.")
    amb = d.get("ambient", [])
    if not isinstance(amb, list) or len(amb) > 16:
        errors.append("« ambient » doit être une liste de 16 lignes au plus.")
    else:
        total = 0
        for i, a in enumerate(amb):
            if not isinstance(a, dict) or not isinstance(a.get("look"), str):
                errors.append(f"ambient[{i}] : « look » manquant.")
                continue
            c = a.get("count", 0)
            if not isinstance(c, int) or not 0 <= c <= 40:
                errors.append(f"ambient[{i}] : « count » doit être entre 0 et 40.")
            else:
                total += c
        limit = max(160, sum(x.get("count", 0) for x in (base or {}).get("ambient", [])))
        if total > limit:
            errors.append(f"Trop d'animaux d'ambiance ({total}) : {limit} au plus pour garder 45 images/s sur téléphone.")
    pal = d.get("palette")
    if pal is not None:
        if not isinstance(pal, dict):
            errors.append("« palette » doit être un objet.")
        else:
            for k, v in pal.items():
                if isinstance(v, dict) and not all(isinstance(v.get(c, 0), (int, float)) and 0 <= v.get(c, 0) <= 4 for c in "rgba"):
                    errors.append(f"palette.{k} : couleurs r, g, b, a entre 0 et 1.")
    return errors


# ---------------------------------------------------------------------------- HTTP

class Handler(BaseHTTPRequestHandler):
    server_version = "LoomaContent/1.0"

    def log_message(self, fmt, *args):
        sys.stderr.write("[LOOMA] %s - %s\n" % (self.address_string(), fmt % args))

    # -- réponses
    def send_bytes(self, code, body: bytes, ctype: str, cache: str = "no-cache"):
        self.send_response(code)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", cache)
        self.send_header("Access-Control-Allow-Origin", "*")  # le jeu WebGL lit le contenu depuis un autre domaine
        self.send_header("X-Content-Type-Options", "nosniff")
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(body)

    def send_json(self, code, obj):
        self.send_bytes(code, json.dumps(obj, ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8")

    def authorized(self) -> bool:
        if not TOKEN:
            return False
        given = self.headers.get("X-Looma-Token", "")
        return hmac.compare_digest(given.encode("utf-8"), TOKEN.encode("utf-8"))

    def read_body(self):
        n = int(self.headers.get("Content-Length") or 0)
        if n > MAX_BODY:
            raise ValueError("Fichier trop gros (25 Mo au plus).")
        return self.rfile.read(n)

    # -- routes
    def do_OPTIONS(self):
        self.send_response(HTTPStatus.NO_CONTENT)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, DELETE, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type, X-Looma-Token")
        self.end_headers()

    def do_HEAD(self):
        self.do_GET()

    def do_GET(self):
        url = urlparse(self.path)
        path = url.path
        if path in ("/", "/admin", "/admin/"):
            return self.send_bytes(200, ADMIN_PAGE.read_bytes(), "text/html; charset=utf-8")
        if path == "/content/manifest.json":
            m = load_manifest()
            m.pop("history", None)  # l'historique reste côté admin
            return self.send_json(200, m)
        if path.startswith("/content/"):
            rel = path[len("/content/"):]
            if not SAFE_PATH.match(rel) or not (CONTENT / rel).is_file():
                return self.send_json(404, {"error": "introuvable"})
            ext = rel.rsplit(".", 1)[-1]
            ctype = "application/json; charset=utf-8" if ext == "json" else AUDIO_EXT[ext]
            return self.send_bytes(200, (CONTENT / rel).read_bytes(), ctype, "public, max-age=60")
        if path == "/api/status":
            m = load_manifest()
            return self.send_json(200, {"version": m.get("version", 0), "updated": m.get("updated"),
                                        "writable": bool(TOKEN), "files": len(m.get("files", []))})
        if path == "/api/levels":
            out = []
            for u in UNIVERSES:
                for n in range(1, 7):
                    lid = f"{u}_0{n}"
                    b = base_level(lid)
                    if b is None:
                        continue
                    d, over = current_level(lid)
                    out.append({"id": lid, "universe": u, "number": n, "title": (d.get("title") or {}).get("fr", lid), "published": over})
            return self.send_json(200, out)
        if path.startswith("/api/level/"):
            lid = path.rsplit("/", 1)[-1]
            if not LEVEL_ID.match(lid):
                return self.send_json(400, {"error": "identifiant de niveau invalide"})
            d, over = current_level(lid)
            if d is None:
                return self.send_json(404, {"error": "niveau inconnu"})
            return self.send_json(200, {"level": d, "published": over})
        if path == "/api/audio":
            m = load_manifest()
            pub = {f["path"].split("/")[1].rsplit(".", 1)[0]: f for f in m.get("files", []) if f["path"].startswith("audio/")}
            return self.send_json(200, [{"slot": s, "published": s in pub, "size": pub.get(s, {}).get("size")} for s in AUDIO_SLOTS])
        if path == "/api/history":
            return self.send_json(200, load_manifest().get("history", []))
        return self.send_json(404, {"error": "introuvable"})

    def do_POST(self):
        if not self.authorized():
            return self.send_json(401, {"error": "mot de passe admin manquant ou faux" if TOKEN else "serveur en lecture seule (LOOMA_ADMIN_TOKEN non défini)"})
        url = urlparse(self.path)
        try:
            body = self.read_body()
        except ValueError as e:
            return self.send_json(413, {"error": str(e)})
        if url.path.startswith("/api/level/"):
            lid = url.path.rsplit("/", 1)[-1]
            if not LEVEL_ID.match(lid) or base_level(lid) is None:
                return self.send_json(400, {"error": "niveau inconnu"})
            try:
                payload = json.loads(body.decode("utf-8"))
            except ValueError:
                return self.send_json(400, {"error": "JSON illisible"})
            level, note = payload.get("level"), str(payload.get("note", ""))
            errors = validate_level(lid, level)
            if errors:
                return self.send_json(422, {"errors": errors})
            rel = f"levels/{lid}.json"
            backup(rel)
            (CONTENT / "levels").mkdir(parents=True, exist_ok=True)
            (CONTENT / rel).write_text(json.dumps(level, indent=4, ensure_ascii=False), encoding="utf-8")
            m = publish(rel, note)
            return self.send_json(200, {"ok": True, "version": m["version"]})
        if url.path.startswith("/api/audio/"):
            slot = url.path.rsplit("/", 1)[-1]
            ext = (parse_qs(url.query).get("ext") or [""])[0].lower()
            if slot not in AUDIO_SLOTS or ext not in AUDIO_EXT:
                return self.send_json(400, {"error": "emplacement ou format inconnu (mp3, ogg, wav)"})
            if len(body) < 1024:
                return self.send_json(400, {"error": "fichier audio vide ou trop petit"})
            (CONTENT / "audio").mkdir(parents=True, exist_ok=True)
            for old in (CONTENT / "audio").glob(slot + ".*"):  # un seul fichier par emplacement
                backup(f"audio/{old.name}")
                old.unlink()
                if old.suffix[1:] != ext:
                    publish(f"audio/{old.name}", "remplacé par un autre format", removed=True)
            rel = f"audio/{slot}.{ext}"
            (CONTENT / rel).write_bytes(body)
            m = publish(rel, f"musique {slot}")
            return self.send_json(200, {"ok": True, "version": m["version"]})
        return self.send_json(404, {"error": "introuvable"})

    def do_DELETE(self):
        if not self.authorized():
            return self.send_json(401, {"error": "mot de passe admin manquant ou faux"})
        url = urlparse(self.path)
        if url.path.startswith("/api/level/"):
            lid = url.path.rsplit("/", 1)[-1]
            rel = f"levels/{lid}.json"
        elif url.path.startswith("/api/audio/"):
            slot = url.path.rsplit("/", 1)[-1]
            found = list((CONTENT / "audio").glob(slot + ".*")) if slot in AUDIO_SLOTS else []
            rel = f"audio/{found[0].name}" if found else None
        else:
            return self.send_json(404, {"error": "introuvable"})
        if not rel or not SAFE_PATH.match(rel) or not (CONTENT / rel).exists():
            return self.send_json(404, {"error": "rien de publié à retirer"})
        backup(rel)
        (CONTENT / rel).unlink()
        m = publish(rel, "retour à la version de l'application", removed=True)
        return self.send_json(200, {"ok": True, "version": m["version"]})


def main():
    CONTENT.mkdir(parents=True, exist_ok=True)
    if not manifest_path().exists():
        save_manifest(load_manifest())
    print(f"[LOOMA] Contenu : {CONTENT}")
    print(f"[LOOMA] Niveaux d'origine : {BASE_LEVELS}")
    print(f"[LOOMA] Espace admin : http://localhost:{PORT}/admin  ({'écriture activée' if TOKEN else 'LECTURE SEULE : définir LOOMA_ADMIN_TOKEN pour publier'})")
    ThreadingHTTPServer(("0.0.0.0", PORT), Handler).serve_forever()


if __name__ == "__main__":
    main()

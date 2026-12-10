#!/usr/bin/env python3
"""
Prépare l'espace admin statique dans le dossier du site GitHub Pages (branche webgl-test) :
    admin/index.html                 la page (copie de pages-admin/index.html)
    admin/base/index.json            la liste des 66 niveaux livrés avec l'application
    admin/base/levels/<id>.json      les niveaux d'origine (pour comparer et « revenir à l'original »)
    content/manifest.json            créé vide s'il n'existe pas ; JAMAIS écrasé (c'est le contenu publié par l'admin)
    content/history.json             idem

Usage :  python tools/content-server/build_pages_admin.py <dossier du site>
À lancer à chaque nouvelle version web, après avoir récupéré la branche (git pull) : content/ n'est jamais touché.
"""
import json
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
LEVELS = HERE.parent.parent / "Assets" / "LOOMA" / "Resources" / "LoomaLevels"
UNIVERSES = ["stony", "dimerss", "wild_jungle", "coral_kingdom", "frozen_highlands", "mangrove_world",
             "amberfen", "moonlit_lake", "deep_blue", "forgotten_waters", "skyfall_springs"]


def main(site: Path) -> None:
    admin = site / "admin"
    base = admin / "base" / "levels"
    if base.exists():
        shutil.rmtree(base)
    base.mkdir(parents=True)
    shutil.copy2(HERE / "pages-admin" / "index.html", admin / "index.html")
    index = []
    for u in UNIVERSES:
        for n in range(1, 7):
            lid = f"{u}_0{n}"
            src = LEVELS / f"{lid}.json"
            if not src.exists():
                continue
            d = json.loads(src.read_text(encoding="utf-8"))
            shutil.copy2(src, base / src.name)
            index.append({"id": lid, "universe": u, "number": n, "title": (d.get("title") or {}).get("fr", lid)})
    (admin / "base" / "index.json").write_text(json.dumps(index, ensure_ascii=False, indent=1), encoding="utf-8")
    content = site / "content"
    content.mkdir(exist_ok=True)
    if not (content / "manifest.json").exists():
        (content / "manifest.json").write_text(json.dumps({"version": 0, "updated": None, "files": [], "removed": []}, indent=2), encoding="utf-8")
    if not (content / "history.json").exists():
        (content / "history.json").write_text("[]", encoding="utf-8")
    print(f"[LOOMA] Espace admin prêt : {len(index)} niveaux ; content/ conservé ({site})")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(Path(sys.argv[1]))

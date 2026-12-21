"""Compte les signatures géométriques déclarées dans les niveaux LOOMA.

Exécution depuis le projet
    python Tools/Design/audit_world_shapes_v1.py
    python Tools/Design/audit_world_shapes_v1.py --check

Ce relevé décrit les données JSON. Il ne mesure pas les maillages rendus.
"""

import argparse
from collections import Counter, defaultdict
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
SHAPE_KEYS = ("streamPath", "poolCenter", "poolRadii", "waterRect")
CAMERA_KEYS = ("camTarget", "camYaw", "camDistance", "panMin", "panMax")


def signature(level, keys):
    return json.dumps([level.get(key) for key in keys], ensure_ascii=False,
                      sort_keys=True, separators=(",", ":"))


def audit(root):
    directory = root / "Assets/LOOMA/Resources/LoomaLevels"
    levels = []
    for path in sorted(directory.glob("*.json")):
        data = json.loads(path.read_text(encoding="utf-8-sig"))
        if not all(key in data for key in ("id", "universe", *SHAPE_KEYS, *CAMERA_KEYS)):
            raise ValueError(f"Champs manquants dans {path.name}")
        levels.append(data)
    if not levels:
        raise ValueError(f"Aucun niveau dans {directory}")

    groups = defaultdict(list)
    worlds = defaultdict(list)
    for level in levels:
        groups[signature(level, SHAPE_KEYS)].append(level["id"])
        worlds[level["universe"]].append(level)

    return {
        "description": "Signatures des données déclarées, sans mesure du rendu Unity.",
        "level_count": len(levels),
        "world_count": len(worlds),
        "shape_keys": list(SHAPE_KEYS),
        "shape_signature_count": len(groups),
        "shape_groups": sorted((sorted(ids) for ids in groups.values()),
                               key=lambda ids: (-len(ids), ids)),
        "unique_values_by_field": {
            key: len(Counter(signature(level, (key,)) for level in levels))
            for key in (*SHAPE_KEYS, *CAMERA_KEYS)
        },
        "levels_by_world": {world: len(items) for world, items in sorted(worlds.items())},
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Vérifie le relevé enregistré")
    args = parser.parse_args()
    output = ROOT / "docs/audits/world_shapes_v1.json"
    result = json.dumps(audit(ROOT), ensure_ascii=False, indent=2) + "\n"
    if args.check:
        if not output.exists() or output.read_text(encoding="utf-8") != result:
            raise SystemExit("Le relevé enregistré diffère des données actuelles.")
        print("Relevé conforme.")
    else:
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_text(result, encoding="utf-8", newline="\n")
        print(output)


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""Stage the original type-9 (Parallax) background sprites of Rogue.lio: the planets and the nebula.

Reads the pinned reference checkout only: LIO/Rogue.lio (the five type-9 rows) and the BLO archives the rows
name at f[13] (BLO group) and f[14] (member). Every original is checked against its pinned SHA-256
(LIO from the canonical manifest, BLOs from shared/RogueTrader.OriginalData/PinnedBloArchives.cs) before
and after it is read. Output goes to client/OriginalContent/background/ (git-ignored): indexed PNG atlases
with original palettes, plus background.json, which the client draws from.

Fidelity boundaries: f[10] and the raw f[19] values are staged verbatim and shown as uninterpreted; no
parallax, depth, scaling or animation meaning is claimed for them (see scripts/audit-ambient-world.py).
The client draws the first frame of each sprite, still, at the raw LIO x/y in map pixels, behind the
placed level art. Row 1-5 positions/image references/f[10]/f[19] are pinned below from the canonical
bytes; a mismatch refuses the staging instead of inventing a replacement.
"""
from __future__ import annotations
import argparse
import csv
import json
from pathlib import Path
import sys
import tempfile
from decode_blo import parse_blo, decode_cfs, FormatError
from stage_level_art import COMMIT, ROOT, child, pinned_blo_hashes, read_pinned, sha

LIO_PATH = "LIO/Rogue.lio"
SCHEMA_VERSION = 1
# (row, id, name, x, y, f[10], f[13] group, f[14] member, f[19] raw) of the pinned Rogue.lio type-9 rows.
EXPECTED = [
    (1, 2, "Planets - Jupiter", 7824, 5504, 35, "Planets", "jupiter", 0),
    (2, 31, "Planets - Mars", 7408, 10848, 35, "Planets", "mars", -5),
    (3, 32, "LNebula2", 12077, 8726, 30, "BackgroundSprites", "Lnebula2", -20),
    (4, 33, "Planets - Moon1", 15376, 5056, 35, "Planets", "moon1", -2),
    (5, 34, "Planets - Moon0", 8688, 7168, 40, "Planets", "moon0", -7),
]


def parallax_rows(text: str) -> list[dict]:
    """The type-9 rows of a Rogue.lio text, in row order, pinned to the five canonical rows."""
    rows = []
    for number, values in enumerate(csv.reader(text.splitlines(), skipinitialspace=True), 1):
        if not values or values[0] != "9":
            continue
        if len(values) != 21 or values[1] != "v23":
            raise ValueError(f"Type-9 row {number} has {len(values)} fields or version {values[1]!r}; the pinned file has 21 v23 fields.")
        rows.append({"row": number, "id": int(values[2]), "name": values[3], "x": int(values[4]), "y": int(values[5]),
            "width": int(values[6]), "height": int(values[7]), "f10": int(values[10]), "group": values[13],
            "member": values[14], "f19": int(values[19])})
    actual = [(r["row"], r["id"], r["name"], r["x"], r["y"], r["f10"], r["group"], r["member"], r["f19"]) for r in rows]
    if actual != EXPECTED:
        raise ValueError(f"Type-9 rows differ from the pinned Rogue.lio: {actual!r}")
    return rows


def stage(source: Path, manifest_path: Path, out: Path) -> dict:
    source = source.resolve(strict=True)
    out = out.resolve()
    if out == source or out.is_relative_to(source):
        raise ValueError("Output must stay outside the originals")
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    if manifest["canonicalSource"]["commit"] != COMMIT:
        raise ValueError("Wrong canonical manifest commit")
    assets = {item["originalPath"]: item for item in manifest["assets"]}
    item = assets[LIO_PATH]
    lio_bytes = read_pinned(source, LIO_PATH, item["originalSizeBytes"], item["originalSha256"])
    rows = parallax_rows(lio_bytes.decode("latin-1"))

    pins = pinned_blo_hashes()
    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="background-stage-", dir=out.parent) as temporary:
        staging = Path(temporary)
        archives: dict[str, tuple[str, bytes, dict]] = {}
        objects = []
        for row in rows:
            key = row["group"].casefold()
            if key not in archives:
                pinned = next((path for path in pins if path.casefold() == f"blo/{key}.blo"), None)
                if pinned is None:
                    raise ValueError(f"Archive is not a pinned canonical BLO: {row['group']}")
                data = read_pinned(source, pinned, *pins[pinned])
                archives[key] = (pinned, data, {entry["objectName"].casefold(): entry for entry in parse_blo(data)[1]})
            pinned, data, directory = archives[key]
            entry = directory.get(f"{row['member']}.cfs".casefold())
            if entry is None:
                print(f"BACKGROUND_ART_OMITTED row {row['row']}: member {row['member']}.cfs is absent from {pinned}", file=sys.stderr)
                continue
            try:
                metadata, image = decode_cfs(data[entry["dataOffset"]:entry["dataOffset"] + entry["sizeBytes"]])
            except FormatError as exception:
                print(f"BACKGROUND_ART_OMITTED row {row['row']}: cannot decode {entry['objectName']}: {exception}", file=sys.stderr)
                continue
            relative = f"{Path(pinned).stem}/{Path(entry['objectName']).stem}.png"
            png = child(staging, relative)
            png.parent.mkdir(parents=True, exist_ok=True)
            image.save(png, optimize=False)
            objects.append({**row, "archive": pinned, "member": entry["objectName"], "png": relative,
                "pngSha256": sha(png.read_bytes()), "width": metadata["width"], "height": metadata["height"],
                "rowCount": metadata["rowCount"], "columnCount": metadata["columnCount"],
                "frameCount": metadata["frameCount"], "animationTime": metadata["animationTime"]})

        read_pinned(source, LIO_PATH, len(lio_bytes), sha(lio_bytes))
        for pinned, _, _ in archives.values():
            read_pinned(source, pinned, *pins[pinned])
        if not objects:
            raise ValueError("No usable background sprites, previous staging unchanged")
        document = {"schemaVersion": SCHEMA_VERSION, "canonicalCommit": COMMIT,
            "source": {"lio": LIO_PATH, "lioSha256": sha(lio_bytes)},
            "objects": objects}
        child(staging, "background.json").write_text(json.dumps(document, indent=1) + "\n", encoding="utf-8")
        out.mkdir(parents=True, exist_ok=True)
        for obj in objects:
            target = child(out, obj["png"])
            target.parent.mkdir(parents=True, exist_ok=True)
            child(staging, obj["png"]).replace(target)
        child(staging, "background.json").replace(child(out, "background.json"))
        print("BACKGROUND_ART_STAGE_PASS " + json.dumps({"objects": len(objects), "output": str(out)}))
        return document


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-root", type=Path, default=ROOT / ".tools/references/cosmic-rift-assets")
    parser.add_argument("--manifest", type=Path, default=ROOT / "docs/original-research/ASSET_MANIFEST.json")
    parser.add_argument("--out", type=Path, default=ROOT / "client/OriginalContent/background")
    args = parser.parse_args()
    try:
        stage(args.source_root, args.manifest, args.out)
        return 0
    except (OSError, ValueError, KeyError, FormatError) as exception:
        print(f"BACKGROUND_ART_STAGE_FAILED: {exception}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

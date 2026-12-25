#!/usr/bin/env python3
"""Stage the original sounds the Rogue records name (RT-F024 sound layers, RT-F066 ambient sounds).

Reads the pinned reference checkout only. Three record files name sounds as `archive, member, maximum simultaneous`:

- ITM/Rogue_mp.itm: a type-6 projectile its firing (f[215]), explosion (f[219]) and bounce (f[223]) sound, a type-8 group its
  firing sound (f[93]). A projectile's f[142] names the group it bursts into, whose own sound is staged as `burst`.
- VEH/Rogue.veh: a type-2 ship its idle (f[438]), thrust (f[442]), rotate (f[446]) and death (f[450]) sound.
- LIO/Rogue.lio: a type-7 object a sound for a box on the map: centre f[4] and f[5], size f[6] and f[7], sound f[26] to f[28].
  LIO coordinates start at the level's own offset (LVL header OffsetX and OffsetY, in tiles), which is taken off here as the
  emulator does for hides (ArenaLio.cs), so the boxes are in the map pixels the game flies in.

The field names are the InfantryOnline emulator's (bb97579: ItmInfo.Projectile.cs, ItmInfo.MultiUse.cs, VehInfo.Car.cs and
LioInfo.Sound.cs); they are RECONSTRUCTED, the values ORIGINAL. Every file is checked against its pinned SHA-256 before and
after reading. Output goes to client/OriginalContent/sounds/ (git-ignored): each WAV member byte for byte, named .snd so that
Godot does not convert it, and sounds.json.
"""
from __future__ import annotations
import argparse
import csv
import json
from pathlib import Path
import struct
import sys
from decode_blo import parse_blo, FormatError
from stage_level_art import COMMIT, ROOT, child, pinned_blo_hashes, read_pinned, sha

ITM_PATH, VEH_PATH, LIO_PATH, LVL_PATH = "ITM/Rogue_mp.itm", "VEH/Rogue.veh", "LIO/Rogue.lio", "LVL/Rogue.lvl"
LEVEL_OFFSET, TILE_SIZE = 2072, 16
SCHEMA_VERSION = 1
PROJECTILE_SOUNDS = {"fire": 215, "explode": 219, "bounce": 223}
GROUP_FIRE, EXPLODE_ITEM = 93, 142
SHIP_SOUNDS = {"idle": 438, "thrust": 442, "rotate": 446, "death": 450}


def rows(text: str) -> list[list[str]]:
    return [[value.strip() for value in row] for row in csv.reader(text.splitlines(), skipinitialspace=True)]


def reference(row: list[str], field: int) -> dict | None:
    """The sound named at a field, or None when the record names none."""
    archive, member, limit = row[field:field + 3]
    if archive in ("", "0") or archive.casefold() == "none" or member.casefold() == "none":
        return None
    return {"archive": archive, "member": member, "maxSimultaneous": int(limit)}


def named(row: list[str], fields: dict[str, int]) -> dict:
    return {key: sound for key, field in fields.items() if (sound := reference(row, field))}


def item_sounds(text: str) -> dict[str, dict]:
    records = {row[2]: row for row in rows(text) if len(row) > 3 and row[0] in ("6", "8")}
    found = {}
    for item, row in records.items():
        sounds = named(row, PROJECTILE_SOUNDS if row[0] == "6" else {"fire": GROUP_FIRE})
        burst = records.get(row[EXPLODE_ITEM]) if row[0] == "6" else None
        if burst is not None and burst[0] == "8" and (sound := reference(burst, GROUP_FIRE)):
            sounds["burst"] = sound
        if sounds:
            found[item] = sounds
    return found


def ship_sounds(text: str) -> dict[str, dict]:
    return {row[2]: named(row, SHIP_SOUNDS) for row in rows(text) if len(row) > 453 and row[0] == "2"}


def place_sounds(text: str, offset_x: int, offset_y: int) -> list[dict]:
    places = []
    for row in rows(text):
        if len(row) > 28 and row[0] == "7" and (sound := reference(row, 26)):
            places.append({"id": row[2], "name": row[3], "x": int(row[4]) - offset_x, "y": int(row[5]) - offset_y, "width": int(row[6]), "height": int(row[7]),
                "onEntry": row[12] == "1", "sound": sound})
    return places


def check_wav(name: str, data: bytes) -> None:
    if len(data) < 44 or data[:4] != b"RIFF" or data[8:12] != b"WAVE" or data[12:16] != b"fmt ":
        raise ValueError(f"Not a WAV file: {name}")
    codec, channels, _, _, _, bits = struct.unpack_from("<HHIIHH", data, 20)
    if codec != 1 or channels not in (1, 2) or bits not in (8, 16):
        raise ValueError(f"Unexpected WAV format in {name}")


def stage(source: Path, manifest_path: Path, out: Path) -> dict:
    source = source.resolve(strict=True)
    out = out.resolve()
    if out == source or out.is_relative_to(source):
        raise ValueError("Output must stay outside the originals")
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    if manifest["canonicalSource"]["commit"] != COMMIT:
        raise ValueError("Wrong canonical manifest commit")
    assets = {item["originalPath"]: item for item in manifest["assets"]}
    records = {path: read_pinned(source, path, assets[path]["originalSizeBytes"], assets[path]["originalSha256"])
        for path in (ITM_PATH, VEH_PATH, LIO_PATH, LVL_PATH)}
    items = item_sounds(records[ITM_PATH].decode("latin-1"))
    ships = ship_sounds(records[VEH_PATH].decode("latin-1"))
    offset_x, offset_y = (tiles * TILE_SIZE for tiles in struct.unpack_from("<ii", records[LVL_PATH], LEVEL_OFFSET))
    places = place_sounds(records[LIO_PATH].decode("latin-1"), offset_x, offset_y)

    pins = pinned_blo_hashes()
    archives: dict[str, tuple[str, bytes, dict]] = {}
    files: dict[str, str] = {}
    for sound in [s for group in (*items.values(), *ships.values()) for s in group.values()] + [p["sound"] for p in places]:
        archive, member = sound.pop("archive"), sound.pop("member")
        key = archive.casefold()
        if key not in archives:
            pinned = next((path for path in pins if path.casefold() == f"blo/{key}.blo"), None)
            if pinned is None:
                raise ValueError(f"Archive is not a pinned canonical BLO: {archive}")
            data = read_pinned(source, pinned, *pins[pinned])
            archives[key] = (pinned, data, {entry["objectName"].casefold(): entry for entry in parse_blo(data)[1]})
        pinned, data, directory = archives[key]
        entry = directory.get(f"{member}.wav".casefold())
        if entry is None:
            raise ValueError(f"Member {member}.wav is absent from {pinned}")
        relative = f"{Path(pinned).stem}/{Path(entry['objectName']).stem}.snd".lower()
        if relative not in files:
            wav = data[entry["dataOffset"]:entry["dataOffset"] + entry["sizeBytes"]]
            check_wav(relative, wav)
            target = child(out, relative)
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(wav)
            files[relative] = entry["sha256"]
        sound["file"] = relative

    for path, data in records.items():
        read_pinned(source, path, len(data), sha(data))
    for pinned, _, _ in archives.values():
        read_pinned(source, pinned, *pins[pinned])
    document = {"schemaVersion": SCHEMA_VERSION, "canonicalCommit": COMMIT, "files": files, "items": items, "ships": ships, "places": places}
    child(out, "sounds.json").write_text(json.dumps(document, indent=1) + "\n", encoding="utf-8")
    print("SOUND_STAGE_PASS " + json.dumps({"files": len(files), "items": len(items), "ships": len(ships), "places": len(places), "output": str(out)}))
    return document


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-root", type=Path, default=ROOT / ".tools/references/cosmic-rift-assets")
    parser.add_argument("--manifest", type=Path, default=ROOT / "docs/original-research/ASSET_MANIFEST.json")
    parser.add_argument("--out", type=Path, default=ROOT / "client/OriginalContent/sounds")
    args = parser.parse_args()
    try:
        stage(args.source_root, args.manifest, args.out)
        return 0
    except (OSError, ValueError, KeyError, FormatError, struct.error) as exception:
        print(f"SOUND_STAGE_FAILED: {exception}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

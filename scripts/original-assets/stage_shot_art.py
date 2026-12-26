#!/usr/bin/env python3
"""Stage the original shot, trail, mine and explosion sprites the item and ship records name (RT-F024, RT-F075).

Reads the pinned reference checkout only. A graphic reference is eight fields: archive, member, light permutation, palette
offset, hue, saturation, value, animation time.

- ITM/Rogue_mp.itm, a type-6 projectile: its own sprite f[183], trail f[199] (one puff every f[119]) and explosion f[207].
- VEH/Rogue.veh, a type-2 ship: its death explosion f[398] and engine trail f[406], with the engine's place f[367] and f[368]
  and the time between puffs f[380].

The field names are the InfantryOnline emulator's (bb97579: ItmInfo.Projectile.cs, ItmInfo.Graphics.cs, VehInfo.Car.cs); they
are RECONSTRUCTED, the values ORIGINAL. RECONSTRUCTED too: hue is a turn of the colour circle in percent, saturation and value
are changes in percent (as for the gas clouds of the level art), animation time is milliseconds per frame and 0 takes the
sprite's own, and the two puff times are hundredths of a second like the other item times. With that reading the Bio Cannon,
Bio Orbitor and Bio Mine come out green throughout; the other Bio weapons come out cyan, blue, teal or red, so the reading
still needs the native comparison. Light permutation and palette offset are staged but not applied.

Every file is checked against its pinned SHA-256 before and after reading. Output goes to client/OriginalContent/shots/
(git-ignored): one PNG atlas per sprite and colour, and shots.json.
"""
from __future__ import annotations
import argparse
import colorsys
import csv
import json
from pathlib import Path
import struct
import sys
from PIL import Image
from decode_blo import parse_blo, decode_cfs, FormatError
from stage_level_art import COMMIT, ROOT, child, pinned_blo_hashes, read_pinned, sha

ITM_PATH, VEH_PATH = "ITM/Rogue_mp.itm", "VEH/Rogue.veh"
SCHEMA_VERSION = 1


def rows(text: str) -> list[list[str]]:
    return [[value.strip() for value in row] for row in csv.reader(text.splitlines(), skipinitialspace=True)]


def graphic(row: list[str], field: int) -> dict | None:
    """The graphic named at a field, or None when the record names none."""
    archive, member = row[field:field + 2]
    if archive in ("", "0") or archive.casefold() == "none" or member.casefold() == "none":
        return None
    light, palette, hue, saturation, value, time = (int(part) for part in row[field + 2:field + 8])
    return {"archive": archive, "member": member, "light": light, "paletteOffset": palette, "hue": hue, "saturation": saturation,
        "value": value, "animationTime": time}


def item_graphics(text: str) -> dict[str, dict]:
    found = {}
    for row in rows(text):
        if len(row) > 214 and row[0] == "6":
            named = {key: g for key, field in (("shot", 183), ("trail", 199), ("explosion", 207)) if (g := graphic(row, field))}
            if named:
                found[row[2]] = named | {"trailDelay": int(row[119] or 0)}
    return found


def ship_graphics(text: str) -> dict[str, dict]:
    return {row[2]: {key: g for key, field in (("death", 398), ("thrust", 406)) if (g := graphic(row, field))}
        | {"thrustX": int(row[367]), "thrustY": int(row[368]), "thrustDelay": int(row[380])}
        for row in rows(text) if len(row) > 413 and row[0] == "2"}


def recolour(palette: list[int], hue: int, saturation: int, value: int) -> list[int]:
    """The palette with its hue turned and its saturation and value changed, each in percent."""
    result = []
    for index in range(0, len(palette), 3):
        h, s, v = colorsys.rgb_to_hsv(*(part / 255 for part in palette[index:index + 3]))
        colour = colorsys.hsv_to_rgb((h + hue / 100) % 1, min(1, max(0, s * (1 + saturation / 100))), min(1, max(0, v * (1 + value / 100))))
        result += [round(part * 255) for part in colour]
    return result


def stage(source: Path, manifest_path: Path, out: Path) -> dict:
    source = source.resolve(strict=True)
    out = out.resolve()
    if out == source or out.is_relative_to(source):
        raise ValueError("Output must stay outside the originals")
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    if manifest["canonicalSource"]["commit"] != COMMIT:
        raise ValueError("Wrong canonical manifest commit")
    assets = {item["originalPath"]: item for item in manifest["assets"]}
    records = {path: read_pinned(source, path, assets[path]["originalSizeBytes"], assets[path]["originalSha256"]) for path in (ITM_PATH, VEH_PATH)}
    items = item_graphics(records[ITM_PATH].decode("latin-1"))
    ships = ship_graphics(records[VEH_PATH].decode("latin-1"))

    pins = pinned_blo_hashes()
    archives: dict[str, tuple[str, bytes, dict]] = {}
    decoded: dict[tuple[str, str], tuple[str, dict, Image.Image]] = {}
    sprites: dict[str, dict] = {}
    for g in [value for record in (*items.values(), *ships.values()) for value in record.values() if isinstance(value, dict)]:
        key = g["archive"].casefold()
        if key not in archives:
            pinned = next((path for path in pins if path.casefold() == f"blo/{key}.blo"), None)
            if pinned is None:
                raise ValueError(f"Archive is not a pinned canonical BLO: {g['archive']}")
            data = read_pinned(source, pinned, *pins[pinned])
            archives[key] = (pinned, data, {entry["objectName"].casefold(): entry for entry in parse_blo(data)[1]})
        pinned, data, directory = archives[key]
        entry = directory.get(f"{g['member']}.cfs".casefold())
        if entry is None:
            raise ValueError(f"Member {g['member']}.cfs is absent from {pinned}")
        name = f"{Path(pinned).stem}/{Path(entry['objectName']).stem}".lower()
        if name not in decoded:
            decoded[name] = decode_cfs(data[entry["dataOffset"]:entry["dataOffset"] + entry["sizeBytes"]])
        metadata, image = decoded[name]
        hue, saturation, value = g["hue"], g["saturation"], g["value"]
        relative = f"{name}_{hue}_{saturation}_{value}.png"
        if relative not in sprites:
            png = child(out, relative)
            png.parent.mkdir(parents=True, exist_ok=True)
            coloured = image.copy()
            coloured.putpalette(recolour(metadata["paletteRgb"], hue, saturation, value))
            coloured.info["transparency"] = image.info["transparency"]
            coloured.save(png, optimize=False)
            sprites[relative] = {"width": metadata["width"], "height": metadata["height"], "rowCount": metadata["rowCount"],
                "columnCount": metadata["columnCount"], "directional": metadata["rowMeaning"] == 1, "animationTime": metadata["animationTime"]}
        g["png"] = relative

    for path, data in records.items():
        read_pinned(source, path, len(data), sha(data))
    for pinned, _, _ in archives.values():
        read_pinned(source, pinned, *pins[pinned])
    document = {"schemaVersion": SCHEMA_VERSION, "canonicalCommit": COMMIT, "sprites": sprites, "items": items, "ships": ships}
    child(out, "shots.json").write_text(json.dumps(document, indent=1) + "\n", encoding="utf-8")
    print("SHOT_ART_STAGE_PASS " + json.dumps({"sprites": len(sprites), "items": len(items), "ships": len(ships), "output": str(out)}))
    return document


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-root", type=Path, default=ROOT / ".tools/references/cosmic-rift-assets")
    parser.add_argument("--manifest", type=Path, default=ROOT / "docs/original-research/ASSET_MANIFEST.json")
    parser.add_argument("--out", type=Path, default=ROOT / "client/OriginalContent/shots")
    args = parser.parse_args()
    try:
        stage(args.source_root, args.manifest, args.out)
        return 0
    except (OSError, ValueError, KeyError, FormatError, struct.error) as exception:
        print(f"SHOT_ART_STAGE_FAILED: {exception}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

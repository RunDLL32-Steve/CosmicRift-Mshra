"""Synthetic tests for the Rogue.lio type-9 (Parallax) background row reader; no original bytes are embedded."""
import importlib.util
from pathlib import Path
import sys
import unittest
from unittest.mock import patch
import tempfile
import json

sys.path.insert(0, str(Path(__file__).parent))
spec = importlib.util.spec_from_file_location("stage_background_art", Path(__file__).with_name("stage_background_art.py"))
background_art = importlib.util.module_from_spec(spec)
spec.loader.exec_module(background_art)


def lio_text(rows):
    lines = []
    for row, id_, name, x, y, f10, group, member, f19 in rows:
        fields = ["9", "v23", str(id_), f'"{name}"', str(x), str(y), "0", "0", "0", "-3", str(f10), str(f10), "1",
                  group, member, "0", "0", "0", "0", str(f19), "0"]
        lines.append(",".join(fields))
    return "\n".join(lines) + "\n"


class BackgroundArtTests(unittest.TestCase):
    def test_type9_rows_parse_in_row_order_with_raw_fields(self):
        rows = background_art.parallax_rows(lio_text(background_art.EXPECTED))
        self.assertEqual([r["row"] for r in rows], [1, 2, 3, 4, 5])
        self.assertEqual((rows[2]["name"], rows[2]["group"], rows[2]["member"], rows[2]["f10"], rows[2]["f19"]),
                         ("LNebula2", "BackgroundSprites", "Lnebula2", 30, -20))
        self.assertEqual((rows[0]["x"], rows[0]["y"], rows[0]["width"], rows[0]["height"]), (7824, 5504, 0, 0))

    def test_non_type9_rows_are_ignored(self):
        text = lio_text(background_art.EXPECTED)
        text += '8,v23,1,"Scorpius Nebula",16432,1888,2000,1000,0,-3,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0\n'
        self.assertEqual(len(background_art.parallax_rows(text)), 5)

    def test_missing_and_undecodable_members_leave_other_rows_staged(self):
        class Image:
            def save(self, path, **kwargs):
                path.write_bytes(b"png")
        metadata = {"width": 1, "height": 1, "rowCount": 1, "columnCount": 1, "frameCount": 1, "animationTime": 0}
        entries = [{"objectName": name + ".cfs", "dataOffset": i, "sizeBytes": 1}
                   for i, name in enumerate(["jupiter", "mars", "Lnebula2", "moon1"])]
        def decode(data):
            if data == b"b":
                raise background_art.FormatError("bad image")
            return metadata, Image()
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            source = root / "source"
            source.mkdir()
            manifest = root / "manifest.json"
            manifest.write_text(json.dumps({"canonicalSource": {"commit": background_art.COMMIT},
                "assets": [{"originalPath": background_art.LIO_PATH, "originalSizeBytes": 1, "originalSha256": "pin"}]}))
            def read(source, path, *pin):
                return lio_text(background_art.EXPECTED).encode() if path == background_art.LIO_PATH else b"abcd"
            pins = {"BLO/Planets.blo": (4, "pin"), "BLO/BackgroundSprites.blo": (4, "pin")}
            with patch.object(background_art, "read_pinned", side_effect=read), patch.object(background_art, "pinned_blo_hashes", return_value=pins), \
                 patch.object(background_art, "parse_blo", return_value=(None, entries)), patch.object(background_art, "decode_cfs", side_effect=decode):
                document = background_art.stage(source, manifest, root / "out")
            self.assertEqual([o["row"] for o in document["objects"]], [1, 3, 4])
            self.assertEqual(json.loads((root / "out/background.json").read_text())["objects"], document["objects"])

    def test_pinned_source_failure_does_not_replace_existing_document(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            source = root / "source"
            source.mkdir()
            out = root / "out"
            out.mkdir()
            existing = out / "background.json"
            existing.write_text("existing")
            manifest = root / "manifest.json"
            manifest.write_text(json.dumps({"canonicalSource": {"commit": background_art.COMMIT},
                "assets": [{"originalPath": background_art.LIO_PATH, "originalSizeBytes": 1, "originalSha256": "pin"}]}))
            with patch.object(background_art, "read_pinned", side_effect=ValueError("hash mismatch")):
                with self.assertRaisesRegex(ValueError, "hash mismatch"):
                    background_art.stage(source, manifest, out)
            self.assertEqual(existing.read_text(), "existing")

    def test_post_read_hash_failure_preserves_existing_output(self):
        class Image:
            def save(self, path, **kwargs):
                path.write_bytes(b"new")
        metadata = {"width": 1, "height": 1, "rowCount": 1, "columnCount": 1, "frameCount": 1, "animationTime": 0}
        entries = [{"objectName": name + ".cfs", "dataOffset": 0, "sizeBytes": 1}
                   for name in ["jupiter", "mars", "Lnebula2", "moon1", "moon0"]]
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            source = root / "source"
            source.mkdir()
            out = root / "out"
            (out / "Planets").mkdir(parents=True)
            existing = out / "Planets/jupiter.png"
            existing.write_bytes(b"old")
            (out / "background.json").write_text("old document")
            manifest = root / "manifest.json"
            manifest.write_text(json.dumps({"canonicalSource": {"commit": background_art.COMMIT},
                "assets": [{"originalPath": background_art.LIO_PATH, "originalSizeBytes": 1, "originalSha256": "pin"}]}))
            calls = 0
            def read(source, path, *pin):
                nonlocal calls
                calls += 1
                if calls > 3:
                    raise ValueError("post-read hash mismatch")
                return lio_text(background_art.EXPECTED).encode() if path == background_art.LIO_PATH else b"x"
            pins = {"BLO/Planets.blo": (1, "pin"), "BLO/BackgroundSprites.blo": (1, "pin")}
            with patch.object(background_art, "read_pinned", side_effect=read), patch.object(background_art, "pinned_blo_hashes", return_value=pins), \
                 patch.object(background_art, "parse_blo", return_value=(None, entries)), patch.object(background_art, "decode_cfs", return_value=(metadata, Image())):
                with self.assertRaisesRegex(ValueError, "post-read hash mismatch"):
                    background_art.stage(source, manifest, out)
            self.assertEqual(existing.read_bytes(), b"old")
            self.assertEqual((out / "background.json").read_text(), "old document")

    def test_a_row_differing_from_the_pin_is_refused(self):
        changed = [row[:8] + (row[8] + 1,) if row[0] == 2 else row for row in background_art.EXPECTED]
        with self.assertRaises(ValueError):
            background_art.parallax_rows(lio_text(changed))

    def test_a_short_type9_row_is_refused(self):
        with self.assertRaises(ValueError):
            background_art.parallax_rows('9,v23,2,"Planets - Jupiter",7824,5504\n')


if __name__ == "__main__":
    unittest.main()

"""Synthetic tests for the Rogue.lio type-9 (Parallax) background row reader; no original bytes are embedded."""
import importlib.util
from pathlib import Path
import sys
import unittest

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
        text = '8,v23,1,"Scorpius Nebula",16432,1888,2000,1000,0,-3,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0\n'
        text += lio_text(background_art.EXPECTED)
        self.assertEqual(len(background_art.parallax_rows(text)), 5)

    def test_a_row_differing_from_the_pin_is_refused(self):
        changed = [row[:8] + (row[8] + 1,) if row[0] == 2 else row for row in background_art.EXPECTED]
        with self.assertRaises(ValueError):
            background_art.parallax_rows(lio_text(changed))

    def test_a_short_type9_row_is_refused(self):
        with self.assertRaises(ValueError):
            background_art.parallax_rows('9,v23,2,"Planets - Jupiter",7824,5504\n')


if __name__ == "__main__":
    unittest.main()

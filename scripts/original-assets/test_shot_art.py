"""Synthetic tests for the shot art staging; no original bytes are embedded."""
import importlib.util
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent))
spec = importlib.util.spec_from_file_location("stage_shot_art", Path(__file__).with_name("stage_shot_art.py"))
art = importlib.util.module_from_spec(spec)
spec.loader.exec_module(art)


def row(kind, record, length, **fields):
    values = [kind, "v1", record, "name"] + ["0"] * (length - 4)
    for key, value in fields.items():
        at = int(key[1:])
        for offset, part in enumerate(value.split(",")):
            values[at + offset] = part
    return ",".join(values)


class ShotArtTests(unittest.TestCase):
    def test_projectile_names_its_shot_trail_and_explosion(self):
        text = "\n".join([
            row("6", "10", 227, f119="8", f183="Bombs,ball,0,0,25,5,-5,30", f199="None,None", f207="Bombs,boom,100,-1,0,0,0,0"),
            row("6", "11", 227, f183="None,None", f199="None,None", f207="None,None"),
            row("4", "12", 227, f183="Bombs,ball"),
        ])
        found = art.item_graphics(text)
        self.assertEqual(list(found), ["10"])
        self.assertEqual(found["10"]["trailDelay"], 8)
        self.assertNotIn("trail", found["10"])
        self.assertEqual(found["10"]["shot"], {"archive": "Bombs", "member": "ball", "light": 0, "paletteOffset": 0, "hue": 25,
            "saturation": 5, "value": -5, "animationTime": 30})
        self.assertEqual(found["10"]["explosion"]["light"], 100)

    def test_ship_names_its_death_and_its_engines(self):
        found = art.ship_graphics(row("2", "2004", 460, f367="18,10", f380="8", f398="Fx,Death,0,0,95,-5,0,100", f406="Fx,thrust,0,0,0,0,0,0"))
        self.assertEqual((found["2004"]["thrustX"], found["2004"]["thrustY"], found["2004"]["thrustDelay"]), (18, 10, 8))
        self.assertEqual((found["2004"]["death"]["member"], found["2004"]["thrust"]["member"]), ("Death", "thrust"))

    def test_hue_is_a_turn_and_the_rest_are_changes_in_percent(self):
        self.assertEqual(art.recolour([255, 0, 0], 0, 0, 0), [255, 0, 0])
        self.assertEqual(art.recolour([255, 0, 0], 50, 0, 0), [0, 255, 255])
        self.assertEqual(art.recolour([200, 200, 200], 25, 20, -10), [180, 180, 180])
        self.assertEqual(art.recolour([255, 0, 0], 0, 0, 20), [255, 0, 0])


if __name__ == "__main__":
    unittest.main()

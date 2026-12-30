"""Synthetic tests for the sound staging; no original bytes are embedded."""
import importlib.util
from pathlib import Path
import struct
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent))
spec = importlib.util.spec_from_file_location("stage_sounds", Path(__file__).with_name("stage_sounds.py"))
sounds = importlib.util.module_from_spec(spec)
spec.loader.exec_module(sounds)


def row(kind, record, length, **fields):
    values = [kind, "v1", record, "name"] + ["0"] * (length - 4)
    for key, value in fields.items():
        at = int(key[1:])
        for offset, part in enumerate(value.split(",")):
            values[at + offset] = part
    return ",".join(values)


class SoundTests(unittest.TestCase):
    def test_projectile_names_its_sounds_and_the_group_it_bursts_into(self):
        text = "\n".join([
            row("6", "10", 227, f215="Guns,shot,8", f219="Guns,bang,3", f223="None,None,2", f142="20"),
            row("8", "20", 103, f93="Guns,burst,0"),
            row("6", "30", 227, f215="None,None,3", f219="None,None,0", f223="None,None,0"),
        ])
        found = sounds.item_sounds(text)
        self.assertEqual(set(found), {"10", "20"})
        self.assertEqual(found["10"], {"fire": {"archive": "Guns", "member": "shot", "maxSimultaneous": 8},
            "explode": {"archive": "Guns", "member": "bang", "maxSimultaneous": 3},
            "burst": {"archive": "Guns", "member": "burst", "maxSimultaneous": 0}})
        self.assertEqual(found["20"]["fire"]["member"], "burst")

    def test_only_ships_have_ship_sounds(self):
        text = "\n".join([row("2", "2002", 460, f438="None,None,0", f442="Util,Thrust,0", f446="Util,Rev,0", f450="Guns,boom,0"),
            row("5", "400", 460, f442="Util,Thrust,0")])
        found = sounds.ship_sounds(text)
        self.assertEqual(list(found), ["2002"])
        self.assertEqual({key: value["member"] for key, value in found["2002"].items()}, {"thrust": "Thrust", "rotate": "Rev", "death": "boom"})

    def test_a_place_keeps_its_box_in_map_pixels(self):
        text = row("7", "10", 30, f4="1719,1799,100,200", f12="1", f26="Amb,dock,0")
        self.assertEqual(sounds.place_sounds(text, 48, 32), [{"id": "10", "name": "name", "x": 1671, "y": 1767, "width": 100, "height": 200,
            "onEntry": True, "sound": {"archive": "Amb", "member": "dock", "maxSimultaneous": 0}}])

    def test_only_plain_wav_members_are_accepted(self):
        def wav(codec):
            return b"RIFF" + struct.pack("<I", 36) + b"WAVEfmt " + struct.pack("<IHHIIHH", 16, codec, 1, 22050, 44100, 2, 16) + b"data" + struct.pack("<I", 0)
        sounds.check_wav("ok", wav(1))
        for bad in (wav(2), b"RIFF", b"CFS" + bytes(60)):
            with self.assertRaises(ValueError):
                sounds.check_wav("bad", bad)


if __name__ == "__main__":
    unittest.main()

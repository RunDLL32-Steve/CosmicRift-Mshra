"""Headless fixtures for prepare-local-client.py; no game files or registry needed."""
import importlib.util
import hashlib
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("local_client", Path(__file__).with_name("prepare-local-client.py"))
client = importlib.util.module_from_spec(spec)
spec.loader.exec_module(client)


def fake_exe(extra=b""):
    return b"\0\0".join(original for original, _, count in client.PATCHES for _ in range(count)) + b"\0\0" + extra


class PatchTests(unittest.TestCase):
    def test_replaces_every_address_without_moving_anything(self):
        data = fake_exe(b"tail")
        patched = client.patch_client(data)
        self.assertEqual(len(patched), len(data))
        self.assertTrue(patched.endswith(b"tail"))
        self.assertNotIn(b"aaerox", patched)
        self.assertNotIn(b"HarmlessGames", patched)

    def test_refuses_a_different_number_of_addresses(self):
        for data in (fake_exe(b"infdir1.aaerox.com"), fake_exe().replace(b"HarmlessGames", b"Harmless_____", 1)):
            with self.assertRaisesRegex(ValueError, "expected"):
                client.patch_client(data)

    def test_refuses_an_address_it_does_not_know(self):
        for extra in (b"https://patch.example.com/x", "news.example.net".encode("utf-16-le")):
            with self.assertRaisesRegex(ValueError, "outside address"):
                client.patch_client(fake_exe(b"\0\0" + extra))


class CopyTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.source, self.copy = Path(folder.name, "installed"), Path(folder.name, "copy")
        (self.source / "imgs").mkdir(parents=True)
        (self.source / client.EXE).write_bytes(fake_exe())
        for name in ("settings.ini", "Infantry.lst", "weblinks.txt", "steam_api64.dll", "SDL3.dll", "imgs/a.blo"):
            (self.source / name).write_text("installed")

    def make(self):
        with patch.object(client, "EXE_SHA256", hashlib.sha256(fake_exe()).hexdigest()):
            return client.copy_client(self.source, self.copy)

    def test_leaves_logins_servers_links_and_steam_behind(self):
        self.assertTrue(self.make())
        names = {p.relative_to(self.copy).as_posix() for p in self.copy.rglob("*") if p.is_file()}
        self.assertEqual(names, {client.EXE, "SDL3.dll", "imgs/a.blo", "local-client.json"})
        self.assertEqual((self.source / client.EXE).read_bytes(), fake_exe())

    def test_keeps_a_good_copy_and_refuses_a_changed_one(self):
        self.make()
        self.assertFalse(self.make())
        (self.copy / client.EXE).write_bytes(fake_exe())
        with self.assertRaisesRegex(ValueError, "out of date"):
            self.make()

    def test_refuses_an_unknown_build(self):
        with self.assertRaisesRegex(ValueError, "unknown"):
            client.copy_client(self.source, self.copy)
        self.assertFalse(self.copy.exists())


if __name__ == "__main__":
    unittest.main()

"""Copy the user's own installed FreeInfantry client and make the copy talk to this PC only.

The installed client is only read. The copy gets loopback addresses in place of the public
directory, account and web servers, its own registry namespace, and no Steam library.
Nothing this script reads or writes belongs in the repository.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import sys

EXE = "FreeInfantry.exe"
EXE_SHA256 = "a29adda92c086e4c89c6598e1149dab75c605d3b0a39daa941fe8258717fbe9c"
NAMESPACE = "RTLocalClient"
# (original, replacement, occurrences). A replacement is null-padded, so no offset moves.
PATCHES = (
    (b"infdir1.aaerox.com", b"127.0.0.1", 1),
    (b"infdir2.aaerox.com", b"127.0.0.1", 1),
    (b"https://accounts.freeinfantry.com", b"http://127.0.0.1:9", 1),
    (b"HarmlessGames", NAMESPACE.encode(), 6),
    ("freeinfantry.com".encode("utf-16-le"), "127.0.0.1".encode("utf-16-le"), 1),
)
OUTSIDE = re.compile(rb"aaerox|harmlessgames|(?:[a-z0-9-]+\.)+(?:com|net|org)\b", re.IGNORECASE)
# Saved logins, server lists, website links and Steam files stay behind.
LEFT_OUT = {"settings.ini", "default.ini", "infantry.lst", "manifest.xml", "installscript.vdf",
            "weblinks.txt", "banner.dat", "lastused.mc0", "steam_api64.dll", "steam_appid.txt"}


def patch_client(data):
    for original, replacement, expected in PATCHES:
        found = data.count(original)
        if found != expected:
            raise ValueError(f"expected {expected} of {original!r}, found {found}")
        data = data.replace(original, replacement.ljust(len(original), b"\0"))
    # Dropping the nulls lets one pattern see both ASCII and UTF-16 text.
    for text in (*re.findall(rb"[\x20-\x7e]{6,}", data),
                 *(wide.replace(b"\0", b"") for wide in re.findall(rb"(?:[\x20-\x7e]\0){6,}", data))):
        if OUTSIDE.search(text):
            raise ValueError(f"an outside address is left in the client: {text[:80]!r}")
    return data


def settings(login_port):
    return (f"[Launcher]\nAccounts=http://127.0.0.1:{login_port}\nDirectory1=127.0.0.1\nDirectory2=127.0.0.1\n"
            "Version=1.0.0.20\nWebsite=http://127.0.0.1:9\n\n[Credentials]\nUsername=\nPassword=\n")


def zone_list(zone_name, zone_port):
    return f'"{zone_name}","127.0.0.1",{zone_port},1,0,"The original Rogue Trader zone on this PC.",50,0\n'


def installed_client():
    """The FreeInfantry folder in any of this PC's Steam libraries."""
    import winreg
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam") as key:
        steam = Path(winreg.QueryValueEx(key, "SteamPath")[0])
    listing = (steam / "steamapps/libraryfolders.vdf").read_text(encoding="utf-8")
    for library in [steam, *(Path(p.replace("\\\\", "\\")) for p in re.findall(r'"path"\s+"([^"]+)"', listing))]:
        if (library / "steamapps/common/FreeInfantry" / EXE).is_file():
            return library / "steamapps/common/FreeInfantry"
    raise FileNotFoundError("FreeInfantry is not in a Steam library here; pass its folder with -ClientSource")


def copy_client(source, destination):
    data = (source / EXE).read_bytes()
    digest = hashlib.sha256(data).hexdigest()
    if digest != EXE_SHA256:
        raise ValueError(f"unknown {EXE} build {digest}; inspect its addresses before adding it here")
    patched = patch_client(data)
    recipe = {"source": digest, "patched": hashlib.sha256(patched).hexdigest(), "leftOut": sorted(LEFT_OUT)}
    marker = destination / "local-client.json"
    if marker.is_file() and json.loads(marker.read_text(encoding="utf-8")) == recipe \
            and hashlib.sha256((destination / EXE).read_bytes()).hexdigest() == recipe["patched"]:
        return False
    if destination.exists():
        raise ValueError(f"{destination} is incomplete or out of date; run stop-local-original.ps1 -Clean first")
    shutil.copytree(source, destination, ignore=lambda _, names: [n for n in names if n.lower() in LEFT_OUT or n == EXE])
    (destination / EXE).write_bytes(patched)
    marker.write_text(json.dumps(recipe, indent=2), encoding="utf-8")
    return True


def write_registry():
    import winreg
    for profile in range(6):
        with winreg.CreateKey(winreg.HKEY_CURRENT_USER, rf"Software\{NAMESPACE}\Infantry\Profile{profile}\Options") as key:
            for name in ("SDirectoryAddress", "SDirectoryAddressBackup"):
                winreg.SetValueEx(key, name, 0, winreg.REG_SZ, "127.0.0.1")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", type=Path)
    parser.add_argument("--source", type=Path)
    parser.add_argument("--zone-name", required=True)
    parser.add_argument("--zone-port", type=int, required=True)
    parser.add_argument("--login-port", type=int, required=True)
    args = parser.parse_args()
    try:
        copied = copy_client(args.source or installed_client(), args.destination)
    except (OSError, ValueError) as error:
        sys.exit(f"LOCAL_CLIENT_FAILED: {error}")
    for name in ("settings.ini", "default.ini"):
        (args.destination / name).write_text(settings(args.login_port), encoding="ascii")
    (args.destination / "Infantry.lst").write_text(zone_list(args.zone_name, args.zone_port), encoding="ascii")
    write_registry()
    print("LOCAL_CLIENT_READY:", "copied" if copied else "kept the existing copy")


if __name__ == "__main__":
    main()

# The original zone in the original client, on this PC

Part of the [compatibility plan](../IMPLEMENTATION_PLAN.md). Related open items: RT-F380 and RT-F384 in the [native client plan](../../../docs/architecture/NATIVE_CLIENT_PLAN.md). Nothing is ticked by this work.

## Use it

```powershell
./scripts/compatibility/start-local-original.ps1
```

Choose Start Playing if the welcome notice appears, type a pilot name, press Enter Zone, close the stand-alone notice, then press F11 to pick a ship.

```powershell
./scripts/compatibility/stop-local-original.ps1
```

-   `start-local-original.ps1 -ServersOnly` starts the zone and login server without the client.
-   `start-local-original.ps1 -ClientSource <folder>` names the installed FreeInfantry folder when it is not in a Steam library.
-   `stop-local-original.ps1 -Clean` also removes the client copy (about 1 GB), its settings and its registry entries.

It needs the ignored `.tools/` references that `run-native-session-host.ps1` uses, Python, and an installed FreeInfantry 1.59.

## What runs

| Part   | What it is                                                                                                                                             | Address                                                        |
| ------ | ------------------------------------------------------------------------------------------------------------------------------------------------------ | -------------------------------------------------------------- |
| Zone   | The derived emulator server with the unchanged original Rogue Trader files, staged and hash-checked by [stage-zone.ps1](../SessionHost/stage-zone.ps1) | UDP 127.0.0.1:43213 and 43214                                  |
| Login  | [LocalLogin](../LocalLogin/Program.cs), written for this repository. Accounts live in memory until it stops                                            | TCP 127.0.0.1:21010                                            |
| Client | A copy of the installed client made by [prepare-local-client.py](../prepare-local-client.py)                                                           | connects to the zone; its saved settings name the login server |

Everything is written under `.tools/compatibility/local-working/local-original/`. **No game file, client or patched executable is in the repository, and none may be added.**

## Staying on this PC

-   The installed client is only read. In the copy, the directory, account and web addresses are replaced with 127.0.0.1, and the registry folder with `RTLocalClient`. The Steam library, saved logins, server lists and website links are not copied.
-   Only the inspected 1.59 build (SHA-256 in the script) is accepted. A different build, a different number of addresses, or any other web address left in the file stops the script.
-   The start script stops everything if a server listens beyond 127.0.0.1, or if the client has a TCP connection to another computer 5 seconds after it starts. It does not watch the client after that.
-   Each start registers a throwaway pilot with our own login server and passes its ticket to the client. The stand-alone zone does not check the ticket; the client refuses to enter a zone without one.

## Limits

-   FreeInfantry 1.59 is a modern rebuild of the client. What it shows is RECONSTRUCTED evidence, not proof of how the original game behaved.
-   The zone is stand-alone: nothing a pilot earns is saved.
-   NEW/provisional host settings: 4 players, 180-second connection timeout (at 10 seconds the zone drops a player who leaves the first notice open), and the radar routing in [write-session-config.ps1](../SessionHost/write-session-config.ps1).

## Checks

`python scripts/compatibility/test-prepare-local-client.py` covers the client copy without game files. Results of the full run are in the [dated log](../../../docs/development-log/2026-12-30-local-original-zone.md).

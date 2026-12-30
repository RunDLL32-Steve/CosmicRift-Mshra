# Local original zone — December 30, 2026

The [start and stop scripts](../../scripts/compatibility/plan.d/local-original-zone.md) run the original Rogue Trader zone, a login server and a local-only client copy on one PC. The owner asked for this so that original behaviour can be looked up without any public server.

## Observed on the owner's PC

| Check                                                    | Result                                                                                                                                          |
| -------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- |
| Servers from an empty folder                             | Ready in 24 seconds, including both builds. Zone on 127.0.0.1:43213 and 43214, login on 127.0.0.1:21010                                         |
| Servers and client from an empty folder                  | Ready in 20 seconds. The client ran without the Steam library, and the installed client was unchanged. Output can be piped                      |
| Joining                                                  | The client listed only the local zone. The zone logged the player joining and opened `Arena 1`, and F11 showed the picker with the twelve ships |
| Network during that session                              | No TCP connection to another computer, checked after start, on joining and in the arena                                                         |
| Login server                                             | Register 201, repeated 409, empty 400; login 200, wrong password 404                                                                            |
| Second start, stop, `-Clean`                             | Second start refused. Stop ended all three programs and freed the ports. `-Clean` removed the folder and the registry entries                   |
| Folder without the client                                | Refused before anything started                                                                                                                 |
| `run-native-session-host.ps1 -Start -DurationSeconds 10` | Controlled exit 0, original hashes unchanged, 0 logged exceptions                                                                               |

`run-native-session-host.ps1` now shares its staging step with the new scripts. The configuration it writes is identical to before, so RuntimeChecks was not rerun.

An earlier session the same night, with the same client changes made by hand, also docked an Asp at Cold Harbor, opened the store and flew.

## Not shown

After the joining test, the website links were left out of the copy and the servers stopped redirecting their output. Starting, the network check and stopping were repeated after that; joining was not. UDP traffic was not captured. RT-F380, RT-F384, RT-F387 and RT-F393 stay open: this client is a modern rebuild, and asset delivery and the ready handshake were not examined.

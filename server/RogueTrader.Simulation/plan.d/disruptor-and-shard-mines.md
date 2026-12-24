# Disruptor Mine and Shard Mine

Both mines use the rules of [RT-F038](rt-f038.md). `OriginalMineBuilder.StoreMines` derives them into `data/stations/trading_outpost.json`. No tracker or parity box is ticked.

## ORIGINAL

All values come from `ITM/Rogue_mp.itm`, fields counted from 0.

| Value                                                | Disruptor Mine, row 61, id 1001             | Shard Mine, row 56, id 1056                           |
| ---------------------------------------------------- | ------------------------------------------- | ----------------------------------------------------- |
| Buy f[8] and resale f[15]                            | 45                                          | 50                                                    |
| Carry limit f[13]                                    | -10, ten mines                              | -10, ten mines                                        |
| Held category f[20]                                  | 7                                           | 7                                                     |
| Hulls f[5]                                           | `!%1`, every hull                           | `(2\|8\|15\|16)&!%1`, hulls 2000, 2002, 2011 and 2012 |
| Lay delay f[54]                                      | 400                                         | 125                                                   |
| Trigger radius f[108]                                | 56                                          | 78                                                    |
| Hull damage: radius, inner, outer                    | f[159..161] = 100, 20000, 5000 (electronic) | f[155..157] = 150, 20000, 5000 (explosive)            |
| Energy drain f[171..173]                             | 100, 750000, 0                              | 150, 750000, 0                                        |
| Life f[110] and inactive time f[115]                 | 6000 and 0                                  | 6000 and 0                                            |
| Live limit f[131] in category f[130]                 | 3 in category 8                             | 3 in category 8                                       |
| Stops recharge, fire, thrust and turning f[134..138] | radius 100, 150 each                        | none                                                  |
| Bursts into f[142]                                   | nothing                                     | 3011, row 101                                         |

-   Row 101 (id 3011) lists ten of row 57 (id 1057, Shard Piece), with no offset and no angle.
-   The Shard Piece has muzzle velocity f[101]=2000, scatter f[97..98]=0 to 359, bounce speed f[103]=1000, bounce count f[104]=20, life f[110]=700, inactive time f[115]=20 and damage mode f[116]=2. Its explosive damage f[155..157] is 10, 5000, 2000 and its energy drain f[171..173] is 10, 320000, 320000.
-   `CFG/rogue.cfg` `[HeldCategory]` sets Limit7=1, so a pilot holds one kind of mine.
-   `NWS/Rogue.nws` 415 sets the resale price of mines and ammunition to the purchase price. The rows agree.

## RECONSTRUCTED

-   Times are in units of 10 ms and energy amounts in thousandths. The mines are laid 4 s and 1.25 s apart, live 60 s and arm at once. The Disruptor stops each system for 1.5 s, which is 90 ticks.
-   The Disruptor reaches every ship whose edge is inside 100 pixels, as in the emulator's `Vehicle.applyExplosionDamage`. A second hit sets the end times anew.
-   A stop to fire also stops the laying of mines. A mine is an item of the same record type as the guns, and f[54], its delay, is named fireDelay.
-   The three live mines are shared between all kinds through f[130]=8, a reading of the field name `maxLiveCategoryCode`.
-   A Shard Piece flies at 200 pixels per second for 7 s. It flies through ships for its first 0.2 s, bounces 20 times at full speed and spares the pilot who laid the mine (damage mode 2). A piece whose life runs out vanishes without a blast.

## NEW

-   A mine never goes off for, hurts or disrupts the pilot who laid it, although f[116] is 0 on both rows. This is the existing rule for mines.
-   The hull damage and drain need the ship's centre inside the blast radius, and fall in a straight line from inner to outer. The Disruptor can therefore stop a ship that its blast does not hurt.
-   A mine whose life runs out vanishes without a blast, a stop or a burst.
-   Each piece's course depends only on its shot id, so a replay scatters the pieces the same way. A piece that destroys a ship is a kill for the pilot who laid the mine.
-   Ships in a safe zone are spared by the blast, the stop and the pieces, and no mine is laid there (RT-F065).
-   A saved sector keeps the mines but not the pieces in flight.
-   The starter ship may lay both mines, as it may use other Terran weapons.

## Open

-   The Concussion Mine (row 62, id 1005) is not sold. Its item text promises a push whose strength no source gives.
-   Explosion recoil f[120..128] is not applied to any mine. The Disruptor's f[121] is 1000 and f[123] is 100; the other sold mines have 500 and 20.
-   The Shard Mine's item text speaks of kinetic damage, but its row and its piece's row carry only explosive damage. The rows are followed.
-   `NWS/Rogue.nws` 240 says that mines have weight, but f[7] is 0 on both rows. The rows are followed.
-   The damage mode fields f[174] and f[116] on the mine rows, the live limit per team f[132]=15, the sign of f[13], and the sounds and pictures are not used.
-   The native client has not confirmed the time unit or the radii.

Evidence: `tests/Unit/Trading/EffectMineTests.cs` and `tests/Unit/SpaceMineTests.cs`.

# Changelog

## RT-F160 Scrap Credits multi-unit acceptance — December 31, 2026

-   RT-F160: 3 Wreckage traded at a Trading Post pay exactly 900 (3 x 300 from ITM row 90 f[31]) in one completion, with no `2008` or credit-item `19` left in the inventory; the shipped station has no `StationGood` id `19` and raw item 19 (mass 0, buy 0, sell -1) is pinned via the asset-gated catalog. Tests only; no production code changed. Evidence: `tests/Unit/Trading/ScrapCreditsAcceptanceTests.cs`, plan [rt-f160.md](server/RogueTrader.Trading/plan.d/rt-f160.md). Registry is now 397/47/350.

## Cassandra/Yankee defense satellites and Global Iron spawns pins — December 31, 2026

-   RT-F359–RT-F364: LIO/Rogue.lio rows 73–78 (CassandraDefSatC, YankeeDefStatA/B/C and Global Iron SpawnA/B) are pinned per-row, raw and shipped (LIO minus 48, delays x6). Tests only; no production code changed. Registry is now 397/46/351. Operational interpretation stays pending.

## Dock Sound LIO pins — December 30, 2026

-   RT-F329–RT-F334: LIO/Rogue.lio rows 43–48 (Northern Cross DockD, Cassandra Dock, YankeeDockA–D) are pinned exactly through `OriginalLioSound`, decoding type 7 fields f[10]..f[28] with emulator (bb97579) labels only; f[29] is preserved raw as `TrailingField` with no assigned meaning. No playback, docking or trigger behaviour. Registry is now 397/40/357.

## Northern Cross and HyperBuoyWarp warp pins — December 30, 2026

-   RT-F293–RT-F296: LIO/Rogue.lio rows 7–10 (Northern CrossA/B/C and HyperBuoyWarp) are pinned exactly, with their derived map centres (LIO minus 48) and the group 0 / group 10 warp resolver and Hyper Recall behaviour. Tests only; no production code changed. Registry is now 397/40/357. RT-F054 Hyper Beacon lifecycle stays open.

## RT-F292 Cold Harbor SpawnA closeout — December 30, 2026

-   RT-F292 is ticked on existing verified evidence only: no new decoding or behaviour. `OriginalWarpFieldTests` (8 passed) pins LIO/Rogue.lio row 6 exactly, group 0 / team 0, and CFG [WarpGroup] InitialEntry=0; `OriginalMapTests.CommittedSector_MatchesPinnedOriginals` (1 passed) pins the row-6 sector spawn and team spawns 6, 7, 29, 30. Evidence is recorded in `shared/RogueTrader.OriginalData/plan.d/rt-f292.md`; registry is now 397/40/357.

## Original zone on this PC — December 30, 2026

-   NEW: `scripts/compatibility/start-local-original.ps1` starts the original Rogue Trader zone, our own login server and a local-only copy of your installed FreeInfantry client. `stop-local-original.ps1` stops them, and `-Clean` removes the copy. No public server or Steam is used, and no game file is in the repository. No feature box is ticked.

## Computer pilot groundwork — December 29, 2026

-   NEW: an automatic pilot can fly the player's ship for one tick through the same input as a person (`WorldSimulationExtensions.Tick`). Nothing in the game uses it yet, and no feature box is ticked.

## Computer-controlled ship groundwork — December 29, 2026

-   NEW: the simulation can move extra ships flown by automatic pilots, with the same flight rules as the player's ship. They cannot fight or be hit yet, and the game creates none. No feature box is ticked.

## Original colours on the map — December 26, 2026

-   RT-F074 slice: stations, walls, gas clouds and safe-zone markings are drawn in the colours the original map gives them. Cold Harbor is green, Northern Cross red and Yankee Station purple, and most gas clouds are yellow-green or red. Cassandra and the Marianas keep the colours they had.
-   RECONSTRUCTED: the colour change, read as for the weapon sprites (hue as a turn of the colour circle in percent). `stage_level_art.py` writes the coloured sprites (schema 5), and `run-client.ps1` prepares the map art again when it is older.

## Original shots, trails and explosions — December 25, 2026

-   RT-F024 and RT-F075 slice: weapons, mines, meteors and satellite shots are drawn with the sprites their item records name, in each weapon's own colours. Beams are drawn as the original beam trail, missiles point where they fly, and every shot and mine explodes with its original explosion.
-   Your ship leaves its original engine trail while you thrust, from one or two engines as its record places them, and a destroyed ship shows its original death explosion.
-   RECONSTRUCTED: the colour change (hue as a turn of the colour circle in percent) and the animation times. NEW: engine trails for your own ship only, and which row of a sprite with several plain rows is shown.
-   The sprites are copied by `scripts/original-assets/stage_shot_art.py`, which `run-client.ps1` and `export-windows.ps1` call. Without them the plain shapes stay.
-   `run-client.ps1` now also prepares the original ship sprites when they are missing. Before, a fresh checkout drew ships as plain arrows until they were prepared by hand.

## Original sounds — December 25, 2026

-   RT-F024, RT-F066 and RT-F069 slice: the game plays the original sounds. Every weapon, mine, meteor and defense satellite uses the firing and explosion sound its item record names, and a sound plays at most as many times at once as the record allows.
-   Your ship's engine sounds while you thrust and while you turn, and ships explode with their original sound. The docks play the docking announcement when you fly in, and two places near Cassandra have their ambient sound.
-   The pause menu has a volume slider. At 0 the sound is off. It is saved on this computer in `user://sound.cfg`.
-   NEW: how sounds fade with distance and pan, the looping engine and the 48-sound ceiling. How the original mixed them is unknown.
-   The sounds are copied from the original archives by `scripts/original-assets/stage_sounds.py`, which `run-client.ps1` and `export-windows.ps1` call. Without them the game is silent. `scripts/sync-reference-assets.ps1` already fetches the archives.

## Original ships can strafe — December 30, 2026

-   Q and E push the ship left and right without turning it (NEW keys, rebindable). An older saved controls file that already uses Q or E keeps them, and the new action stays unbound until you choose a key.
-   All twelve original ships strafe at 82.5 pixels per second squared, about half their forward thrust (`VEH/Rogue.veh` f[207], 22). In docks and trade zones the original value is lower (15, 56.2) and the zone's friction applies to it. The top speed limits side and forward speed together.
-   Side thrust works while boosting, but strafing alone neither starts the boost nor uses its energy. Engine upgrades do not raise it (NEW: no source ties them to it).
-   The replay format moves to version 8; versions 2 to 7 still load.
-   A hit that switches off a ship's thrust switches off its side thrust too.
-   Still open: the original keys and feel, and strafing in the network protocol, which online play will need.

## Two defensive weapons with a slot of their own — December 25, 2026

-   RT-F234 and RT-F245: home stores sell the Wake Caster (2,000 credits, every ship) and the Bio Orbitor (5,000, the four Skithzar ships). They use energy only, and V fires them (NEW key, rebindable).
-   The Wake Caster leaves two energy pellets behind your ship that last 5.5 seconds and hurt an enemy that touches them. NEW: a pellet keeps a quarter of your ship's speed.
-   The Bio Orbitor fires two pulses that fly one circle and then go on ahead for a short way.
-   The key list in the pause menu now scrolls. Before, the menu had grown past the bottom of a 720-pixel screen, and its lower buttons could not be reached.
-   Replay recordings are at format version 7. Older ones still read.

## Ten more original weapon groups — December 24, 2026

-   **Dual guns:** the four dual guns fire two parallel shots per pull at their original prices, energy and ammunition. A dual gun with one round left gives way to a gun that can fire.
-   **Volley launchers:** the Cluster Rocket Launcher fires four scattering rockets for one round, and every ship can carry it. The Bio Missile Launcher, for the four Skithzar ships, fires two missiles that each fly one full circle and then go on ahead.
-   **Rocket Pods:** they fire three shots, then wait for a refill that comes 2 seconds after the first. The Heavy Mass Driver has a clip too. Changing weapons, resetting or relaunching never refills a clip early.
-   **X-Laser:** a beam for the bomb slot that passes through walls and rocks and explodes on the first enemy ship or structure.
-   **Bounces:** the Reflex Bomb bounces four times and explodes on the next hit; its blast can hurt your own ship. Other weapons bounce as often as their original rows say.
-   **Disabling weapons:** the Disruptor Projector, BioPulse Bomb and Disabler switch off energy recharge or thrust on ships they catch, your own included. The flight display says which systems are off and for how long. A reset or relaunch does not switch them on early.
-   **Shrapnel:** the Shrapnel Missile Launcher and BioShrapnel Bomb burst into ten bouncing pieces on impact or after 20 seconds.
-   **Splitting missiles:** the MIRV and BioMissile Storm launchers fire a carrier that splits into six turning missiles.
-   **Moltor Shower Launcher:** its stone bursts into five pieces, and each of those into five more.
-   **Mines:** stores sell the Disruptor Mine, which shuts down enemy ships for 1.5 seconds, and the Terran Shard Mine, which bursts into ten bouncing shards. A disrupted ship cannot lay mines.
-   Shots that fly into terrain that deletes weapons now disappear without exploding. A shot whose muzzle lies in or behind a wall, at the nose or at the ship's side, starts in front of the wall.
-   The Missile Manufactory offers all nine of its original products.

## Pilots build a Missile Manufactory — December 24, 2026

-   RT-F264: home stores sell the Missile Manufactory kit for its original 1,200 credits. Like the Defense Manufactory it needs a Nanobot Control System in your hold, and a team may have one.
-   It turns one Refined Tellerium into one Moltor Crystal or one Tachyon Rocket in 1.5 seconds, for no credits, up to the original carry limits of 7 and 12. Its seven other products came with their launchers (see above).

## Two missile launchers and the missile slot — December 24, 2026

-   Home stores sell the Tachyon Rocket Launcher (7,000 credits) and the Moltor Crystal Launcher (12,000) with their missiles at 65 credits each. A launcher fits a slot of its own beside the gun and the bombs, and N fires it (NEW key, rebindable). Four ships can carry the Tachyon launcher and only the Rip'Pir the Moltor Crystal one, as in the original.
-   A missile costs no energy, only a round. It explodes on contact with a wide blast: 15 hull damage for a Tachyon Rocket and 25 for a Moltor Crystal. The Moltor Crystal's blast also hurts your own ship.
-   NEW: missiles keep 55% of your ship's speed, like the beams, and last 20 seconds.

## Start over with another ship — December 24, 2026

-   RT-F035: the pause menu has START OVER, the original's `?wipecharacter`. It offers the twelve starting ships again. The ship you choose replaces your pilot for good: credits, cargo, upgrades, weapons, ships, team, bounty and reputation are gone, and you begin like a new pilot. So a pilot can now change race.
-   It asks twice: press a ship, then press it again. KEEP MY PILOT or Escape leaves everything as it was.
-   Everything changes in one save, so a failed save or a closed game keeps the old pilot. If the game cannot tell whether that save worked, it checks again before anyone flies on. What the old pilot was still owed is settled first.
-   Structures the old pilot built stay in the sector for their team.

## Home stores sell beam weapons — December 24, 2026

-   The Weapons page has three more original guns: Laser Cannon 2,000, HEL Cannon 3,000 and Particle Beam 5,000 credits. Every ship can carry them and they use no ammunition. Their shots fly almost twice as fast as a cannon's (400 against 220 pixels per second) but cost more energy.
-   NEW: a beam keeps 55% of your ship's speed, where a cannon shot keeps all of it. The original value is -550 and its sign is unexplained.
-   NEW: a gun you bought is now used ahead of the one your ship came with, even when it costs the same or less. That holds for every ship you own that can carry it: a Laser Cannon bought for the Asp also takes the place of the D-Cannon on your Grazi ships. Selling it puts the ships' own guns back. This also lets Grazi pilots buy the Moltor Cannon.
-   Still open: the original beam trails. The original news file asks for an Advanced Fire Control that the original item file does not contain, so nothing extra is needed.

## Structures built close together all work — December 24, 2026

-   Fixed: a Micro Refinery, Micro Repair Dock or manufactory built within range of another structure could not be used, although it cost its kit and took the team's place for it. Only the oldest structure in range opened, so a refinery built on the spot at your own outpost was lost.
-   Every structure in range now takes its own orders. The station screen has a GO TO button that moves on to the next one, and each keeps its own prices.

## Pilots build a Defense Manufactory — December 22, 2026

-   RT-F057: home stores sell the Defense Manufactory kit for its original 750 credits, and the Nanobot Control System it needs for 5,000. The control system only has to be in your hold and is not used up.
-   The manufactory makes a GunSat from 25 Alloy or a BeamSat from 35 Alloy, for no credits, in 1.5 seconds. Nothing is taken until the satellite is finished, so losing the manufactory first costs nothing. A team may have one.
-   Not offered: the Munitions Manufactory, whose original kit excludes all twelve ships, and the Missile Manufactory, whose missiles no weapon in the game fires yet.

## The outpost builds a Micro Refinery and a Micro Repair Dock — December 22, 2026

-   RT-F056: a Rogue Trader Outpost also builds the Micro Refinery and the Micro Repair Dock, each for 20 Alloy and 500 credits. Both have 250 hull, carry no gun and are placed with Home like the other kits. Each kit weighs 2,000,000, most of a small ship's hold.
-   The Micro Refinery refines like the original refineries. The Micro Repair Dock sells the Repair Docks' three services for half their price (5, 10 and 50 credits); it does not sell the Full Repair.
-   A team may have two Micro Refineries and one Micro Repair Dock.

## Pilots build a Rogue Trader Outpost and defense satellites — December 22, 2026

-   RT-F055: home stores sell the Trading Post kit for its original 5,000 credits. Fly to where you want it and press Home, the key the original news file names, and a Rogue Trader Outpost with 500 hull stands there for your team. It buys refined ore, Alloy and Wreckage at the Trading Posts' prices, but at once, and it shoots at other teams.
-   RT-F056: the outpost builds a GunSat (10 Alloy and 200 credits) or a BeamSat (20 Alloy and 400 credits). The new satellite is a kit in your hold, placed with Home as well. End (NEW key) changes between kits. A hold takes one kit of each kind, and kits stay with you when the ship is destroyed. Changing team takes every kit in your hold, the 5,000-credit outpost included, as in the original; build or sell your kits first. They stay with you when you become a spectator.
-   The original team limits apply: one outpost, eight GunSats and eight BeamSats, with at most four of a kind within 3,500 pixels. The satellites a team's station already has count too.
-   Built structures are saved with the sector, with their team, builder and damage. A kit is taken from the profile once, after the sector that holds the structure is saved, so a relaunch neither loses the structure nor gives the kit back.
-   While the sector map is open, Home still centres the map and builds nothing.
-   Still open: the outpost fires one of its cannon's two barrels (the offsets are undecoded), stealing an outpost at 10% hull (RT-F058), and the original art.

## New pilots choose their first ship — December 24, 2026

-   RT-F035: a new pilot now chooses their first ship, free and once, from all twelve original hulls (four Terran, four Skithzar, four Grazi), as the original's game overview describes. Until now everyone started in the Terran Asp, so the eight other ships, and the guns, bombs and mines only they can carry, could not be reached.
-   The choice sets the pilot's race: later ships are still sold only to a pilot who owns one of the same race. Closing the game before choosing saves nothing; an existing pilot keeps their ships and is not asked.
-   Still open: starting over with another ship (the original's `?wipecharacter`).

## Moltor and Bio Mines — December 22, 2026

-   RT-F090 and RT-F126: home stores sell the Moltor Mine to the four Grazi hulls and the Bio Mine to the four Skithzar hulls, at the original 25 credits, bought back for 25, up to ten in the hold. Both work like the Plasma Mine; the Bio Mine does Explosive hull damage instead of Energy, and they take 1.75 and 2 seconds between drops instead of 1.5.
-   RT-F038: a pilot holds one kind of mine at a time (`rogue.cfg` HeldCategory Limit7=1), so another kind is sold only once the last is laid or sold. All kinds share the limit of three in space.
-   Mines already laid stay in the sector, with their own kind, when their owner changes to a hull that cannot lay them.
-   Still open: the Shard Mine (its spray of projectiles is undecoded), and the Disruptor, Concussion and Repulsor Mines (they disable or push ships).

## Entry and time-away fixes from the backlog review — December 22, 2026

-   A pilot who comes back from spectator mode now enters through the team's original entry warp group, like any other entry (RT-F052), instead of one fixed point. The point is drawn once per stay in spectator mode, so the saved ship, a relaunch and the ship picker agree (review of #146, R2-1).
-   Minerals no longer depend on how time away is split. The shortcut for long absences skipped attempts and random draws, so one long absence and the same time in parts gave different fields. Every attempt now runs. Nothing refilled early before or refills early now.

## The Solar Mold grows, and the Null stations wait for a crowded sector — December 22, 2026

-   RT-F062: one Solar Mold stands in the sector from the start, in the area of `LIO/Rogue.lio` row 80, and after one is destroyed another comes within 80 minutes. It has 500 hull, repairs 1 hull a second, never fires, and is announced with the original "Solar Mold infestation reported!".
-   Every 50 seconds the mold grows an armed Mold Spore close to it, up to 20 (row 81). A spore has 75 hull and shoots at every pilot in range (6 damage, 300 energy drain). Spores stop growing when the mold is destroyed, and those already out stay until they are shot down.
-   RT-F059 correction: the Null Death Orb and Null Kill Station no longer appear in the top left corner of the map. Their rows place them around the Tellerium of row 54, which the original drops only with 80 pilots in the sector, so they stay away from smaller sectors.
-   NEW: the green growth drawn for the mold and its spores (the original sprites are not staged) and the shot radius, scaled as for every other station shot.
-   Still open for RT-F062: spores that drop prizes (NWS 336), more than one mold (NWS 278) and explosions. The Pirate Base (row 20) looks for relative id 6, which nothing in the pinned zone has, so it is not placed.

## Guns that use ammunition, and weapons sell back — December 22, 2026

-   Home stores sell four more original guns: Light Mass Driver 2,500, Mass Driver 5,000, Heavy Mass Driver 8,500 and Moltor Cannon 5,000. Each shot uses one round and only 10 to 25 energy, against 60 for a Plasma Cannon shot.
-   The Weapons page sells their ammunition at the original prices, up to the original carry limits: Light Mass Driver Pellets 1 credit (500), Mass Driver Pellets 2 (250), Heavy Mass Driver Pellets 3 (150) and Moltor Rocks 2 (250). Rounds sell back for what they cost and stay with you when the ship is destroyed. The flight display shows how many are left.
-   Guns and bomb projectors you bought sell back for their original resale price (ITM f[15]), 1,500 to 7,500 credits. The gun a ship comes with cannot be sold.
-   NEW: a gun with no ammunition is passed over when you dock or enter the sector, so a pilot who runs out gets the next best gun back. It never changes in flight.
-   No cheating: rounds leave the hold with each shot and are taken from the saved profile once a second through the same idempotent queue as space mines, and before every sector save, so a relaunch or a reset never gives fired rounds back.
-   The Moltor Cannon's shots keep 75% of the ship's speed (inheritedSpeed 750, read as per mille like the other guns' 1000). Not applied: recoil, and the Heavy Mass Driver's clip of 5, whose normal reload delay is 0. No parity box is ticked.

## Home stores sell original guns and energy bombs — December 22, 2026

-   Every home store has a Weapons page with 13 original weapons at their original prices. Until now every ship could only fire the cannon it started with. Guns: Plasma Cannon 2,000, Bio Cannon 2,000, D-Cannon 5,000, Fusion Torch 5,500 and Meson Cannon 9,000. Bombs: Plasma 5,000, Moltor 5,500, Meson and Tachyon 6,000, Fusion 6,500, Tetron and Mega Moltor 7,500 and Blackout 8,500.
-   A ship has one gun slot and one bomb slot, and the original hull rules decide who can carry what. Space fires the gun and B fires the bomb (NEW key, rebindable). NEW: in each slot the highest-priced weapon you own that the ship can carry is fitted, weapons are kept when the ship is destroyed, and one that would not be fitted is refused without charge.
-   Meson Cannon, Fusion Torch and bomb shots explode where they hit and hurt ships close by, with less damage farther out (radius 16 to 150, falloff RECONSTRUCTED from the emulator). The blast of a bomb or a Meson Cannon also hurts your own ship if you are too close.
-   Not sold yet: weapons that need ammunition, bounce, split or stop a ship's systems, and the beam weapons, whose negative inherited speed is undecoded. No parity box is ticked.

## Null Death Orbs and Kill Stations appear and shoot at everyone — December 1, 2026

-   Steve's list: RT-F059. The original map's two Null spawners (`LIO/Rogue.lio` rows 19 and 23, f[20] -401 and -405) now place VEH 401 Null Death Orb and VEH 405 Null Kill Station through the same hide loop and turret rules as the station defense satellites (#136, which this builds on). Each has 500 hull, repairs 0.33 hull every 330 ms once it is back at 50 hull, tracks within 2,500 px and fires within 2,000 px, and fires its ITM weapon (DeathOrbCannon 1014 or DeathRay 1037: Energy hull damage 20, shield drain 750, one shot every 1.5 s, shots live 20 s) at the nearest pilot it can see.
-   Original values: both rows carry AssignFrequency 9999, which is no team, so unlike a GunSat they never hold fire for a team and the player's shots always hit them. Spawn area 2,000 x 2,000 around the map corner (LIO (0, 0), less the 48 px offset), no spawn within 1,000 px of a pilot, one Death Orb up to two per area and one per sector (Kill Station 1 and 1), InitialCount 0 and 4,800 s (80 minutes) between attempts, so the first one can appear 80 minutes after the sector starts. The timers run in real time like every sector timer, and a relaunch restores each structure's kind, hull, clip and shots in flight.
-   The pilot sees the original warning ("Attention! A Null Death Orb has been detected! All pilots on alert!", f[23]) as a HUD message when one appears, and a notice when they destroy one. NEW: the draw (purple, the original sprites are not staged), the message delivery, the shot radius (Plasma Cannon scale, as for the satellites), and no explosion or drop yet.
-   Still open for RT-F059: Null Wreckage (NWS 268; no ITM row has that name, both NPCs drop ordinary Wreckage x1), the drop and explosion on destruction, NWS 340's "large amount" of wreckage, and the Pirate Base row (-403).

## The original Repair Dock services — November 17, 2026

-   The Repair Docks now sell what the original dock sold (RT-F047). VEH id 407's three product blocks, read with the emulator's ComputerProduct layout, are "Repair 5 Hull Points" for 10 credits, "Repair 10 Hull Points" for 20 and "Remove Armor" for 100. Each takes Time 150, which is 1.5 s. The repairs make the type 1 MultiItems Minor Repair (39) and Major Repair (40), whose f[33] Health (5 and 10) is restored as hull points.
-   Remove Armor is the type 15 UpgradeItem 41. Its (input, output) pairs swap the first armour you hold (ids 37, 38, 23, 5, 4, 24, 6, 13 and 16, all nine Hull Armor rows) for the empty ArmorRemoveHack 42 (emulator `Player.applyUpgradeItem`). It takes the armour off for 100 credits and leaves every other upgrade alone. With no armour fitted it is refused and nothing is charged.
-   Full Repair (500 credits, Steve's Nov 4 price) is kept. It is NEW: the original dock does not sell it. It is instant.
-   The prices replace the provisional 10 credits per hull point (50 and 100). All five Repair Docks take orders within CFG `ComputerProduceRadius=250`. A timed repair waits for any other timed order (refinery or Trading Post), and the dock runs one repair at a time.
-   Nothing is charged until the repair is delivered. It then commits in one transaction, and an order lost to a relaunch costs nothing. The Repairs page shows each service's time, says which armour Remove Armor would take off, and reads WORKING while a repair runs.
-   Core: `IPriceSource.TryGetRepairRemovals` and the Repair transaction can now remove one owned upgrade, which is recorded in the transaction's `UpgradeId`. `StationRepair` gains `time` and `removesUpgrades`. `data/stations/trading_outpost.json` is regenerated. Still open for RT-F047: native client acceptance and the repair presentation.

## The original Trading Post rules — November 17, 2026

-   The Trading Posts now follow the original record (RT-F045). VEH id 404's four product blocks are read with the emulator's 14-field ComputerProduct layout, the same one the Refinery uses. Each block has Quantity -1, PlayerItemNeededQuantity -1 and Cost 0. A trade therefore hands in every unit of the good you hold, for one credit item per unit, for free. Each credit item is a type 1 MultiItem, and its f[31] Cash is paid per item: 55 for Refined Tellerium, 80 for Refined Krandazite, 300 for Wreckage and 20 for Alloy (emulator `Player.applyMultiItem`).
-   Trade Tellerium and Trade Krandazite have Time 150, so they pay after 1.5 s. Trade Wreckage and Trade Alloy have Time 0 and pay at once.
-   CFG `[Vehicle] ComputerProduceRadius=250`: both Trading Posts take orders within 250 map pixels, up from the provisional 150. CFG `ComputerProduceInParallel=0`: a timed trade is refused while any other timed order runs, and that includes a refinery order. An instant trade is never refused for that.
-   The Market page has one TRADE button per recipe (all held), shows each recipe's time and reads TRADING while an order runs. The order is paid even if you undock first.
-   No cheating and no loss, as at the refineries. Nothing changes until the trade's time ends, and then it commits in one transaction. A trade lost to a relaunch pays nothing and takes nothing, and a trade whose goods are gone by then is refused.
-   `StationTrade.rawField4` becomes `time`, with `outputQuantity`, `inputQuantity` and `cost` taken from the record. `data/stations/trading_outpost.json` is regenerated. Still open for RT-F045: native client acceptance and the NWS row 303 Wreckage 20-vs-100 note.

## Both original Refineries, with the original refine rules — November 16, 2026

-   Refinery B is now on the map. `LIO/Rogue.lio` rows 13 'RefineryA' and 14 'RefineryB' both place actor -400 (VEH id 400, the Refinery). Refinery A stays at map (10704, 576), and Refinery B stands at (29456, 29728) in the south-east. Both offer the same three recipes, and the radar and sector map show both.
-   The refine rules now follow the original record. VEH id 400's three product blocks use the emulator's 14-field ComputerProduct layout (`VehComputerFields`, InfantryOnline `ArenaComputer` at the pinned commit). Each block has Quantity -1, PlayerItemNeededQuantity -1 and Cost 0, and Time 150, 150 and 0. A refine therefore turns every unit of the ore you hold into the same number of refined units, for free. Tellerium and Krandazite take 1.5 s (Time x 10 ms). Iron Ore turns into Alloy at once.
-   CFG `[Vehicle] ComputerProduceInParallel=0`: while a timed order is still running, a new timed order is refused ("the refinery is still working on an order"). An untimed Iron Ore order is not. CFG `ComputerProduceRadius=250`: the Refinery takes orders within 250 map pixels, up from the provisional 150.
-   The Refinery page has one REFINE button per recipe (all held), shows each recipe's time and reads REFINING while an order runs. The order is delivered even if you undock first.
-   No cheating and no loss. Nothing changes until the order's time ends, and then it commits in one transaction. If the order is lost to a relaunch, or the ore is gone by then, nothing is refined and nothing is lost. (The emulator takes the ore when the order is placed.) The emulator's single production line belongs to the whole arena. Here it is kept per pilot, because station services are still per profile.
-   New `RejectionReason.SiteBusy`. `StationRefineRecipe.rawField4` becomes `time`, with `outputQuantity`, `inputQuantity` and `cost` taken from the record. `data/stations/trading_outpost.json` is regenerated. Still open for RT-F044: native client acceptance. The Trading Posts and Repair Docks are computers with the same 250 radius and Time fields, and they are left to RT-F045/RT-F047.

## Plasma Mines: the first original secondary weapon — November 16, 2026

-   Home stores (Cold Harbor and every team store) now sell the original Plasma Mine (`ITM/Rogue_mp.itm` row 13, id 102, "Space Mines") for its raw buy price of 25 credits and buy it back for its raw sell price of 25. The store's Upgrades page has BUY 1, FILL and SELL 1 buttons. A hold carries at most 10, the size of the item's maxAllowed of -10.
-   Tab lays a mine where the ship is (Infantry's generic default is Shift+Tab, and Shift is the boost here, so both work). The mine stays still because its original muzzle velocity and inherited speed are both 0. A pilot can lay one every 1.5 s (fireDelay 150) and have up to 3 in space at once (maxLivePerPlayer 3).
-   A mine goes off when another ship's edge comes within 56 px of it (proximityRadius). Its blast reaches ships within 100 px. It drains up to 750 shield or energy (energy damage inner 750000) and does up to 20 hull damage (electronic, "Energy", inner 20000), falling to 0 drain and 5 damage at the blast's edge. The original shield rule applies: a shield that takes the whole drain keeps the hull safe. A mine lasts 60 s (aliveTime 6000) and then vanishes. Mine kills count as kills for whoever laid the mine. Armour reduces the hull damage by type, as it does for cannon hits. No mine can be laid in a safe zone, and ships in one neither set mines off nor take their blast.
-   No cheating: a laid mine leaves the hold at once and is taken from the profile through the same saved, idempotent queue as pickups (a new `UseItems` transaction). So a relaunch or reload can never give a laid mine back. Mines lying in space are saved with the sector and keep ageing while nobody is flying, so they never last longer than their life.
-   Bought mines are kept when the ship is destroyed, following Steve's rule that all purchased items remain. The rest of the hold is still lost and spills into space.
-   NEW readings, also listed in the station data: time fields use the 10 ms unit of fireDelay; radii are map pixels; drain and damage fall off linearly; a mine never triggers on or hurts its owner; maxLivePerTeam 15 is not applied; every hull may carry mines. The other six mines and their child or stun effects stay open, so RT-F038 and RT-F088 stay unchecked. The replay format moves to version 4 (bit 2 = lay a mine), and versions 2 and 3 still load.

## Sent to spectator mode after 60 seconds still in a Repair Dock or trade zone — November 16, 2026

-   RT-F065 follow-up (Steve, November 16, 2026: the original behaviour). `CFG/rogue.cfg` gives the Repair Docks (`[Terrain9]`) and the refinery and Trading Post zones (`[Terrain15]`) `MaxTimeAllowed=60`, and the news line of 8/27/01 says "You can only stay in the safe zones protecting Refineries or Trading Posts for 60 seconds. After that you will be sent to spec." The SpaceDocks at each team's station (`[Terrain10]`, `MaxTimeAllowed=0`) and open space have no limit.
-   Timing (RECONSTRUCTED from the InfantryOnline emulator's `Arena.poll` at bb97579, no code copied): the clock is the time since your ship last moved a whole pixel or fired. Turning in place does not reset it, and a shot refused in a safe zone does not either (NEW). After 30 s still in a timed zone the HUD warns "WARNING! Staying in this location for another 30 seconds will send you to spectator mode." (the emulator's text), and past 60 s you are sent to spectator mode ("You have been sent to spectator mode due to inactivity."). The HUD shows the seconds left while you are in a timed zone. Steve confirmed this reading on November 17, 2026: moving in the zone resets the clock.
-   Shopping counts as activity (Steve, November 17, 2026, NEW): while a station screen is open (trading, repairing, buying) the clock stays at zero, and the 60 seconds start again when you close it.
-   Otherwise the clock is real time. It keeps running while the game is paused, while the ship picker is open, and while you are logged out. Each saved ship now carries when it last moved (profile schema 8, `stillSinceUtc`; older saves read as a ship that just moved), so relaunching or switching ships cannot restart it.
-   Spectator mode: the ship leaves the game, so it does not fly, fire, recharge, collect cargo or take damage, and it is saved at the team spawn. Any open station screen, pause menu or map closes and the ship picker opens, which is how you enter again ("You must choose a ship before you can enter", CFG `ExitSpectatorMessage`). The chosen ship enters at the team spawn, at rest, with its hull damage, energy, cargo and upgrades kept, so spectator mode is never a free repair (NEW for this path). A ship parked in a timed zone for longer than the limit enters at the team spawn too. The simulation decides all of this; the client only shows it. Not done: a free-flying spectator camera, watching other pilots, and the F11 key (RT-F286, RT-F050), the emulator's separate 720 s `InactivityTimeout` anywhere on the map, and client prediction of the clock (C7).
-   With the rest of the backlog: a spectator is not aimed at or hit by meteors, defense satellites or mines, and laying a mine counts as activity, like a shot. Fixed (review R1-1): a spectator who chooses a different owned ship now also enters at the team spawn instead of where that ship was parked; its own hull damage is kept.

## Sell installed upgrades back, holding caps on purchases — November 17, 2026

-   New: installed upgrades and armour can be sold back at a home store for the original resale price (ITM f[15], for example SuperBoosters cost 10,000 and resell for 7,500). The Upgrades page has a SELL button per module; the sale is saved before it is shown, cannot be repeated, and removes the module (so a sold armour stops protecting the ship). Armour resells for 0 credits and modules with the "cannot be sold" value -1 get no button. NEW transaction kind `SellUpgrade`; no profile schema change.
-   New: a purchase that would take the number of items held past the original limit (ITM f[13]) is refused whole, as in the original server. Upgrades are already one of each.
-   Recorded: each good and upgrade in `data/stations/trading_outpost.json` now carries the original droppable flag and holding cap. The game has no voluntary item drop yet, so the flag is not enforced anywhere; a destroyed ship still loses its hold as before.

## Pilot kill rewards use the original formula — November 17, 2026

-   Added the original kill-reward formula from the InfantryOnline emulator (`Rewards.cs` calculatePlayerKillRewards) with the pinned `rogue.cfg` [Cash], [Experience], [Point] and [Bounty] numbers: cash and points grow with the victim's and the killer's bounty, the killer's bounty rises, teammates within 500 units of the death share points and bounty, and team kills pay nothing. The float math and truncation order are the emulator's.
-   Each pilot has a bounty that starts at the [Bounty] Start value, is capped at 30000, is saved with the profile (a relogin keeps it) and goes back to the start when the ship is destroyed. Kill cash and bounty are paid in one idempotent transaction, so a retry or replay pays once.
-   Not wired yet: there is no pilot-versus-pilot combat in the simulation, so the formula waits for the multiplayer server. Practice targets still pay the flat 75 (NEW). Points and experience are computed but have no stat to store them.

## Free Traders team and manual team switching — November 17, 2026

-   The original fifth team, CFG `[TeamInfo4]` Free Traders (10 pilots, no station, no home store), is now in the team list. The pause menu has JOIN FREE TRADERS and JOIN A STATION TEAM. The server checks the switch the way the original `?team` command does: the ship must be in a SpaceDock store zone (CFG `TeamChangeEnabled`; open space, Repair Docks and Refineries refuse it), hold at least 500 energy (`TeamSwitchMinEnergy` 500000 / 1000), and the team must have room.
-   Joining costs cargo, as in the original (`ManualJoinTeam` and `JoinTeam` wipe the hold): unrefined Tellerium, Iron Ore, Krandazite, Wreckage and any deployable are removed in the same save as the team. Refined ore and Alloy stay. The ship keeps its hull (no repair), its reactor refills, and it is warped through warp group 0, which puts a Free Trader at a random open point of the DeepSpaceWarpA box in deep space.
-   Free Traders is never filled by the balance rule (first pilot Cold Harbor, then the emptiest station team). The chosen team is saved on the profile (profile format 8), so a relogin keeps it; nothing is wiped or moved on a relogin. Private numbered frequencies are not built yet.
-   Review fixes: the join now saves the team, the hold wipe and the new deep space ship position in one save (the warp is resolved first), so a failed save changes none of them and a relaunch can never restore the new team at the old station position; a retry never wipes twice. A switch request for another pilot than the open profile is refused without changing anything.

## Hyperdrive review fixes: saved keys and energy cost — December 1, 2026

-   Fixed: an older saved controls file with forward on J or fire on K no longer shares that key with the new Hyper Jump / Hyper Recall actions. Saved actions keep their keys; a new action only takes default keys no other action uses and otherwise starts unbound, and an unbound action stays unbound on later launches (it is saved as an empty entry).
-   Fixed: only the original -2 energy field means "needs and spends full energy". A positive cost above the reactor capacity (for example 2000 energy on a 1700 reactor) is now refused without moving the ship, instead of being treated as the full-energy sentinel.

## HyperCore, Hyper Jump and Hyper Recall — November 17, 2026

-   Buy a HyperCore (5,000), Hyper Jump (2,500) and Hyper Recall (2,500) at any home store; each is owned once, kept when the ship is destroyed and saved with the profile like the other upgrades. Press J to Hyper Jump or K to Hyper Recall (new keys, rebindable). The server checks that you own the system and the HyperCore, that the ship has full energy and is not in a terrain that forbids it, and that the delay since the last warp has passed; it then picks the landing itself. Hyper Jump lands on a random open point of the original RandomHyperJump box (15,000 x 15,000); Hyper Recall puts you back in your team's own warp box (the militia's SpaceDock side). The jump spends all the ship's energy, keeps its velocity, and is saved at the new position at once.
-   NEW/provisional readings, listed in `HyperDrive`: the -2 in the item's per-terrain energy block means "needs and spends full energy" (the Warp-Start and Warp-Team descriptions say "Requires full energy"), f[54] fireDelay is a 0.5 s delay between warps and f[57] entryFireDelay a 10 s delay after the ship enters the world. Hyper Beacon, Controlled Hyper Jump, Hyper Gate, Portal, Warp-Start and Warp-Team stay open; no object of the pinned Rogue.lio carries relative id 10, so Recall has no buoy to home on and always uses the team's spawn group. RT-F054 stays open.

## Team spawns and respawns use the original warp groups — November 17, 2026

-   A pilot who joins a team, and a ship that respawns after destruction, now appears at a random valid point of the team's original LIO warp rows (group 0) instead of one fixed point per team: a team-1 pilot lands in one of the four Northern Cross boxes. The server draws the choice from a seeded random source; the team assignment rule, the 20% credit penalty and the kept weapons and items are unchanged, and a ship saved on the map still resumes at its saved position on relaunch.
-   `data/sectors/rogue_map.json` carries all 13 LIO warp rows (positions are the LIO value minus the 48 pixel offset). New reusable `WarpResolver` (the emulator's `Logic_Lio.Warp` algorithm) and `OriginalWarpField` reader for the later Free Trader and Hyper Jump features. RT-F052 stays open (native verification, stronghold choice).

## Upgrades do what their original descriptions say — November 17, 2026

-   Engine, thruster and power mods now read the original item fields by their real names (InfantryOnline emulator UtilityItem layout): Vehicle Top Speed, Vehicle Hyper Top Speed, Vehicle Thrust, Vehicle Rotate, Extra Capacity and Recharge Rate. Before, the first three fields were read as thrust, top speed and rotation.
-   What changes in play: TurboBoosters raise top speed and Shift boost top speed by 5% and no longer raise thrust. The AfterBurners only raise the boost's top speed. The Reaction Thrusters raise thrust and the Maneuver Thrusters raise turning. Capacitors add 150 to 400 energy, the Chargers add 10 or 20 energy per second, and boosters cost some recharge ("at an overall energy cost").
-   RECONSTRUCTED: the speed, thrust and turning values are read as per mille of the hull value (50 = +5%), because the emulator stores these fields but never applies them. HyperDrive systems still have no effect, and slots and stacking are unchanged.

## The hangar keeps working after a failed save — November 16, 2026

-   Fixed: one failed profile write while flying (a periodic ship save, for example) left the save core refusing every later ship save until the game was relaunched. The Hangar and the ship picker then refused every ship change ("could not be saved (ProfileNotOpen)"), and the damage taken after the failure was never saved, so a relaunch brought back the older, healthier hull. A ship save that hits such a refusal now reads the profile back from disk once and saves the same condition again, so the next save after the disk recovers goes through and the hangar parks the ship exactly as it docked. Covered by `OwnedShipSessionTests.TheHangar_StillSwitchesAfterAFailedShipSave_AndParksTheLatestHull` (fails on main with `ProfileNotOpen`).
-   The Hangar now says so when the chosen ship's launch from the dock could not be saved, instead of reporting success.

## Map art timing and gas-cloud shading from the LVL format source — November 10, 2026

-   Every placed sprite in `LVL/Rogue.lvl` is now read with the format source's field layout (Gibbed `Level/Entity.cs`): a 7-bit starting frame, a 10-bit AnimationTime, TimeDelta, the draw flags, and the signed Value and Saturation, Hue, light, palette shift and the remaining uninterpreted bits. `level.json` moves to schema 4 (19 fields per sprite); `run-client.ps1` re-stages older copies. The old reading took 16 x AnimationTime as a cycle length and Hue as a start phase.
-   Animation timing, RECONSTRUCTED: entity and CFS AnimationTime are milliseconds per frame (Gibbed's Blob Editor steps one frame per CFS AnimationTime ms; the Rogue.lvl entity values sit in the same range as the CFS values), and 0 is a still frame. Gas clouds now loop in 8.7 s (58 frames x 150 ms) instead of 24 s, rocks turn in 15 s or 18 s instead of 40 s or 48 s, and mineral prize sprites run at 150 ms (Tellerium, Krandazite) and 80 ms (Iron Ore) per frame.
-   The 927 gas clouds with Value -10 draw 10% darker (percent scale RECONSTRUCTED), on top of the 50% smart translucency. Hue, Saturation and light are staged but not applied because their scale is unknown and Hue is also set on stations, walls and safe-zone markings. The gas cloud CFS files have blit mode 0 and no shadow or light indices, so no additional shadow or light indices are available to apply. RT-F074 stays open.

## Gas clouds are see-through and drift over ships — November 10, 2026

-   Steve's ask: gas clouds no longer draw as solid blocks. `LVL/Rogue.lvl` gives each placed sprite draw flags that the map art did not read until now (format source: Gibbed `Level/Entity.cs` at the pinned InfantryOnline tools commit). 1,408 gas clouds (gasCloud, gasCloud1*, gasCloud2* and gasCloud3sm*) are "smart translucent" and drawn last, so the client now draws them over ships, shots and explosions at 50% opacity. The 275 small dense gasCloud4sm* clouds are opaque in the level, so they stay solid and under ships. The 50% strength is RECONSTRUCTED: the format source does not give it or say when it applies.
-   Two other visible changes come from the same flags. The 61 safe-zone floor markings that the level marks smart translucent now also draw at 50%, still under ships. The 37 animated station dishes (`Dish_ani_`) are opaque but marked "drawn last", so they now draw over ships.
-   `level.json` moves to schema 2; `scripts/run-client.ps1` re-stages an older copy on its own. No gameplay change.

## Shots fly at their original speed and range — November 9, 2026

-   G10 W2/W3: the starting Plasma Cannon, Bio Cannon and D-Cannon now fire at their original speed and lifetime. A shot leaves at 220 px/s plus the ship's own speed and lives 5.5 s, about 1,210 px from a ship at rest (was 700 px/s for 2.5 s, invented). Fired straight ahead at the Asp's top speed it flies 545 px/s; a shot fired from rest cannot catch a ship fleeing at top speed.
-   RECONSTRUCTED readings, from the InfantryOnline emulator (bb97579): muzzleVelocity is thousandths of a pixel per 10 ms tick, the same unit that gives the Asp its 325 px/s (lead-aim code `Vehicle.Computer.cs:202`, `Bot/WeaponController.cs:197/205`, `Math.cs:207–230`), and aliveTime is in 10 ms ticks like fireDelay. `OriginalShipPhysics.MuzzleVelocityPixelsPerSecond` and `LifetimeSeconds` hold the two readings and refuse negative sentinels and still projectiles. No native measurement has confirmed them; FLIGHT_FIELD_EVIDENCE section 5 now lists the shot and ship-size checks for a local run.
-   The G10 table marks W2, W3, W5 and F11 (radius 21 px since #120) as matching the original reading, and its tests now measure the derived Asp and Plasma Cannon. The legacy Interceptor's NEW `plasma_cannon.json` is unchanged. [G10_VALIDATION.md](docs/original-research/G10_VALIDATION.md).

## The radar uses the original colours and frame — November 9, 2026

-   The radar in the lower-right corner now uses Rogue Trader's own look. Your ship is drawn in the CFG `[Radar]` ColorSelf green (`0x00ff00`, `CFG/rogue.cfg` line 2278) and the practice targets in ColorEnemy red (`0xff4040`, line 2280). ColorFriendly yellow (`0xffff00`, line 2279) is loaded but nothing uses it yet, because there are no other ships. The values live in `data/ui/radar.json`, and `RadarLookTests` checks them against the pinned file.
-   The frame is the original `[Uiart]` RadarBorder art (`cruiart,newradar`, line 2751): the RADAR title plate, the title bar, the side and bottom edges and the pipe on the lower-right corner. The art is never committed. `scripts/original-assets/stage_ui_art.py` checks `CFG/rogue.cfg` and `BLO/cruiart.blo` against their pins and writes the atlas and `ui.json` to the git-ignored `client/OriginalContent/ui/`. `run-client.ps1` and `export-windows.ps1` run it, and `sync-reference-assets.ps1` now fetches `cruiart.blo`. Without the art, the radar keeps its plain NEW frame.
-   RECONSTRUCTED: how the eight pieces join into a frame (the native layout code is not available); pieces 4 and 7 are staged but not placed. Still NEW: the whole-map view, the station, outpost and mineral marks, and the colours read as 0xRRGGBB. RT-F064 and RT-F025 stay open: the original radar range, zoom, blip shapes, FontColor keys and line-of-sight rules are not applied.

## Client prediction knows the Shift boost and the walls — November 9, 2026

-   Holding Shift is now part of what the client sends (`InputFlags.Hyper`), and the server applies it, so the boost works over the network path and not only in the local game. The motion audit allows a boosting ship its boost top speed.
-   Client prediction runs the boost exactly as the server does: it engages only while thrusting with a tick's energy, pays 99 to 120 energy a second by hull, and pauses recharge. Snapshots now carry each ship's energy for this (wire version 2: 37 bytes per entity instead of 33; version 1 frames are refused). Energy spent by firing, mining or hits is still decided by the server alone and arrives in the next snapshot.
-   A predictor given the sector's tile map predicts wall bounces with the same code the server uses, so flying into a wall no longer snaps the ship back when the snapshot arrives. `ShipMotion` and `WorldSimulation` share one step for asteroids, walls, boost and terrain flight. Both use the terrain at the end of the tick for its energy rate.
-   Evidence: `tests/Unit/Prediction/BoostAndWallPredictionTests.cs` covers wire inputs, authoritative corrections, and matching prediction as ships cross the three dock and trade terrains. No original feature checkbox changes; 397/22/375 unchanged.

## Destroyed ships leave their original Wreckage — November 9, 2026

-   A destroyed ship now leaves the hull's own drop where it died, next to the cargo it spills: 1 Wreckage on every original hull. The value is original: `VEH/Rogue.veh` f[68] DropItemId = 2008 and f[69] DropQuantity = 1 on all twelve player hulls, and 2008 is `ITM/Rogue_mp.itm` row 87 Wreckage. `NWS/Rogue.nws` row 41 says the same ("leave a small piece of wreckage where you were").
-   When station services are online, the wreck drops after the server records the destruction and takes the 20% penalty. The hull wreck and spilled cargo share a destruction ID that prevents duplicate piles while the sector retains that drop. The hull leaves its own pile even when its hold is empty. The pile expires according to its terrain, after 720 s in open space.
-   The local testbed blocks the destroyed pilot and every profile on the same installation from collecting that hull pile. The sector saves the pilot and installation identifiers. The simulation also allows collection by an eligible pilot from a different origin. This NEW pickup rule keeps an alternate profile on the same installation from farming the 300-credit Wreckage for a main profile when the 20% penalty is lower. In the original, other pilots collected your wreck.
-   Each `data/ships/original_*.json` gains a derived `wreck` block (regenerated by `OriginalShipBuilder`). Still open for RT-F043: the newer NWS rows 338 and 340 ("more than 1 wreckage", part of the ammo; NPCs drop a large amount) are not backed by any field in the pinned data, and the spectator/team-change drop order is untouched.

## Station defense satellites — November 9, 2026

-   Each of the four stations is now guarded by three original GunSats (VEH 410, RT-F278), placed where `LIO/Rogue.lio` puts them (ColdHarbourDefSatA to YankeeDefStatC, RT-F351 to RT-F362). Each one belongs to the station's team.
-   A satellite fires the PirateStationCannon (ITM 1038, RT-F168) at a pilot of another team within 2,500 pixels, unless a wall is in the way. It fires every 0.25 s, reloads for 1.5 s after five shots, and aims where the pilot will be if they hold course. Its shots fly at 400 pixels a second for 5.5 s, so they fall short of a pilot more than 2,200 pixels away. A hit drains 250 shield energy, or does 5 Energy hull damage, less the hull's Energy armour, once the shield cannot take that. Satellites never fire at a pilot inside a safe zone. Your own team's satellites hold their fire, and your shots pass through them.
-   Your shots can destroy an enemy satellite (50 hull). It repairs 0.5 hull every 0.5 s while it still has at least 5 hull. Below 5 hull it is disabled: it neither fires nor repairs, and its spawner's next 10-minute attempt replaces it with a full-hull satellite (NEW, waiting on the owner's ruling; in the original emulator it would stay disabled for good). A destroyed satellite comes back on its spawner's next 10-minute attempt. Its wreckage drop, explosion and any reward are not in yet.
-   Sector saves keep satellite hull, partial repairs, clip and firing progress, spawner timers and cannon shots already in flight. While docked, paused or offline, repairs and timers advance and in-flight shots age in place. Saves from before the satellite feature start with fresh spawners. The client draws satellites with a NEW shape until the original sprite is staged.

## Meteor showers — November 8, 2026

-   The original map's meteor showers are in (RT-F061). Four hidden spawners in `LIO/Rogue.lio` (MeteorShowerA to D) attempt to place one Meteor Shower (VEH 402) each at sector start, then every 5 or 10 minutes depending on the spawner. They place showers in a 15,000-pixel square around the map centre when the pilot is more than 500 pixels from the centre and fewer than three showers are active. Each shower announces "Meteor Shower Detected!".
-   A shower fires a meteor (ITM 1007) every 0.35 s at the nearest pilot within 20,000 pixels, aimed where the pilot will be if they hold course. A meteor flies at 425 px/s for 20 s, drains 750 shield energy and, once the shield cannot take that, does 15 Kinetic hull damage (less with armour), so a few hits can destroy an Asp; the usual destruction penalty applies. Meteors stop on walls and asteroids, cannot hit a pilot in a safe zone, and never hit practice targets. Meteors in flight are saved with the sector, so a relaunch does not dodge them, and they keep ageing while you are away, so one cannot hit after its 20 s life.
-   NEW: a shower disappears after 5 seconds (VEH RemoveGlobalTimer 5 read as seconds; Steve's call pending). The meteor's hit radius uses the same provisional scale as the player's cannon. RandomizeAim is not applied. The client draws showers and meteors with NEW shapes until their original sprites are staged.
-   Meteor showers skip pilots in safe zones under the testbed's reconstructed RT-F065 rules. Shots already in flight still cross a Repair Dock without damaging a pilot there. A restored shower keeps the remainder of its firing interval.
-   Shower timers and standing showers are saved with the sector and keep running while docked, paused or closed, so a relaunch neither brings one early nor clears one. Older sector files load with fresh spawners.
-   Fixed (review R4-1, R4-2): an hour away now gives the same showers, timers and random stream whether it passes in one step or many; before, a long gap skipped the attempts in between. A shower that came and went while you were docked, paused or away no longer shows its alert when you return.

## Safe zones at the docks, Repair Docks and Trading Posts — November 8, 2026

-   RT-F065 (gameplay slice): the three terrains that `CFG/rogue.cfg` marks `Safety=1` are now safe zones: Repair Docks (`[Terrain9]`), the SpaceDock store zones around each team's station (`[Terrain10]`) and the refinery and Trading Post zones (`[Terrain15]`). A ship in a safe zone cannot be hit, since shots fly straight through it, and cannot fire. The HUD shows SAFE ZONE while you are in one. The emulator does not enforce `Safety` on its server (its bots only skip targets standing in one), so "no damage, no firing" is a RECONSTRUCTED reading of the key, not proven against the original client.
-   A shot that flies into a SpaceDock store zone or a refinery/trade zone disappears there (`DeleteLiveWeapons=1` on terrains 10 and 15). Shots still cross a Repair Dock (`DeleteLiveWeapons=0`), and they cannot damage a ship inside one.
-   Sitting in any of the three zones drains energy (`EnergyRate=-2000`, read in tenths per second like the hull's own 1,050 recharge). The drain is added to the hull's recharge, so a 105-per-second hull loses 95 a second and empties in about 18 s, never going below 0. The news line of 9/06/01 says "You now lose energy when you sit in a safe zone surrounding a refinery/trading post. Dont dawdle." The CFG applies the same drain at the SpaceDocks and Repair Docks. Adding the drain to the recharge, and the unit, are NEW readings. Because energy is the shield, a ship that waits in a dock leaves with an empty shield.
-   The rules travel in `data/sectors/rogue_map.json` (`terrainRules`, derived by `OriginalMapBuilder` from the CFG and still checked against the pinned originals). `WorldSimulation.DamagePlayer` stays a direct hook that ignores safe zones, so the station acceptance run can still damage a docked ship. Not done yet: the 60-second limit in Repair Docks and trade zones (`MaxTimeAllowed=60`, NWS 8/27/01 "sent to spec"), which needs a ruling on what "spec" means here.

## Armour protects against Kinetic, Explosive and Energy damage — November 8, 2026

-   The three original starting cannons now deal Energy hull damage. NWS row 133 names three hull damage types, and the pinned weapon records identify Mass Drivers as Kinetic and Moltor weapons as Explosive.
-   The nine armours at the station now protect the way their help text says, from their original values (ITM f[52..57], the emulator's utility-item armour pairs): each hit first loses the ignored points, then the armour stops a share of the rest. Ablative Shell stops nothing against Kinetic; Sillicate stops nothing against Energy. Armour still slows the ship, and the invented "+ hull points" bonus is gone. The station list shows each armour's protection.
-   Armour reduces hull damage when a hit exceeds what the shield can absorb. Shield drain is unchanged. The percent unit (read as tenths of a percent), Remove Armor at the Repair Dock, and the speed-block field order stay open. [Evidence](docs/development-log/2026-11-08-armour-damage-types.md).

## Ships fly slower inside docks and trade zones — November 4, 2026

-   Inside a Repair Dock, a SpaceDock or a Trading Post / refinery zone your ship now flies with the original values each hull has for that zone (VEH terrain blocks 9, 10 and 15): a top speed of 300 px/s, a slower turn (150°/s in docks, 195°/s in trade zones; the Hornet keeps its 248°/s in trade zones), and friction, so a coasting ship keeps only 24 % of its speed per second in a dock and 39 % in a trade zone. Holding thrust in a dock settles at about 117 px/s. The Shift boost does not work in these zones and costs no energy there. Open space is unchanged.
-   Upgrades raise dock flight by the same share as open-space flight. The values are the hull data read in the same units as open space; the emulator looks up the zone's block but never applies it, so this is a reconstruction (G10 F12, now MATCH).

## Selected hull sprite correction — November 4, 2026

-   The player renderer resolves the selected ship's canonical vehicle ID through the derived hull manifest instead of always drawing Asp. Picker selection, Hangar switching and profile restoration now use the corresponding atlas. Unmapped legacy hulls use the existing geometric fallback; practice targets retain their explicit provisional Hornet preview.
-   A bounded `--verify-hull-sprites` check drives all twelve picker selections, Hangar switching, reload/reopen and fallback cases using a disposable profile at world tick 0. [Evidence and acceptance limits](docs/development-log/2026-11-04-selected-hull-sprite.md). No original feature or milestone checkbox changes; registry 397/22/375 remains unchanged.

## The map shows its original asteroids, stations and walls — November 4, 2026

-   Steve's ask: the asteroids and stations no longer show as gray blocks. `LVL/Rogue.lvl` places 22,356 original sprites across the map (asteroid rocks, the four-part team stations and their docks, walls, gas clouds, safe-zone markings and the map border), drawn from nine pinned BLO archives (`O_Asteroids`, `O_SpaceStation`, `O_Neutral_Walls`, `O_Animated_Walls`, `O_GasClouds`, `O_Specialtiles`, `o_crmisc`, `o_mapborder`, `Resources`). The client now draws them where the level puts them, and the gray wall tiles and coloured zone tints are no longer drawn when the art is staged. The 4,373 blocked tiles (of 116,065) that no sprite covers, mostly spans between station pylons, keep the NEW wall colour so no collision is invisible. A partly staged or unimported art folder falls back to the NEW look with a warning.
-   Mineral drops show their original prize sprites from `ITM/Rogue_mp.itm` (Tellerium `ResourceA`, Krandazite `ResourceB`, Iron Ore `IronOre`), and the practice asteroids use the original rocks (RockA to RockI, picked by size).
-   The art is never committed. `scripts/original-assets/stage_level_art.py` reads the pinned reference checkout, checks every file's SHA-256, and writes the atlases and `level.json` to the git-ignored `client/OriginalContent/level/`. `scripts/run-client.ps1` runs it on its own when the reference checkout is there and the art is not staged yet; `scripts/sync-reference-assets.ps1` now also fetches the nine archives. Without the staged art the game draws its NEW look as before.
-   RECONSTRUCTED readings: an LVL entity is int16 X, int16 Y (top-left of the sprite in map pixels), an object index in the low 13 bits of the next uint16 and a starting frame in its top 3 bits, then an animation cycle in hundredths of a second (0 = still) and a start phase byte. Rocks sit exactly on their collision tiles and the station trusses join up with this reading. Native blending is still open (RT-F074), so gas clouds draw solid rather than translucent, and the cycle units are not confirmed.

## A zoomable sector map on M — November 4, 2026

-   Steve's ask: pressing M opens a full-screen map of the Rogue sector with the walls, the store, trade and repair zones, every team store, Trading Post, Repair Dock and the refinery, and your ship's position and heading, updated live as you fly. The map is NEW (like the radar, whether the original had one is unknown).
-   Zoom with the mouse wheel, + / - or PageUp / PageDown, from the whole map down to 12 screen pixels per tile. The view follows your ship; drag to look around, and double-click or press Home to follow the ship again. Site names show once you zoom in. M or Escape closes the map; M can be rebound on the pause menu like the other keys.
-   It is a display only. Flight keeps going under the map and the world never pauses for it, and it shows no more than the radar already shows (no other players).

## Each hull flies with its own original stats, weapon and Shift boost — November 4, 2026

-   The placeholders on the twelve original hulls are gone. Every hull now has its original radius (21 pixels, VEH f[35] PhysicalRadius), 1,700 energy that recharges at 105 a second (f[94] and f[95]), and no separate shield: as in the original (CFG EnergyShieldMode=2, NWS rows 39 to 41), the ship's energy is its shield, and the HUD's shield bar shows it.
-   Each race starts with its own cannon (VEH f[129]): Terran hulls the Plasma Cannon, Skithzar hulls the Bio Cannon and Grazi hulls the D-Cannon, derived from their ITM rows. A shot costs 60 energy and fires every 0.25 s. A hit drains 266 shield energy and does no hull damage while the shield can take it; a hit that finds less shield than that empties it and does 5 hull damage (NWS rows 131 to 133), so a recharging shield cannot keep a lone attacker off the hull. Projectile speed and lifetime keep their NEW values until G10 rows W2 and W3 decide the units.
-   Holding Shift while thrusting engages the hull's original boost (hyper thrust): more thrust and a higher top speed (Asp 350 px/s instead of 325, Excelsior 380 instead of 357.5), paid for in energy at 99 to 120 a second by hull. While the boost is engaged energy does not recharge (pending Steve's confirmation), and with too little energy the ship flies on its normal values. Speed and engine upgrades raise the boost by the same fractions. Client prediction does not know the boost yet.
-   Replay recordings move to format 3, which stores the boost; format 2 recordings still play.

## Teams, Trading Posts, Repair Docks and a hangar — November 4, 2026

-   Teams (Steve's rule): the first pilot to join goes to Cold Harbor. After that, each new pilot joins whichever of the four station teams (Cold Harbor, Northern Cross, Cassandra, Yankee Station) has the fewest pilots, so the teams take turns and stay even. A team stops at its CFG limit of 10 pilots. Each team spawns at its original initial-entry warp, on the nearest open store-zone tile when the warp box centre is a wall (Cassandra's is). The original did not force even teams (CFG [Arena] ForceEvenTeams=0), so the rule is NEW.
-   Services moved to their original places (Steve's call): goods and the Trading Outpost recipes now trade only at the two original Trading Posts, and repairs are sold only at the five original Repair Docks. Upgrades and hulls sell at each team's home store. The radar and the world mark every site in its service's colour, and docking opens only that site's pages.
-   A NEW Hangar page at every team's home store lets a docked pilot fly another owned ship. The ship left behind is parked there as it is, and the chosen ship keeps the hull it was parked with. The server refuses a change anywhere but a home store, and the client refuses it while a destruction is still being saved, so changing ships is never a way out of a fight or a free repair.

## The sector is the full-size original map — November 4, 2026

-   G10 F10: the game now flies the original Rogue map at its real size, 1999 × 1998 tiles of 16 pixels, instead of a practice sector drawn about 23 times smaller. Crossing it at the Asp's top speed takes 98 s, as the original reading predicts. World units are the original map's pixels, and every LIO position is moved by the map's 48-pixel offset as the community server does.
-   The walls come from `LVL/Rogue.lvl` through the G6 reader (`data/sectors/rogue_map.json`, derived and checked tile by tile against the pinned map). A ship bounces off a wall the way the community server's bot does: it keeps 72.7 % of its speed and reverses the part that crossed into the wall. Shots stop at walls, and nothing can leave the map.
-   The player spawns at Cold Harbor SpawnA, the warp the CFG's initial entry group gives the Cold Harbor team (assuming the solo pilot is on that team, NEW). The Trading Outpost screen now sits at the Cold Harbor SpaceDock, the original store zone. The refinery and every mineral spawn stand at their original places, so the refinery is about 9,000 pixels (half a minute) from the spawn. The practice targets and asteroids keep their layout and moved to a range east of Cold Harbor.
-   A drop now lasts as long as the terrain it lands on allows (CFG PrizeExpire): 12 minutes in open space and 2 minutes in a dock, refinery or trade zone. This covers mineral drops and a destroyed ship's spilled cargo. The pickup distance is the original 80 pixels, and drops never land on a wall.
-   A NEW radar in the bottom-right corner shows the whole map with you, the station, the refinery, targets and drops. Whether the original had a radar is still unknown.
-   Saves carry over: a sector saved before this change is moved onto the map once, so no pile is refilled or lost. A corrupt map save starts afresh and never rewinds to the old sector save, and the old save is retired once the map sector is saved. Each ship you own remembers which coordinates it was saved in (profile schema 7). A ship saved in the old practice sector keeps its hull and heading and starts at Cold Harbor the next time it is flown. Shots walk the tile grid exactly, so they cannot cut through a wall corner. Not done yet: flight changes inside docks and trade zones (F12), selling at the original Trading Posts and repairing at the Repair Docks instead of all at Cold Harbor, and the second refinery.

## C1 raw BLO directory/member reader — November 2, 2026

-   Queue C1: a pure C# reader preserves the original bytes and complete raw name fields of all 89 pinned BLO archives (87 v2 / two v1), with 1,262 ordinal member identities, payload copies and SHA-256 hashes. Canonical reads verify exact allowlisted path, length and hash; malformed spans and nonempty overlaps reject before member hashing. Latin-1 `Name` is a NEW diagnostic projection; original non-ASCII encoding is unproven.
-   Local verification passed: 21 new C1 xUnit cases; the full unit run passed 1,043, failed zero and skipped five unrelated key supplementals (1,048 total), with the canonical C1 fact executing all 89 archives / 1,262 members. Decoder 10/10, staging 4/4 and foundational integrity 46/46 passed. Independent exact-head PR review remains pending; the owner authorized publication and merge on November 3, 2026. [Contract](docs/original-research/C1_BLO_READER_CONTRACT.md), [dated evidence](docs/development-log/2026-11-02-c1-blo-reader.md). No extraction, decoding, native checks or gameplay acceptance; 397/22/375 unchanged.

## Owned ships, a ship picker and the cost of being destroyed — November 3, 2026

-   Steve's rules (November 3, 2026): a player owns several ships, at most one of each hull, saved on their account, and picks one when they get into the game (the picker opens when the client and map load). The picked ship enters with the hull it was saved with, so quitting or switching ships never repairs damage for free; the station's Full Repair restores a full hull for 500 credits (Steve, November 4, 2026). A new or just-bought ship starts at full hull. A destroyed ship respawns at the spawn with a full hull and keeps its weapons and everything bought, but the cargo in its hold (minerals and every other hold item) leaves the account when it reaches 0 hull and is dropped into space where it died, one pile per item, which anyone can pick up and which expires after 720 s like other drops (Steve, November 4, 2026). The player also loses 20% of the credits they hold, rounded down. Cargo picked up just before the destruction is saved first, so it drops too and cannot come back after the respawn. Full Repair now fills any hull, including the legacy Interceptor's 100 points.
-   Profile schema 6 adds `ownedShips`. A schema 5 save loads with its hull as its only owned ship, still active and in the same condition; nothing else changes. Before the first save at schema 6 the repository keeps a byte-for-byte copy of the old file as `<id>.profile.schema5.json`, which later saves never overwrite.
-   The server decides every change. Buying a hull (`BuyShip`, at a station, one of each) and the destruction penalty (`ShipDestroyed`) are idempotent transactions saved before they are acknowledged. A destruction is keyed by world and tick, so a retry, reload or relaunch never charges twice. Switching ships parks the old ship exactly as it was, so switching is never a free repair. A ship save at hull 0 is refused, so a wreck cannot be saved and reloaded to dodge the penalty. A reset while the destruction is unsaved is refused too.
-   The 12 original hulls are real ships now (Steve, November 3, 2026). `OriginalShipBuilder` derives `data/ships/original_*.json` and `data/ships/roster.json` from the pinned files: name, flight (G10's `OriginalShipPhysics`), hold cap (VEH f[48] StopWeight), hull points (VEH f[6], raw 50). New pilots start in the Asp (RPG row 1). Older saves keep their Interceptor, which stays on the roster and counts as a Terran hull.
-   The Trading Outpost gets a Ship Hulls page that sells the 12 type-16 exchanges (ITM rows 181–192) at their original 15,000 credits. As in the original, a hull can only be bought by a pilot who already owns one of the same-race hulls that ITM f[5] names (`ShipRequirementNotMet` otherwise).
-   Placeholders, listed in each ship file's `newValues`: radius 14 (VEH f[35]=21 is only a candidate), shield 50, energy 100 and 20/s (raw f[94..96] 1700/1050/1700, units undecoded). Every hull fires the Plasma Cannon for now; the Grazi start with the D-Cannon and the Skithzar with the Bio Cannon in the originals. Hull sprites are not per-hull yet.
-   The client reads the flyable hulls from the roster, shows the picker at launch, and gives each ship its own hold cap.

## The ship flies like the original Asp — November 3, 2026

-   Steve asked to implement the original models after the G10 check. The ship now uses the Asp's own flight values from `VEH/Rogue.veh`, read the way the InfantryOnline emulator reads them: top speed 325 px/s (was 360), acceleration 168.7 px/s² forward and backward (was 120), so full speed comes in 1.9 s instead of 3.0 s, a turn rate of 207°/s (was 189°/s), and a bounce that keeps 72.7 % of the speed (was 25 %). The Plasma Cannon fires every 250 ms (was 200 ms), from its original fireDelay of 25. Ships still coast without drag in open space, as in the original. A test fails if the ship or weapon file drifts from the original values.
-   `OriginalShipPhysics.From(hull)` and `OriginalShipPhysics.All(hulls)` give each of the twelve original hulls its own flight values (for example the Hornet turns at 248°/s and the Excelsior tops out at 357.5 px/s), ready for the owned-ships roster.
-   Not changed yet: the practice sector is still drawn at 1/23 of the original map size, so it takes about 4 s to cross instead of about 98 s. Fixing that needs the original spawn point, the map walls and a radar. Strafe and hyper wait on how the original keys worked, and projectile speed, range, damage and energy keep their NEW values until their units are known. Old saves load unchanged (position, heading, hull and upgrades are kept; upgrades still add their percentage on top).
-   Engine upgrades now raise reverse thrust by the same share as forward thrust. Before, only forward thrust went up, which broke the rule that reverse equals forward.

## Flight and weapon check against the originals — November 3, 2026

-   Queue G10, first slice: a [validation table](docs/original-research/G10_VALIDATION.md) compares the prototype's flight, weapon, controls and HUD with the original files read the way the InfantryOnline emulator reads them. The prototype numbers are measured by running the simulation, and a test fails if either side changes. Two rows match the original reading (reverse thrust equals forward thrust, and ships coast without drag in open space). The rest differ or are missing: the Asp's top speed reads as 325 px/s against the prototype's 360, it reaches it in 1.9 s against 3.0 s, it turns at 207°/s against 189°/s, it bounces keeping 73 % of its speed against 25 %, and the Plasma Cannon fires every 250 ms against 200 ms. The biggest gap is scale: the practice sector shrinks the original map about 23 times, so it takes 4 s to cross instead of about 98 s. Strafe, hyper, dock terrains and the original HUD are not in the prototype yet. Nothing in the game changes; the table lists questions only the original game can answer. Counts unchanged.

## A sector reset keeps hull damage — November 3, 2026

-   Steve's rule (November 3, 2026): resetting the sector puts your ship back at the spawn with the hull it had, so a reset is no longer a free repair. A destroyed ship still comes back with a full hull (NEW/provisional, unchanged). Repairs stay at the station.

## Original map reader: walls, terrain zones and map objects — November 3, 2026

-   Queue G6 (merged in [PR 111](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/111)): the original-data module can now read the original Rogue Trader map file (`LVL/Rogue.lvl`, 1999 × 1998 tiles of 16 pixels) and its object list (`LIO/Rogue.lio`). `OriginalLevel` keeps every byte of the map (header, the 222 art references, the three tile layers and 22,356 placed-object records), `OriginalCollisionGrid` answers per tile whether it is a wall (116,065 wall tiles), its vision value and its terrain zone (open space 0, repair dock 9, space dock 10, refinery/trade zone 15), and `OriginalLio` reads all 81 map objects (warp fields, spawns, sounds, texts, planets) with their position and size. Every refinery, trading post and repair dock spawn point lands inside its matching terrain zone, which cross-checks the two files. A broken or unknown file version is refused with a clear reason. This entry records the data-reader milestone. The later full-size sector and placed-art entries describe Godot's use of the map. Native terrain and coordinate behavior remain open. [OriginalData entry](shared/RogueTrader.OriginalData/plan.d/g6.md). Counts unchanged.

## The mineral field follows the original server's rules — November 3, 2026

-   Steve asked for the mineral field to follow the InfantryOnline emulator's reading of the Rogue.lio hide rows (from the Zone-Assets comparison, now in this change). This replaces the "about five full holds" cap from earlier in the same change. Each drop is 1 unit (f[21]). A spawn drops a clump of 15 (Krandazite 10) in a small box around a random point in its area, and an area refills only once it is empty (f[18]=1). The whole sector holds at most 100 Tellerium, 100 Iron Ore and 50 Krandazite (f[19]). f[14] is now read as the fewest players the spawn needs (0, 40, 60 or 80), not a clear radius, so in single player only Tellerium A-C, Krandazite A and Iron Ore A-C run. Drops vanish 720 s after landing ([Terrain0] PrizeExpire). Failed tries wait 300 s and the next try after a success comes 300 s later (f[11]/f[12] read as tenths of a second). Tellerium SpawnG, skipped before, is now included.
-   A fresh sector starts with one clump per active spawn, about 45 Tellerium, 10 Krandazite and 45 Iron Ore, not every spawn full.
-   Drop expiry is saved with the sector and keeps running while docked, paused or closed, like the spawn timers. A sector saved before this change gives its piles a full 720 s from the next launch, so a field stocked under the old limits drains back down.
-   NEW: there is no terrain map yet, so the open-space expiry applies everywhere; a drop that would land in an asteroid uses up a try; the player count is 1 until a dedicated server supplies it.

## Zone-Assets Rogue Trader comparison — November 2, 2026

-   Research note [ZONE_ASSETS_COMPARISON.md](docs/original-research/ZONE_ASSETS_COMPARISON.md). The Rogue Trader files in InfantryOnline/Zone-Assets (`401633b`) are the same revision as our canonical pin: CFG, ITM, VEH, RPG, LIO and NWS differ only in line endings, and `Rogue.lvl`, `cruiart.blo` and `UtilityEffects.blo` have the same SHA-256. Ammo still has no weight in any copy, and mineral weights are unchanged.
-   Decoding the map settles G8 item 6: the Rogue LVL uses only terrains 0, 9, 10 and 15, which sit on the LIO repair docks, space docks, refineries and trading posts. The orphan `roguetrader.lvl` is an older version-5 build of the same map with the same walls.
-   The InfantryOnline emulator's LIO hide names read the mineral rows differently from our builder: 1-unit drops (f[21]) placed in clumps of 15 or 10, an area refilling only when empty, map-wide caps of 100 Tellerium, 100 Iron Ore and 50 Krandazite, five spawns gated on 40–80 players, and dropped items expiring after 720 s in open space. Steve adopted this reading on November 3 (entry above).

## Weapon and ammo value audit — November 2, 2026

-   Queue G5 remainder (merged in [PR 106](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/106)): a [value audit](docs/original-research/G5_WEAPON_VALUE_AUDIT.md) of the original weapon, ammo and child-chain records, with the exact row, field and raw value for each open question. The MIRV/Wake Caster "offset" turns out to be one of six child-entry fields (sideways and forward offsets, height, heading change and a link mode, per the upstream parser's names); all six are now kept. Seven more raw projectile fields are exposed (ammo per shot, ammo capacity, bounce count, proximity radius, inactive time, damage mode, point-blank). The meanings of inheritedSpeed -550 and aliveTime -65, all units, trigger/expiry behavior and collision shape remain open, and the pinned ammo weights (all 0) disagree with the 2003 news notes. No firing behavior. [OriginalData entry](shared/RogueTrader.OriginalData/plan.d/g5.md). Counts unchanged.

## The world keeps its state: no more credit farms from relaunch or reset — November 2, 2026

-   Owner rule (Steve, November 2, 2026): the game will be multiplayer, so the world keeps its state for as long as the server runs. Relaunching the client, logging out or resetting the sector no longer gives back the targets, the cargo piles (about 2,700 credits of wreckage) or the mineral field. A collected pile stays gone, a destroyed target group comes back only 1 minute (real time) after the last target fell, and mineral spawns carry on with their own timers and random state instead of restocking.
-   In the local build the client hosts the world, so the save folder stands in for the running server. The sector (`WorldSimulation.CaptureSector`/`RestoreSector`) is written to `world/<sector>.sector.json` next to the profile, under the same single-owner lock, with an atomic write, one backup generation and quarantine for unreadable files (`SectorStateStore`). It is saved before any pickup or kill reward is granted to the profile, and rewards still owed are kept in that file, so a crash between the two saves can neither refill the sector nor lose the reward. Sector reset now only puts your ship back at the spawn.
-   Mineral respawns keep running in real time while you are docked, paused or in the inspector, and while the game is closed (Steve, November 2, 2026). The piles that fall due appear exactly as they would have in flight, and each spawn still stops at its pile limit.
-   Sector saves are coalesced to at most one every half second (each one flushes about 90 KB, median ~5 ms in the cloud container), and a reward is granted once the save covering it is done.
-   Players keep their items: wallet, hold, upgrades and ship were already saved in the profile; now cargo and kill rewards that were not saved yet also survive a quit or crash and are granted once on the next launch.
-   NEW and still open: a player who edits or deletes files in their own save folder, or moves the system clock forward, can still cheat the local build. That ends when a dedicated server owns this state.

## Old saves over the new hold cap can refine again — November 2, 2026

-   A save made under the old 4,000,000 hold cap can carry more than the Asp's new 2,500,000, and until now it could not refine at all: refining adds the refined good, so the cargo check ran and refused the whole hold. A change to the hold is now allowed when the result is within the cap or no heavier than the hold already is (`CargoCatalog.AllowsChange`, used by `CatalogCargoPolicy`). Every original refinery recipe makes the hold lighter (Tellerium 50,000 to 25,000, Krandazite 100,000 to 50,000, Iron Ore 100,000 to Alloy 75,000), so an over-cap save can refine straight away; it still cannot pick up or buy anything until it is back under the cap. No profile is rewritten and the schema is unchanged. The no-heavier rule is NEW.
-   TASK_QUEUE.md: M7, C9 and C10 move from the active rows to the merged history.

## Smaller mineral piles, per-ship hold weight and reproducible smoke runs — November 2, 2026

-   Mineral piles now hold 1 unit each, and each spawn area keeps up to 100 piles (50 for Krandazite). The LIO fields are read the other way round from before: f[18]=1 is the pile size and f[19] the most piles at a time. A fresh sector starts each spawn full, as Steve asked. Before this, a single 100-unit Tellerium pile weighed more than a whole hold.
-   The hold's weight cap belongs to the ship now (`ShipDefinition.Cargo.Capacity`), not the station. The starter ship takes the original Asp's VEH f[48] StopWeight of 2,500,000, which is 50 Tellerium at its original ITM weight, replacing the made-up 4,000,000. Reading StopWeight as a hard cap is NEW; the half-capacity performance penalty stays open in RT-F030.
-   The derived station and mineral JSON are now written with LF line endings on every OS, so their pinned-data oracle tests pass under `scripts/verify.ps1` on Windows (the inherited CRLF mismatch from review R3-2).
-   Fixes a flaky station smoke test. Mineral placement was seeded from `string.GetHashCode` of a random world id, which .NET randomizes per process, so a Tellerium pile sometimes landed on the launch lane and filled the hold before the wreckage step. Placement now takes its salt from the world id's GUID bytes (`MineralFieldCatalog.ForWorld`), so a logged world id replays its field. Smoke runs number their worlds, so every acceptance run lays the field out the same way. Normal play still gets a new random field for every world.

## Recoverable sector transfers — November 2, 2026

-   Queue C10: a server-side model for moving a player's ship from one sector to another that survives crashes and retries. One journal entry per player says which sector owns the ship; a transfer freezes the ship in the source, reserves a checked spawn point in the destination, and only then flips ownership in a single write. After a crash, anything before that write is undone and anything after it is finished, and repeating a request never moves the ship twice. Tests crash it at every step, restart it, run two servers at once and soak it with random faults, and the ship is never lost or active in two sectors. Not wired into the game yet (there is one sector), and no original sector or gate rule is encoded; all of it is NEW. [Persistence entry](server/RogueTrader.Persistence/plan.d/c10.md). Counts unchanged.

## Controlled-ship prediction groundwork — November 1–2, 2026

-   Queue C7 is LOCAL ACCEPTANCE VERIFIED / UNPUBLISHED: pure motion prediction, bounded intent, authoritative correction/replay and finite-motion guards. Three added wire-codec/C6 schedules cover ongoing issue during delayed useful snapshots, loss, reorder, blackout and queue pressure. The completion unit run passed 1,063 cases, zero failed, five key skips (1,068 total), including all three new two-way wire-codec/C6 schedule cases (`artifacts/test-results/c7-completion-unit.trx`). Production code is unchanged from `c5f6ea2`. The earlier full wrapper passed 1,060 unit cases with five skips, six integration cases and Godot import/smoke (three input, 11 station, six flight checks); it was not rerun for the test/documentation-only completion change. Independent acceptance verdict: [completion audit](docs/development-log/2026-11-02-c7-completion-audit.md). Publication PR/sprint/merge gates remain open. [Evidence](docs/development-log/2026-11-01-c7-prediction.md). No transport, renderer integration, original feature or master M3 acceptance; counts unchanged.

## Bounty and reputation rules — November 2, 2026

-   Queue C9: a NEW data-driven rule file (`data/conduct/rules.json`) turns named conduct events into bounty and per-category reputation changes, and the transaction core records them once per transaction id, with clamping and no decay. Profile schema 5 saves bounty and standing; older saves open with no bounty and neutral standing. Nothing in the game raises these events yet. [Persistence entry](server/RogueTrader.Persistence/plan.d/c9.md), [data](data/conduct/IMPLEMENTATION_PLAN.md). RT-F051 stays open; counts unchanged.

## Server input validation — November 2, 2026

-   Queue C8: the headless server session now refuses thrust or turn outside [-1, 1], inputs that acknowledge a snapshot the server has not produced, and submissions beyond a per-sender allowance (four per tick, bursts up to 120), all before anything is queued. A motion audit flags any tick in which the ship moves faster than its maximum speed and any move between ticks that bypassed the session. Findings are reported, not enforced. Every threshold is NEW pending approval. [Server entry](server/RogueTrader.Server/plan.d/c8.md). Counts unchanged.

## Ignore rules for build and local files — November 2, 2026

-   `.gitignore` now also covers test results and coverage (`TestResults/`, `*.trx`, coverage files), BenchmarkDotNet output, NuGet packages, Godot `.mono/`, `.import/`, crash dumps and `export_credentials.cfg`, VS Code/Rider files, more OS junk, logs and temp files. Godot `*.import`/`*.uid` files, `project.godot` and `export_presets.cfg` stay committed. No tracked file is newly ignored.

## Headless server session and tick benchmark — November 2, 2026

-   Queue C6: a new `RogueTrader.Server` library runs the simulation headless in fixed 60 Hz ticks and takes client input only as queued intent for a named tick. Competing inputs for one tick resolve by highest sequence whatever the arrival order; late, stale, duplicate, too-far-ahead, over-capacity and malformed inputs are refused without changing anything. No sockets, snapshots or multiple clients yet; all queue rules are NEW. [Server entry](server/RogueTrader.Server/plan.d/c6.md).
-   Queue C4: `tests/LoadTests` is a Stopwatch tick benchmark that reports the tick-time distribution with host, runtime, data hashes and revision, for the bare simulation and for the C6 session path. It reports only and asserts no threshold. [Load test entry](tests/LoadTests/plan.d/c4.md), [run](docs/development-log/2026-11-02-c4-c6.md). Counts unchanged.

## Target respawn timer runs while docked or paused — November 1, 2026

-   The one-minute target respawn countdown now keeps running while the player is docked, paused or in the inspector (`WorldSimulation.ElapseWithoutTicking`), as Steve asked. Nothing else in the world moves while it is not ticking.

## Mining, refining and pickup rewards — November 1, 2026

-   Queue M7 mining slice: the practice sector now holds the original mineral spawns (11 of the 12 `LIO/Rogue.lio` type 5 mineral rows: Tellerium, Krandazite, Iron Ore), which respawn on their own delays. Every pickup, mineral or not, is saved once through the idempotent GrantReward core with a stable per-sector-instance id, so a failed save or a reload no longer loses or duplicates cargo. A refinery (VEH id 400 recipes, LIO row 13 position) turns ore into refined goods the Trading Outpost buys; profile schema 4 adds the `Refine` kind. Every reading of the undecoded LIO fields, the map scale, one-for-one free refining and placement is NEW and listed in [data/minerals](data/minerals/IMPLEMENTATION_PLAN.md) and [data/stations](data/stations/IMPLEMENTATION_PLAN.md). RT-F042/F044 and master M2 boxes stay open; counts unchanged.

## Practice target respawn — November 1, 2026

-   Once all three practice targets are destroyed, the group respawns after one minute (`targetRespawnSeconds` in the sector file, NEW) and each new wave pays its kill rewards once. A sector reset no longer brings destroyed targets back or re-arms their rewards; relaunching still starts a fresh group. The HUD counts down to the next group. [Client entry](client/UI/plan.d/m9.md), [reward data](data/rewards/IMPLEMENTATION_PLAN.md). Counts unchanged.

## First playable progression loop — November 1, 2026

-   Queues M7 (kill-reward slice) and M9: destroying a practice target pays the raw rogue.cfg `[Cash] KillReward` of 75 credits once, through the idempotent transaction core with a stable per-sector-instance transaction id, and the HUD shows it. Paying it flat per kill, the practice targets and their respawn on reset/relaunch are NEW and listed in [data/rewards](data/rewards/IMPLEMENTATION_PLAN.md). A new [integration suite](tests/Integration/IMPLEMENTATION_PLAN.md) plays the loop (kill, pickup, trade, upgrade, repair), exits and relaunches from the save folder, and checks exact progression, duplicate kills, lost acknowledgements, refused saves, interrupted and corrupt saves. Reloading the profile now reports cargo it discarded because it was never saved (M8 review follow-up). [Client entry](client/UI/plan.d/m9.md). Engineering persistence acceptance only; RT-F051/F068 and master M2 boxes stay open; counts unchanged.

## HUD, Trading Outpost and save/load — November 1, 2026

-   Queue M8: the Godot client opens a local saved profile through the transaction core and shows credits, cargo and upgrades on the HUD. Key F docks at a Trading Outpost derived from the pinned originals (four trade recipes, three repair rows, 35 upgrade and armor rows at original prices), with NEW placement, wallet, capacity, repair prices and upgrade effects listed in the file. Profile schema 3 saves hull, position and heading. Repairs at full hull are refused without charge, and collected cargo survives a failed save. [Client entry](client/UI/plan.d/m8.md), [station data](data/stations/IMPLEMENTATION_PLAN.md), [persistence entry](server/RogueTrader.Persistence/plan.d/m8.md). No native UI parity; RT-F025/F026/F041/F045/F047/F048/F049/F068 and master M2 boxes stay open; counts unchanged.

## Repairs and upgrade pricing — October 27, 2026

-   Queue M5: add `RepairAsync` (priced, station-gated, idempotent wallet debit with `RepairId` recorded; profile schema 2 with a built-in 1-to-2 migration so older saves load and older builds refuse the newer file) and price the original upgrade categories (35 ITM rows) at their raw buy field in `StationPriceTable`. Repair prices are never derived from original data (raw buy 0, amount/unit undecoded). The original data names five upgrade groups, not six. [Persistence entry](server/RogueTrader.Persistence/plan.d/m5.md). RT-F047/F048/F049 and master M2 boxes stay open; counts unchanged.

## G9 initialized reset input observation — October 19, 2026

-   Add one actual selected standalone StartGame.vehicleReset snapshot after accepted catalog/provenance and before arena creation, source-backed expected false, and the same JSON evidence on success/controlled rejection. [Contract/evidence and limits](docs/development-log/2026-10-19-g9-reset-input-observation.md); [live branch log](docs/development-log/cloud/claim-g9-dependency-checkpoint.md). No session/native reset eligibility or original completion.

## G9 conditional reset lifecycle source — October 19, 2026

-   Record guarded gameStart/gameReset → resetVehicles → selected destroy body and contrast its direct calls with kill(Player,int). [Evidence and limits](docs/development-log/2026-10-19-g9-reset-lifecycle-source.md). Markdown only; no runtime/native, universal no-drop or original completion claim. Live workflow status: [PR85](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/85) and its [branch log](docs/development-log/cloud/claim-g9-dependency-checkpoint.md).

## G9 selected-catalog probe strengthening — October 18, 2026

-   Implement complete raw/actual-ID and object-lookup diagnostics in existing ArenaProbe, with selected input/digest/loaded-assembly provenance and literal missing66 check. [Readiness/evidence](docs/development-log/2026-10-18-g9-catalog-membership.md): first-author and cleared round1-rework wrapper/helper runs exit0, Accepted=true,200 exact IDs with consistent object lookups and expected missing66 Warning. No original feature/count or production rule change.

## G9 Uiart/logo documentation precision — October 18, 2026

-   Preserve known exact-name absence while removing unsupported visual/intent/shipping/fallback claims; record bounded pinned Uiart string/archive access and consolidate stable G9 summaries around its ledger. [Evidence and limits](docs/development-log/2026-10-18-g9-uiart-source.md). Markdown only; no accepted checks rerun, original changes or feature/count completion.

## G9 Portal source roles — October 18, 2026

-   Distinguish this pinned loader's Portal iconGraphic pair from its None/None prefire/warp slots and the selected archive-container loading path. [Raw/normalized roles, source evidence and limits](docs/development-log/2026-10-18-g9-portal-source.md). Markdown only; no missing-warp-effect/replacement/native-role acceptance, runtime rerun or feature/count change.

## G9 BallGraphic source applicability — October 18, 2026

-   Document the pinned C# string/archive-access boundary and nearby sprite-reader/version contexts without treating a seven-token shape as CFG grammar evidence. [Source table and limits](docs/development-log/2026-10-18-g9-ballgraphic-source.md). Markdown only; no parser/runtime rerun, original value change or acceptance/count change. G9/RT-F069/RT-F379 remain open.

## G9 bounded maker/death diagnostic — October 18, 2026

-   Trace pinned VehicleMaker83/84/85 → Computer425/426/427 sources and add nine actual-handler diagnostics to existing RuntimeChecks. Isolated packet/action/factory/death/veto controls pass within70 checks, retaining canonical bytes/values and Nanobot2023; no native client, poll or physics ticks. [Evidence and limitations](docs/development-log/2026-10-18-g9-creation-source.md). G9/RT-F069/RT-F386 remain open; no production rule or original completion claim.

## G9 dependency documentation checkpoint — October 18, 2026

-   Reproduce the existing 89-archive / 1,262-member / 609-candidate inventory in memory, retaining eight raw residuals, and reconcile current supplemental byte access with historical package/startup evidence. Record conditional Computer explosion/death source paths and remaining offline/native work in the [G9 ledger](scripts/original-assets/plan.d/g9.md). No executable behavior, canonical content, registry count or acceptance checkbox changes; G9 and RT-F069 remain in progress/open.

## Generic mining extraction — October 18, 2026

-   Queue M3: optional external deposit/equipment definitions, deterministic surface-range extraction, finite asteroid depletion and collectible-to-cargo capacity handling. All extraction tuning and rules are NEW/provisional. Existing clients omit mining definitions and keep their current behavior.
-   Replay format v2 records Mine input and hashes deposits, cooldown, generated-pile sequence and pile geometry; v1 is explicitly rejected. [Local evidence and remaining fidelity limits](docs/development-log/2026-10-18-m3-mining.md). RT-F042 and original Milestone 2 acceptance remain unchecked; registry counts unchanged.

## Documentation and task organization — October 17, 2026

-   Reconcile active source/module, merge-state, compatibility-check and parity-limit descriptions against `d14df02`; distinguish dated runs from current source and full original acceptance. Correct the BallGraphic archive/member interpretation and one vehicle-loader XML field-count comment using preserved source evidence. No executable behavior or canonical content changes.
-   Move superseded root reports/handoffs to `docs/archive/2026-10/`, add a documentation index and give each active queue item a separate source-referenced brief plus a reusable template. Keep original feature/milestone acceptance flags and full scope unchanged.
-   Record audit coverage, local-reference/tracker checks and independent review under `docs/audits/`; no builds, native desktop runs or gameplay simulations for this documentation work.

## Trading station buy/sell - October 16, 2026

-   Add `server/RogueTrader.Trading` (queue item M4): a dock-radius proximity predicate in world units, a `StationPriceTable` price source (explicit tables or a provisional binding of the original ITM buy/sell fields with sentinels kept raw), `CatalogCargoPolicy` (the production `ICargoPolicy` over the simulation `CargoCatalog`) and `TradingService`, which passes the server-side docking verdict to the Persistence transaction core. Selling credits and removes atomically, buying checks wallet and cargo capacity, and replays stay idempotent. A new small project was unavoidable because Persistence and Simulation do not reference each other.
-   28 new unit tests (553 total, 5 pre-existing skips) cover success, insufficient funds, cargo full, out of range, replay, atomicity under injected faults and conservation. Every dock radius, capacity and price is NEW/provisional; the raw ITM sell value -1 is treated as not traded only in this provisional rule. RT-F044, RT-F045 and RT-F049 stay open (original station inventories, units and proximity are unresolved); nothing is wired into the client.

## Generic cargo capacity and collectible pickup - October 16, 2026

-   Add `CargoCatalog`/`CargoHold` to `server/RogueTrader.Simulation`: data-driven (JSON or code) hard weight capacity and per-item unit weights; pickup adds as many units as fit, refuses the rest, never creates or destroys units. `WorldSimulation` collects `CollectibleState` piles along the swept ship path each fixed tick, in catalog order, leaving any remainder in space; an optional initial inventory seeds the hold from a persisted profile.
-   19 new unit tests (525 total) cover capacity edges, partial/refused pickup, per-tick conservation, seeded random invariants, replay and 30 Hz determinism, JSON validation, `ICargoPolicy` equivalence and the seven original Resources masses. All capacities, quantities and radii are NEW/provisional. RT-F030 and RT-F042 stay open: the native threshold/overload formula, pickup range and LIO spawn semantics are unresolved, and nothing is wired into the client or transaction processor yet.

## Original hull raw-data loader - October 15, 2026

-   Add `shared/RogueTrader.OriginalData`: raw CSV record reader (every field by index, source file, 1-based row, version token), SHA-256/length guard for RPG/Rogue.rpg, VEH/Rogue.veh and ITM/Rogue_mp.itm, and a loader that links the twelve RPG hull rows to VEH Car rows by vehicle id. Typed accessors return raw unscaled values with their field index; negative values are flagged, never replaced; all sixteen terrain speed blocks stay available.
-   40 new unit tests (81 total) assert the RT-F001-RT-F012 catalog values; assets are located from the environment, repository or git and tests are reported as skipped if absent. Originals unchanged. No hull checkbox ticked: native selection, loadout and movement remain unverified.

## Persistence and transaction core — October 15, 2026

-   Add `server/RogueTrader.Persistence`: immutable player profile, in-memory and isolated file repositories (atomic temp-and-replace write, previous-generation backup, SHA-256 checksum envelope, quarantine instead of deletion, versioned schema with migration hook, single-owner lock) and an idempotent, per-profile serialized, revision-checked transaction processor (buy, sell, buy upgrade, grant reward) with typed rejection reasons.
-   129 new unit tests cover the master 20.2 economy bullets, concurrent double-spend, crash recovery and corruption handling (210/210 total with the hull loader). Review fixes: a save file holding another (or case-variant) profile id is refused instead of served, Windows device names are invalid profile ids, ids with unpaired surrogates are rejected instead of being altered on save, reward items are snapshotted, and the in-memory repository is thread-safe across profiles. The layer is data-agnostic and not wired into gameplay; no original-parity feature or master M2 box is checked.

## Native runtime safeguards — October 14, 2026

-   Fix derived emulator sales: validate owned quantity and widened cash arithmetic, recheck script mutations, remove inventory before crediting and sync the committed balance.
-   Fix null-script capacity crashes while retaining existing sport queue exceptions.
-   Correct bounded-host radar configuration; reject invalid divisors and logged runtime exceptions. Share fresh configuration generation and compile before execution to prevent stale verification.
-   Verify 35 actual-handler checks against 16 reproduced baseline failures, plus invalid-config rejection and a 10-second full-asset host with zero exceptions. Canonical/upstream files remain unchanged.
-   Catalog purchase overflow/fulfillment/cash-ordering separately as open RT-F396. Native entry, store eligibility, durable progression and full original gameplay remain unverified.

## RT-F397 isolated issue branch — October 14, 2026

-   Prepare a derived-only correction for full int length accounting in both outgoing byte-array writers, preserving serialized bytes and received-packet parsing. Add canonical cache/packet checks and60 whole/indexed boundary/queue fixtures. Root baseline exposed29 canonical length discrepancies,24 synthetic length defects and16 incorrect queue choices; fixed passes all46 canonical packets/60 fixtures with unchanged wire bytes and originals; native receiver delivery is unverified.

## Original package and native-route verification — October 13, 2026

-   Produce standalone OriginalContent Windows package;source/export nativeUI frame/navigation/remap regression andthree renderedpages pass atworldtick0 withoutSDK/runtime discovery.
-   Inventoryall89 archives/1,262members and609candidates;retainmissing/unknownreferences withoutsubstitution. Crosscheck12hulls,200items,30vehicles,81LIO,19,198originalpropertyvalues and222maprefs;preserve fullLVL graphicaltrailer.
-   Initialize actualoriginal genericarena:25computers,100materialdrops,51teams,42hides withzero gameplayticks/clientinputs.
-   FixderivedVehicleMaker originalfield18 omission:exactly8 bountyvalues corrected,allotherexports unchanged;originals intact.
-   RecoverauthenticsharedSoccerBLO andverifyfullasset boundedloopbackhost/controlled120sexit. Compileofflinelegacy patch-endpoint guard;nativehandshake acceptance remainsopen.
-   Prepare/run user-approved isolatednativecopy;welcomeobserved,Start/entrynotverified. Desktopautomation stoppedwhileuserplaying;onlyownedprocesses/testkeys cleanedup.394featurechecks/subplans reconciled.

## Original fidelity checkpoint — October 13, 2026

-   Add verified original BLO/CFS importer/stager:11 archives,231 objects,36,516 frames;14 focused pixel/format/hash checks passed.
-   Add source-client inspector:all12 original hulls/direction/state frames, sprite members and exact map overview;3 rendered pages verify tick0/resources and Debug build has zero warnings/errors.
-   Build/run actual pinned InfantryOnline parser and bounded offline loopback/ping host; original help dependencies recovered with provenance, owned processes/sockets cleaned up.
-   Fix compatibility runner unhandled diagnostic IOException/by-ref JSON serialization; retain separate upstream shutdown race/native-client parity as open.
-   Catalog372 stable original features and six per-record domain plans; reconcile folder docs with two additional agents and save continuation checkpoint at user's usage-window boundary.
-   Updated standalone export, native appearance/gameplay/economy and full dependency closure remain unfinished.

## 0.1.0 — First Contact — October 12, 2026

-   Establish Godot/.NET solution, portable pinned toolchain, local Git, modular folders, conventions, scripts and automated Windows workflow.
-   Implement 60 Hz momentum flight and projectile combat in a Godot-independent C# simulation, driven by validated external JSON.
-   Add playable Godot client with camera, telemetry HUD, asteroids/targets, geometric placeholder graphics, remappable controls and pause/reset.
-   Add automated movement, combat and data validation tests plus source/export runtime acceptance harnesses and rendered QA captures.
-   Document original Rogue Trader evidence, InfantryOnline archive/parser/asset candidates, supplied gameplay reference and historical-vs-provisional differences.
-   Reconcile master scope with the requested original gameplay and assets for Rogue Trader; add folder subplans and a central progress index.
-   Install the requested Watch skill separately from the game project.

Windows prototype acceptance passed: 41 unit tests, native-input/world smoke in source and export, and rendered standalone launch without SDK/runtime discovery. Original asset/content fidelity, Rogue Trader economy/progression and multiplayer remain subsequent work.

Canonical fowlmouth original assets are now acquired as an unchanged reference foundation with 46 hash/byte-length checks. Original reproduction and InfantryOnline engine compatibility remain separate open gates.

-   Add unchanged original-content indexing and canonical hull/resource catalog; validate3,086 raw records and preserve source hashes.
-   Evaluate InfantryOnline/native-client compatibility and record a concrete original-content engine spike before committing to the production engine.

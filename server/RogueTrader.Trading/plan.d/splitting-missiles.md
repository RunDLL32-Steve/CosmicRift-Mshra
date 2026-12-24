-   Splitting missiles: the MIRV Missile Launcher and the BioMissile Storm Launcher (branch `ag-08-mirv`, December 24, 2026; review pending, no parity box ticked). Fields are 0-based; times are 10 ms units.

    -   **ORIGINAL (`ITM/Rogue_mp.itm`), the launchers:**
        -   Row 6, id 1047, MIRV Missile Launcher: price f[8]=14000, resale f[15]=5000, hulls f[5]=`16|15` (Ravager and Excelsior), ammunition f[31]=2002, burst f[142]=3008.
        -   Row 126, id 1063, BioMissile Storm Launcher: price f[8]=15000, resale f[15]=5500, hulls f[5]=`1|3` (Skithist and Kragath), ammunition f[31]=2013, burst f[142]=3012.
        -   Both: missile slot f[20]=9, one round a shot f[32]=1, energy f[36]=150000 (150), delay f[54]=400 (4 s), speed f[101]=2750 (275 px/s), inherited speed f[94]=-550, life f[110]=-65, unarmed time f[115]=65. Every damage and drain field is 0.
        -   Row 82, id 2002, MIRV Missiles: price f[8]=85, resale f[15]=85, weight f[7]=0, limit f[13]=-4. Row 128, id 2013, BioStorm Missiles: price f[8]=90, resale f[15]=65, weight f[7]=0, limit f[13]=-4.
    -   **ORIGINAL, the pieces.** The burst rows (type 8) list six each, in sixes from f[97], with the angles -5, -10, -15, 5, 10 and 15 and no offset: 3008 lists 1045, 1048, 1045, 1046, 1049, 1046, and 3012 lists 1059, 1062, 1066, 1058, 1061, 1064. Every piece does explosive hull damage f[156]=10000 (10) falling to f[157]=3000 (3) at f[155]=56 px, drains nothing at f[171]=56 px (f[173]=0), bursts into nothing itself (f[142]=0), has damageMode f[116]=0 and inherits f[94]=1200.

        | id         | speed f[101] | drain f[172] | arms f[115] | life f[110] | turn f[111..114]   | total turn |
        | ---------- | ------------ | ------------ | ----------- | ----------- | ------------------ | ---------- |
        | 1045, 1046 | 150 px/s     | 350          | 0.2 s       | 20 s        | 0, 22, ∓350, ±75   | ±15.675°   |
        | 1048, 1049 | 125 px/s     | 350          | 0.2 s       | 20 s        | 0, 22, ∓350, ±50   | ±6.6°      |
        | 1058, 1059 | 250 px/s     | 450          | 0.1 s       | 20 s        | 50, 135, ∓350, ±75 | ±361.78°   |
        | 1061, 1062 | 250 px/s     | 350          | 0.15 s      | -5.5 s      | 50, 250, ∓150, ±25 | ±705°      |
        | 1064, 1066 | 200 px/s     | 350          | 0.15 s      | -5.5 s      | 50, 240, ∓100, ±15 | ±377.625°  |

        The upper sign belongs to the first id of each pair. The second is its mirror image, and the start angles mirror too.

    -   **ORIGINAL (`VEH/Rogue.veh` id 425, Missile Manufactory):** one MIRV Missile (2002) takes 1 Refined Tellerium (2004) and 1.5 s. One BioStorm Missile (2013) takes 1.5 s and a quantity of -1.
    -   **RECONSTRUCTED:**
        -   The carrier is unarmed for as long as it lives, so it flies through every ship and structure and splits when its life runs out, after 0.65 s and 178.75 px from a ship at rest. A negative life explodes at its end and a positive one vanishes (see the note in `OriginalWeaponBuilder`), so the four cloud pieces go off after 5.5 s and the others vanish after 20 s.
        -   The total turn is f[113] x t + f[114] x t x t / 2 with t = f[112] - f[111], in thousandths of a yaw unit with 240 units to the circle. No source states that unit.
        -   damageMode 0 has no target filter, so the pieces' blasts also hurt the pilot who fired.
    -   **NEW:**
        -   Because every piece is a type 6 row with f[142]=0, a split has one level: no nested burst row and no loop occurs. The pieces are fixed in the derived data, so nothing is looked up in flight. They belong to the pilot who fired and count in the state hash like any other shot.
        -   A carrier that struck a ship would release its pieces at that ship. The shipped carriers never do, because they arm (f[115]=65) only as they split.
        -   A piece takes 120% of the carrier's velocity, not of the ship's. A carrier flies at 275 px/s plus 55% of the ship's speed, so from a ship at rest the pieces carry 330 px/s and fly at 480 or 455 px/s (MIRV) and 580 or 530 px/s (Storm) before the spread. From a Ravager at its top speed of 325 px/s the carrier does 453.75 px/s, and the pieces carry 544.5 px/s and fly at 694.5 or 669.5 px/s. From a Skithist at 335 px/s they carry 551.1 px/s and fly at 801.1 or 751.1 px/s. These speeds are sensible: a piece always leaves both its carrier and its ship behind. With 120% of the ship's velocity instead, a piece from a ship at rest would do 125 to 250 px/s and drop behind the point its own carrier was heading for. They are faster than the other missiles, which do 250 to 350 px/s from a ship at rest.
        -   Only a piece's own speed turns; the carried part keeps its direction. The Storm's loops are therefore drawn out along the course.
        -   A wall or rock ends the carrier early. It bursts there, and pieces that head into the wall go off on the next tick.
        -   A terrain that deletes shots (CFG `DeleteLiveWeapons`, terrains 10 and 15) deletes the carrier with its pieces. A safe terrain that keeps shots (9) lets it split, but neither the pieces nor their blasts reach a ship in a safe zone.
        -   The game makes one BioStorm Missile from one ore at a time, where the original's -1 names all the ore held.
        -   The store page shows a launcher as 6 x its pieces' hull damage, with their lowest and highest drain and their blast.
    -   **Open:** the sign of f[94]=-550; the unit of the turn fields; proximityRadius f[108]=40; f[99]=-5 and f[100]=5 on the four cloud pieces, whose names are not recorded here; recoil f[66]=400; explosion fields f[119..129]; the pieces' own energy cost f[36]=350000 on 1045, 1046, 1048 and 1049, which is not charged; whether other shots should explode at the edge of a terrain that deletes them, as they do now.
    -   Evidence: `tests/Unit/Trading/SplittingMissileTests.cs`.

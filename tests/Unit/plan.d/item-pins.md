# Shared checks for original item rows — December 30, 2026

Parent: [Unit test implementation plan](../IMPLEMENTATION_PLAN.md).

[OriginalItemPins.cs](../OriginalItemPins.cs) holds the checks that every card about rows of `ITM/Rogue_mp.itm` needs, so that a new test class only writes down the expected values (`ItemPin`):

-   `AssertRows` compares each row with its pin and lists all differences. A skill, asset pair, entry, child or reference that the row has and the pin leaves out is a difference too.
-   `AssertStable` compares the complete result again on the same resolver, on a second fresh load and after lookups that fail.
-   `AssertGated` checks that tests of the original data are skipped without it.

The expected values come from the original record, never from the resolver. [OriginalItemPinsTests.cs](../OriginalItemPinsTests.cs) proves the checks with six rows and one wrong or missing value at a time. Existing pin tests stay as they are. No feature box is ticked.

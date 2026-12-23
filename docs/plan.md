# Plan: milestones 1 and 2

**Milestone 2 is built and waiting for the owner's test. Milestone 3 has not started.** Work stops after each milestone until the owner has tested it in the game and approved it.

## Decided by the owner (2026-12-23)

- The test PC runs **Linux**.
- Everyone who plays will install Kiln and this mod.
- The first drives must be reachable **around level 10**. Later tiers can come from later enemies.
- Names: **Ancient Reliquary** (box) and **Keeping Core** (drive). The mod id is `ancient-reliquary` and is now fixed.
- Crafting stations in the base use items in the box, like magic chests.
- 120 slots per box is fine for v1. Raise stack sizes too, if it can be done safely.

## Biggest risks first

| # | Risk | What we do | When we know |
|---|---|---|---|
| 1 | The mod fails to load, often after a game update, and the box vanishes with its contents | Practice the recovery on purpose. Write the "empty the box" command and the update routine | M2 |
| 2 | Dismantling the box, or losing its base, destroys the items | Refuse pickup while it holds anything. Test every way a box can disappear | M2 |
| 3 | The game's chest upgrade replaces our box | Cancel the upgrade on our box | M2 |
| 4 | A crash between the world save and the character save loses or copies the last item moved | Measure it, request a save after large moves, document what is left | M2, then M7 |
| 5 | Kiln is early access and changes often | Pin one version. Keep Kiln calls in a few files. Test before upgrading | Always |
| 6 | Raised stacks get cut to normal size if the mod is removed | "Empty the box" splits them first. Raise materials only, by one modest factor | M3 |
| 7 | Our own placed model may not show for players | Try a plain test cube before paying for any art | Start of M6 |

If risk 1 or 2 cannot be controlled, we stop and rethink before milestone 3.

## Design we would start with

- **Items:** real game stacks in one real 120-slot container. Never our own item list.
- **Moves:** the client asks, and the server checks sender, distance and slot contents, then uses `Items.MoveChecked`.
- **Capacity:** one function decides it. Later that function can count drives and Flame level.
- **Linking later:** each box gets a permanent id, and storage code takes a list of containers with one entry in v1.

## Milestone 1: the mod loads

**Build:** one Kiln mod that runs on client and server and logs one line on each, plus one offline test.

**How you test it:** follow [testing-linux.md](testing-linux.md).

**Done when:** both logs show our line, and you can stop and restart both without errors.

## Milestone 2: the box holds items

**Build:**

1. The box, using the Enormous Magic Chest's look as the placeholder, 120 slots, crafting stations allowed to use it, and a cheap test recipe.
2. No pickup while it holds anything, for the box and for the only Flame Altar around it. No chest upgrade.
3. A data version number, and a backup before any format change.
4. The admin "empty the box" command.

It opens the game's normal chest screen. Our own screen comes in milestone 3.

**How you test it:** follow [testing-linux.md](testing-linux.md). "Server" means it already passed on a real server without a player.

| Test | Pass |
|---|---|
| Place the box in a base and open it | It opens and shows more than 72 slots |
| Put in 120 stacks, restart the server | All 120 are there with the same counts. **Server: passed** |
| Store a leveled, damaged, gemmed weapon, restart, take it out | Level, perks, gem and durability unchanged |
| Try to pick up the full box | Refused, with a clear message |
| Remove the Flame Altar with a full box | Refused. **Server: without our protection the box is lost at the next restart** |
| Craft at a station with materials only in the box | It works, and the box loses exactly those materials |
| Try the chest upgrade | Refused, or proven harmless |
| Two players grab the same stack | One gets it, nobody gets a copy |
| Take items with a full backpack | What does not fit stays in the box |
| Kill the server right after a move | Written down: kept, lost or copied |
| Remove the mod, start, save, then restore the backup | The box and its items are back. **Server: passed** |
| Run `/reliquary empty` | Everything lands in normal chests, box is empty. **Server: passed** |

**Done when:** the restart, gear, pickup and restore tests pass, and we have agreed what to do about anything written down.

## Added to later milestones

- **Milestone 3:** raise stack sizes for materials. Test with a throwaway world: raise, fill, remove the mod, and confirm what gets cut.
- **Milestone 5:** first Keeping Core from the Hollow Halls, later ones from Shroud Gazers, then Ancient constructs. Needs the owner's approval.

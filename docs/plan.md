# Plan: milestones 1 and 2

Nothing here is built yet. Work stops after each milestone until the owner has tested it in the game and approved it.

## Biggest risks first

| # | Risk | What we do | When we know |
|---|---|---|---|
| 1 | The mod fails to load, often after a game update, and the box vanishes with its contents | Practice the recovery on purpose. Write the "empty the box" command and the update routine | M2 |
| 2 | Dismantling the box, or losing its base, destroys the items | Refuse pickup while it holds anything. Test every way a box can disappear | M2 |
| 3 | The game's chest upgrade replaces our box | Cancel the upgrade on our box | M2 |
| 4 | A crash between the world save and the character save loses or copies the last item moved | Measure it, request a save after large moves, document what is left | M2, then M7 |
| 5 | Kiln is early access and changes often | Pin one version. Keep Kiln calls in a few files. Test before upgrading | Always |
| 6 | 120 stacks may feel small | Agree on it now. Code treats storage as a *list* of containers, so more can be added | Before M2 |
| 7 | Our own placed model may not show for players | Try a plain test cube before paying for any art | Start of M6 |

If risk 1 or 2 cannot be controlled, we stop and rethink before milestone 3.

## Design we would start with

- **Items:** real game stacks in one real 120-slot container. Never our own item list.
- **Moves:** the client asks, and the server checks sender, distance and slot contents, then uses `Items.MoveChecked`.
- **Capacity:** one function decides it. Later that function can count drives and Flame level.
- **Linking later:** each box gets a permanent id, and storage code takes a list of containers with one entry in v1.

## Milestone 1: the mod loads

**Build:** one Kiln mod that runs on client and server and logs one line on each, plus one offline test.

**Settle first:** the mod id. It becomes part of every saved box and item, so it can never change once real items exist.

**How you test it:**

1. Install Kiln on your game and on a local dedicated server, same version.
2. Deploy the mod to both.
3. Start the server and read `kiln/logs/kiln.log`. Our line should be there, with no errors.
4. Join from your game. Our line should be in the client's `kiln/logs/kiln.log` too.

**Done when:** both logs show our line, and you can stop and restart both without errors.

## Milestone 2: the box holds items

**Build:**

1. The box, using the Enormous Magic Chest's look as the placeholder, 120 slots, and a cheap test recipe.
2. No pickup while it holds anything. No chest upgrade.
3. A data version number, and a backup before any format change.
4. The admin "empty the box" command.

It opens the game's normal chest screen. Our own screen comes in milestone 3.

**How you test it, on a throwaway world:**

| Test | Pass |
|---|---|
| Place the box in a base and open it | It opens and shows more than 72 slots |
| Put in 120 stacks, restart the server | All 120 are there with the same counts |
| Store a leveled, damaged, gemmed weapon, restart, take it out | Level, perks, gem and durability unchanged |
| Try to pick up the full box | Refused, with a clear message |
| Remove the Flame Altar with a full box | Written down, whatever happens |
| Try the chest upgrade | Refused, or proven harmless |
| Two players grab the same stack | One gets it, nobody gets a copy |
| Take items with a full backpack | What does not fit stays in the box |
| Kill the server right after a move | Written down: kept, lost or copied |
| Remove the mod, start, save, then restore the backup | The box and its items are back |
| Run "empty the box" | Everything lands in normal chests, box is empty |

**Done when:** the restart, gear, pickup and restore tests pass, and we have agreed what to do about anything written down.

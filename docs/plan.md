# Plan: milestones 1 to 7

**Everything for v1 is built. No player has tested any of it yet.** What is left is the owner's: the tests in [testing-linux.md](testing-linux.md), alone and with a friend, then [install.md](install.md).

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
| 4 | A crash between the world save and the character save loses or copies the last item moved | Measure it and document what is left | M2, then M7 |
| 5 | Kiln is early access and changes often | Pin one version. Keep Kiln calls in a few files. Test before upgrading | Always |
| 6 | Raised stacks are cut, everywhere, the first time the world starts without the mod | A server setting for materials only, off until the owner decides. "Empty the box" splits them, `/reliquary bigstacks` lists the rest | M3 |
| 7 | Our own placed model may not show for players | We made the art ourselves, so nothing was paid. If it fails, the game's chest should show instead, says Kiln | M6, needs a player |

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

## Milestone 3: combined view, search, deposit, withdraw

**Build:**

1. A window that opens over the game's chest screen: backpack left, combined contents right, search, an amount, and buttons to withdraw, deposit, and deposit everything the box already knows. Its look is a draft. The final look is milestone 6.
2. The server checks every request: who asks, how far away, whether it is our box, and that a request runs only once.
3. Bigger stacks for materials, as a server setting that is off.

**How you test it:** the milestone 3 table in [testing-linux.md](testing-linux.md).

**Open question for the owner:** turn bigger stacks on? See "Bigger stacks" in [findings.md](findings.md).

## Milestone 4: Keeping Cores set the capacity

The owner left the design to Claude. Chosen, and easy to change in `KeepingCores.cs` before release:

| Choice | Why |
|---|---|
| 5 sockets | As in the approved picture of the box |
| No core, no room | The lore says so, and it makes the first core matter |
| Kindled Keeping Core: 12 stacks | Five hold 60, a bit less than the game's biggest chest (72) |
| Radiant Keeping Core: 23 stacks | Five hold 115, which with the 5 sockets is Kiln's limit of 120 |
| Room is counted in stacks, not in fixed slots | A core can be taken out whenever the rest still fits, wherever the items lie |

**Build:**

1. Two craftable cores, which are real items in the box's last 5 slots.
2. A row of sockets in our window: set, swap, take out. `/reliquary addcore` does the first without the window.
3. A core whose room is in use cannot be taken out. The game's own chest screen cannot touch the sockets, nor put more into a full box.

**How you test it:** the milestone 4 table in [testing-linux.md](testing-linux.md).

**Boxes from 0.3.0** keep every item, but take nothing new until enough cores are set.

## Milestone 5: cores come from Ancient creatures

| Creature | Leaves |
|---|---|
| The big one in a Hollow Halls (Cyclops or Hero) | 3 Gatherer's Shards, always |
| Necromancer in a Hollow Halls | 1 shard, half the time |
| Elite fighter in a Hollow Halls | 1 shard, one time in four |
| Ancient construct | 1 shard half the time, 1 Silent Core one time in ten |
| Heavy Ancient construct | 3 shards and 1 Silent Core, always |

| Core | Recipe, at the Workbench | The recipe opens when somebody first carries |
|---|---|---|
| Kindled | 3 Gatherer's Shards, 5 Metal Scraps, 10 Stone | a Gatherer's Shard |
| Radiant | 1 Silent Core, 3 Gatherer's Shards, 5 Metal Sheets | a Silent Core |

- One Hollow Halls gives at least one Kindled core, which fits level 10. Radiant cores wait for the constructs.
- A recipe opens for **everyone in the world**, since the box is shared.
- The numbers are in `Rules/CreatureDrops.cs` and `KeepingCores.cs`, and may change at any time.
- Shroud Gazers were left out: I found no creature with that name in the game's files.
- The box itself got its real recipe in milestone 7.

**How you test it:** the milestone 5 table in [testing-linux.md](testing-linux.md).

## Milestone 6: models, icons and window

**The owner approved the looks from these renders (2026-12-24).**

![Models](looks/models.jpg)

Blender renders, not the game: the box closed and open, the Kindled, Radiant and Silent Core, a Gatherer's Shard.

- All of it is made by a script, `art/build_models.py`, in Blender. No AI images and no Higgsfield credits.
- The box keeps the size, collision, sounds and moving front of the Enormous Magic Chest. Only its look changes. The front swings out from the bottom, as on the game's chests.
- The Silent Core is a dark core without a ring. The shard is a broken piece of its shell. Neither had a concept.
- In the window, the sockets look like the round sockets on the box, and gear shows its rarity color.

![Window](looks/window-preview.jpg)

Kiln's preview tool, which cannot show item icons or the game's font and art.

**How you test it:** the milestone 6 table in [testing-linux.md](testing-linux.md).

## Milestone 7: ready for friends

- The box costs 20 Stone, 10 Wood Logs and 10 Metal Scraps at the Workbench, known from the start. It needs no shard: one Hollow Halls gives three, exactly enough for the first core.
- One file to install, `ancient-reliquary-0.7.1.kiln`, the same for the server and every player. Kiln refuses players without it.
- Install steps for G-Portal and friends: [install.md](install.md).

**How you test it:** the milestone 7 table in [testing-linux.md](testing-linux.md), with one friend.

Version 1.0.0 comes when all tables pass. Nothing about saved items changes with it.

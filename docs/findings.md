# Findings

Researched 2026-12-23. Updated the same day with milestone 1 results.

**How sure is each claim?**

- **Built**: I ran it here.
- **Server**: I ran it on a real Enshrouded dedicated server.
- **Docs**: Kiln's documentation or source says so.
- **Unknown**: nobody has shown it, so it needs a test in the game.

**Tested on a real server** (milestones 1 to 5): see "Checked here" at the end. I have not used a game client, so anything a player sees or does is untested until the owner reports it.

## Short answer

The idea is possible with Kiln, with two limits:

1. **One box holds at most 120 stacks.** Kiln caps a container there. The game's biggest chest holds 72. "Near-endless" storage would need several containers behind one screen, which v1 leaves room for.
2. **If our mod fails to load, the box and everything in it leaves the world.** Kiln copies the world first, so it can be recovered, but only from that backup. This is the biggest risk in the project. See [If the mod is removed or breaks](#if-the-mod-is-removed-or-breaks).

| Need | Kiln support | Still unproven |
|---|---|---|
| New placeable object | **Yes.** `ContainerBlock`, 1 to 120 slots | Lid and prompts with a real player |
| New items and recipes | **Yes.** `ItemBlock`, `RecipeBlock`, recipes locked behind "knowledge" | Whether a player sees an opened recipe |
| Creature drops | **Yes**, on the server | Exact drop table names for each Ancient construct |
| Custom UI | **Yes, as our own window in the game's style**, or a panel beside the chest screen. The game's chest grid itself cannot be rebuilt | Much of it in a real game |
| Custom models | **Yes on paper.** glTF files, and new models rather than only replacements | A custom placed model drawn on a player's screen |
| Saved data | **Yes.** Items sit in the game's own save, extra mod data in Kiln's | A crash between the world save and the character save |

Kiln calls itself early access. Many features were tested only on its developers' servers, some with no player connected.

## What I read

The repo contained only `README.md`: no Kiln project, no `reference/` mods, no `reference/style/` screenshots. I read the public sources instead:

| Source | Commit | License | May we reuse code? |
|---|---|---|---|
| [Kiln](https://github.com/frostdev-ops/kiln) (0.2.0-dev.33.28, mod API 0.2.74) | `19fdfc7c` | MIT, except `gpl/kiln-eml` (GPL) | Yes, with notice. Avoid the GPL folder |
| [Kiln Auto Loot](https://github.com/frostdev-ops/kiln-auto-loot) 0.2.36 | `41c58844` | MIT, © 2026 Frostdev | Yes, with notice |
| [shroudlink](https://github.com/bjck/shroudlink) (All Chests as One Storage) | `ca8fd132` | MIT, © 2026 bjck | Yes, with notice, but it is Rust for another loader |
| [EnshroudedBlenderTools](https://github.com/Baik90/EnshroudedBlenderTools) 0.29.11 | `1fae29f0` | AGPL-3.0 | Use as a tool. Do not copy its code |

The Nexus pages (281, 355, 421, 438) refused automated reading. Anything only stated there is unverified, including whether the Nexus downloads match these commits. We have copied no code so far.

## How the reference mods handle items

### All Chests as One Storage

- Finds chests within 40 m of the player and builds one list: item, total, and which chest slots hold it.
- Search matches every typed word against the item's internal name. Pages hold 64 entries.
- Clicking moves whole real stacks to the backpack until it is full, then says how many moved.
- Has no deposit, no partial amounts and no storage of its own. Only loaded chests near the player count.
- **Groups by item id alone.** Two swords with different levels or perks look the same.

**We take:** a combined view over real stacks. **We avoid:** grouping gear by id.

### Kiln Auto Loot

- One mod runs on both sides. The client draws the UI and sends requests. The server decides and moves items.
- Uses `Items.Read`, `Items.Move`, `Items.TakeChecked` and `Items.Give`, and checks that each feature is available first.
- Keeps rules in plain C# (`src/Core`) with offline tests, separate from game calls.
- Notes that the character and the world are saved separately, so a crash can leave an item in both.

**We take:** the client/server split and the testable core. **We avoid:** take-then-give for gear. Moving the real stack keeps its state.

## Kiln in detail

### The box

`Blocks.Define("name", new ContainerBlock { Slots = 120, ... })` makes a craftable chest with its own item and recipe. `Visual.Like` borrows an existing chest's look, which gives us the placeholder. (Docs, and the API compiles: Built.)

- The 120 limit is in Kiln's source: `managed/services/Kiln.Blocks/World/FurnitureCompiler.cs:19`.
- A placed box survives a restart **only inside a Flame Altar base**. Outside one, the game keeps nothing.
- Every player needs Kiln. Once we ship our own model or icons, every player needs our mod too.
- The box starts from an existing game chest and may keep that chest's upgrade feature, which might swap our box for a normal chest. We cancel it with `ContainerActionEvent`. **Not tested:** it needs a player.
- **Loading must not fail.** A `[Subscribe]` method for an event that Kiln has switched off makes the whole mod fail to load, and then the boxes vanish. So `OnLoad` only defines the box, and everything else starts later and may fail alone (`ReliquaryServer.Try`).

### Moving items safely

`Items.MoveChecked` names the exact stack the player saw. If that slot has changed, nothing moves and we get `SlotChanged`. (Docs, compiles: Built.)

| Danger | What protects us |
|---|---|
| Two players take the same stack | The first move wins. The second gets `SlotChanged` |
| Same request sent twice | Second one finds the source changed. *Gap:* an identical plain stack put back in that slot passes, so we also number our requests |
| Backpack full | `NoRoom` or `Partial`, and we report how many moved |
| Player disconnects mid-transfer | The move happens inside one server step, so there is no halfway state |
| Gear losing level, perks, gem or durability | The same item entity moves. It is never recreated |
| Server crash | **Not fully solved.** See below |

The game does not check distance or permission on transfers, so our server code must check both.

**Crash limit:** the world file and the character file are saved separately. A crash between them can lose or duplicate whatever just moved. Kiln Auto Loot documents the same problem, and I found no way for a mod to remove it completely. The world saves itself every 30 seconds, so the gap is the same as for the game's own chests. We do not request extra saves: saving only the box sooner could turn a copy into a loss.

### Protecting a filled box

- **Removing a placed object destroys what it holds** (Kiln's build docs). `Gameplay.ProtectObject` can refuse the pickup, and we use that whenever the box is not empty.
- The protection must be put back after every restart, because the box gets a new entity id.
- **Removing the last Flame Altar destroys the box at the next restart.** (Tested) It stays in the world until then, and all 120 stacks go with it. So while a box holds items, the only altar around it cannot be picked up or abandoned.
- An empty box does not hold its altar. If no altar covers it any more, nothing can be put in until one does. (Tested up to the refusal itself)
- If two altars cover the box, either may go. The one left is then protected.
- Other mods and admin tools can still remove a box or an altar. The protection only stops players.
- **Closed gap:** two players could use an empty box in the same game step (1/60 s), one setting the first core and one picking the box up. The box is now protected before the core moves. Tested on a server up to the protection itself; the race needs two players.
- **Unknown:** whether a base that expires by itself gets past our protection.

### Drives

Drives (Keeping Cores) are real items in the last 5 slots of the box. The other 115 hold items. The room is a number of stacks, see `Rules/BoxSpace.cs`.

- A drive can be removed only when the stacks in the box fit without it.
- `Gameplay.ProtectObject` locks the sockets on the game's own chest screen. When the box is full, it locks every empty slot too.
- **Side effect:** with some slots protected, Kiln also refuses moves where the game picks the slot, such as quick deposit, and sorting. Those go through our own window. (Docs)
- **Never use a core as an ingredient.** Stations craft from the box, locked slots included.

### Recipes and creature drops

- A recipe can stay hidden until the server grants a "knowledge" (`Knowledge.Grant`). This needs Kiln 0.2.0-dev.33.28 or newer.
- We can add our own item to an existing drop table, or react when loot appears by a corpse.
- Ancient enemies exist in the game data as `Enemy_AncientConstruct_...`: ten modular types, a spider critter and one heavy boss.
- I found one drop table name, `LootContainer_Enemy_AncientConstruct_Critter`. The others must come from your game files with `kiln catalog build`.
- They are **late game**. The Archaic Core and related materials are tier 7. See [an early source](#an-early-source-for-the-first-drives).

### The screen

| Option | Result |
|---|---|
| Change the game's chest grid | Not offered by Kiln |
| Panel beside the chest screen (`Ui.Inventory.AddPanel`) | Search and buttons next to the normal grid |
| Our own window in the game's look (`Ui.Window`) | Combined totals, search, deposit, withdraw |

**Recommendation:** our own window for the combined view, built from Kiln's game-look widgets. This part of Kiln is marked experimental, so it goes behind one small class that is easy to fix.

### Custom models and Enshrouded Mesh Tools

Kiln turns a glTF model from Blender into a game model on each player's PC with `kiln cook`. That adds a **new** model and replaces nothing. Limits: 12 materials, 64 meshes over all detail levels, 65,535 vertices per mesh part.

**Enshrouded Mesh Tools: not confirmed.** I could not open its page (Nexus 421). A search snippet says it exports the game's models and imports them into Blender. I found nothing showing that it adds new models or works beside Kiln. We do not need either: Kiln covers shipping, so its only job would be importing game chests as a size and material reference. EnshroudedBlenderTools, or Kiln's own `tools/kfc/kfc.py`, may cover that too.

### Saved data

| Data | Where it lives |
|---|---|
| Stored items | The box's own slots, in the game's world save |
| Drives | The box's own slots, same save |
| Format version, settings | Kiln's `WorldData`, saved in step with the world |
| Box id | Nowhere. A placed box never moves, so its position is its id |

Keeping items out of our own data means a bug in our format cannot erase them. `Saves.Backup(name)` makes the backup before any format change.

### Bigger stacks

Kiln can raise an item's stack limit, up to 65,535. (Docs)

- **It applies everywhere, not only in our box.** The limit belongs to the item, so backpacks, chests and dropped stacks change too.
- **Starting without the raise deletes the extra items at once.** (Tested) Kiln's docs say a stack is cut when next touched. On our server the game cut them all while loading: 24 stacks of 1,000 logs became 250 each, and 18,000 logs were gone. This hits every chest in the world, and happens whenever the mod is missing, fails to load, or its number is lowered.
- A character who carries big stacks into a world without the mod probably loses the extra too. Not tested.
- While the server runs, Kiln guards against this, even if the mod is reloaded.
- Another mod that changes stack sizes, such as Kiln Auto Loot, would compete with ours for the same setting.

**So it is a server setting that is off by default** (`materialStackMultiplier`). With it on, 1,000-log stacks survived restarts, and `/reliquary empty` split them back to 250. `/reliquary bigstacks` lists what would be cut.

Raising stacks also adds the most room for the least work: at 4 times the size, 120 slots hold what 480 did.

### Using the box from crafting stations

`ContainerBlock` has `CraftingStock = true`, which makes a box count as a magic chest for crafting in its base. (Docs) Kiln's docs say a locked chest still feeds its stations. Test 8 below checks it in a game.

### An early source for the first drives

Ancient constructs live in Cinder's Cradle, around level 45 and up. The community wiki points to better early options:

| Tier | Source | Why it fits |
|---|---|---|
| First | Hollow Cyclops, the usual last fight of a Hollow Halls | The [Hollow Halls](https://enshrouded.wiki.gg/wiki/Hollow_Halls) are "ancient dungeon complexes". The first is in the Springlands, and what drops there is about level 8 |
| Middle | [Shroud Gazers](https://enshrouded.wiki.gg/wiki/Shroud_Gazer) | They drop [Archaic Essence](https://enshrouded.wiki.gg/wiki/Archaic_Essence_I), "initially used by the Ancients" |
| Last | Ancient constructs | They carry Archaic Cores |

**Unknown:** the drop table names, and whether the Springlands hall's last enemy uses one of its own. Read both from the game files in milestone 5.

## If the mod is removed or breaks

| What happens | Result (first row tested, the others from the docs) |
|---|---|
| Our mod is missing or fails to load, Kiln still runs | Loose items become "[Missing: ...]" placeholders and wait. **The placed box and its contents are left out of the world, and the next save makes that permanent.** Kiln first copies the world to `kiln/backups/new-build/<time>-missing-mods/` |
| Stacks were raised and the mod is gone | Oversized stacks in every chest are cut to normal size while the world loads. The rest is deleted. (Tested) |
| Kiln itself is gone | Nothing protects the box or its contents, and no copy is made |
| Game update that Kiln does not support yet | Kiln may stay idle, which is the same as the row above |

**To recover (tested, all 120 stacks came back):** stop the server, put the mod back, restore the copy, start. Steps in `docs/testing-linux.md`. Kiln keeps only its newest 3 copies, so do it soon. Anything done in the world since then is lost.

**What we will do about it:**

1. An admin "empty the box" command that moves everything to normal chests, split into normal-sized stacks. Run it before removing the mod.
2. A fixed update routine: back up, wait until Kiln supports the new game build, test on a throwaway world, then update the real server.
3. Turn off automatic game updates on the G-Portal server if the panel allows it. **Unknown**, please check.


## G-Portal

- Kiln's docs list G-Portal as working, based on **one player's report** with an older version (0.2.0-dev.31.33). The Kiln team has not run a rented server.
- Install: stop the server, upload `dinput8.dll` and the `kiln` folder next to `enshrouded_server.exe`, start, then read `kiln/logs/kiln.log`. Our mod goes in `kiln/mods/`. Steps: [install.md](install.md).
- **Rehearsed here (2026-12-24), not on G-Portal:** Kiln's server pack for rented hosts, unzipped over a plain server with only our packaged mod and the test mod added. It loads, and all 18 server tests pass.

## Similar mods

Search results show Flamebound Ledger (Nexus 438), Streamlined Logistics (402), Endless Chests (263) and Global Storage (238). I have not been able to check what they do. From its tagline, Flamebound Ledger makes existing chests searchable. Ours differs by holding the items itself, with drives earned through play.

## What we still do not know

Each has a small test. Early ones come first because they could change the design.

| # | Question | Test | When |
|---|---|---|---|
| 3 | Is a player refused when picking up a full box or its altar? What does base expiry do? | Try each with a full box | M2, needs a player |
| 4 | Does the game's chest upgrade swap or shrink our box? | Try the upgrade | M2 |
| 5 | Is a 120-slot chest usable on the game's own screen, with sorting? | Open, scroll, sort, use a controller | M2 |
| 12 | Does our window open by itself over the game's chest screen, and what does Esc close? | Open the box | M3, needs a player |
| 13 | Which backpack slots does the game refuse to give up (action bar, held item)? | Deposit from each | M3, needs a player |
| 6 | Does gear keep its perks, gem and durability? Level, rarity and gem slot do | Move one marked item in and out, restart | M2, needs a player |
| 7 | How wide is the crash gap between box and backpack? | Move an item, kill the server at once, compare | M2, M7, needs a player |
| 8 | Are the sockets really refused on the game's own chest screen? Does crafting from the box still work? The docs say yes to both | Milestone 4 table, tests 7 to 10 | M4, needs a player |
| 9 | Can players see and pick up the pieces a creature leaves? Does a recipe opened for the world show up in their Workbench? | Milestone 5 table | M5, needs a player |
| 10 | Does our box show up for a player, with its materials and moving front? Do the icons and small models? | Milestone 6 table | M6, needs a player |
| 11 | Does G-Portal run the current Kiln version? | Throwaway G-Portal world | M7 |

## Checked here

On Linux with .NET 10.0.405 and Kiln 0.2.0-dev.33.28 from the public feed, in a throwaway project outside this repo:

- The `kiln-mod` template builds with no warnings.
- `KilnPack` produces a `.kiln` file and a `.zip`.
- The unit test template passes its 3 tests with no game installed.
- A file using `ContainerBlock`, `Items.Read`, `Items.MoveChecked`, `Gameplay.ProtectObject`, `WorldData` and `EntityData` compiles. That proves the names exist, not how they behave.
- `GameItems.*` constants, used in Kiln's examples, need a catalog built from your game. Plain item names such as `"Prop_Storage_24_T1_Box"` work without it.

On a real Enshrouded dedicated server under Wine 11, in a throwaway world:

- Kiln recognizes the current server build (`8fbc801b...`) as verified.
- `ancient-reliquary-0.1.0.kiln` loads, and loads again after a restart on the same saved world.
- Kiln reports that players need the mod to join: "vanilla clients are refused".
- After a stop, the world was saved and closed, but the process kept retrying Steam and never exited. The server did the same **with Kiln switched off**, so the mod is not the cause. That test machine cannot reach Steam's network. Expect a normal stop on your PC, and tell me if it hangs.

**Milestone 2**, same server, using `AncientReliquary.ServerTests` and no player:

- A placed box has 120 slots and belongs to its base's crafting stock.
- 120 stacks, three of them upgraded swords, came back after a restart in the same slots with the same counts, level, rarity and gem slot. The restart cleared the game's "new" marker on the swords, as it does in the game's own chests.
- A filled box and its only altar are protected at once, and again after a restart. That Kiln then really refuses a player's pickup is documented, but even Kiln's authors list it as not seen.
- `/reliquary empty` moved nothing without a chest, stopped at 96 stacks when the only small chest was full, and finished with more chests. Totals matched every time.
- Killing the server while that command ran brought back the last save, with nothing lost or doubled. Box and chests are in the same file. A backpack is not.
- Starting without the mod and saving removed the box for good. Restoring Kiln's copy brought it back with every stack.

**Milestone 3**, same server, no player. Chests stood in for backpacks, running the same code that serves players:

- Deposits fill up existing stacks. Withdrawing takes the smallest stacks first. Totals matched every time.
- Two moves at once from the same stacks took 740 of 740 between them. One putting in while another takes out also matched.
- Two swords stayed separate, and the one asked for moved with its level, rarity and state.
- A full target took 40 of 100 and the rest stayed.
- **The game splits at most 128 off a stack in one move**, whatever Kiln is asked for. Whole stacks move at once. We go on in steps of 128.
- Two bugs from 0.2.0, fixed in 0.3.0: having two boxes, or picking up an empty box, could make Kiln switch the whole mod off, and with it the protection of every box.

Not tested here: the window in a real game, opening it from the box, icons, a controller, and messages over a real connection. The window was only drawn in Kiln's preview tool, which has no game art.

**Milestone 4**, same server, no player:

- Both cores exist with their recipes at the Workbench. Their placeholder looks load.
- Without a core nothing goes in. With one Kindled core the 13th stack is refused, while existing stacks still fill up.
- A core in use stays. Swapping, setting and taking out never lost or doubled an item, also with two people taking the same core at once.
- After a restart the cores are in their sockets, everything else is unchanged, and the protection is back.
- A box with 120 stacks and no cores, as from 0.3.0, keeps them all through a restart, and `/reliquary empty` gets them out.
- **Kiln does not report our box when it is placed** (`EntityJoinLevelEvent` stayed silent, even when asked for every kind of entity). 0.3.0 relied on it and could notice a new box up to a second late. 0.4.0 searches in every step instead, which takes 0.03 ms.
- Kiln finds a placed chest under another name than the one it was placed by: `Prop_Storage_24_T1_Box` becomes `Prop_Decoration_T1_Storage_24`.
- The game's Stone is `Build_TerrainMaterial_T1_Stone`.

Not tested here: the socket row in a real game, and whether the game's own chest screen refuses the locked slots.

**Milestone 5**, same server, no player:

- Creatures were spawned and killed by the test. The Hollow Halls Cyclops left 3 shards, the heavy construct 3 shards and a Silent Core, a small spider nothing, and 12 ordinary constructs 4 shards.
- We do not use the game's drop tables. Only one names a construct, and we could not tell which creature uses which. Instead we watch deaths (`EntityDeathEvent`) and drop the pieces ourselves, by the creature's name.
- Loose pieces on the ground are not saved by the game. A restart removes them. (Docs)
- Both recipes start closed, open for the world with `/reliquary recipes`, and stay open after a restart. Whether a player's menu follows is untested.
- No creature in the game's files is called "Gazer".
- Kiln has fake players for tests ("lab bots"), but leaves them out of its releases. Building them needs Microsoft's Windows SDK.

**Milestone 6**, no player and no game screen:

- Kiln's converter accepted all five models with the settings a player's launcher uses, the box on the chests' own skeleton. Server and players get the same file list.
- On the server, the box and items name our models. Collision, animation and saved identity are still those of the game's chest.
- A box filled with 120 stacks by 0.5.0 opened in 0.6.0 with everything in it, and was protected again.
- All the game's storage chests share one skeleton. Its moving part is the front, which hangs from its top edge and swings out 16 degrees. There is no lid.
- A dedicated server never draws models, so it skips converting them.
- Kiln's docs say its materials have not been seen in the game yet, and that a model that cannot be built falls back to the look it started from. Neither is tested by us.

**Milestone 7**, no player, 0.7.0 on Kiln's server pack:

- The pack has no `.exe` files and the same `dinput8.dll` as the full install.
- Changing `saveDirectory` starts a new world and leaves the old save file untouched. Kiln keeps its notes by the world's own id, so two worlds do not mix.
- `kilnctl init` makes a server with text chat **off**. The game then does not send typed lines (Kiln's docs), so no command works. The guides say to switch it on.

Not tested: the backup before a format change. There is only one format so far.

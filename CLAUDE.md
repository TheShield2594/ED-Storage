# ED Storage

An Enshrouded mod built with Kiln (C#, .NET 10). One craftable box holds a base's items, and drives ("Keeping Cores") earned from ancient creatures give it capacity. The owner maintains this alone, so favor simple, readable code that is easy to fix after a game patch.

**Status:** all milestones built, version 0.7.1. The owner approved the looks from renders. **No player has tested anything yet.** Next: the owner's tests, alone and with a friend, then G-Portal. Fix what they report. Add no features until they ask.

## Read first

- `docs/findings.md`: what Kiln can do, what is unproven, licenses
- `docs/plan.md`: the owner's decisions, current milestones and how to test them
- `docs/testing-linux.md`: running the local test server, and every test the owner does
- `docs/install.md`: G-Portal and friends. Change the version there with every release
- `docs/style-guide.md` and `docs/lore.md`: before any model, icon, UI or in-game text

## How we work

- One milestone at a time. After each, stop, tell the owner how to test it in the game, and wait for their OK.
- Read Kiln's current documentation before using an API. Never guess function names or game internals. If something is undocumented, say so and propose a small test.
- Separate what was tested in the game from what only compiles or is only documented.
- When a test settles something in "What we still do not know", update `docs/findings.md`.
- If something is not possible, say so plainly and suggest the closest thing that is.

## Milestones

1. Mod loads on client and local dedicated server and logs a message
2. Placeholder box opens and holds more than a normal chest; items survive a restart
3. Matching stacks combine; search, deposit and withdraw work
4. Drives are craftable and set the capacity
5. Drive recipes come from Ancient creatures
6. Final models, icons and UI
7. Multiplayer testing, packaging, install steps for G-Portal and friends

V1 is one box in one base. Do not build linked boxes or Flame-level capacity yet, but do not block them: storage code takes a *list* of containers, each box has a permanent id, and one class decides capacity (`Rules/BoxSpace.cs`).

## Item safety

Items must never be lost or duplicated.

- The server decides. Clients only send requests.
- Stored items are real game stacks in a real container. Never keep our own item counts as the source of truth.
- Move with `Items.MoveChecked`. Never take-then-give: it destroys gear state.
- Merge only truly identical stacks. Show gear one by one.
- For every request, check the sender, their right to open chests, the distance and that the target is our box. The game does not check these.
- Nothing goes into a box unless `ReliquaryGuard.WhyNotFill` says null: every protection works and a Flame Altar covers the box. Taking out must still work then.
- Refuse to remove a box that holds anything, or a drive whose space is in use.
- Anything we put into a box goes to a slot we name (`BoxSpace.Place`). If the game chose, it could land in a socket or beyond the cores' room.
- Never make a Keeping Core an ingredient of any recipe: stations craft from the box and would pull it out of its socket.
- A core's recipe opens through world knowledge named in both `KeepingCores.cs` and `quests/recipes.json`. Never rename it.
- Protection is lost on restart because entity ids change. Find the boxes and protect them again.
- Saved data carries a version number. Call `Saves.Backup` before changing the format.
- Never change the mod id, block names or item names after release. Saved items point to them.
- Raised stack sizes (a server setting, off by default) are cut back **while the world loads**, everywhere, deleting the rest, if the mod is missing or its number is lowered. Never turn it on by default.
- The game splits at most 128 off a stack in one move. Use `Stock.Portion`.
- An exception in `Tick.Pre` five times in a minute switches the whole mod off, and with it all protection.
- `OnLoad` only defines the box, its cores and their pieces. Anything a game patch could break starts later, in `ReliquaryServer`, and may fail alone.
- The game keeps nothing outside a base: guard the last Flame Altar around a filled box too.
- If our mod does not load, a placed box **and its contents** drop out of the world. Treat any load failure as an emergency. See `docs/findings.md`.

Consider for every change that touches items: two players at once, a disconnect mid-transfer, a server crash, a full inventory, removing a drive in use, destroying the box.

## Testing rule

Use a local server and a throwaway world. **Never the owner's real world or the G-Portal server.**

Before handing a milestone over, test the server half on a real dedicated server when one can run (see `docs/testing-linux.md`).

## Licenses

- Check the license before reusing any code. With no clear license, copy nothing.
- If we reuse code, keep its notice and credit the author in `THIRD-PARTY.md`.
- Kiln, Kiln Auto Loot and shroudlink are MIT. Kiln's `gpl/kiln-eml` is GPL and EnshroudedBlenderTools is AGPL: do not copy from those.
- Never commit or ship files or images extracted from the game.

## Art and UI

- Everything must look like it shipped with the game. Follow `docs/style-guide.md`.
- Start with an existing game chest as the placeholder. Then prefer adapting game shapes and materials.
- Tell the owner the Higgsfield credit cost and wait for an OK **before** generating anything.
- Generated models are drafts. Clean them in Blender: scale, triangle count, textures, materials.
- Show concepts and get approval before finalizing any model or UI.
- Reject anything sci-fi, glossy, neon or cartoonish.

## Code layout

- Models, textures and icons come from `art/build_models.py`. Read `art/README.md` before touching them. Their ids are in `Looks.cs`.
- Rules (grouping, search, capacity) go in plain C# with no Kiln calls, covered by offline tests.
- The window (`Client/ReliquaryWindow.cs`) holds all of Kiln's experimental window kit. `Storage.cs` and `Sockets.cs` are the only places that move stacks for players.
- Keep Kiln calls in a few small classes, so a Kiln update breaks as little as possible.
- Check that a Kiln feature is available before using it. The compiler warns with KILN121.
- Read and change items only on the game's tick thread.

## Commands

Kiln version: `0.2.0-dev.33.28`. Use the same version on the server and every client.

"Checked" commands have been run on Linux. The rest come from Kiln's docs and need a PC with the game. Run everything from the repo root.

Needs the .NET 10 SDK. `nuget.config` already points at Kiln's feed.

Build (checked):

```bash
dotnet build AncientReliquary
```

Run the offline tests, no game needed (checked). These do **not** simulate real item moves:

```bash
dotnet test AncientReliquary.Tests
```

Package for release, into `AncientReliquary/dist/` (checked):

```bash
dotnet build AncientReliquary -c Release -t:KilnPack -p:KilnPackageOutputPath=dist/
```

Copy to a local server (checked). Remove any `ancient-reliquary*.kiln` from its `kiln/mods/` first:

```bash
dotnet build AncientReliquary -t:KilnDeploy -p:KilnServer="<server folder>"
```

Run the server tests (checked). **Throwaway world only: they build a base and place chests.** Deploy the test mod, start the server, run `Before`, restart, run `After`, then `Stock`, then `Look`, then `Core`, restart, run `Reloaded_sockets`. On a fresh world run `Drops`, restart, run `Reloaded_recipes`. They need `"materialStackMultiplier": 4` in the server's `kiln/config/ancient-reliquary.json`. Results are in `kiln/logs/tests/`. Remove the test mod afterwards and never release it:

```bash
dotnet build AncientReliquary.ServerTests -t:KilnDeploy -p:KilnServer="<server folder>"
```

```bash
echo "test ancient-reliquary-servertests Before" > "<server folder>/kiln/control/t.cmd"
```

Follow the server log (from docs):

```bash
kiln logs --server "<server folder>" -f
```

List the game's item and drop table names (from docs):

```bash
kiln catalog build
```

**Run:** follow `docs/testing-linux.md`.

The Kiln version appears in the three `.csproj` files and `nuget.config`. Change all four together.

`Kiln.*` packages must come only from Kiln's feed. Keep the package source mapping in `nuget.config`.

# ED Storage

An Enshrouded mod built with Kiln (C#, .NET 10). One craftable box holds a base's items, and drives earned from Ancient constructs give it capacity. The owner maintains this alone, so favor simple, readable code that is easy to fix after a game patch.

**Status:** planning. No mod code yet. Do not write any until the owner approves `docs/plan.md`.

## Read first

- `docs/findings.md`: what Kiln can do, what is unproven, licenses
- `docs/plan.md`: current milestones and how to test them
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

V1 is one box in one base. Do not build linked boxes or Flame-level capacity yet, but do not block them: storage code takes a *list* of containers, each box has a permanent id, and one function decides capacity.

## Item safety

Items must never be lost or duplicated.

- The server decides. Clients only send requests.
- Stored items are real game stacks in a real container. Never keep our own item counts as the source of truth.
- Move with `Items.MoveChecked`. Never take-then-give: it destroys gear state.
- Merge only truly identical stacks. Show gear one by one.
- For every request, check the sender, the distance and that the target is our box. The game does not check these.
- Refuse to remove a box that holds anything, or a drive whose space is in use.
- Protection is lost on restart because entity ids change. Find the boxes and protect them again.
- Saved data carries a version number. Call `Saves.Backup` before changing the format.
- Never change the mod id, block names or item names after release. Saved items point to them.
- If our mod does not load, a placed box **and its contents** drop out of the world. Treat any load failure as an emergency. See `docs/findings.md`.

Consider for every change that touches items: two players at once, a disconnect mid-transfer, a server crash, a full inventory, removing a drive in use, destroying the box.

## Testing rule

Use a local server and a throwaway world. **Never the owner's real world or the G-Portal server.**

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

## Code layout (from milestone 1)

- Rules (grouping, search, capacity) go in plain C# with no Kiln calls, covered by offline tests.
- Keep Kiln calls in a few small classes, so a Kiln update breaks as little as possible.
- Check that a Kiln feature is available before using it. The compiler warns with KILN121.
- Read and change items only on the game's tick thread.

## Commands

Kiln version: `0.2.0-dev.33.28`. Use the same version on the server and every client.

"Checked" commands ran in a throwaway project on Linux. The rest come from Kiln's docs and need a Windows PC with the game. `<Mod>` stands for the project name, not chosen yet.

Set up a PC once (checked). Needs the .NET 10 SDK. Download the templates:

```bash
curl -fO https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/sdk/feed/flatcontainer/kiln.templates/0.2.0-dev.33.28/kiln.templates.0.2.0-dev.33.28.nupkg
```

Install them from the file, never by name:

```bash
dotnet new install ./kiln.templates.0.2.0-dev.33.28.nupkg
```

Build (checked):

```bash
dotnet build <Mod>
```

Run the offline tests, no game needed (checked). These do **not** simulate real item moves:

```bash
dotnet test <Mod>.Tests
```

Package for release (checked):

```bash
dotnet build <Mod> -c Release -t:KilnPack -p:KilnPackageOutputPath=dist/
```

Copy to a local server (from docs):

```bash
dotnet build <Mod> -t:KilnDeploy -p:KilnServer="<server folder>"
```

Run tests inside the running server (from docs):

```bash
kiln test <mod-id> --server "<server folder>"
```

Follow the server log (from docs):

```bash
kiln logs --server "<server folder>" -f
```

List the game's item and drop table names (from docs):

```bash
kiln catalog build
```

**Run:** install "Enshrouded Dedicated Server" from Steam (Library, Tools) or SteamCMD app 2278520. Unzip Kiln's server pack into its folder and start the server as usual. Then read `kiln/logs/kiln.log`.

`Kiln.*` packages must come only from Kiln's feed. Keep the package source mapping in `nuget.config`.

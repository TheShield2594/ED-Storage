# The mod's own models, textures and icons

`build_models.py` makes all of them, with Blender's Python module. No game files and no AI images go in. To change a look, change the numbers in that file.

Needs Python 3.13 and Blender's module, once:

```bash
pip install bpy
```

Build everything. The box takes about two minutes:

```bash
python art/build_models.py
```

Only one thing, with half-size textures, for a quick look:

```bash
python art/build_models.py box --draft
```

Only the icons, from the last build:

```bash
python art/build_models.py --pictures
```

The Blender files land in `art/blend/`, to open and look at. They are not kept in git, and changes made in them are lost at the next build.

## Where things go

| What | Where |
|---|---|
| Models, and coarser ones for far away | `AncientReliquary/assets/src/` |
| Textures | `AncientReliquary/assets/textures/` |
| Icons, the window's socket picture | `AncientReliquary/icons/` |
| Materials: which texture does what, how strong the glow is | `AncientReliquary/blocks/materials.json` |
| Recipe that turns the models into the game's format | `AncientReliquary/assets/cook.json` |
| List of the finished files, written by the cook | `AncientReliquary/assets/assets.json` |

Ship all of these. Never ship `assets/cooked/`: every player's launcher makes it from their own game.

## Rules

- Never change a model's id in `cook.json`, `assets.json` and `Looks.cs`. All three must match.
- After adding or renaming a model or a coarser version, write `assets.json` again. This uses the tool in Kiln's source code and any game or server folder:

```bash
python3 <kiln source>/tools/modelcook/modelcook.py --game "<server folder>" --exe "<server folder>/enshrouded_server.exe" recipe AncientReliquary/assets/cook.json --update-manifest
```

- The box must keep the size of the game's Enormous Magic Chest (1.05 × 1.00 × 0.98 m). We use that chest's collision.
- The box is bound to the skeleton all the game's chests share. Joint `j2` is the hinge at the top of the front, and the game swings it 16 degrees when the box is used. Everything in `panel` moves with it.

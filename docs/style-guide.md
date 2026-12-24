# Style guide

**Status: draft.** `reference/style/` does not exist in the repo, so this is based on official Steam screenshots, icons on the community wiki and Kiln's UI notes. Points marked **needs your screenshots** are gaps, not guesses.

## Sources

| Key | What it shows | Where |
|---|---|---|
| **S-UI** | Backpack beside a crafting station | [Steam](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1203620/ac421b730ae26e35a390c7cec7c35f3ae59ea253/ss_ac421b730ae26e35a390c7cec7c35f3ae59ea253.1920x1080.jpg) |
| **S-Dye** | Colorize Items window | [Steam](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1203620/6ec6a959480c23224b309f0d57d7eb6e1952339d/ss_6ec6a959480c23224b309f0d57d7eb6e1952339d.1920x1080.jpg) |
| **S-Hall** | Ancient hall with an orrery | [Steam](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1203620/92de763e372f286ada1eb57798c8d8106da1f31d/ss_92de763e372f286ada1eb57798c8d8106da1f31d.1920x1080.jpg) |
| **S-Gate** | Ancient gate in sunlight | [Steam](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1203620/f214fd4869c74e1f99c18b03f771e9c624814188/ss_f214fd4869c74e1f99c18b03f771e9c624814188.1920x1080.jpg) |
| **S-Sky** | Ancient platform and a construct | [Steam](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1203620/09cebe42aab81ebd2131302642adaf9736f186e2/ss_09cebe42aab81ebd2131302642adaf9736f186e2.1920x1080.jpg) |
| **W-Magic** | Magic chest icons | Wiki: [Small](https://enshrouded.wiki.gg/images/Small_Magic_Chest.png), [Huge](https://enshrouded.wiki.gg/images/Huge_Magic_Chest.png), [Enormous](https://enshrouded.wiki.gg/images/Enormous_Magic_Chest.png) |
| **W-Blocks** | Ancient building blocks | Wiki: [Stone](https://enshrouded.wiki.gg/images/Ancient_Stone_Block.png), [Circles](https://enshrouded.wiki.gg/images/Ancient_Circles_Block.png), [Beacon](https://enshrouded.wiki.gg/images/Ancient_Beacon_Block.png) |
| **W-Props** | Ancient furniture | Wiki: [Workbench](https://enshrouded.wiki.gg/images/Ancient_Workbench.png), [Wall Brazier](https://enshrouded.wiki.gg/images/Ancient_Temple_Wall_Brazier.png) |
| **W-Core** | Archaic Core and Construct Eye | Wiki: [Core](https://enshrouded.wiki.gg/images/Archaic_Core.png), [Eye](https://enshrouded.wiki.gg/images/Ancient_S.P.D.R._Construct_Eye.png) |
| **W-Con** | Ancient constructs | Wiki: [G.U.N.R.](https://enshrouded.wiki.gg/images/Ancient_G.U.N.R._Construct.png), [G.A.R.D.](https://enshrouded.wiki.gg/images/Ancient_G.A.R.D._Construct_%28Dozer%29.png) |
| **W-Log** | Ancient containers behind a lore page | Wiki: [Report 34](https://enshrouded.wiki.gg/images/Construct_Report%2C_No._34_Lore.png), [Vessel storage](https://enshrouded.wiki.gg/images/Proto_Vessel_Storage_Handover_Report_Lore.png) |
| **K-UI** | Measured UI sizes | Kiln docs, `docs/kiln/modding/game-look-ui.md` |
| **B-Tex** | Texture and mesh figures | [EnshroudedBlenderTools README](https://github.com/Baik90/EnshroudedBlenderTools) |

Game images belong to Keen Games. Link to them here; do not commit them or ship them in the mod.

## The direction in one line

**An Ancient relic that has been carried home and put to use:** dark stone, worn bronze, thin gold circles, one small warm light.

It should sit between the bronze-bound Enormous Magic Chest and the Ancient Workbench.

## The box

### Shape

- Chunky, close to a cube, and heavy at the base. *W-Magic*
- Ancient objects flare into wide curved feet and lips. Use that on the base and rim. *W-Props, W-Log*
- Decorate with circles only: overlapping rings, arcs, a round eye in the middle of the front. *W-Blocks, S-Gate, S-Hall, W-Con*
- One round feature on the front must read from across a room. Every magic chest has its ring handle there. *W-Magic*
- Drive sockets are round recesses. No rectangular bays, vents, cables, screens or buttons.
- Bevel every edge. Nothing in the references has a razor-sharp corner.

### Size

- Fit the footprint of the Enormous Magic Chest, so it is still furniture.
- Measured from the game's collision for that chest: about 1.05 wide, 1.00 high, 0.98 m deep.

### Materials

| Part | Material | Source |
|---|---|---|
| Body, about 60% | Dark blue-grey stone, matte, fine surface texture | W-Blocks, S-Gate |
| Frame, about 30% | Aged bronze, brighter on worn edges, dark in the recesses | W-Props, W-Con |
| Inlay, under 10% | Thin raised gold lines in rings and arcs | S-Gate, W-Blocks |
| Light, under 5% | Small glowing core behind the front ring | W-Core, S-Hall |

### Wear

- Bronze: rubbed bright on edges, brown to green-grey in recesses. *W-Props*
- Stone: small chips and scratches on corners, none across the middle of the inlay. *W-Blocks*
- No clean factory finish, and no heavy rust or moss. The Ancient workbench is old but kept. *W-Props*

### Colors

Sampled from the source images, so lighting is baked in. Use them for comparison and match final values beside real objects in the game.

| Use | Colors | Sampled from |
|---|---|---|
| Stone | `#0d0f0e` `#1e2122` `#2a3034` `#4b5155` | Ancient Circles Block |
| Bronze | `#312a1e` `#473d29` `#635943` `#908a72` | Ancient Workbench |
| Warm bronze and wood | `#3e3227` `#6e5133` `#84613b` `#9a8054` | Enormous Magic Chest |
| Amber light | `#95621e` `#bd8319` `#d1bc81` | Ancient Beacon Block |
| Core light | `#b97a64` `#eec8b5` `#fdf3e6` | Archaic Core |

### Glow

- **Amber to warm white.** Ancient blocks, tower windows and the Archaic Core all glow this way, and it matches the Flame. *W-Blocks, S-Sky, W-Core*
- Pale blue is Ancient too, used for lamps. Use at most one small accent. *S-Hall*
- **Avoid teal**: that marks ordinary magic chests. *W-Magic*
- **Avoid magenta**: that marks hostile construct energy. *W-Con, S-Sky*
- The light sits deep behind bronze and lights its own recess. No glowing outlines or strips along edges.
- More drives means more lit sockets, not a brighter box.

### Detail and textures

| Item | Target | Source |
|---|---|---|
| Triangles, closest view | About 1,500 to 3,000 | *Our target.* A game table has 1,182 and a stool 124 (B-Tex) |
| Detail levels | 3 to 5 | Table 5, stool 2 (B-Tex) |
| Texture size | 2048 at most | Table uses 2048 (B-Tex) |
| Maps | Color, normal, metal/roughness/occlusion, glow | B-Tex |
| Style | Realistic materials with slightly simplified, painterly detail | S-Hall, W-Magic |

Put engraving in the normal map. Model only what changes the outline.

## The drives

- Hand-sized: a dark stone and bronze ring around a small glowing core, based on the Construct Eye's split shell. *W-Core*
- Tiers differ by **shape** as well as light: more rings and more gold at higher tiers. Color alone is not enough.
- No flat rectangles, connectors, labels or numbers.

## Chosen concepts (2026-12-23)

The owner approved these on the condition that they match the style of the game. Compared with the game images listed under Sources:

**Box: matches, with changes.** [Concept](concepts/box.jpg), an AI-made draft. The proportions, circles, round front and corner frame fit. When modelling, change:

- Stone darker and without cracks, with a fine engraved surface. *W-Blocks*
- Bronze smoother and more golden-olive, without hammered dents. *W-Props*
- Feet and rim in one smooth curve instead of stepped blocks. Fewer rivets. *W-Props*
- The number of sockets follows milestone 4.

**Drives: match, with changes.** AI-made drafts, approved by the owner: [basic, one ring](concepts/core-basic.jpg) and [stronger, two crossed rings](concepts/core-strong.jpg). The smooth split shell, stepped round opening and engraved circles follow the Construct Eye. When modelling, change:

- Duller metal and more wear. The drafts are too clean and shiny. *W-Core*
- A smaller, dimmer light, deeper inside. It must not look like a camera lens or robot eye.
- Thicker rings on the stronger one, so they still show at a distance.

An earlier set was rejected: cracked boulders with bronze straps. Ancient objects are smooth and precisely made.

## Final models (milestone 6)

**Approved by the owner from the [renders](looks/models.jpg) (2026-12-24).** Not seen in the game yet.

| Thing | Look | Triangles, near to far |
|---|---|---|
| Ancient Reliquary | Bronze frame, stone panels, round front, five empty sockets under it | 3,566 / 1,595 / 540 |
| Kindled Keeping Core | One ring, amber light | 2,064 / 824 |
| Radiant Keeping Core | Two crossed rings, double circles, amber light | 2,544 / 1,016 |
| Silent Core | No ring, no light | 1,584 / 632 |
| Gatherer's Shard | Broken piece of shell with gold circles | 352 |

The sockets on the box always look empty. Showing the real cores there is not planned for v1.

## Icons

- One object, three-quarter view, transparent background, soft light from above. *W-Magic, W-Blocks*
- 256 × 256 PNG, made by `art/build_models.py`.
- Must still read at about 78 pixels, the slot size on screen. *S-UI*

## The screen

### Layout

Two framed panels side by side at 1920 × 1080. *S-UI*

- **Left:** the player's backpack, 8 columns, unchanged in order and spacing.
- **Right:** box name, search field, combined item grid (8 columns), capacity line, drive sockets.
- **Bottom:** key hints in a centered row, as in the game.

Measured from S-UI: slots are about 78 px wide and repeat every 80 px. The panels are about 730 and 960 px wide.

### Look

| Part | Rule | Source |
|---|---|---|
| Panel | Blurred game view under a dark slate-violet tint, about `#2e2e39`, with faint overlapping circles | S-UI, S-Dye |
| Frame | Thin gold line, small double-ring ornaments at opposite corners | S-UI, S-Dye |
| Title | Centered bold capitals with a fading line below | S-UI, S-Dye |
| Dividers | Thin pale lines that fade at both ends | S-UI |
| Slots | Square, slightly rough edge. Count at bottom right | S-UI |
| Slot background | The game's rarity color for that item | S-UI |
| Selected slot | White outline with a soft glow | S-UI, S-Dye |
| Scrollbar | Ornate gold handle | S-Dye |
| Main button | Slate with pointed ends and a bronze edge | S-UI |
| Have/need counts | Green when there is enough | S-UI |

### Type and sizes

- Use the game's own font through Kiln (Harmonique Display). Do not bundle a font file. *K-UI*
- Title 46, body 24, list names 25, captions 16. Buttons 49 high, other controls 47. *K-UI*
- Spacing steps: 4, 8, 12, 16, 24, 32. *K-UI*
- Use Kiln's named color tokens, never color codes in our code. One exception: the rarity colors of gear, which have no token.

### Behavior

- Keep the game's words: Backpack, Sort, Move, Back.
- Stacks combine into one total. Gear stays as separate entries, so level and perks remain visible.
- When something fails, say what happened and what moved: "Backpack full. Took 40 of 100."
- Must work with a controller.
- **Needs your screenshots:** the plain chest screen, item tooltips and a text search field. None appear in the official shots.

## Before accepting any asset

Reject it if any answer is no.

1. Placed beside an Enormous Magic Chest and an Ancient Workbench, does it look like the same artist made it?
2. Does it hold up in daylight, at night and by firelight?
3. Can you tell what it is in silhouette?
4. Is it free of anything sci-fi, glossy, neon or cartoonish?
5. Is the glow the smallest part of it?
6. Have you approved the concept?

## Screenshots to add to `reference/style/`

1. The game's chest screen with items in it, and one item tooltip.
2. Enormous Magic Chest from the front, side and at an angle, with your character beside it.
3. Ancient Workbench, Ancient Cupboard and Infusion Altar, the same way.
4. Flame Altar, by day and by night.
5. Any in-game text search field.

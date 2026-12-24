# Test on your Linux PC

This sets up a throwaway server on the same PC you play on. Never point it at your real world.

**Do not use 0.2.0.** With two boxes, or after picking up an empty one, it could switch itself off and leave boxes unprotected. 0.3.0 and later fix that.

Already checked on a real server without a player: see "Checked here" in [findings.md](findings.md). **What still needs you: everything a player sees or does.**

## 1. Get the pieces, once

You need:

- `steamcmd`
- GE-Proton in Steam's `compatibilitytools.d` folder, or Wine 10 or newer
- Linux 6.14 or newer is best. Older works with one change, noted in step 2

Download Kiln's server tools:

```bash
mkdir -p ~/reliquary-test && cd ~/reliquary-test
curl -fO https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/runtime/kilnctl
curl -fO https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/runtime/kiln-runtime-0.2.0-dev.33.28.zip
chmod +x kilnctl
```

Download the [Kiln Launcher](https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/linux/kiln-launcher_0.2.0-dev.33.28_amd64.AppImage) for your own game. Open it and let it install Kiln.

## 2. Make the server, once

Create it. Add `--wine system` at the end if you use Wine instead of GE-Proton:

```bash
./kilnctl init reliquary-test --dir ~/reliquary-test/server --port 15637
```

On a kernel older than 6.14, set `require_ntsync = false` in `~/.config/kiln/instances/reliquary-test.toml`.

Download the game server, about 8 GB:

```bash
./kilnctl install reliquary-test
```

Set up Wine for it:

```bash
./kilnctl prefix reliquary-test
```

Install Kiln into it:

```bash
./kilnctl deploy reliquary-test --bundle kiln-runtime-0.2.0-dev.33.28.zip
```

Open `~/reliquary-test/server/enshrouded_server.json`:

- Your join passwords are there. Use the Admin one.
- **Change `"enableTextChat": false` to `true`.** Without it you cannot type any `/reliquary` command and see no message from the mod. Older versions of this guide left this out.

## 3. Install the mod

Use `ancient-reliquary-0.7.1.kiln`, or build it with the package command in `CLAUDE.md`.

- **Server:** copy it to `~/reliquary-test/server/kiln/mods/`. Delete any older `ancient-reliquary` file there.
- **Your game:** add the same file in the Kiln Launcher. Then start the game from the launcher: it first builds our models from your own game files. That needs a moment, once per version.

## 4. Does it load?

Start the server:

```bash
./kilnctl start reliquary-test
```

Look for our two lines:

```bash
grep "Ancient Reliquary" ~/reliquary-test/server/kiln/logs/kiln.log
```

| Check | Pass |
|---|---|
| Server log | `Ancient Reliquary 0.7.1 loaded on the dedicated server.` and `ready. Boxes are protected and may be filled.` |
| Start the game from the launcher, reach the main menu, then read `kiln/logs/kiln.log` in the game's folder | `Ancient Reliquary 0.7.1 loaded on the game client.` |
| In the game: Join, Dedicated server, search for `127.0.0.1` | You get in |
| Stop the server, start it again, rejoin | Same lines, no errors, same world |

Stop it with:

```bash
./kilnctl stop reliquary-test
```

## 5. Milestone 2 test

Start the server again:

```bash
./kilnctl start reliquary-test
```

**Since 0.4.0 the box holds nothing without a core.** As admin, type `/reliquary give radiant 5` in chat and set all five first, as in part 7.

Join with the **Admin** password. Place a Flame Altar and a Workbench, and craft the **Ancient Reliquary** there from 20 Stone, 10 Wood Logs and 10 Metal Scraps. Place it inside the base.

| # | Do this | Pass |
|---|---|---|
| 1 | Open the box and close our window with Esc | The normal chest screen is there. You can scroll to the last slots. Sorting is refused, with a message: that is new and intended |
| 2 | Put in a worn, upgraded weapon with a gem, and some materials. Note its stats. Restart the server, rejoin, take the weapon out | Level, perks, gem and durability are the same |
| 3 | Pick up the box while it holds something | Refused, with a chat message. The items are still in it |
| 4 | Pick up or abandon the Flame Altar while the box holds something | Refused, with a chat message |
| 5 | Craft something whose materials are only in the box | It works and takes exactly those materials |
| 6 | Look for an upgrade option on the box and try it | None, or refused |
| 7 | Fill your backpack, then take a stack out of the box | What does not fit stays in the box |
| 8 | Place a few normal chests in the base and type `/reliquary empty` in chat | Everything moves to the chests |
| 9 | Take a core from the chests into your backpack. Pick up the Flame Altar and try to set the core | Refused, with a message that no Flame Altar covers the box |
| 10 | Place the altar again, set the core, then take it out | Both work |
| 11 | Pick up the empty box, place it again, and set a core for the next tests | It works |

Do test 3 with something you can afford to lose: nobody, including Kiln's authors, has seen it run with a real player yet.

If a friend can join: both grab the same stack at the same moment. One of you gets it, and there is no copy.

Optional, to measure what a crash can cost: take a stack from the box, then at once run this and start the server again. Tell me where the stack is: box, backpack, both or neither.

```bash
for p in $(pgrep -f enshrouded_server.exe); do [ /proc/$p/cwd -ef ~/reliquary-test/server ] && kill -9 $p; done
```

If anything fails, send me both `kiln.log` files.

## 6. Milestone 3 test

Put wood in the box as several stacks, plus a few other items and two weapons of the same kind.

| # | Do this | Pass |
|---|---|---|
| 1 | Open the box | Our window opens over the chest screen, with icons. If not, type `/reliquary open` in chat and tell me |
| 2 | Look at the wood and the two weapons | Wood is one entry with the total. The weapons are separate |
| 3 | Type part of a name in the search field | Only matching items stay |
| 4 | Choose the wood, set an amount, Withdraw. Then Withdraw all | You get exactly that many, and the totals fit |
| 5 | Deposit one item, then use Deposit matching | Only items the box already holds go in. Your worn gear and action bar stay |
| 6 | Fill your backpack and withdraw | "Backpack full. Took X of Y." The rest stays in the box |
| 7 | Move an upgraded weapon in and out | Level, perks, gem and durability are the same |
| 8 | Close our window with Esc, then press Open beside the chest | It comes back |
| 9 | Open a normal chest | Nothing of ours shows |
| 10 | Use only a controller | You can reach everything |

With a friend: both open the box and withdraw the same item at once. Together you get what was there, no more.

## 7. Milestone 4 test

Start with a new, empty box. As admin, type `/reliquary give kindled 2` and `/reliquary give radiant` in chat.

| # | Do this | Pass |
|---|---|---|
| 1 | Open the box and deposit something | "0 of 0 stacks", and nothing goes in |
| 2 | Choose an empty socket at the bottom right | The best core in your backpack goes in. If the window fails, use `/reliquary addcore` |
| 3 | Set a Kindled core alone and store more than 12 stacks | It stops at 12 and says another core would make room |
| 4 | Choose the socket to take that core out | Refused. It says how many stacks must go first |
| 5 | Choose the Radiant core in your backpack, then the filled socket | They swap, and the room is 23 |
| 6 | Set a second core, then take one out while the rest still fits | It comes out |
| 7 | Close our window with Esc. On the game's chest screen, try to drag a core out of the last slots | Refused, with a chat message |
| 8 | Same screen, with a full box: drag an item in | Refused |
| 9 | Same screen, with room left: drag one item in, take one out | Both work. Quick deposit and sort are refused |
| 10 | Craft at a station with materials only in the box | It works, and the cores stay |
| 11 | Restart the server | Cores and items are as before |

**A box from 0.3.0** keeps its items. It takes nothing new until its cores have room for them.

## 8. Milestone 5 test

Use a world where nobody has held a shard, and do not type `/reliquary give shard` or `silent` before test 3.

| # | Do this | Pass |
|---|---|---|
| 1 | Look for the Keeping Cores in the Workbench's menu | They are not there, or are shown as locked |
| 2 | Kill the last big enemy of a Hollow Halls | 3 Gatherer's Shards lie by the body. You can see them and pick them up |
| 3 | Pick them up and wait a few seconds | A chat message, and the Kindled Keeping Core is in the Workbench's menu for everyone |
| 4 | Craft it | It takes 3 shards, 5 Metal Scraps and 10 Stone, also straight from the box |
| 5 | Type `/reliquary give silent` | The recipe of the Radiant Keeping Core opens |
| 6 | Restart the server | Both recipes are still there |
| 7 | If your character is strong enough: kill Ancient constructs | Some leave a shard, a few a Silent Core |

No time for a dungeon? Do tests 1 and 3 with `/reliquary give shard 3`. If the recipes never open, `/reliquary recipes` opens both. Tell me if you needed it.

## 9. Milestone 6 test

Nobody has seen our models in the game yet. If you only have time for one thing, do test 1.

| # | Do this | Pass |
|---|---|---|
| 1 | Place the box | It looks like the [pictures](looks/models.jpg), not like a magic chest |
| 2 | Look at the see-through preview before placing it | Same shape, and it stands on the floor |
| 3 | Open and close it | The front swings out at the bottom and back again |
| 4 | Walk around it, touch it, stand on it | You are stopped where the box is, no gap and no invisible wall |
| 5 | Walk 50 m away and back | It gets simpler far away without a visible jump or hole |
| 6 | Look at it at noon, at night and by firelight, next to an Enormous Magic Chest | It fits in. The light is small, not glaring |
| 7 | Type `/reliquary give` with `kindled`, `radiant`, `silent` and `shard` | Four different icons, easy to tell apart |
| 8 | Drop each one on the ground | You see our small models |
| 9 | Open the box's window | Five bronze rings at the bottom right. A set core sits inside its ring. Gear has colored slots |
| 10 | A box you placed with 0.5.0 | It has the new look and all its items |

**If the box still looks like a magic chest,** or is invisible, your items are safe: only the look failed. Send me the game's `kiln.log` and a screenshot.

Screenshots of tests 1, 6 and 9 help me most.

## 10. Milestone 7 test: two players

Both of you need Kiln and the mod. Your friend can join your PC over your home network if you replace `"ip": "127.0.0.1"` in `enshrouded_server.json` with your PC's address there. Use things you can afford to lose, and count them before and after.

| # | Do this | Pass |
|---|---|---|
| 1 | Your friend tries to join without the mod | Refused, and the message names Ancient Reliquary |
| 2 | Both open the box | Both see the same. What one takes out disappears for the other within about a second |
| 3 | Put exactly 100 wood in. Both withdraw all of it at the same moment | Together you have 100 |
| 4 | One deposits wood while the other withdraws wood | The total fits |
| 5 | Both take the same upgraded weapon at the same moment | One gets it. The other reads that it is no longer there |
| 6 | One moves a lot of items, the other tries to take out a core | "Someone else is moving things here", or it works afterwards. Nothing is lost |
| 7 | Deposit a full backpack and kill your game while it runs: `pkill -9 -f enshrouded.exe`. Join again | Every item is in the box or in the backpack, never both |
| 8 | Withdraw and walk away more than 10 m at once | It stops. What did not move is still in the box |
| 9 | One picks up an empty box while the other has it open | The other's window closes. No error |
| 10 | Both craft at different stations from the box, with material for only one | One gets the item |
| 11 | Your friend, without admin rights, types `/reliquary give radiant` | Refused |

**The crash test,** to learn what a server crash can cost: note what is in the box and in your backpack. Take out one stack and at once run:

```bash
for p in $(pgrep -f enshrouded_server.exe); do [ /proc/$p/cwd -ef ~/reliquary-test/server ] && kill -9 $p; done
```

Start the server, join, and tell me where the stack is: box, backpack, both or neither. Do it three times. The game saves boxes and backpacks separately, so "both" or "neither" is possible, as with the game's own chests. I want to know how often.

When all of this passes, go on with [install.md](install.md).

### Optional: bigger stacks

**Throwaway world only.** Set `"materialStackMultiplier": 4` in `~/reliquary-test/server/kiln/config/ancient-reliquary.json` and restart the server. Materials then stack 4 times higher everywhere.

If that world ever starts without the mod, or with a lower number, the game deletes everything above the normal size in every chest. `/reliquary bigstacks` lists such stacks, but only in loaded chests and on players who are online.

## If the box ever vanishes

This happens when the server ran without the mod. Stop the server first. Then it depends on what ran:

- **Kiln ran, but our mod was missing or failed:** Kiln copied the world just before. Go on below.
- **Kiln did not run either** (no new lines in `kiln/logs/kiln.log`): there is no copy of that moment. A folder found below would be older than you think. Use your own backup.

1. Put the mod back in `kiln/mods/`.
2. Go to the server folder and find the newest copy. **Its name is the time it was made: check that it fits.**

```bash
ls -d kiln/backups/new-build/*-missing-mods
```

3. Move the damaged world aside:

```bash
mv savegame savegame-damaged && mv kiln/data/worlds kiln/data/worlds-damaged
```

4. Put the copy in its place, with that folder's name instead of `<copy>`:

```bash
cp -a <copy>/savegame savegame && cp -a <copy>/kiln-worlds kiln/data/worlds
```

5. Start the server. When everything is back, you can delete the two `-damaged` folders.

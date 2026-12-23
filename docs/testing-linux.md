# Test on your Linux PC

This sets up a throwaway server on the same PC you play on. Never point it at your real world.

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

Your join passwords are in `~/reliquary-test/server/enshrouded_server.json`. Use the Admin one.

## 3. Install the mod

Use `ancient-reliquary-0.2.0.kiln`, or build it with the package command in `CLAUDE.md`.

- **Server:** copy it to `~/reliquary-test/server/kiln/mods/`. Delete any older `ancient-reliquary` file there.
- **Your game:** add the same file in the Kiln Launcher.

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
| Server log | `Ancient Reliquary 0.2.0 loaded on the dedicated server.` and `the world is running.` |
| Start the game from the launcher, reach the main menu, then read `kiln/logs/kiln.log` in the game's folder | `Ancient Reliquary 0.2.0 loaded on the game client.` |
| In the game: Join, Dedicated server, search for `127.0.0.1` | You get in |
| Stop the server, start it again, rejoin | Same lines, no errors, same world |

Stop it with:

```bash
./kilnctl stop reliquary-test
```

## 5. Milestone 2 test

Join with the **Admin** password. Place a Flame Altar and a Workbench, and craft the **Ancient Reliquary** there from 5 Wood Logs. Place it inside the base. It looks like the Enormous Magic Chest for now.

| # | Do this | Pass |
|---|---|---|
| 1 | Open the box | Its title is "Ancient Reliquary". You can reach all 120 slots, sort works |
| 2 | Put in a worn, upgraded weapon with a gem, and some materials. Note its stats. Restart the server, rejoin, take the weapon out | Level, perks, gem and durability are the same |
| 3 | Pick up the box while it holds something | Refused, with a chat message. The items are still in it |
| 4 | Pick up or abandon the Flame Altar while the box holds something | Refused, with a chat message |
| 5 | Craft something whose materials are only in the box | It works and takes exactly those materials |
| 6 | Look for an upgrade option on the box and try it | None, or refused |
| 7 | Fill your backpack, then take a stack out of the box | What does not fit stays in the box |
| 8 | Place a few normal chests in the base and type `/reliquary empty` in chat | Everything moves to the chests |
| 9 | Pick up the empty box, place it again | It works |

Do test 3 with something you can afford to lose: nobody, including Kiln's authors, has seen it run with a real player yet.

If a friend can join: both grab the same stack at the same moment. One of you gets it, and there is no copy.

Optional, to measure what a crash can cost: take a stack from the box, then at once run this and start the server again. Tell me where the stack is: box, backpack, both or neither.

```bash
pkill -9 -f enshrouded_server.exe
```

If anything fails, send me both `kiln.log` files.

## If the box ever vanishes

This happens when the server ran without the mod. Kiln copied the world first.

1. Stop the server.
2. Put the mod back in `kiln/mods/`.
3. Go to the server folder and find the newest copy:

```bash
ls -d kiln/backups/new-build/*-missing-mods
```

4. Put it back, with that folder's name in place of `<copy>`:

```bash
cp -a <copy>/savegame/. savegame/ && cp -a <copy>/kiln-worlds/. kiln/data/worlds/
```

5. Start the server.

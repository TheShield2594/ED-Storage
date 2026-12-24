# Install on G-Portal and for friends

**Not before the local tests in [testing-linux.md](testing-linux.md) pass.** This mod changes the world: once a box stands in it, the server must always start with Kiln and this mod. If it ever starts without them, the box **and everything in it** is gone from the world, until you restore a backup.

Everyone needs the same two versions:

| What | Version |
|---|---|
| Kiln | 0.2.0-dev.33.28 |
| Ancient Reliquary | 0.7.1, the file `ancient-reliquary-0.7.1.kiln` |

Decline Kiln updates in the launcher until you update the server too.

## For friends

1. Install the Kiln Launcher: [Windows](https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/windows/kiln-launcher_0.2.0-dev.33.28_x64-setup.exe) or [Linux](https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/linux/kiln-launcher_0.2.0-dev.33.28_amd64.AppImage).
2. Open it. It finds the game by itself. Choose **Install** for Kiln.
3. Drag `ancient-reliquary-0.7.1.kiln` onto the launcher's window. It says "Added and switched on".
4. Press **Play** in the launcher, every time. The first start takes longer, because it builds the box's look from your own game.
5. Join the server as usual.

| You see | Do this |
|---|---|
| The server refuses you and names Ancient Reliquary | You have no mod, or another version. Repeat step 3 with the file from the server's owner |
| The server refuses you and asks for Kiln | You started the game without the launcher |
| The box looks like a magic chest | Your items are safe. Close the game and press Play in the launcher again |

## For the server's owner: G-Portal

Players have reported Kiln working on G-Portal. We have not tried it, and neither have Kiln's authors. So do part A first, with nothing at stake.

**A backup** below always means both folders, downloaded while the server is stopped: `savegame` and, once Kiln has run there, `kiln/data/worlds`. The first is the world, the second is what Kiln noted about it.

### A. Does it run there?

1. Tell your friends the server is down for a while, and stop it in the G-Portal panel.
2. Connect with FTP, using the login from the panel. **Download the whole `savegame` folder and `enshrouded_server.json` to your PC.** Keep that copy.
3. Use a throwaway world: in `enshrouded_server.json`, change `"saveDirectory": "./savegame"` to `"./savegame-test"`. If the panel does not let you, stop here and tell me. Do not go on with the real world.
4. Set `"enableTextChat": true` there as well. Without it nobody can type commands or see the mod's messages.
5. Download Kiln's [server pack](https://frostdev.io/kiln/downloads/0.2.0-dev.33.28/runtime/kiln-server-0.2.0-dev.33.28.zip) (137 MB) and unzip it on your PC. It has no `.exe` files, which G-Portal blocks.
6. Upload `dinput8.dll` and the whole `kiln` folder into the folder with the game server's files, where `enshrouded_server.json` is.
7. Upload `ancient-reliquary-0.7.1.kiln` into `kiln/mods/`.
8. Start the server, wait two minutes, then open `kiln/logs/kiln.log` over FTP. Look for these lines:

| Line | Means |
|---|---|
| `build ...: verified` | Kiln knows this version of the game |
| `Ancient Reliquary 0.7.1 loaded on the dedicated server.` | The mod runs |
| `Ancient Reliquary: ready. Boxes are protected and may be filled.` | Ready to join. It comes a little after the others |

**All three must be there, and no line with `EMERGENCY`, `Off on this game version` or `NOT`** from Ancient Reliquary. What to do if there is one:

- **`EMERGENCY`: stop the server at once.** Boxes, cores or big stacks are already missing from the running world, and every save makes that final. Follow [If the box vanished](#if-the-box-vanished), and send me the log. This holds for every start, also after an update.
- **`Off on this game version` or `NOT`:** nothing is lost yet, but the Flame Altar around a filled box may no longer be held. Without its altar, a box and its items are gone at the next restart. So:
  1. Have everyone else leave, and stay away until the boxes are empty or the mod works fully again. Leave all Flame Altars alone and put nothing into a box.
  2. Type `/reliquary list`, then `/reliquary empty 1` for box 1, `/reliquary empty 2` for box 2 and so on. If the commands refuse, go to every box you placed and take everything out by hand, cores too. Open each one again to check that it is empty.
  3. If neither works, stop the server and leave it off. The items are still in the saved world, but only a version of Kiln or the mod that works can get them out. Make a backup now, and do not start the server without one.
  4. Send me the log.

If there is no `kiln.log` at all, ask G-Portal's support to set `WINEDLLOVERRIDES` to `dinput8=n,b`.

9. Join, place a box, set a core, put something in. Restart the server **from the panel** and check that it is all still there.
10. Restart once more, and check in the FTP folder that `dinput8.dll` and `kiln` are still there. A host that cleans up its files would cost you the box.

### B. The real world

Only when part A worked, and all tests with a friend passed.

1. Stop the server and make a fresh backup.
2. Change `"saveDirectory"` back to `"./savegame"`.
3. In `kiln/config/`, make sure `ancient-reliquary.json` says `"materialStackMultiplier": 1`, or is not there.
4. Start the server, read the log as above, and tell your friends to use the launcher from now on.

### Every time there is a game update

1. Turn off automatic updates in the panel, if G-Portal offers that. **I do not know whether it does.**
2. Only if you ever raised stack sizes: check for big stacks, because if Kiln does not work on the new version they are cut and the rest is gone. `/reliquary bigstacks` sees only players who are online and chests that are loaded, so:
   - Have every player who ever held a big stack join. From now on nobody moves items, except to split what the command lists.
   - Go to each base with chests, type `/reliquary bigstacks` there and split what it lists in chests and backpacks. Repeat until it lists nothing more in either: half of a big stack can still be too big. What it lists in a reliquary is split when you empty that one.
   - Type it once more with everyone still online. **Nobody leaves while it still lists a backpack.** Once it lists none, the others leave at once, without touching their items. Anyone who did move something is checked again first.
   - If you could not check every player and every chest, do not update yet.
3. **Have everyone else leave, and stay away until the update is done.** Anybody still playing could put things back into a box you have just emptied, and lose them.
4. Before updating: as admin, type `/reliquary list`, then `/reliquary empty 1` for box 1, `/reliquary empty 2` for box 2 and so on. Everything moves into the normal chests of that box's base. If you ever raised stack sizes, go to each base with chests once more: `/reliquary bigstacks` must find nothing at all there.
5. As the very last thing, type `/reliquary list` again: every box must show 0 stacks and 0 cores. Stop the server right after that, and make a backup.
6. Update the game, then Kiln when a version for it is out, on the server and at everyone's PC.
7. Read `kiln.log` as in part A. The box may be filled again only when all three lines are there and none of the bad ones. At `EMERGENCY`, stop the server at once, as described there.

Never use the panel's "reinstall" while a box is filled. It may remove Kiln.

### Taking the mod out for good

1. Empty every box as above and pick it up. `/reliquary list` must then say that none is placed.
2. If you ever raised stack sizes: `/reliquary bigstacks` must find nothing. **It only sees players who are online and chests that are loaded.** So check every player and every base as in step 2 of a game update. Whoever is not checked can lose items.
3. Have everyone else leave and stay away. As the very last thing, `/reliquary list` must still say that none is placed.
4. Stop the server, make a backup, then delete the mod's file from `kiln/mods/`. Cores and shards that are left turn into "missing" items.

### Who may use the box

Everyone near it whose role may open chests: `canAccessInventories` of their group in `enshrouded_server.json`, the same right the game's own chests ask for. Everybody else is refused.

### If the box vanished

Stop the server **at once** and do not start it again. Put the mod back, move both folders aside and put in their place the ones from your newest backup, then start. If the log said `EMERGENCY` with the mod in place, starting again does not help: put the backup back, but leave the server off until there is a version of Kiln or the mod that works. Kiln also makes a copy by itself when it runs without our mod, see [testing-linux.md](testing-linux.md#if-the-box-ever-vanishes). Without Kiln there is no such copy: yours is the only one.

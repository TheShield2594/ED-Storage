# Test on your Linux PC

This sets up a throwaway server on the same PC you play on. Never point it at your real world.

Already checked without the game client: a real Enshrouded server (exe build known to Kiln as `8fbc801b...`) loaded the mod, saved, and loaded it again on the same world. **What still needs you: the mod in your own game, and joining the server.**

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

Use `ancient-reliquary-0.1.0.kiln`, or build it with the package command in `CLAUDE.md`.

- **Server:** copy it to `~/reliquary-test/server/kiln/mods/`. Keep only one version there.
- **Your game:** add the same file in the Kiln Launcher.

## 4. Milestone 1 test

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
| Server log | `Ancient Reliquary 0.1.0 loaded on the dedicated server.` and `the world is running.` |
| Start the game from the launcher, reach the main menu, then read `kiln/logs/kiln.log` in the game's folder | `Ancient Reliquary 0.1.0 loaded on the game client.` |
| In the game: Join, Dedicated server, search for `127.0.0.1` | You get in |
| Stop the server, start it again, rejoin | Same lines, no errors, same world |

Stop it with:

```bash
./kilnctl stop reliquary-test
```

If anything fails, send me both `kiln.log` files.

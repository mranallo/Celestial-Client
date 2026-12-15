# Celestial Client

A clean, lightweight PvP client for Minecraft Bedrock Edition. Celestial adds a customizable HUD, music playlists, cosmetics and texture pack previews. Minecraft Bedrock is required and installed separately.

## Windows 11

[Download Celestial.exe](https://github.com/mranallo/Celestial-Client/releases/latest/download/Celestial.exe) · [Release notes](https://github.com/mranallo/Celestial-Client/releases/latest) · [Windows guide](windows/README.md)

1. Save and open **Celestial.exe**. Only the updater needs the accompanying `Celestial.release` file.
2. Select **Launch game** and keep Celestial open while playing.
3. Press **K** in a world to open the Celestial Menu.

The Windows launcher checks for signed updates at startup and every hour. Reopen Celestial to use a downloaded update. The Windows executable has no Authenticode publisher signature.

## Linux

Celestial launches an existing game installation, draws a click-through HUD, and includes an optional world behavior pack for PvP combos.

### Start

Run `./build/celestial` or select **Celestial Client** from the desktop app menu after installation. Module switches save automatically. Ctrl+Enter launches the game and Ctrl+Q closes Celestial.

1. Follow the [Linux Bedrock Launcher setup guide](https://mcpelauncher.readthedocs.io/en/latest/getting_started/index.html) and complete game setup there. Celestial looks for `mcpelauncher-client` on PATH. For a custom installation set `CELESTIAL_LAUNCHER` to the game client executable.
2. Select **Launch game** to start the newest installed compatible version directly with your standard Bedrock data directory, or **Attach HUD** for an already running game. Keep Celestial open. **Stop HUD** ends monitoring. The timer starts on attachment.
3. The overlay targets Omarchy with layer shell and a focused XWayland game. Native Wayland game windows are unsupported. If the X11 class differs, set `CELESTIAL_GAME_CLASS` to the game window's WM_CLASS class when starting Celestial. The HUD sits at the upper left of the active display, so fullscreen works best.
4. FPS estimates XDamage update batches over one second. Compositor batching, partial redraws or missing notifications can skew the number or leave it at zero. It does not measure engine frames. While Minecraft has focus and its X11 cursor has been transparent for 350 ms, Celestial samples movement keys and mouse buttons every 8 ms. Very brief taps may be missed. This approximates mouse capture. A hidden cursor outside gameplay can show the overlay, and modes with a visible cursor can hide it. Input stays in memory. Peak tracks the highest left CPS since attachment.

## Confirmed PvP combos

Find the optional combo pack at `build/Celestial.mcpack`. Import it into Bedrock and activate it in the world's Behavior Packs settings. If file association is unavailable, extract the archive into its own folder inside the game's development_behavior_packs directory. The manifest must be directly inside that folder. Targets Bedrock 1.21.90+ with @minecraft/server 2.0.0.

The [Bedrock damage event](https://learn.microsoft.com/en-us/minecraft/creator/scriptapi/minecraft/server/worldafterevents?view=minecraft-bedrock-stable) drives the action bar. Consecutive damaging melee hits against one player count until you take damage, switch targets or go 60 game ticks without another hit. Other action bar displays may conflict. The world host must activate the pack. It cannot count hits on unrelated public servers.

## Build and test

Use CMake, a C++17 compiler, Qt 6 base, declarative, SVG and Wayland, LayerShellQt, libX11, libXdamage, libXfixes, libarchive, Python 3 and Node 22.7+.

```sh
bin/test
cmake --install build --prefix "$HOME/.local"
```

Tests cover the offscreen launcher, HUD visibility and rolling counters, and combo rules. Verify overlay placement, FPS and combat events in a real game before relying on them.

## Linux updates

The installed Linux launcher checks the selected release feed at startup and hourly. Use **Updates** to set the repository or clear the address to turn off checks. Signed Linux updates are staged in the user data directory and run on the next launch. Direct CMake build launches keep running the development binary. The Linux package requires the same system libraries as a local build.

For the release maintainer, run `bin/linux-release` after building and then `python3 -B tests/linux-updates.py`. The packager requires the original signing key. The local outputs are `build/Celestial-linux-x86_64.zip` and `build/Celestial-linux-x86_64.release`. The Windows publishing helper handles only the Windows files. Linux updates require attaching both Linux assets to the same release.

## Bedrock 1.21.114.1 text input on this machine

The local game wrapper selects Linux runtime 1.7.6 when Celestial passes the game directory for 1.21.114.1. Other versions retain the default runtime. This works around [upstream issue 2034](https://github.com/minecraft-linux/mcpelauncher-manifest/issues/2034). The compatibility runtime lives under `~/.local/opt/bedrock/compat-1.7.6` alongside a backup of the original wrapper. This machine-specific setup is separate from the Celestial build.

## Celestial Menu

Press **K** during mouse-controlled gameplay to open the menu. It uses the same Minecraft focus and hidden-cursor check as the HUD, including when all modules are off. A visible cursor in chat or a menu normally prevents activation. This is a desktop overlay and cannot read Bedrock's actual world state. Opening it transfers keyboard focus away from the game, which can bring up Bedrock's pause screen. Multiplayer continues running.

- **Modules** groups the HUD modules by Performance, Input and Session. Click a row to toggle it or its three dots to edit its layout. Settings are shared with the launcher.
- **Layout** lets you drag any module and scroll over it to resize from 50% to 250%. Dimmed modules are disabled. Click the module name to cycle through overlapping modules. Use the minus and plus buttons for precise sizing, Reset to restore the selected module, and the arrow to move the toolbar. Positions and scales save automatically.
- **Cosmetics** offers Celestial Logo, Launcher Banner, Solar, Button, and two animated GIFs, Happy Cat and [Pop Cat](https://tenor.com/view/popcat-cat-gif-22048751). Select a design or Remove cape from K → Cosmetics. The choice is saved and sent directly to the running renderer.

Press **K** to close from any page. **Esc** goes back one page or closes the main menu. Bedrock controls the separate combo pack's action bar.

### Button

Choose **Texture Packs → Celestial PvP · Button → Preview** to see the 16× claw blades, cat armor, matching Button totem and aurora sky. Enable the pack before launching Minecraft. The photo cape is a separate choice in **Cosmetics** and works with other texture packs too.

### Local capes

The selected design is drawn on the local player in third person. Unequip any existing Bedrock cape or elytra to see it. The setting does not grant an account cape or send it to other players. A world or server resource pack that overrides the player definition may prevent the cape from appearing.

Celestial builds a local resource pack from the installed player definition and its artwork. The pack remains active even with no cape selected so the transparent texture can be replaced in game. Celestial passes its x86-64 Linux renderer extension to MCPELauncher only for games started through Celestial. The extension uses the game-window swap callback and OpenGL ES 3.1 to locate the marked cape atlas and upload the selected design. Other launchers, renderers or resource packs may not support live changes. The extended build requires GCC and EGL/GLES headers.

Open K → Cosmetics and click a design or Remove cape. Close the menu to view the result in third person. No sneak gesture is required.

### Local chat badges

Use **Chat** in the launcher to save a comma-separated list of exact gamertags, then launch Bedrock. The local resource pack adds a pulsing blue [CELESTIAL] label for listed names in the HUD and chat history. It matches `<Name> message` and `Name: message` without changing the displayed message. Clear and save the list to disable on next launch. The badge is a local annotation. It does not detect installed clients or alter network messages. Custom server formatting and alternative chat screens can prevent matching.

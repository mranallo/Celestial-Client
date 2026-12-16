# Celestial for Windows 11

Send only Celestial.exe. It is a portable Windows Forms app targeting .NET Framework 4.8. It uses the registered Minecraft URI and requires a separately installed, licensed Minecraft for Windows. The file is unsigned.

1. Save Celestial.exe to a folder you can find again and double-click it.
2. Click Launch game. Keep Celestial open while you play.
3. Press **K** in a world to open the Celestial Menu. Pick **Modules**, **Layout**, **Cosmetics** or the music note. Press **Esc** to return to the menu or **K** to resume. The search field accepts normal typing.
4. Use the three dots beside a module to edit its position and size. Scroll or use the minus and plus buttons to resize from 50% to 250%. The toolbar can move between the top and bottom edges.
5. In **Texture Packs**, preview Eclipse, Solar and Button or import your own pack. With Minecraft closed, enable a single texture pack. When the launcher cannot identify one Bedrock profile, import using **Open in game** and manage Global Resources in Minecraft.
6. When the Bedrock profile is available the launcher installs the fixed badge pack at launch. Only the Linux edition has a gamertag editor. Bedrock updates may change the supported UI bindings.

Use **Color Theme** below the K menu or Modules to select one of six palettes. Your choice saves immediately and also colors the HUD and Layout preview.

Choose **K → Modules → Next** or scroll the launcher list to enable the [six optional HUD modules](../README.md#optional-hud-modules). Crosshair, Local clock, System RAM, Ctrl / Shift, Left CPS graph and FPS graph all start off.

Click the preview next to **Crosshair** to cycle through Split, Dot, Plus, Ring, Box and T. The toggle hides or restores Bedrock's crosshair through the existing visual pack. If Bedrock keeps the old crosshair, rejoin the world or launch the game through Celestial again.

Open **Visuals** or **K → Modules → Visuals / Camera** to change the [13 visual modules](../README.md#visual-modules). Choices save automatically. Sword pose, hurt color, Low Fire and glint color load on world entry. Native video and camera settings apply on the next game launch. Sword blocking is cosmetic. Both responds to sneaking and Bedrock item use, which some swords do not trigger on right-click.

The HUD uses foreground process and hidden cursor checks to approximate gameplay. Fullscreen presentation and cursor behavior require verification on Windows. Try windowed mode if the HUD is hidden. Input checks cover movement, space, Ctrl, Shift, mouse buttons and the menu key during gameplay. The app stores module layout and color under %LOCALAPPDATA%\\CelestialClient. A replacement executable can reuse those preferences.

## Build on Linux

Run `windows/test.sh` from the project checkout with the Linux project's Qt development dependencies, ImageMagick, curl, unzip, Python 3 and .NET 10 runtime plus Python cryptography. The script downloads pinned Microsoft compiler and reference packages, checks hashes, generates the pack and builds `build/win/Celestial.exe`. To change the baked-in list, run `CELESTIAL_BADGES='TechnoLion44,AnotherName' windows/test.sh` and bump the resource pack version before distributing a revised pack. This list is visible to recipients. It does not verify client identity or sync changes.

Before wider distribution, test the Windows executable against an installed retail game, including input in chat, window switching, layout persistence, multiple display scales and resource pack activation. The Windows implementation differs from Linux as described below.

## Button

Choose **Texture Packs → Celestial PvP · Button → Preview** to see the 16× claw blades, cat armor, matching Button totem and aurora sky. Enable the pack before launching Minecraft. The photo cape is a separate choice in **Cosmetics** and works with other texture packs too.

## Frame rate and cosmetics

FPS uses the bundled Intel PresentMon 2.6.1 x64 console program. Its license is embedded and extracted beside the helper. The FPS tile samples Minecraft's presentation intervals over roughly half a second. Windows tracing permissions may prevent capture. The launcher doesn't request elevation. Toggle FPS off to stop the helper.

Choose Celestial Logo, Launcher Banner, Solar, Button, Happy Cat or [Pop Cat](https://tenor.com/view/popcat-cat-gif-22048751) under **Cosmetics**. On Windows, rejoin to see the selected cape after the development pack is set up. Linux can switch the texture live through its launcher extension. Windows generates a local resource pack with a render controller for third-person capes and plays both animated cat capes at 10 fps. Unequip any official cape and elytra. If prompted, select the game folder containing the player definition. Older manually imported Celestial Capes packs may need removal through Minecraft's Storage settings.

## Publishing signed releases

The first build generates a private RSA signing key at ~/.config/celestial-release/windows.pem. Back it up privately. Never share that file. The public key is embedded in the Windows program. This is separate from Windows publisher signing.

### GitHub Releases shortcut

The default release repository is [mranallo/Celestial-Client](https://github.com/mranallo/Celestial-Client). Use `windows/github-release.sh mranallo/Celestial-Client --publish` with an account that has write access. No client source code is required there. Sign in using `gh auth login --hostname github.com --web`. The helper also accepts the local GitHub CLI at `build/github/gh`.

- Run `windows/github-release.sh OWNER/REPO` to build and test locally with the download address embedded.
- Run `windows/github-release.sh OWNER/REPO --publish` to build, test, upload the two release files and verify their public downloads. This makes the Windows executable public and marks this version as latest.
- Give players the link `https://github.com/OWNER/REPO/releases/latest/download/Celestial.exe`. Increase `windows/version` for each update and publish to the same repository.

### Manual publishing

To override the built-in address, set CELESTIAL_UPDATES to your public HTTPS release directory before running windows/test.sh. With GitHub Releases, use https://github.com/OWNER/REPO/releases/latest/download. The Windows launcher also accepts a public repository URL through **Updates → Save and check**. This saves the source for that Windows user. Clearing the field turns off future online checks. Builds older than 0.7.0 with a blank feed need a one-time manual replacement.

To publish on GitHub, create a public release in the chosen repository, attach build/win/Celestial.exe and build/win/Celestial.release from the same tested build, then mark the release as latest. Keep both filenames unchanged. For each subsequent release, increment windows/version before building and use the same signing key. The build itself never publishes anything.

Celestial checks at startup and hourly while open. A verified newer copy is staged under %LOCALAPPDATA%\CelestialClient\Updates. Reopening the original executable launches that copy. The launcher verifies the signature and executable hash again before starting it. Settings and playlists remain in the same user folder. A failed download leaves the current launcher running.

## Music

Open Music and choose one of the [three playlist tabs](../README.md#music). Use **Rename** to name it or **Import music** to add local MP3, OGG Vorbis, WAV or FLAC files. Your existing playlist is in the first tab. Click a playlist song to start it. Use the row buttons to reorder or remove songs. Left restarts the current song after ten seconds or skips back earlier. Right advances, and Up and Down adjust volume. Close the player window to keep listening. If automatic discovery fails, use Choose folder to select an accessible Minecraft sounds/music directory containing Ogg Vorbis files. Set the in-game Music volume to zero to avoid overlap. The playlist stores relative paths. Audio files remain on the player's computer.

This build embeds NAudio and NVorbis. See NAudio-license.txt and NVorbis-license.txt for notices.

## Now Playing

Now Playing is enabled by default. Use Edit layout to reposition or resize the card. Both builds use assets/tracks.tsv to match Bedrock filenames to credits. The album thumbnail source URLs and Apple collection identifiers are in assets/covers/sources.txt. Unrecognized local files use the filename and an unknown artist label.

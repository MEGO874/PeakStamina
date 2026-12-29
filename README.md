# Peak Stamina

[Download for Windows x64](https://github.com/MEGO874/PeakStamina/releases/latest) · [Русский](README.ru.md) · [MIT license](LICENSE)

Peak Stamina is a single Windows executable for the Steam version of PEAK. It adds team and item markers, spectator and death lists, and a local stamina toggle. The desktop launcher is in Russian. The in-game menu is in English.

## Start

1. Close PEAK, open Steam, then run `PeakStamina.exe`.
2. Click **Запустить PEAK** to launch the game. Host or join a lobby.
3. Press **Insert** to open the menu. When you quit PEAK, let the launcher finish restoring the game files.

| Key | Action |
| --- | --- |
| Insert | Show or hide the menu |
| Esc | Close the menu |
| J | Toggle infinite stamina |
| F8 | Show or hide the overlay and both lists |

## Overlay

Drag the title bar to move the window. Adjust the display range in 25 m steps up to 1,000 m, or drag all the way left for **All**. You can independently toggle model outlines, names, distance, height difference, off-screen arrows and last living positions. Settings are stored in `%LOCALAPPDATA%\PeakStamina\overlay.ini`.

![Overlay settings preview](docs/Menu.png)

Mint indicates a living teammate. Amber **DOWN** means unconscious. Pink **LAST** marks the last known position before death. For example, `Nora [39m] +22m` means Nora is 39 m away in a straight line and 22 m above you. After death, distances are measured from the camera.

![Example player labels, item icons and spectator lists](docs/Hud.png)

## Items

Press **Insert** and open **Items**. Both icons are embedded in the EXE. These settings are independent of the player markers and their range.

| Control | What appears on screen |
| --- | --- |
| Food | A burger over food, including berries, packaged items, and mushrooms. The icon does not indicate whether an item is safe to eat. |
| Unopened luggage | A suitcase over closed luggage of all types, including cursed luggage and respawn chests. |
| Ground backpacks | A suitcase over loose packs. Worn and stored packs are excluded. |
| Item distance | Distance in meters below each icon. |

The initial item range is 100 m. Set it in 10 m steps up to 300 m or drag left to **All**. Icon size ranges from 18 to 42 px before HUD scaling. Only objects in the camera's field of view are marked, even behind terrain. Overlapping icons of the same type favor the closest item. Picked-up items and opened containers disappear from the HUD.

![Items controls with sample distances](docs/Items.png)

## Team

Open **Team** for status, range and spectator targets. Use the wheel or page buttons for larger lobbies. **Spectators** lists each observer and their target. Enable **Watching me only** to filter for observers following you. **Dead** lists all dead players separately. Empty HUD lists disappear.

The game shares remote targets through player ghosts. An unconscious player may be watching locally without a networked ghost. The overlay cannot identify that remote view. A question mark means an observer's target is unknown.

![Team tab preview](docs/Team.png)

The images show the shared interface rendered with sample data. Tests cover the interface, roster transitions, projection, stamina logic and session recovery without launching PEAK. Live multiplayer and in-game silhouette rendering have not been tested.

## Stamina

Stamina starts off each session. Enabling it stops normal stamina consumption for the local character without refilling the bar or changing maximum stamina. Disabling it preserves an active Sugar Rush. The setting follows your character across scene changes. Shortcuts are ignored while editing a text field.

## Session and recovery

The launcher temporarily registers `PeakStaminaRuntime.dll` in `ScriptingAssemblies.json` and `RuntimeInitializeOnLoads.json` and places the embedded runtime in `PEAK_Data\Managed`. Backups and a recovery journal are stored in `%LOCALAPPDATA%\PeakStamina`. The launcher restores the original files when the game exits. It leaves the game assembly, saves and network settings unchanged.

If a session ends unexpectedly, close PEAK and reopen the launcher. If another application has modified the temporary files, keep the backups and verify PEAK's files in Steam before reopening the launcher.

## Compatibility and build

The release was checked against PEAK 3.2.0, Steam build 27441198. The default installation path is `C:\Program Files (x86)\Steam\steamapps\common\PEAK`. Run `PeakStamina.exe --check` for an offline compatibility check. Exit code 0 means the check passed. The launcher rejects a changed game assembly until compatibility is reviewed and the tool is rebuilt.

Use Windows x64, .NET Framework 4.8, PowerShell and the installed Steam game libraries. Close PEAK before building.

```powershell
git clone https://github.com/MEGO874/PeakStamina.git
Set-Location PeakStamina
.\build.ps1 -Test
```

The script creates `PeakStamina.exe` in the repository root. Use `-GameDirectory` to select a different library for compilation and testing. The desktop launcher uses the default path above. No game DLLs or game assets are distributed.

Manifest validation and outline rendering are adapted from [K.L.E.P.T.O.](https://github.com/MEGO874/K.L.E.P.T.O) by MEGO874 under the MIT license.

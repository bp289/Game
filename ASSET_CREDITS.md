# maidgame asset credits

## Mansion prototype grid

`Assets/Levels/Materials/GridBox_Default.png` is the original one-metre texture from Unity ProBuilder 4.5.2, © 2020 Unity Technologies ApS, distributed under the Unity Companion License for Unity-dependent projects. The mansion materials tint it in the shader.

## Player model

The revolver uses the player's own Blender project `Pistol - Fire and Reload.blend`, preserved in `ArtSource/Pistol`. The Unity export `Assets/Resources/Player-Pistol.fbx` contains the hinged pistol, gloves and sleeves, loader, cartridges and four animations. The export bakes the arm deformation and carries the UVs and material colors into Unity. The reference image and animation controls stay in the source file.

The original 256 × 256 texture sheet `Assets/Resources/Player-Pistol-PSX.png` was made for this project with Blender Python. It covers the brown sleeves and gloves, silver and black revolver, speedloader and brass cartridges. The Blender project includes a packed copy. `PistolPaint.shader` uses the UVs and point sampling.

The ammunition chest at `Assets/Resources/Nightgrid/Placeholders/Ammo.obj` was made for maidgame and uses HunterMetal.shader.

## Double barrel

[PSX Double Barrel Shotgun](https://sketchfab.com/3d-models/psx-double-barrel-shotgun-7d90bd28bb564b4f806d3f34f5974ef1) by Charckes (@charlesmoch), Sketchfab Free Standard. The player's downloaded model and its original packed 256 × 256 sheet were adapted in `Shotgun.blend` with a break hinge, chamber rims and animated triggers. The Unity model `Player-Shotgun.fbx` includes the player's textured arms and the new deploy, recoil and reload animations.

The shells and their texture come from [PSX Shotgun](https://sketchfab.com/3d-models/psx-shotgun-227daf7aaa3c418481dc294723026381) by [Tomitos](https://sketchfab.com/Tomitos_), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The shell was scaled, duplicated, and animated for ejection and loading. The earlier pump shotgun stays archived.

## Audio in the game

- Shotgun.wav and ShotgunCock.wav are unchanged copies of the player's REAPER renders `Shotgun1.wav` and `Shotgun Cock 1.wav`. The session media includes [Shotgun 02 by clueless79](https://freesound.org/people/clueless79/sounds/544676/) and [Various Shotgun Pumps by jeseid77](https://freesound.org/people/jeseid77/sounds/86246/) ([Sampling+](https://creativecommons.org/licenses/sampling+/1.0/)). Confirm the final layers and the first sample's license before distribution.

- Pickup.wav uses [Chik-Chak 1 (Gun Slide)](https://freesound.org/people/magnuswaker/sounds/530225/) by magnuswaker. Resampled at 1.5× speed, converted to mono, trimmed and faded. Verify the source license before publishing.
- Revolver.wav is the player's REAPER render. Confirm the final layer list and licenses before distribution. The following are candidate sources from the editing session, not a confirmed final mix.
  - [Barreta M9](https://soundbible.com/1906-Barreta-M9.html) by Dion Stapper, public domain.
  - [Gun Silencer](https://soundbible.com/930-Gun-Silencer.html) by Mike Koenig, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). Edited for playback rate, timing and layering.
  - [Contact Mic Metal on Metal 1](https://freesound.org/people/JarredGibb/sounds/219059/) by JarredGibb and [Cyberpistol](https://freesound.org/people/jwsounddesigner/sounds/636023/) by jwsounddesigner. Verify use and licensing.
  - [44 Magnum](https://soundbible.com/1179-44-Magnum.html) by Mike Koenig, CC BY 3.0. Separate impact test with pitch, filter, saturation and bass edits.

## Retired weapons

The following assets are no longer in the game. Archived Unity paths below are relative to `gamework/Archive/Retired weapons`.

The temporary bombard, long rifle, and crossbow meshes were created for maidgame. Previous placeholder meshes are archived in `Assets/Art/PreviousRevolver` and `Assets/Art/PreviousGatling`.

The leather gauntlets in `Assets/Resources/Nightgrid/Player` are original Blender meshes made for maidgame using the player's illustration as a style reference. `RunnerGlove.obj` is the right trigger hand. `SupportGlove.obj` and `ShotgunSupportGlove.obj` are left-hand grips, with the latter fitted to the Tomitos shotgun pump. All three share the original 64 × 64 texture `HunterLeather.png` and use CyberMetal.shader with point sampling. The editable source is `Player-Gloves.blend`.

The former Gatling model is a Blender reconstruction of the Gatling gun from the player's reference photo. The original designer and underlying reference rights are unconfirmed. The 728-triangle model and 512 × 128 texture were created for this project. The editable source is `Gatling-PSX.blend`. The Unity meshes `Housing.obj` and `Barrels.obj` in `Assets/Resources/Nightgrid/Gatling` are grouped by motion, reoriented and scaled from that file. They share `GatlingPSX.png`. The high-detail version stays outside the game.

### Imported models

[Ps1 - Allen & Wheelock .32cal Rimfire Revolver](https://sketchfab.com/3d-models/ps1-allen-wheelock-32cal-rimfire-revolver-79bddff37bf545ea8aecdee67482bfe0) by [swordmanck](https://sketchfab.com/swordmanck), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

The earlier revolver model is retained for reference. `Assets/Art/Swordmanck` preserves CW_Allen_Wheelockx.fbx and CW_Allen_Wheelockx_tex.png from the player's ps1-allen-wheelock-32cal-rimfire-revolver.zip. The three first-person meshes in `Assets/Resources/Nightgrid/Swordmanck` preserve all 346 triangles and the original UVs. They were reoriented, scaled and given local pivots for the grip, spinning cylinder and moving hammer. AllenWheelock.png is a copy of the original 256 × 256 texture.

[PSX Shotgun](https://sketchfab.com/3d-models/psx-shotgun-227daf7aaa3c418481dc294723026381) by [Tomitos](https://sketchfab.com/Tomitos_), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

The practice yard and Weapon Lab previously used this shotgun. `Assets/Art/Tomitos` contains the original Shotgun.fbx, T_Shotgun512.png and T_Shells.png from psx-shotgun.zip. The first-person meshes in `Assets/Resources/Nightgrid/Tomitos` use a new grip origin, orientation and uniform scale. Shotgun.obj contains the fixed parts and ShotgunPump.obj contains the original moving fore-end. Both use the original texture, copied as Shotgun.png. The double barrel reuses the shells from that source.

[12 sci-fi/cyberpunk guns asset-pack](https://ab8b.itch.io/cyberpunk-guns-asset-pack) © 2024 Abigail 8bits, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

Assets/Art/Abigail8bits contains the original gun and collectible FBX files, unchanged. Unity assigned unweighted vertices to bone 0 during import. The separate Cyberpunk Arsenal.blend working copy uses nearest texture sampling and a reframed viewport. The rigs and geometry are original. The earlier Rail and Rocket exports used rescaled coordinates, new grip origins and extracted textures. They are archived in `Assets/Art/Abigail8bits/PreviousLongGuns` and no longer appear in the loadout. The rocket impact effect was generated for maidgame.

The earlier shotgun with its separate fore-end, sliding rails and extracted texture is archived in `Assets/Art/Abigail8bits/PreviousShotgun` outside the runtime Resources folder.

### Archived audio

- The former Gatling used `Assets/Resources/Sound/Mini.wav`, an unchanged copy of the player's `Machine gun sound 1.wav` render. The session media includes `212606__pgi__machine-gun-002-triple-shot.ogg` by pgi. The final layers and their licenses are unconfirmed.

## Earlier assets

Freedoom contributors © 2001–2024. Retain [the full notice](Freedoom-Revolver-LICENSE.txt) for earlier revolver assets. Current use unconfirmed.

For each new import record the author, original link, license, local path, edits and whether the asset ships.

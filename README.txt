Project guide

Both scenes use the same player, revolver and double barrel in a moonlit practice yard.

Open this folder with Unity Hub using 6000.4.2f1. Wait for import.
The editor creates and opens Assets/maidgame.unity once. If needed use
maidgame > Create missing test scene. On later visits open the scene and press Play.

WASD move, mouse look, Space jump, Left Shift dash, hold Left Ctrl slide.
Press 1 for the revolver or 2 for the shotgun. Scroll to switch weapons.
Click to fire. R reloads the equipped weapon. Empty weapons reload automatically when you have ammo.
Backspace returns to spawn. Escape opens the pause menu in the top right.
Choose Player Settings to adjust running, jumping, gravity, dash speed, wall jumps,
stamina, recharge time, mouse sensitivity and vertical FOV. The FOV slider previews
45 to 160 degrees while paused. Weapon framing stays the same.
Save stores overrides locally on this machine. Defaults restores the Runner values
for this session. Choose Defaults and then Save to clear the saved overrides.
Choose Weapon Size to adjust the viewmodel. Escape returns from either page.
Click Play or press Escape from the pause menu to resume.
Slide then jump to carry momentum. Try the left ledges, weave right,
or run straight through the gate and jump across to the red platform.
The dash meter refills when dash is ready.

Runner > First person > Field Of View sets the vertical world FOV, default 105 degrees.
Dashing briefly adds 14 degrees.
Select Runner in the Hierarchy and find First person > Viewmodel X in the Inspector.
Increase it to shift the weapon and arms right. Default 0.275, previous position 0.21.
Preview in Play mode, then set the preferred value outside Play mode and save the scene.
Slide lowers the camera and preserves speed. Collider height stays fixed.
The editor script leaves an existing maidgame.unity untouched.
Press Space again in the air to double jump once per landing. Near a wall, Space kicks off for free. Double jumps and airborne Shift dashes each spend one of three regenerating points. Hold opposite movement input to brake and reverse in flight.

Code layout
Runner is the Unity entry point. It reads movement settings in OnEnable and forwards input and collisions.
CharacterFactory injects IMovement and a fresh WeaponInventory into each Character.
WeaponFactory.Create() chooses the initial weapons. Each Weapon has its own manager,
ammo, timers and fire behaviour. Weapon code and data classes live together in
Assets/Combat/Weapons. Its Presentation folder includes the models, HUD, audio
and Weapon Lab. Its Editor folder contains the weapon checks. The shared settings
live in Assets/Resources/Weapons.
PlayerCombat connects PlayerWeapons, ProjectileSimulation and WeaponPresentation.
PlayerWeapons reads input and sends commands to the inventory and its EquippedWeapon.
Each weapon chooses a firing behaviour. The revolver uses a ray and the shotgun
launches independent projectiles. A collider with IShotTarget can receive damage.
WeaponEffects draws tracers and impacts. WeaponHud times confirmed hit markers.
WeaponPresentation connects the HUD, audio and model to the current weapon's
read-only status and synchronous events.
The HUD refreshes both ammo counts before the command returns. It draws those values
and the current reload progress on the next IMGUI repaint.
See Docs/Weapons/WeaponArchitecture.md for the component tree and
Docs/Weapons/WeaponEvents.md for the publisher and subscriber methods.
ParkourMovement publishes grounded movement, strafing, look, slide and dash data.
Runner injects one IWeaponMotion into WeaponView per player. That instance keeps
its stride, sway and landing response while either weapon animates. WeaponMotion
sets the running cadence at 2.4 steps per second and the lateral amplitude at
3.5 cm before smoothing. Extra speed widens the swing without speeding it up. The camera banks
slightly on strafes. Weapon recoil never changes the direction of a shot.
Override Runner.CreateWeaponMotion to replace the common movement layer.
Fire Delay in each weapon asset sets both the time between shots and the duration
of the complete Fire animation. Set it to 2 for a two-second firing cycle.
Use character.Weapons.EquippedWeapon?.SetFireDelay(seconds) for a runtime override.
Timing changes take effect on the next shot. Reloads wait for recoil to settle.
Run maidgame > Check weapons for inventory, event ordering, ammo, reload and movement tests.
Movement/ParkourMovement owns physics, camera motion, jumping, dashing and stamina.
UI/PlayerHud draws the crosshair and meters using IMovementStatus and the current dash speed.
Run Unity in batch mode with -executeMethod PauseMenuChecks.Run to check the player
and weapon controls. It writes menu captures to Logs and uses isolated preference keys.

Adding a weapon
Create a Revolver or Shotgun asset under Create > maidgame > Weapons for a variant.
For a new weapon type, derive from WeaponData. Choose its IFireBehaviour and
AnimatedWeapon in CreateFireBehaviour and CreateView. Override CreateManager if
the default firing or reload rules need to change. Add the asset to the starting
loadout in WeaponFactory.Create() or call inventory.AddWeapon(factory.Create(data), now).
Weapon Lab lists inventory entries and saves the fit against the asset.
The first weapon added is equipped automatically. Removing the equipped weapon
selects its successor, wrapping to the first entry. An empty inventory hides the HUD.
On a switch, any active reload is cancelled without spending reserve. Callbacks
run synchronously on the Unity thread. A nested inventory change during a weapon
command or selection returns false. Issue a new command after the first returns.

Counter-strafing
Release D and tap A briefly to brake. Hold A to reverse. Releasing both keys
lets friction slow you down. In the air, turn the camera with the strafe to
build speed. Air Wish Speed limits added velocity along the input direction.
Tune Runner > Strafing before entering Play mode.
Hold Space to chain hops. Tap Space again in flight for a double jump. Alternate A/D while turning smoothly toward the strafe to gain speed. The speed meter at lower left shows horizontal m/s and turns red above running speed.

Revolver
Each click fires one round. The player starts with six rounds loaded and six in reserve.
The default fire delay matches the imported clip at about 0.767 seconds.
The muzzle rises by frame 4, holds through frame 11, dips below aim at frame 34
and settles at frame 47. The next click can fire once the pistol settles.
The first shot can interrupt the draw. Recoil does not move the aiming camera.
The HUD shows rounds, reserve and the number of plates destroyed.
Each plate takes two hits and respawns after 2.25 seconds.
A rotating chest adds six rounds, up to 18 in reserve. It respawns after 12 seconds.

Double barrel
Each click fires a shell with 12 moving pellets. You start with two loaded and two spare.
Crates supply two shells while the shotgun is equipped, up to six in reserve.
The default delay is 0.55 seconds between shots. Reload waits for the kick to finish.
Switching cancels a reload without spending spare shells.
The separate weapon camera uses 40 degrees for the shotgun and 60 for the revolver.
Adjust each weapon in the Weapon Lab. The range uses the same saved settings
from Assets/Resources/WeaponLayouts.asset.

Night range
The PracticeRange component on Practice yard owns targets, ammo crates and the
plate counter. Disable or remove the component to play without the range. Weapons
work in other levels without any range setup.
The floor, walls and jump platforms are editable cubes. Moonlight.mat supplies
the sky. The old Bellworks scenery is disabled. RetroPrint on View controls
pixel grid height and the brief red tint at the edges of the screen during dashes.
The HUD stays at display resolution.
Layer 8 (Viewmodel) is reserved for first-person models and muzzle flashes.
Weapon camera renders that layer with a fresh depth buffer after the main camera.
Tracers, impact effects and practice plates remain in the world.

Player model and animation
Assets/Resources/Player-Pistol.fbx contains the hinged revolver, arms and speedloader.
The Blender source snapshot and Python exporter are in ArtSource/Pistol.
PistolView samples Ready, Deploy, Fire and Reload. The loader and cartridges
appear only during Reload. The Muzzle bone carries the Unity flash.
The shotgun comes from ArtSource/Shotgun/Shotgun.blend. To re-export
with Blender in background mode, use ArtSource/Pistol/export_pistol.py with
Assets/Resources/Player-Shotgun.fbx as the output argument after --.
The shotgun FBX contains Ready, Deploy, Fire (Blender Shoot) and Reload at 60 fps.
Keep the existing FBX metadata to preserve clip ranges. The shared arm texture is
Player-Pistol-PSX.png. The barrel and shell sheets are packed in the Blender source.
Run maidgame > Check pistol clips and Check shotgun clips after updating the FBX files.
In either scene, press Escape and choose Weapon Size to adjust the rig.
The cyan line projects the barrel's direction from the muzzle. Line it up with
the center crosshair using the sliders. Shots still aim from the camera.
Save to game writes WeaponLayouts.asset in the Unity Editor.
See ASSET_CREDITS.md for current and archived art and audio.

Zombie
Open ArtSource/Zombie/Zombie.blend for the model and its packed 64 x 64 texture.
Use the Rig workspace to pose the skeleton. The reaching pose has no keyframes.
The zombie is a Blender source asset only. It has no animations or Unity prefab.

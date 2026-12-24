SLIPWAY

Both scenes use the same player, revolver and arms in a moonlit practice yard.

Open this folder with Unity Hub using 6000.4.2f1. Wait for import.
The editor creates and opens Assets/Slipway.unity once. If needed use
Slipway > Create missing test scene. On later visits open Slipway and press Play.

WASD move, mouse look, Space jump, Left Shift dash, hold Left Ctrl slide.
Click to fire. R reloads the revolver. An empty cylinder reloads automatically.
Backspace returns to spawn. Escape releases the cursor. Click to resume.
Slide then jump to carry momentum. Try the left ledges, weave right,
or run straight through the gate and jump across to the red platform.
The silver meter refills when dash is ready.

Select Runner in the Hierarchy and find First person > Viewmodel X in the Inspector.
Increase it to shift the weapon and arms right. Default 0.275, previous position 0.21.
Preview in Play mode, then set the preferred value outside Play mode and save the scene.
Slide lowers the camera and preserves speed. Collider height stays fixed.
The editor script leaves an existing Slipway.unity untouched.
Press Space again in the air to double jump once per landing. Near a wall, Space kicks off for free. Double jumps and airborne Shift dashes each spend one of three regenerating points. Hold opposite movement input to brake and reverse in flight.

Code layout
Runner is the Unity entry point. It reads movement settings in OnEnable and forwards input and collisions.
Runner passes a WeaponFactory to CharacterFactory. CharacterFactory injects IMovement
and a fresh WeaponRack into each Character. Override CreateMovement or CreateWeapon
in a derived factory and supply the factory through Runner.CreateCharacterFactory.
Runner also passes the camera, the character's rack and an IWeaponView factory into
PlayerWeapons.Initialize. Override Runner.CreateWeaponView to change presentation.
ParkourMovement publishes grounded movement, strafing, look, slide and dash data.
Runner injects one IWeaponMotion into WeaponView per player. That instance keeps
its stride, sway and landing response while the pistol animates. WeaponMotion
sets the running cadence at 2.4 steps per second and the lateral amplitude at
3.5 cm before smoothing. Extra speed widens the swing without speeding it up. The camera banks
slightly on strafes. Weapon recoil never changes the direction of a shot.
Override Runner.CreateWeaponMotion to replace the common movement layer.
Use rack.Equipped.SetFireDelay(seconds) to adjust the minimum time between shots.
Run Slipway > Check weapons to test factory injection, ammo and reloads.
Movement/ParkourMovement owns physics, camera motion, jumping, dashing and stamina.
UI/PlayerHud draws the crosshair and meters using only IMovementStatus.

Counter-strafing
Release D and tap A briefly to brake. Hold A to reverse. Releasing both keys
lets friction slow you down. In the air, turn the camera with the strafe to
build speed. Air Wish Speed limits added velocity along the input direction.
Tune Runner > Strafing before entering Play mode.
Hold Space to chain hops. Tap Space again in flight for a double jump. Alternate A/D while turning smoothly toward the strafe to gain speed. The speed meter at lower left shows horizontal m/s and turns red above running speed.

Revolver
Each click fires one round. The player starts with six rounds loaded and six in reserve.
The fire delay is 0.23 seconds. The muzzle rises by frame 5, rolls through frame 7
and returns close to aim by frame 14. The small follow-through ends at frame 22.
The first shot can interrupt the draw. Recoil does not move the aiming camera.
The HUD shows rounds, reserve and the number of plates destroyed.
Each plate takes two hits and respawns after 2.25 seconds.
A rotating chest adds six rounds, up to 18 in reserve. It respawns after 12 seconds.

Night range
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
Run Slipway > Check pistol clips after updating the FBX.
Use Slipway > Open Weapon Lab to adjust the rig in Play mode. F1 switches
between the sliders and the range. Save to game writes WeaponLayouts.asset.
See ASSET_CREDITS.md for current and archived art and audio.

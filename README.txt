SLIPWAY / NIGHTGRID 07
Open this folder with Unity Hub using 6000.4.2f1. Wait for import.
The editor creates and opens Assets/Slipway.unity once. If needed use
Slipway > Create missing test scene. On later visits open Slipway and press Play.

WASD move, mouse look, Space jump, Left Shift dash, hold Left Ctrl slide.
Empty weapons reload automatically from reserve. R tops up a partial magazine.
Backspace returns to spawn. Escape releases the cursor. Click to resume.
Slide then jump to carry momentum. Try the left ledges, weave right,
or run straight through the gate and jump across to the violet deck.
The cyan meter refills when dash is ready.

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
its stride, sway and landing response across all weapon changes. WeaponMotion
sets the running cadence at 2.4 steps per second and the lateral amplitude at
3.5 cm before smoothing. Extra speed widens the swing without speeding it up. The camera banks
slightly on strafes. Weapon recoil never changes the direction of a shot.
Override Runner.CreateWeaponMotion to replace the common movement layer.
WeaponFactory.CreateShotAnimation supplies an IShotAnimation to each Weapon.
Adjust the rise time, lift, pullback and roll in WeaponFactory, or return a custom
script implementing Sample(seconds, power, side). ShotPlayback handles the clock
and smooths rapid shots without delaying firing or muzzle flashes.
Run Slipway > Check weapons to test factory injection, ammo and reloads.
Movement/ParkourMovement owns physics, camera motion, jumping, dashing and stamina.
UI/PlayerHud draws the crosshair and meters using only IMovementStatus.

Counter-strafing
Release D and tap A briefly to brake. Hold A to reverse. Releasing both keys
lets friction slow you down. In the air, turn the camera with the strafe to
build speed. Air Wish Speed limits added velocity along the input direction.
Tune Runner > Strafing before entering Play mode.
Hold Space to chain hops. Tap Space again in flight for a double jump. Alternate A/D while turning smoothly toward the strafe to gain speed. The speed meter at lower left shows horizontal m/s and turns pink above running speed.

Weapons
Select with 1-5 or the scroll wheel. Fire with the left mouse button.
1 Revolver   Click per shot. Six rounds.
             Switch back to 1 to see the double spin. Fire to interrupt the draw.
2 Rocket     Click to launch a travelling rocket with a 7 m splash radius. Blast force affects the player, plates and dynamic rigidbodies.
3 Railgun    One instant shot per click. Wait 1.35 s between shots.
4 Minigun    Hold to spin up and fire continuously.
5 Pulse      Hold for up to 1.2 s and release to fire. Switching cancels charge.
The six floating plates respawn after 2.25 seconds. The HUD counts destroyed plates.
The two ammo numbers show the magazine and reserve. Magazine sizes in slot order
are 6, 4, 5, 90 and 8 rounds. Each weapon starts with one spare magazine.
Walk over rotating amber ammo cases to add one magazine per weapon, up to three
in reserve. Cases reappear after 12 seconds. Swapping cancels a reload.
Returning to an empty gun or picking up ammo for it restarts the reload.
Each equip animation can be interrupted by firing. Recoil moves the weapon and
gloved arms without shifting the aim point.

Nightgrid
The editable scene shows the base course. On entering Play mode, Bellworks adds the
night skyline, district signs and illuminated course without changing the colliders.
Restart Play mode after changing the scenery. The RetroPrint component on View
controls the pixel grid height. The HUD stays at display resolution.
Layer 8 (Viewmodel) is reserved for first-person models and muzzle flashes.
Weapon camera renders that layer with a fresh depth buffer after the main camera.
Tracers, projectiles, impact effects and practice plates remain in the world.

Assets/Resources/Nightgrid contains the original weapon, glove, ammo and prop
models. The Phosphor shader is applied at runtime. The player is represented by
first-person gloved arms. Sound contains 19 original mono 22.05 kHz effects. The three minigun reports
cycle during bursts. Weapon swaps and equip animations are silent. Reload sounds
only play when the magazine reloads. The four boot hits follow the shared swing
cycle and pause during flight, dashes and slides. MovementSounds sets the volume
of footsteps, jumps, landings, dashes and slides.
Each model uses UV channel 0 as an eight-slot palette, with U at (slot + 0.5)/8.
Slots 0 to 6 are recess, housing, metal, cyan, pink, white and warning amber. Slot 7 is the weapon accent.

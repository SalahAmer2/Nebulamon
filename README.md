# Nebulamon Vertical Slice

This repo contains a focused Unity gameplay scaffold for a 2D top-down monster combat prototype.

## Included systems

- 8-direction Rigidbody2D movement with normalized diagonal speed
- Single-target lock-on with idle-facing behavior, auto-acquired in the current 1v1 test scene
- Dash melee attack with cooldown, energy cost, and hit knockback
- Fireball ranged attack with projectile travel, cooldown, and higher energy cost
- Energy resource system with gradual regeneration
- Enemy AI that chooses between melee, fireballs, repositioning, and dodge bursts
- Corner HUD health and energy bars for 1v1, with overhead health bars for multi-target/co-op presentation
- Health, defeat, respawn, and team switching flow
- Crystal and battle trigger scaffolds for the next feature pass

## Script layout

- `Assets/Scripts/Data`
- `Assets/Scripts/Combat`
- `Assets/Scripts/Player`
- `Assets/Scripts/AI`
- `Assets/Scripts/Core`
- `Assets/Scripts/World`

## Important note

If this folder has not been initialized as a Unity project yet, create or open it as a Unity 2D project in Unity Hub first so Unity can generate its normal `Packages` and `ProjectSettings` folders. The gameplay scripts here are ready to live inside that project structure.

## Quick scene setup

1. Create two `MonsterDefinition` assets from `Assets/Create/Nebulamon/Monster Definition`.
2. Create a player root with `Rigidbody2D`, a collider, `MonsterStats`, `MovementController`, `LockOnSystem`, `CombatController`, `MonsterSwitcher`, and `PlayerController`.
3. Add two child visuals under the player root and assign them in the `MonsterSwitcher` team list.
4. Create one enemy with `Rigidbody2D`, a collider, `MonsterStats`, `MovementController`, `CombatController`, and `EnemyAIController`.
5. Create one empty `GameManager` object and attach `GameManager`.
6. Press `Play`, move with WASD, melee attack with `Fire1` or `X`, cast fireball with `Fire2` or `Z`, and switch with `1` / `2`.

## Included starter scene

An editor bootstrapper now generates a ready-to-test scene at `Assets/Scenes/CombatTestScene.unity` plus placeholder sprite/data assets the first time the editor reloads scripts.

If you need to reopen it later, use `Nebulamon/Open Combat Test Scene` from the Unity top menu.

If the scene already existed before a new editor feature was added, use `Nebulamon/Sync Combat Test Scene` to apply the latest scene scaffolding such as health bars, energy bars, and updated combat tuning.

## Replacing placeholder art

1. Import your monster and projectile textures as `Sprite (2D and UI)`.
2. Open each monster asset in `Assets/Data/Monsters`.
3. Assign:
- `Overworld Sprite` for the battle sprite
- `Portrait Sprite` if you want a separate portrait, or reuse the same sprite
- `Fireball Attack > Projectile Sprite` for the ranged attack art
4. Leave the projectile tint off if you want the fireball sprite to use its original colors.
5. Run `Nebulamon/Sync Combat Test Scene` so the current test arena refreshes its visuals.

Player team visuals now pull from their assigned monster assets, the enemy can do the same, and fireballs have their own dedicated sprite slot.

## Animator setup

You can animate the monster visuals with Unity's Animator window now.

Where to put the Animator:
- Player monsters: add `Animator` to `StarterAzureVisual` and `StarterVerdantVisual` under `PlayerRoot`
- Enemy: add `Animator` to `TrainingShade`

The project now drives these Animator parameters automatically:
- `LookX`
- `LookY`
- `MoveX`
- `MoveY`
- `Speed`
- `IsMoving`
- `IsAttacking`
- `AttackType`
- `HealthRatio`
- `EnergyRatio`
- `IsDefeated`

Suggested use:
1. Import a sprite sheet or frame sprites.
2. Set `Sprite Mode` to `Multiple` if needed, then slice in the Sprite Editor.
3. Select the frames and drag them onto the monster visual object to create an animation clip and controller.
4. Open the Animator window and build states like `Idle`, `Move`, `Attack`, `Defeated`.
5. Use `IsMoving` and `Speed` for movement transitions, and `IsAttacking` or `AttackType` for attack states.

For simple idle/walk animation, you can loop clips directly. If you want, the next step can be adding a more opinionated 8-direction animator controller template for your monsters.

There is now also an editor helper for rebuilding a full 8-direction controller from clips in a folder:
- `Nebulamon/Animation/Rebuild Selected 8-Dir Controller`
- `Nebulamon/Animation/Rebuild Player Red Dragon Controller`

Current clip expectations:
- `Idle_Down`, `Idle_Left`, `Idle_LowerLeft`, `Idle_LowerRight`, `Idle_Right`, `Idle_Up`, `Idle_UpperLeft`, `Idle_UpperRight`
- `Move_Down`, `Move_Left`, `Move_LowerLeft`, `Move_LowerRight`, `Move_Right`, `Move_Up`, `Move_UpperLeft`, `Move_UpperRight`

Optional clips the builder will use if present:
- directional basic attack clips such as `BasicAttack_Down`, `Attack_Down`, `Melee_Down`, `DashMelee_Down`
- directional fireball clips such as `Fireball_Down`, `RangedAttack_Down`, `Cast_Down`
- one defeat clip such as `Defeated`, `Defeat`, or `Death`

If attack or defeat clips are missing, the builder keeps the controller usable by temporarily falling back to idle clips until you add the real ones.

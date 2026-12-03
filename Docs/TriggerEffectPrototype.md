# Trigger and effect prototype

Open `Assets/Prototypes/TriggerEffects/TriggerEffectPrototype.unity` and press Play.
The player, Cinemachine camera, movement settings, HUD and existing developer controls come from `Design Pro`.
Move with the existing controls. F respawns the player; G reloads the scene.

- Left plate opens the sliding door.
- Right plate fires one complete crusher cycle.
- Leaving either plate starts a one-second release countdown.
- Returning during that second cancels release without sending a second activation.
- To fire the crusher again, allow the plate to release, wait for the crusher to rearm, then step back on.

The crusher is a moving physical obstacle. This prototype does not add a health, damage or death system.

## How the code connects

Start reading the runtime scripts in this order:

1. `Assets/Scripts/Puzzles/TriggerEffect.cs`
2. `Assets/Scripts/Puzzles/PressurePlateTrigger.cs`
3. `Assets/Scripts/Puzzles/DoorEffect.cs`
4. `Assets/Scripts/Puzzles/CrusherEffect.cs`

`TriggerEffect` is an abstract MonoBehaviour. Its `SetTriggered(bool active)` method is the common contract. The plate stores an array of these components. Any effect derived from this class can occupy one of those Inspector slots.

```csharp
foreach (TriggerEffect effect in effects)
{
    if (effect != null)
        effect.SetTriggered(active);
}
```

`PressurePlateTrigger.SetActive` sends this message only when its logical state changes. Physical occupancy and logical activation are separate. The plate can be empty while its effects remain active during the release delay.

The Collider collection records every valid overlapping collider. One player can have several colliders, so a single exit must not release the plate while another collider still overlaps. Disabled or destroyed colliders are removed during `FixedUpdate`.

## The delay

The release deadline is:

$$
t_{\text{release}} = t_{\text{exit}} + d
$$

The settings asset supplies the delay, with a default of one second. The implementation uses physics time because occupancy and moving obstacles are updated during physics steps:

```csharp
releaseAt = Time.fixedTime + settings.ReleaseDelay;
```

While the player is absent, release happens on the first physics step at or after the deadline. The deadline is set once when the plate becomes empty; it is not pushed back every frame. Reentry clears `releasePending`.

## Moving the door

The maximum travel distance in each physics step is:

$$
\Delta s = v\Delta t
$$

The open position is the original position plus a distance along the door's local up direction:

$$
\mathbf p_{\text{open}} = \mathbf p_{\text{closed}} + d\hat{\mathbf u}
$$

`Vector3.MoveTowards` advances toward the current target without passing it. `Rigidbody.MovePosition` moves the kinematic body through the physics system.

```csharp
Vector3 target = WantsOpen ? openPosition : closedPosition;
body.MovePosition(Vector3.MoveTowards(body.position, target,
    settings.MoveSpeed * Time.fixedDeltaTime));
```

Repeated activation simply leaves the door's target at its open position. No extra animation loop is started. Closing begins after the plate's release delay, then takes the configured travel time.

## Running the crusher

The crusher moves through `Ready`, `Slamming`, `Holding`, `Retracting`, and `Rearming` states. Each state performs one job. The hold and rearm timers count down using `Time.fixedDeltaTime`.

A rising activation starts the cycle only while ready. Release does not reverse an ongoing slam. Presses received while busy are ignored rather than queued. Holding the plate continuously does not start repeated cycles.

## Settings and scene references

The three ScriptableObject assets hold shared tuning values. Each placed MonoBehaviour owns its live occupancy, countdown or movement state. Two plates can share the same delay asset while operating independently.

Runtime fields reference `TriggerEffect`, `Rigidbody`, `Transform`, `Collider`, or a settings asset. There are no stored GameObject or prefab references and no runtime scene searches in this system. Each effect caches its own Rigidbody once in `Awake`.

The three prefabs are in `Assets/Prototypes/TriggerEffects/Prefabs`. Drag one into a scene, select a plate, and assign an effect component to its Effects list. The door and crusher effect components live on the moving panel/head children. Each effect in this initial prototype should be controlled by one plate; combining several plates would need an explicit any/all input rule.

All structural meshes were generated through ProBuilder inside the Unity editor and retain their ProBuilderMesh components. Open a prefab to edit its geometry with ProBuilder. The plate's sensor stays fixed while its separate visual surface depresses.

`Assets/Editor/Puzzles/TriggerEffectPrototypeBuilder.cs` is an editor authoring utility. It creates and wires the room, using GameObjects and prefab assets only where Unity's authoring API requires them. Running Build again opens the existing prototype without replacing your edits.

## Verification

Use **Tools > WH1PL4SH > Run Trigger and Effect Checks** from Edit mode. The checks run actual Play mode physics in a temporary scene and restore the previous scene afterward. Results are written to `Library/PuzzlePrototypeChecks.txt`.

These checks cover immediate activation, staying pressed, delayed release, reentry, multiple colliders, disabled actors, sharing settings, door movement, and crusher completion. Test the actual room manually as well by approaching both plates and walking through the door.

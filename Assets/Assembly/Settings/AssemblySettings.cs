using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Right-click in Project → Create → Assembly → Settings

[CreateAssetMenu(menuName = "Assembly/Settings", fileName = "AssemblySettings")]
public class AssemblySettings : ScriptableObject
{
    // Public const values used in code
    public const string CalloutKeyFreeze = "Freeze";
    public const string CalloutKeyOrder = "Order";
    public const string CalloutKeyDelete = "Delete";
    public const string CalloutKeyNone = "None";
    public const string CalloutKeyMenu = "MainMenu";
    public const string CalloutKeyAssembly = "Assembly";

    [Space(4)]
    [Header("─── XR Grab Interactable ──────────────────────────────────────")]
    [Tooltip("Tag of the XRInteractionManager GameObject in the scene. " +
             "Must match the tag assigned to your XR Rig's interaction manager.")]
    public string interactionManagerTag = "XRInteractionManager";

    [Tooltip("How the grabbed object follows the controller:\n" +
             "• VelocityTracking — physical, collides with environment (recommended)\n" +
             "• Kinematic       — teleports, no physics\n" +
             "• InstantMovement — instant, no lag")]
    public XRBaseInteractable.MovementType movementType = XRBaseInteractable.MovementType.VelocityTracking;
    [Tooltip("Multiplier applied to the object's velocity when released. " +
                 "1 = natural throw, >1 = stronger throw. Clamped 0–5.")]
    [Range(0f, 5f)]
    public float throwOnDetachScale = 1.5f;

    [Tooltip("If true, the grabbed part follows the controller's world position.")]
    public bool trackPosition = true;

    [Tooltip("If true, the grabbed part matches the controller's world rotation.")]
    public bool trackRotation = true;



    [Space(4)]
    [Header("─── Input Actions ──────────────────────────────────────────────")]

    [Tooltip("BUTTON — Toggles Freeze Mode on the held object.\n" +
             "First press: freezes part in mid-air (becomes semi-transparent).\n" +
             "Second press: unfreezes and resumes normal grab.")]
    public InputActionReference freezeAction;

    [Tooltip("BUTTON — Only active while a part is frozen.\n" +
             "Opens the Snap Point editor UI (add / move / delete snap points on the frozen part).")]
    public InputActionReference snapEditAction;

    [Tooltip("BUTTON — Only active while holding a part.\n" +
             "Opens the Parameters / Order UI to change that part's assembly step number.")]
    public InputActionReference parametersAction;

    [Tooltip("BUTTON — Starts a timed assembly session.\n" +
             "Disables editing tools; enables the step-by-step assembly workflow.")]
    public InputActionReference startAssemblyAction;

    [Tooltip("BUTTON — Confirms the current selection in any open UI widget " +
             "(e.g., Order picker or Snap Point selector).")]
    public InputActionReference confirmAction;

    [Tooltip("BUTTON — Active only while the Snap Point editor UI is open.\n" +
             "Spawns a new snap point on the frozen part at the controller position.")]
    public InputActionReference addSnapPointAction;

    [Tooltip("BUTTON — Active only while the Snap Point editor UI is open.\n" +
             "Deletes the snap point currently highlighted in the UI list.")]
    public InputActionReference deleteSnapPointAction;

    [Tooltip("BUTTON — Active only while Delete Mode is active.\n" +
             "Permanently removes the targeted or currently held part from the scene.")]
    public InputActionReference deletePartAction;

    [Tooltip("BUTTON — Exits Delete Mode and returns to the default interaction state.")]
    public InputActionReference deleteModeClose;

    [Tooltip("BUTTON — Opens the Start Menu.\n" +
             "Only fires when neither Freeze Mode nor Parameters Mode is active.")]
    public InputActionReference enterMenuMode;

    [Tooltip("BUTTON — Suspends (freezes in place) the currently selected part " +
             "without entering full Freeze Mode. Useful for temporary placement.")]
    public InputActionReference suspendAction;

    [Tooltip("BUTTON — Triggers a physics-based disassembly explosion on the current assembly.\n" +
             "Separates all snapped parts using the Disassemble Physics settings below.")]
    public InputActionReference disassembleAction;

    [Tooltip("VALUE (Vector2) — Thumbstick used to navigate the Order / Parameters UI widget.\n" +
             "Up/Down scrolls the step list; Left/Right changes pages.")]
    public InputActionReference parametersNavigateAction;

    [Tooltip("VALUE (Vector2) — Thumbstick used to navigate the Snap Point relation UI widget.\n" +
             "Up/Down cycles through available snap points on the target part.")]
    public InputActionReference snapEditNavigateAction;



    [Space(4)]
    [Header("─── Snap Tolerances ─────────────────────────────────────────────")]
    [Tooltip("Maximum distance in metres between a part and a snap point for the snap to trigger.\n" +
             "Smaller = more precise placement required. Recommended range: 0.02 – 0.15 m.")]
    [Range(0f, 1f)]
    public float snapDistance = 0.06f;

    [Tooltip("Maximum angular deviation in degrees between part and snap point orientations.\n" +
             "Set to 0 to disable rotation checking (position-only snap).\n" +
             "Recommended range: 10° – 45°.")]
    [Range(0f, 180f)]
    public float snapAngle = 35f;



    [Space(4)]
    [Header("─── Freeze Mode ────────────────────────────────────────────────")]

    [Tooltip("Alpha (opacity) of a part's material while it is in Frozen state.\n" +
             "0 = fully invisible, 1 = fully opaque. Default 0.3 keeps the part visible " +
             "but clearly communicates it is locked.")]
    [Range(0f, 1f)]
    public float frozenPartAlpha = 0.3f;



    [Space(4)]
    [Header("─── Snap Point Gizmos ──────────────────────────────────────────")]

    [Tooltip("Alpha of snap point gizmo renderers when they are NOT the active/selected point.\n" +
             "0 = invisible, 1 = fully opaque. Lower values reduce visual clutter.")]
    [Range(0f, 1f)]
    public float inactiveSnapAlpha = 0.4f;

    [Tooltip("Prefab instantiated in the world to represent each snap point.\n" +
             "REQUIRED components on prefab:\n" +
             "  • Renderer  — used for transparency (inactiveSnapAlpha / active state)\n" +
             "  • TextMeshPro — displays the snap point label/index")]
    public GameObject snapGizmoPrefab;

    [Tooltip("Prefab instantiated for each XR Socket interactor that acts as a snap target.\n" +
             "Attach visual indicators here; no TextMeshPro required.")]
    public GameObject socketPrefab;



    [Space(4)]
    [Header("─── Highlight ───────────────────────────────────────────────────")]
    [Tooltip("Outline/emission colour applied to a part when it is close enough to snap.\n" +
             "Default: warm yellow — clearly visible against most part materials.")]
    public Color highlightColor = new Color(1f, 0.85f, 0.1f);

    [Tooltip("Colour applied to a part when a snap attempt fails (wrong orientation, locked, etc.).\n" +
             "Default: red — universally understood as 'not allowed'.")]
    public Color errorColor = new Color(1f, 0.18f, 0.18f);

    [Tooltip("Highlight colour applied to a part that is targeted or held while Delete Mode is active.\n" +
             "Default: orange-red — distinct from snap highlight to avoid confusion.")]
    public Color deleteHighlightColor = new Color(1f, 0.3f, 0.1f);

    [Tooltip("Speed of the pulsing highlight animation (cycles per second).\n" +
             "Higher = faster pulse. Recommended range: 1 – 5.")]
    [Range(1f, 15f)]
    public float pulseSpeed = 2f;



    [Space(4)]
    [Header("─── Order Label ────────────────────────────────────────────────")]

    [Tooltip("Vertical offset in world units above the part's pivot where the floating " +
             "step-order label is positioned. Increase if parts are tall to avoid overlap.")]
    [Range(0f, 2f)]
    public float orderLabelHeightOffset = 0.3f;



    [Space(4)]
    [Header("─── Part Spawning ──────────────────────────────────────────────")]

    [Tooltip("Distance in metres in front of the player/camera where a newly spawned part appears.\n" +
             "Too small = spawns inside the player; too large = far from hand reach. " +
             "Recommended: 0.3 – 1.0 m.")]
    [Range(0.5f, 15f)]
    public float spawnDistance = 0.5f;

    [Tooltip("Half-width of the random horizontal spread applied to spawn position.\n" +
             "0 = always spawns dead-centre. Adds variety to avoid stacking when spawning multiple parts.")]
    [Range(0f, 1f)]
    public float spawnHorizontalSpread = 0.1f;

    [Tooltip("Half-height of the random vertical spread applied to spawn position.\n" +
             "0 = always spawns at eye-forward level.")]
    [Range(0f, 1f)]
    public float spawnVerticalSpread = 0.05f;

    [Tooltip("Tag of the scene GameObject used as the parent container for all runtime-spawned parts.\n" +
             "Keeps the Hierarchy tidy. Create an empty GameObject and assign this tag to it.")]
    public string partsParentTag = "Parts";


    [Space(4)]
    [Header("─── Spawn Menu ─────────────────────────────────────────────────")]

    [Tooltip("Distance in metres in front of the camera/player where the part-spawn menu appears.\n" +
             "Should be farther than spawnDistance so the menu doesn't overlap spawned parts.")]
    [Range(0.5f, 15f)]
    public float menuSpawnDistance = 1.5f;



    [Space(4)]
    [Header("─── Player ─────────────────────────────────────────────────────")]

    [Tooltip("Tag of the root GameObject that holds the locomotion component (e.g., ActionBasedContinuousMoveProvider).\n" +
             "Used to enable/disable movement during assembly sessions or frozen states.")]
    public string locomotionTag = "Player";



    [Space(4)]
    [Header("─── Notifications ──────────────────────────────────────────────")]

    [Tooltip("How many seconds an ErrorPlate (floating notification panel) stays visible " +
             "before automatically fading out. Minimum 0.5 s to ensure readability.")]
    [Range(1f, 50f)]
    public float notificationDuration = 3f;
    


    [Space(4)]
    [Header("─── Disassemble Physics ────────────────────────────────────────")]

    [Tooltip("Peak force (N) of the explosion impulse applied to each part when disassembling.\n" +
             "Higher values scatter parts more violently. Recommended: 3 – 20.")]
    [Range(0f, 10f)]
    public float explosionForce = 5f;

    [Tooltip("Radius (metres) of the explosion. Parts within this sphere receive the impulse.\n" +
             "Should roughly match the bounding size of your largest assembly.")]
    [Range(0f, 10f)]
    public float explosionRadius = 2f;

    [Tooltip("Upward bias applied to the explosion force (passed to Rigidbody.AddExplosionForce).\n" +
             "0 = purely radial, 1 = strong upward arc. Helps prevent parts sinking through the floor.")]
    [Range(0f, 10f)]
    public float explosionUpward = 1f;

    //maybe i will add it
    [Header("─── Haptics ──────(NOT WORKING RIGHT NOW)──────────────────────")]

    [Tooltip("Vibration amplitude (0–1) sent to the controller motor on a successful snap.\n" +
            "Low amplitude — subtle confirmation without being intrusive.")]
    [Range(0f, 1f)]
    public float snapHapticAmplitude = 0.15f;

    [Tooltip("Duration in seconds of the snap haptic pulse.\n" +
             "Keep short (0.03 – 0.1 s) for a crisp click feel.")]
    [Range(0f, 1f)]
    public float snapHapticDuration = 0.06f;

    [Tooltip("Vibration amplitude (0–1) sent to the controller on a snap error / invalid action.\n" +
             "Higher than snap amplitude to clearly communicate failure.")]
    [Range(0f, 1f)]
    public float errorHapticAmplitude = 0.45f;

    [Tooltip("Duration in seconds of the error haptic pulse.\n" +
             "Slightly longer than snap so the user notices the difference.")]
    [Range(0f, 1f)]
    public float errorHapticDuration = 0.25f;

}
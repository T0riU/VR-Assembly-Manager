using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Right-click in Project → Create → Assembly → Settings

[CreateAssetMenu(menuName = "Assembly/Settings", fileName = "AssemblySettings")]
public class AssemblySettings : ScriptableObject
{

    [Header("─── XR Grab Interactable Setup ───────────────────────────────")]
    [Tooltip("Tag of the XRInteractionManager GameObject in the scene")]
    public string interactionManagerTag = "XRInteractionManager";

    public XRBaseInteractable.MovementType movementType = XRBaseInteractable.MovementType.VelocityTracking;
    public float throwOnDetachScale = 1.5f;
    public bool trackPosition = true;
    public bool trackRotation = true;

    [Header("─── Input Actions ──────────────────────────────────────────────")]
    [Space(4)]

    [Tooltip("BUTTON — Press to freeze held object in place. Press again to unfreeze.")]
    public InputActionReference freezeAction;

    [Tooltip("BUTTON — While frozen: opens Snap Point UI to move/add/delete snap points.")]
    public InputActionReference snapEditAction;

    [Tooltip("BUTTON — While holding a part: opens Order UI to change assembly order.")]
    public InputActionReference parametersAction;

    [Tooltip("BUTTON — Starts the timed assembly session.")]
    public InputActionReference startAssemblyAction;

    [Tooltip("BUTTON — Confirms current selection in any open UI widget (Order / Snap Point).")]
    public InputActionReference confirmAction;

    [Tooltip("BUTTON — While snap point UI is open: adds a new snap point.")]
    public InputActionReference addSnapPointAction;

    [Tooltip("BUTTON — While snap point UI is open: deletes the current snap point.")]
    public InputActionReference deleteSnapPointAction;

    [Tooltip("BUTTON — While Delete Mode is active: deletes the targeted/held part from the scene.")]
    public InputActionReference deletePartAction;

    [Tooltip("BUTTON — While Delete Mode is active: exit Delete Mode.")]
    public InputActionReference deleteModeClose;

    [Tooltip("BUTTON — Start Menu when not in Freeze or Parameters Mode.")]
    public InputActionReference enterMenuMode;

    [Tooltip("VALUE Vector2 — Joystick for navigating the Order/Parameters UI widget.")]
    public InputActionReference parametersNavigateAction;

    [Tooltip("VALUE Vector2 — Joystick for navigating the Snap Point relation UI widget.")]
    public InputActionReference snapEditNavigateAction;

    [Header("─── Snap Tolerances ─────────────────────────────────────────────")]
    [Tooltip("Maximum distance in metres between part and snap point for snap to trigger")]
    public float snapDistance = 0.06f;

    [Tooltip("Maximum angle deviation in degrees for snap to trigger. Set 0 to ignore rotation.")]
    public float snapAngle = 35f;

    [Header("─── Snap Point Materials ──────────────────────────────────────")]
    [Tooltip("One material per snap point index. Index 0 = first snap point, index 1 = second, etc. " +
             "If a snap point index exceeds this array, the last material is used as fallback.")]
    public Material[] snapPointMaterials;

    [Header("─── Freeze Mode ──────────────────────────────────────────────────")]
    [Tooltip("How transparent the part becomes when frozen. 0 = fully invisible, 1 = fully visible")]
    [Range(0f, 1f)]
    public float frozenPartAlpha = 0.3f;

    [Tooltip("Maximum distance in metres the snap point gizmo can be moved from the part centre")]
    public float snapPointRadius = 0.3f;

    [Header("─── Snap Points ─────────────────────────────────────────────────")]
    [Tooltip("How transparent inactive snap point gizmos appear. 0 = invisible, 1 = fully visible")]
    [Range(0f, 1f)]
    public float inactiveSnapAlpha = 0.4f;

    [Tooltip("Prefab spawned to represent each snap point in the world. " +
             "Must contain: a Renderer (for transparency), a TextMeshPro component (for label).")]
    public GameObject snapGizmoPrefab;

    [Header("─── Assembly Timer ───────────────────────────────────────────────")]
    [Tooltip("Time limit in seconds for an assembly session. Set 0 for no limit.")]
    public float assemblyTimeLimit = 120f;

    [Header("─── Highlight ───────────────────────────────────────────────────")]
    public Color highlightColor = new Color(1f, 0.85f, 0.1f);
    public Color errorColor = new Color(1f, 0.18f, 0.18f);

    [Tooltip("Highlight colour shown on a part while Delete Mode is active and the part is targeted/held.")]
    public Color deleteHighlightColor = new Color(1f, 0.3f, 0.1f);

    public float pulseSpeed = 2f;

    [Header("─── Haptics ─────────────────────────────────────────────────────")]
    public float snapHapticAmplitude = 0.15f;
    public float snapHapticDuration = 0.06f;
    public float errorHapticAmplitude = 0.45f;
    public float errorHapticDuration = 0.25f;

    [Header("─── Order Label ──────────────────────────────────────────────────")]
    [Tooltip("Height above part pivot in world units for the floating order label.")]
    public float orderLabelHeightOffset = 0.3f;

    [Header("─── Part Spawning ────────────────────────────────────────────────")]
    [Tooltip("Distance in front of the player/camera at which a newly spawned part is placed.")]
    public float spawnDistance = 0.5f;
    [Tooltip("Horizontal random spread applied when spawning parts in front of the player.")]
    public float spawnHorizontalSpread = 0.1f;
    [Tooltip("Vertical random spread applied when spawning parts in front of the player.")]
    public float spawnVerticalSpread = 0.05f;
    [Tooltip("Tag of the GameObject that acts as parent for all spawned parts in the scene (e.g. 'Parts').")]
    public string partsParentTag = "Parts";
    public const string CalloutKeyFreeze = "Freeze";
    public const string CalloutKeyOrder = "Order";
    public const string CalloutKeyDelete = "Delete";
    public const string CalloutKeyNone = "None";
    public const string CalloutKeyMenu = "MainMenu";
    public const string CalloutKeyAssembly = "Assembly";

    [Header("─── Tooltips ─────────────────────────────────────────────────────")]
    [Tooltip("BUTTON — Toggle visibility of all tooltips (callouts).")]
    public InputActionReference toggleCalloutsAction;

    [Header("─── Spawn Menu ───────────────────────────────────────────────────────")]
    [Tooltip("Distance in front of the camera/player where the menu appears.")]
    public float menuSpawnDistance = 1.5f;

    [Header("─── Player ───────────────────────────────────────────────────────────")]
    [Tooltip("Tag of the GameObject that has the locomotion component.")]
    public string locomotionTag = "Player";

    [Header("Notifications")]
    [Tooltip("How long (seconds) the ErrorPlate notification stays visible.")]
    public float notificationDuration = 3f;
}
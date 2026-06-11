# VR Assembly Trainer

A Unity VR app for Meta Quest where you build your own assembly puzzles and then practice putting them together against the clock.

## What it does

You start by setting up an assembly in Edit Mode. You place 3D parts around you, freeze them in the air, and connect their snap points to tell the app which parts belong together and in what order. Save it, and it becomes a playable puzzle.

When you switch to Play Mode, the parts scatter around you and you rebuild the whole thing from memory. The app times you, watches whether you attach things in the right order, and gives you a score at the end along with a suggestion on whether to try something harder or easier next time.

## The two main modes

### Edit Mode

This is where you create an assembly. You spawn parts from the menu, position them how you like, then freeze a part so it hovers in place while you work on it. Each part has glowing snap point gizmos you can grab and move around. You connect a snap point on one part to a snap point on another to define a connection, then set the step number so the app knows which part should be placed first, second, and so on. When everything looks good you save it and a thumbnail gets captured automatically.

### Play Mode

This is where you actually practice. Parts appear in a semicircle in front of you. One part will be glowing to tell you it should go next. Pick it up, bring it close to the matching socket, and it clicks into place. The timer starts when you place your first part and stops when the last one locks in. You get a results screen showing how you did across accuracy, speed, errors, and rhythm.

## Controls

| Button | What it does |
|---|---|
| A (right) | Freeze or unfreeze a part you are holding |
| B (right) | Open the snap point editor while a part is frozen |
| X (left) | Open the step order picker while holding a part |
| Right thumbstick click | Confirm a selection in any picker widget |
| Right thumbstick | Navigate step pickers and menus |
| Left thumbstick | Navigate the snap point relation picker |
| Left menu button | Open or close the spawn menu or assembly menu |
| Left trigger | Place the base part and start the timer |
| Right trigger | Blow the assembly apart and reset |

## Scoring

At the end of a session the app gives you a score from 0 to 100 percent built from four things.

Accuracy is worth 50 percent and measures whether you attached parts in the correct order. Time is worth 20 percent and rewards finishing within the target window. Errors are worth 20 percent with a penalty for each wrong connection attempt. Cognitive load is the remaining 10 percent and looks at how consistent your working rhythm was throughout.

The difficulty rating shown for each assembly (1 to 5) is based on how many parts it has, how many unique connection types it uses, and the average number of snap points per part. It reflects the assembly itself, not how well you did.

## Saves

Assemblies are stored as JSON files in an AssembliesRoot folder next to the project. Each file contains the prefab names and order indices for every part, the positions and relations of all snap points, a PNG thumbnail baked in as Base64, and your best and most recent finish times.

## Project structure

```
Scripts/
  Core/
    AppModeManager.cs             switches between Menu, Edit, and Assembly modes
    AssemblyModeManager.cs        runs the assembly play session
    ModeManager.cs                handles Freeze, Parameters, and SnapEdit sub-modes
    DeleteModeManager.cs          part deletion in Edit mode

  Parts/
    VRPartBehaviour.cs            main component on every grabbable part
    AssemblyPart.cs               attach and detach logic during assembly
    SnapPointSetup.cs             snap point management and gizmo building
    SnapPointData.cs              data for a single snap point
    PartRegistry.cs               scene-wide list of all active parts

  Sockets/
    AssemblySocket.cs             trigger volume that accepts a matching part
    AssemblySocketManager.cs      legacy socket pool helper

  Persistence/
    AssemblySaveSystem.cs         save, load, and delete assemblies as JSON
    AssemblySettings.cs           ScriptableObject holding all tunable values
    AssemblySettingsSaver.cs      reads and writes settings via PlayerPrefs
    AssemblySettingsPersistence.cs  low-level PlayerPrefs helpers

  Stats/
    AssemblyStats.cs              timer, scoring formulas, difficulty rating

  UI/
    AssemblyMenuUI.cs             in-world menu with start, reload, and toggle buttons
    AssemblyShopScreen.cs         browse and launch saved assemblies
    SettingsScreen.cs             sliders and colour pickers
    MainMenuScreen.cs             top-level menu
    UINavigator.cs                screen stack navigation
    SaveLoadUI.cs                 debug save and load panel
    OrderUI.cs                    step number picker widget
    SnapPointUI.cs                snap point relation picker widget
    PartLabelManager.cs           floating order labels above parts
    ErrorPlate.cs                 floating notification and results panel

  Input/
    XRInputHandler.cs             binds Unity Input Actions to C# events
    XRCalloutManager.cs           shows and hides controller button hints
```

## Setup checklist

1. Create an AssemblySettings asset via Create > Assembly > Settings and assign a snapGizmoPrefab, a socketPrefab, and all the input action references
2. Add a PartRegistry to the scene and point it at the settings asset
3. Add an AssemblySettingsSaver to the scene and point it at the same asset
4. Tag your XR Rig root as Player and an empty container GameObject as Parts
5. Fill in PrefabRegistry with the part prefabs you want available to spawn
6. Wire up the UI references in UIProvider, AssemblyModeManager, and MenuModeManager

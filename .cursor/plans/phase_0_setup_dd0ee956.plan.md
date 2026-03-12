---
name: Phase 0 Setup
overview: Create the project folder structure under Assets/ and write the GlyphMapper.cs debug script. Manual Unity steps (scene creation, component attachment, simulator testing) will be called out for you to do in-editor.
todos:
  - id: create-folders
    content: Create Assets/Scripts/, Assets/Data/Stories/, Assets/Art/, Assets/Audio/ folders
    status: completed
  - id: create-glyphmapper
    content: Write Assets/Scripts/GlyphMapper.cs debug script using Board.Input API
    status: completed
  - id: manual-unity-test
    content: (Manual) Create scene, attach GlyphMapper, test in simulator, record piece ID mapping table
    status: completed
isProject: false
---

# Phase 0: Project Setup and Piece ID Mapping

## Current State

- Unity 6 project exists at the workspace root
- Board SDK 3.2.1 imported (`Board.Editor.rsp`, `Board.rsp` in build artifacts)
- Chop Chop + Mushka model loaded: `Assets/StreamingAssets/chop_chop_mushka_v1.0.0.tflite`
- SDK sample scene + scripts at `Assets/Samples/Board SDK/3.2.1/Input/` (good reference for API usage patterns)
- Default `Assets/Scenes/SampleScene.unity` exists
- Board SDK AI assistant context already in `.cursor/rules/boardSDKgamedev.md` (satisfies the `.cursorrules` step from the guide)

## Step 1: Create Folder Structure

Create the missing folders under `Assets/`:

- `Assets/Scripts/` -- all game scripts
- `Assets/Data/Stories/` -- story JSON files
- `Assets/Art/` -- sprites, textures, UI assets
- `Assets/Audio/` -- sound effects

`Assets/Scenes/` already exists. Each folder needs a `.gitkeep` or Unity will auto-generate `.meta` files on next Editor refresh.

## Step 2: Create GlyphMapper.cs

Write `Assets/Scripts/GlyphMapper.cs` -- a temporary debug MonoBehaviour that:

- Imports `Board.Input` (NOT `using Board;`)
- In `Update()`, calls `BoardInput.GetActiveContacts(BoardContactType.Glyph)`
- On `BoardContactPhase.Began`: logs `"PIECE PLACED -- glyphId: {glyphId}, contactId: {contactId}, position: {screenPosition}, isTouched: {isTouched}"`
- On `BoardContactPhase.Ended`: logs `"PIECE LIFTED -- glyphId: {glyphId}, contactId: {contactId}"`
- Keeps it minimal -- no game logic, just debug output

Reference patterns from `[Assets/Samples/Board SDK/3.2.1/Input/Scripts/BoardInputManager.cs](Assets/Samples/Board SDK/3.2.1/Input/Scripts/BoardInputManager.cs)` for correct API usage (contact iteration, phase switch, etc.).

## Step 3: Manual Unity Steps (you do these in-editor)

After script creation, you'll need to:

1. Open the Unity Editor (it should detect the new folders/scripts and recompile)
2. Create a new scene `Assets/Scenes/GlyphTest.unity` (or use the existing `SampleScene`)
3. Create an empty GameObject, name it "GlyphMapper"
4. Attach the `GlyphMapper` component to it
5. Enter Play Mode
6. Open the Simulator: **Board > Input > Simulator**, enable simulation
7. Place each piece from the Chop Chop + Mushka palette one at a time
8. Record the glyphId for each piece in the console output:


| Piece         | Role              | glyphId |
| ------------- | ----------------- | ------- |
| Wand          | Hint Revealer     | 4       |
| Spoon         | Player 1 Selector | 0       |
| Knife         | Player 2 Selector | 3       |
| Sponge        | --                | 1       |
| Spice Grinder | --                | 2       |
| Brush         | --                | 3       |
| Blower        | --                | 2       |
| Watering Can  | --                | 0       |
| Toy Bag       | --                | 1       |


1. Test placing two pieces simultaneously -- confirm they get different `contactId` values

## Done When

- Complete glyphId table for all 9 Chop Chop + Mushka pieces
- You know which 3 glyphIds to use: wand, spoon (Player 1), knife (Player 2)
- Console logs show correct Began/Ended events for place and lift
- Multi-piece placement confirmed (different contactIds)


---
name: Phase 1 Layout Zones
overview: "Create the main game scene UI layout (story text, 3 word-choice zones, bottom status bar) and the three core scripts: ZoneDetector, PieceHandler, and ZoneHighlighter. The scene itself must be assembled manually in Unity Editor; Cursor creates a SceneSetup helper script and all gameplay scripts."
todos:
  - id: scene-setup
    content: Create Assets/Scripts/Editor/WordDetectiveSceneSetup.cs -- Editor menu script that programmatically builds the full WordDetective.unity scene (Canvas, StoryText, 3 zone panels with WordLabel children, bottom bar with HintCounter/SceneCounter/ScoreDisplay, hint panel overlay)
    status: completed
  - id: zone-detector
    content: Create Assets/Scripts/ZoneDetector.cs -- maps screen position to zone index (0/1/2/-1) with configurable SerializeField boundaries and Y-flip for SDK coords
    status: completed
  - id: piece-handler
    content: Create Assets/Scripts/PieceHandler.cs -- routes BoardInput contacts by glyphId (wand=4, P1=0, P2=3), fires OnWandPlaced/OnPlayerZoneChanged/OnPlayerPieceLifted events, tracks contacts by contactId to deduplicate
    status: completed
  - id: zone-highlighter
    content: Create Assets/Scripts/ZoneHighlighter.cs -- subscribes to PieceHandler events, colorizes zone panels (blue P1, orange P2, green agreement), alpha varies by isTouched state
    status: completed
  - id: manual-unity-wiring
    content: (Manual) Run scene setup tool, attach components, wire SerializeField references, test in Play Mode with Simulator
    status: in_progress
isProject: false
---

# Phase 1: Screen Layout and Zone Detection

## Starting State

- Phase 0 complete: `GlyphMapper.cs` exists, piece ID mapping recorded
- Piece IDs from Phase 0: **wand=4, spoon(P1)=0, knife(P2)=3**
- SDK Y-flip pattern: `anchoredPosition = new Vector2(position.x, Screen.height - position.y)` (from `BoardInputManager.cs` sample)
- Only `Assets/Scripts/GlyphMapper.cs` exists; `Assets/Data/Stories/` is empty; `Assets/Scenes/SampleScene.unity` is the only project scene
- Note: spoon shares glyphId 0 with watering can, knife shares 3 with brush -- this is fine for now since we only care about those 3 pieces during gameplay

## Architecture

```mermaid
flowchart TD
    BoardSDK["BoardInput.GetActiveContacts()"]
    PH[PieceHandler]
    ZD[ZoneDetector]
    ZH[ZoneHighlighter]
    UI["UI Panels (ZoneA/B/C)"]

    BoardSDK -->|"contacts[]"| PH
    PH -->|"screenPosition"| ZD
    ZD -->|"zoneIndex 0/1/2/-1"| PH
    PH -->|"OnPlayerZoneChanged / OnWandPlaced / OnPlayerPieceLifted"| ZH
    ZH -->|"color changes"| UI
```



## Step 1: Scene Setup Helper Script

Create `Assets/Scripts/Editor/WordDetectiveSceneSetup.cs` -- a Unity Editor menu item that programmatically builds the entire `WordDetective.unity` scene when run from **Tools > Word Detective > Create Scene**. This avoids tedious manual UI assembly.

The script will create:

- **Canvas**: Screen Space - Overlay, CanvasScaler reference resolution 1920x1080, Match Width Or Height = 0.5
- **Top half (y 540-1080)**: `StoryText` -- TMP_Text, font size 48, white, width 1600, anchored top-center
- **Bottom half (y 150-540)**: Three zone panels `ZoneA`, `ZoneB`, `ZoneC` -- each an `Image` (dark gray, rounded via sprite), width 500, height 350, evenly spaced across screen thirds. Each contains a `WordLabel` child (TMP_Text, font size 56, bold, centered)
- **Bottom bar (y 0-80)**: `HintCounter` (left), `SceneCounter` (center), `ScoreDisplay` (right) -- all TMP_Text
- **Hint panel**: A semi-transparent overlay panel with `HintText` TMP_Text child, initially inactive
- **GameObjects**: Empty root objects `GameController` (will hold manager scripts) and `ZoneDetector`
- Save as `Assets/Scenes/WordDetective.unity`

This is an Editor-only script (`#if UNITY_EDITOR` / `UnityEditor` namespace). It imports TMP Essentials if not already present.

## Step 2: ZoneDetector.cs

Create `Assets/Scripts/ZoneDetector.cs`:

- `[SerializeField] float zoneYMin = 150f`, `zoneYMax = 540f` -- vertical bounds of the zone area
- `[SerializeField] float[] zoneBoundariesX = { 0, 640, 1280, 1920 }` -- horizontal splits
- `public int GetZone(Vector2 screenPosition)` -- returns 0/1/2 if inside zone area, -1 if outside. **Must apply Y-flip**: Board SDK gives screen coords where y=0 is top; Unity UI has y=0 at bottom. Use `float flippedY = Screen.height - screenPosition.y` before zone comparison.
- `public Rect GetZoneRect(int zoneIndex)` -- returns screen-space Rect for a zone (used later for UI positioning)

Key detail: the SDK sample (`BoardInputManager.cs`) flips Y with `Screen.height - position.y`. ZoneDetector must do the same when comparing against Unity UI coordinates.

## Step 3: PieceHandler.cs

Create `Assets/Scripts/PieceHandler.cs`:

- `[SerializeField] int wandGlyphId = 4`, `player1GlyphId = 0`, `player2GlyphId = 3` (defaults from Phase 0 mapping)
- `[SerializeField] ZoneDetector zoneDetector`
- In `Update()`: iterate `BoardInput.GetActiveContacts(BoardContactType.Glyph)`, route by glyphId
- Track active contacts by `contactId` in a `Dictionary<int, int>` (contactId -> last zone) to avoid spamming events when zone hasn't changed
- Events:
  - `public event Action<int> OnWandPlaced` -- fires with zoneIndex on wand Began
  - `public event Action<int, int, bool> OnPlayerZoneChanged` -- (player, zone, isTouched) on Began/Moved/Stationary when zone or isTouched changes
  - `public event Action<int> OnPlayerPieceLifted` -- (player) on Ended/Canceled
- `HandleWand(BoardContact contact)`: on Began, get zone, if valid fire `OnWandPlaced`
- `HandlePlayerPiece(BoardContact contact, int player)`: on active phases, compute zone, compare with tracked zone/touched state, fire `OnPlayerZoneChanged` only on actual change. On Ended/Canceled, fire `OnPlayerPieceLifted`, remove from tracking dict.

## Step 4: ZoneHighlighter.cs

Create `Assets/Scripts/ZoneHighlighter.cs`:

- `[SerializeField] Image[] zonePanels` (3 elements, drag ZoneA/B/C)
- `[SerializeField] PieceHandler pieceHandler`
- Per-zone state: track which players are present and their isTouched state using a small struct array
- Color scheme:
  - Player 1: `new Color(0.3f, 0.5f, 1.0f)` (blue)
  - Player 2: `new Color(1.0f, 0.6f, 0.2f)` (orange)
  - Agreement: `Color.green`
  - Alpha: 0.3 when isTouched (thinking), 0.7 when committed
- `HighlightZone(int zoneIndex, int player, bool isTouched)`: set zone panel color based on player + touched state. If both players on same zone and both committed, use green.
- `ClearZone(int zoneIndex, int player)`: remove that player's highlight, revert to default dark gray if no players remain
- `ClearAll()`: reset all zones
- In `OnEnable()`/`OnDisable()`: subscribe/unsubscribe to `PieceHandler` events

## Manual Unity Steps (after script creation)

After all scripts compile:

1. Run **Tools > Word Detective > Create Scene** (from the Editor script) to generate the scene
2. Open `Assets/Scenes/WordDetective.unity`
3. On `GameController` object: attach `PieceHandler`, set glyphId defaults (4, 0, 3)
4. On `ZoneDetector` object: attach `ZoneDetector`
5. Drag `ZoneDetector` reference into `PieceHandler`
6. Attach `ZoneHighlighter`, drag in the 3 zone panel Image references
7. Drag `PieceHandler` reference into `ZoneHighlighter`
8. Enter Play Mode, open Simulator, test piece placement in each zone

## Verification Criteria

- Console logs show correct zone index (0, 1, 2) for each piece placement
- Zone panels highlight blue (P1/spoon) or orange (P2/knife)
- Highlight alpha changes: soft (0.3) when held, solid (0.7) when released
- Both players on same zone + both released = green highlight
- Lifting a piece clears that player's highlight
- Piece placed outside zone area (story text region, off-screen) is ignored (zone = -1)


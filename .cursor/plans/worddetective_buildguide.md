# Word Detective — Step-by-Step Build Guide

> **What is this?** A phase-by-phase build guide for "Word Detective," a collaborative 2-player reading comprehension game for the Board.fun console. Each phase has a goal, steps, verification criteria, and suggested Cursor prompts.
>
> **How to use this:** Work through phases in order. Each phase builds on the last. Don't skip ahead — later phases assume earlier ones are working. Copy the Cursor prompts directly into Cursor chat. Adjust glyphIds and paths to match your actual project.

---

## Project Overview

**Game:** Word Detective — 2 players fill in story blanks by placing physical Board pieces on word choices. Agreement between players auto-confirms the selection. A wand piece reveals vocabulary hints.

**Tech Stack:** Unity 6 (C#) + Board SDK v3.2.1 + Chop Chop/Mushka Piece Set

**Display:** 1920×1080 (Board hardware resolution)

**Key SDK Concepts:**
- `BoardInput.GetActiveContacts(BoardContactType.Glyph)` — get all piece contacts
- `BoardContact.glyphId` — which piece (0 to N-1), NOT unique per contact
- `BoardContact.contactId` — unique per contact session, use this for tracking
- `BoardContact.screenPosition` — Vector2 in pixels (1920×1080)
- `BoardContact.phase` — Began, Moved, Stationary, Ended, Canceled
- `BoardContact.isTouched` — true when player is holding the piece, false when resting
- `BoardContact.orientation` — rotation in radians (CCW from vertical)
- One piece set model active at a time
- All contacts canceled when pause screen opens

**Required Using Statements:**
```csharp
using Board.Core;      // BoardApplication, BoardPlayer, BoardPauseScreenContext
using Board.Input;     // BoardInput, BoardContact, BoardContactType, BoardContactPhase
using Board.Session;   // BoardSession, BoardSessionPlayer
using Board.Save;      // BoardSaveGameManager, BoardSaveGameMetadata
```
Do NOT use `using Board;` — each namespace must be imported individually.

---

## Phase 0: Project Setup & Piece ID Mapping

**Goal:** Confirm the SDK works, identify which glyphId maps to which physical piece.

**Prerequisites:** Unity 6 installed, Board SDK `.tgz` imported, Chop Chop + Mushka model loaded, sample scene runs in simulator.

### Steps

**0.1** Create the project folder structure:

```
Assets/
├── Scripts/
├── Data/
│   └── Stories/
├── Art/
├── Audio/
└── Scenes/
```

> **Cursor Prompt:**
> ```
> Create the following empty folder structure under Assets/:
> - Scripts/
> - Data/Stories/
> - Art/
> - Audio/
> - Scenes/
> Also create a .cursorrules file in the project root. Paste in the Board SDK AI Assistant
> context from https://docs.dev.board.fun/more/ai-assistant
> ```

**0.2** Create a GlyphMapper script to identify all piece IDs:

> **Cursor Prompt:**
> ```
> Create a C# MonoBehaviour script at Assets/Scripts/GlyphMapper.cs that:
> 1. Uses Board.Input (BoardInput, BoardContact, BoardContactType, BoardContactPhase)
> 2. In Update(), calls BoardInput.GetActiveContacts(BoardContactType.Glyph)
> 3. For each contact with phase == BoardContactPhase.Began, logs to the Unity console:
>    "PIECE PLACED — glyphId: {glyphId}, contactId: {contactId}, position: {screenPosition}, isTouched: {isTouched}"
> 4. For each contact with phase == BoardContactPhase.Ended, logs:
>    "PIECE LIFTED — glyphId: {glyphId}, contactId: {contactId}"
> This is a temporary debug script. Keep it simple — no game logic.
> ```

**0.3** Create a new scene, attach the GlyphMapper to a GameObject, enter Play Mode, open the Simulator (Board → Input → Simulator), and place each piece from the palette one at a time. Record the mapping:

| Palette Icon | Physical Piece | glyphId |
|---|---|---|
| | Wand | |
| | Spoon | |
| | Knife | |
| | Sponge | |
| | Spice Grinder | |
| | Brush | |
| | Blower | |
| | Watering Can | |
| | Toy Bag | |

**0.4** Also test: place two pieces at once. Confirm they get different `contactId` values but may share `glyphId` if they're the same piece type.

### Done When

- [ ] You have a complete glyphId table for all Chop Chop + Mushka pieces
- [ ] You know which 3 glyphIds you'll use: wand, spoon (Player 1), knife (Player 2)
- [ ] Console logs show correct Began/Ended events for place and lift

---

## Phase 1: Screen Layout & Zone Detection

**Goal:** Display story text and three word-choice zones on screen. Detect which zone a piece is in.

### Steps

**1.1** Create the main game scene:

> **Cursor Prompt:**
> ```
> Create a new Unity scene at Assets/Scenes/WordDetective.unity with a 2D Canvas
> set to Screen Space - Overlay, reference resolution 1920x1080 (scale with screen size).
>
> Layout the following UI elements:
>
> TOP HALF (y: 540-1080):
> - A large TextMeshPro text area centered horizontally for story text.
>   Name it "StoryText". Font size 48. Color white. Width 1600, centered.
>
> BOTTOM HALF (y: 0-540):
> - Three equally-spaced rectangular panels arranged horizontally:
>   - "ZoneA" (left third: x 0-640), "ZoneB" (center: x 640-1280), "ZoneC" (right: x 1280-1920)
>   - Each panel: width 500, height 350, with rounded corners, subtle border
>   - Each panel contains a TextMeshPro child named "WordLabel" (font size 56, bold, centered)
>   - Each panel has a default state (dark gray background) and should be easy to recolor
>
> BOTTOM BAR (y: 0-80):
> - A horizontal bar with TextMeshPro elements for:
>   - "HintCounter" (left) — e.g. "Hints: ●●○"
>   - "SceneCounter" (center) — e.g. "Scene 3/7"
>   - "ScoreDisplay" (right) — e.g. "Score: 45"
>
> Use TextMeshPro for all text. Import TMP Essentials if prompted.
> ```

**1.2** Create the ZoneDetector script:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/ZoneDetector.cs — a MonoBehaviour that maps a screen position
> to one of three word zones.
>
> Requirements:
> - The word zone area occupies the lower portion of the 1920x1080 screen
>   (approximately y: 150 to 540 in screen coordinates)
> - Three zones split the horizontal space into thirds:
>   Zone 0 (left):   x 0 to 640
>   Zone 1 (center): x 640 to 1280
>   Zone 2 (right):  x 1280 to 1920
> - Public method: int GetZone(Vector2 screenPosition) → returns 0, 1, 2, or -1 if outside
> - Make the zone boundaries configurable via [SerializeField] fields so I can tune them
>   in the Inspector without recompiling
> - Add a public method: Rect GetZoneRect(int zoneIndex) that returns the screen-space
>   Rect for a given zone (useful for UI highlighting later)
> ```

**1.3** Create the PieceHandler script to route piece events:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/PieceHandler.cs — a MonoBehaviour that processes Board SDK
> piece contacts and routes them to the correct handler.
>
> Requirements:
> - Uses Board.Input (BoardInput, BoardContact, BoardContactType, BoardContactPhase)
> - Three [SerializeField] int fields: wandGlyphId, player1GlyphId, player2GlyphId
>   (so I can set them in the Inspector from my glyph mapping table)
> - In Update(), get all glyph contacts via BoardInput.GetActiveContacts(BoardContactType.Glyph)
> - For each contact:
>   - If glyphId == wandGlyphId → call HandleWand(contact)
>   - If glyphId == player1GlyphId → call HandlePlayerPiece(contact, 1)
>   - If glyphId == player2GlyphId → call HandlePlayerPiece(contact, 2)
>   - Otherwise ignore (unrecognized piece)
> - HandleWand: on Began phase, get zone from ZoneDetector, fire a C# event
>   OnWandPlaced(int zoneIndex)
> - HandlePlayerPiece: 
>   - On Began or Moved: fire OnPlayerZoneChanged(int player, int zone, bool isTouched)
>   - On Ended or Canceled: fire OnPlayerPieceLifted(int player)
> - Reference ZoneDetector via [SerializeField] (drag in Inspector)
> - Log all events to console with Debug.Log for now
> ```

**1.4** Create a simple zone highlight script:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/ZoneHighlighter.cs — a MonoBehaviour that visually highlights
> word zones when pieces are placed on them.
>
> Requirements:
> - References the three zone panels (ZoneA, ZoneB, ZoneC) via [SerializeField] Image fields
> - Has a method HighlightZone(int zoneIndex, int player, bool isTouched):
>   - player 1 = blue tint (Color: 0.3, 0.5, 1.0, alpha varies)
>   - player 2 = orange tint (Color: 1.0, 0.6, 0.2, alpha varies)
>   - If isTouched == true: alpha 0.3 (soft glow — "thinking" state)
>   - If isTouched == false: alpha 0.7 (solid — "committed" state)
> - Has a method ClearZone(int zoneIndex, int player): removes that player's highlight
> - Has a method ClearAll(): resets all zones to default
> - If BOTH players are on the same zone and both committed (isTouched == false),
>   show a bright green highlight (agreement state)
> - Subscribe to PieceHandler events in Start()
> ```

### Verification

Open Play Mode, open Simulator, place a simulated piece in each zone area. Confirm:
- [ ] Console logs show the correct zone index (0, 1, or 2) for each placement
- [ ] Zone panels highlight blue/orange based on which piece was placed
- [ ] Highlight changes from soft (held) to solid (released) based on isTouched
- [ ] Lifting the piece clears the highlight

---

## Phase 2: Story Engine & Data Loading

**Goal:** Load story JSON, display scenes with blanked words, and show three word options.

### Steps

**2.1** Create the story data models:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/StoryData.cs — C# data classes (NOT MonoBehaviours) for
> deserializing story JSON files. Use System.Serializable and JsonUtility-compatible format.
>
> Classes needed:
>
> [System.Serializable]
> public class StoryData {
>     public string id;
>     public string title;
>     public int grade;
>     public string theme;
>     public string description;
>     public int hint_budget;
>     public SceneData[] scenes;
>     public EndingData ending;
> }
>
> [System.Serializable]
> public class SceneData {
>     public int scene;
>     public string intro_text;
>     public string blank_text;        // contains {BLANK} placeholder
>     public string target_concept;
>     public OptionData[] options;      // always exactly 3
> }
>
> [System.Serializable]
> public class OptionData {
>     public string word;
>     public string type;              // "correct", "close", or "wrong"
>     public string hint;
>     public string outcome;
>     public string transition;        // nullable — only on correct answers
>     public string learn_note;        // nullable — only on wrong/close answers
> }
>
> [System.Serializable]
> public class EndingData {
>     public string perfect_score;
>     public string good_score;
>     public string okay_score;
> }
>
> Make sure all field names match the JSON exactly (snake_case) so JsonUtility
> can deserialize directly.
> ```

**2.2** Copy the story JSON into the project:

```bash
# Copy the brave_explorer.json into your Unity project
cp brave_explorer.json Assets/Data/Stories/brave_explorer.json
```

Make sure the file is in `Assets/Data/Stories/` so Unity includes it as a TextAsset, OR put it in `Assets/StreamingAssets/Stories/` if you prefer file-system loading.

**2.3** Create the StoryEngine:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/StoryEngine.cs — a MonoBehaviour that loads and manages
> story progression.
>
> Requirements:
> - [SerializeField] TextAsset storyFile — drag the JSON file in the Inspector
> - On Awake(), deserialize the JSON into a StoryData object using JsonUtility.FromJson
> - Track current scene index (starts at 0)
> - Public methods:
>   - SceneData GetCurrentScene() — returns current scene data
>   - OptionData GetOption(int zoneIndex) — returns the option at that zone index (0,1,2)
>   - string GetDisplayText() — returns blank_text with {BLANK} replaced by "_________"
>   - string GetIntroText() — returns intro_text for current scene
>   - void AdvanceScene() — increments scene index
>   - bool IsStoryComplete() — true if past last scene
>   - int GetSceneCount() — total scenes
>   - int GetCurrentSceneNumber() — 1-indexed for display
>   - int GetHintBudget() — from story data
>   - string GetEndingText(int correctCount) — returns appropriate ending based on score
>     (perfect = all correct, good = most correct, okay = less than half)
> - Fire a C# event OnSceneChanged(SceneData scene) when scene advances
>
> IMPORTANT: JsonUtility requires the JSON to NOT have a top-level array. Our JSON
> has a top-level object which is fine. But note that JsonUtility needs field names
> to match exactly.
> ```

**2.4** Wire up the UI to display story content:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/UIController.cs — a MonoBehaviour that updates all on-screen
> text and manages display states.
>
> Requirements:
> - [SerializeField] references to:
>   - TMP_Text storyText (the main story text area)
>   - TMP_Text[] wordLabels (array of 3, one per zone)
>   - TMP_Text hintCounter
>   - TMP_Text sceneCounter
>   - TMP_Text scoreDisplay
>   - GameObject hintPanel (a panel that slides in to show hint text)
>   - TMP_Text hintText (text inside the hint panel)
>
> - Public methods:
>   - DisplayScene(SceneData scene):
>     1. Set storyText to scene.intro_text + "\n\n" + scene.blank_text with {BLANK}
>        replaced by a highlighted "________" (use rich text: <color=#FFD700>________</color>)
>     2. Set each wordLabels[i] to scene.options[i].word (capitalized)
>     3. Update sceneCounter text
>
>   - ShowHint(string hintText, int remainingHints):
>     1. Set hintPanel active, populate hintText
>     2. Update hintCounter (use filled/empty circles: ● for remaining, ○ for used)
>     3. After 5 seconds, hide the hint panel (use a coroutine)
>
>   - ShowOutcome(string outcomeText, string type):
>     1. Replace story text with the outcome text
>     2. Color-code based on type: green for "correct", yellow for "close", red for "wrong"
>     3. If type is "wrong", show a "Try Again" prompt
>     4. If type is "correct" or "close", show a "Lift pieces to continue" prompt
>
>   - ShowDisagreement():
>     1. Show a message: "You picked different words! Discuss and agree."
>     2. Subtle animation or pulsing text
>
>   - ShowEnding(string endingText, int score, int totalScenes):
>     1. Display the ending text and final score
>
>   - UpdateScore(int score):
>     1. Update the scoreDisplay
>
> Use TextMeshPro (TMPro namespace) for all text components.
> ```

### Verification

- [ ] Play Mode shows the first scene's intro text and blank text with a gold "________"
- [ ] Three word options appear in the zone panels
- [ ] Scene counter shows "Scene 1/7"
- [ ] You can call DisplayScene with different scene data and the UI updates

---

## Phase 3: Game State Machine & Agreement

**Goal:** Wire up the full game loop — scene display → voting → agreement → resolution → advance.

### Steps

**3.1** Create the GameManager state machine:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/GameManager.cs — the central MonoBehaviour that orchestrates
> the entire game flow as a state machine.
>
> States (use an enum called GameState):
>   TITLE          — "Word Detective" title screen. Wait for any piece placement to start.
>   SCENE_INTRO    — Show intro text for 3 seconds, then transition to PLAYING.
>   PLAYING        — Main gameplay state. Players can investigate (wand) and vote (spoon/knife).
>   RESOLVING      — Show outcome text. Wait for both pieces to be lifted to advance.
>   GAME_COMPLETE  — Show ending screen with score.
>
> References (all via [SerializeField]):
>   - StoryEngine storyEngine
>   - PieceHandler pieceHandler
>   - AgreementChecker agreementChecker (create this next)
>   - ZoneHighlighter zoneHighlighter
>   - UIController uiController
>   - WandHandler wandHandler (create this next)
>   - ScoreManager scoreManager (create this next)
>   - InteractionLogger logger (create later)
>
> Behavior per state:
>
> TITLE:
>   - Display title text and "Place any piece to begin"
>   - On any piece Began event → transition to SCENE_INTRO
>
> SCENE_INTRO:
>   - Call uiController.DisplayScene(storyEngine.GetCurrentScene())
>   - Show intro_text first, then after a brief delay show the full scene with blank
>   - Transition to PLAYING
>
> PLAYING:
>   - Listen for PieceHandler events:
>     - OnWandPlaced → tell WandHandler to reveal hint for that zone
>     - OnPlayerZoneChanged → update ZoneHighlighter + AgreementChecker
>     - OnPlayerPieceLifted → clear that player from AgreementChecker
>   - Listen for AgreementChecker.OnAgreementReached(zoneIndex):
>     - Get the chosen option from StoryEngine
>     - Tell ScoreManager to record the result
>     - Call uiController.ShowOutcome()
>     - Transition to RESOLVING
>   - Listen for AgreementChecker.OnDisagreement:
>     - Call uiController.ShowDisagreement()
>     - Stay in PLAYING (players must re-place to agree)
>
> RESOLVING:
>   - Ignore new piece placements in zones
>   - Track whether both player pieces have been lifted (Ended phase)
>   - When BOTH pieces are lifted:
>     - If the answer was "wrong" → allow retry (go back to PLAYING, same scene)
>     - If "correct" or "close" → advance to next scene
>     - If story is complete → transition to GAME_COMPLETE
>     - Otherwise → transition to SCENE_INTRO for next scene
>   - Reset AgreementChecker and ZoneHighlighter
>
> GAME_COMPLETE:
>   - Call uiController.ShowEnding() with the appropriate ending text
>   - On any piece placement → restart game (reload scene or reset state)
>
> Use a private GameState currentState field and a ChangeState(GameState newState) method
> that handles enter/exit logic for each state.
>
> IMPORTANT: In the RESOLVING and TITLE states, PieceHandler events should be ignored
> or handled differently. Use the currentState check at the top of each event handler.
> ```

**3.2** Create the AgreementChecker:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/AgreementChecker.cs — a MonoBehaviour that tracks whether
> both players have committed to the same word zone.
>
> Requirements:
> - Tracks per player: zone index (int, -1 if not placed), isTouched (bool)
> - Public methods:
>   - SetPlayerZone(int player, int zone, bool isTouched)
>   - ClearPlayerZone(int player) — resets that player's zone to -1
>   - Reset() — clears both players
>   - (int, int) GetPlayerZones() — returns both zone values for UI display
>
> - In Update() or via a public CheckAgreement() called by GameManager:
>   - Skip if either player zone is -1 (not placed)
>   - Skip if either player isTouched is true (still holding — not committed)
>   - If both zones match → fire event OnAgreementReached(int zoneIndex)
>   - If zones differ → fire event OnDisagreement()
>   - Use a flag to prevent firing the same event multiple times
>     (reset the flag when any player changes zone or lifts piece)
>
> Events:
>   - public event System.Action<int> OnAgreementReached
>   - public event System.Action OnDisagreement
> ```

**3.3** Create the WandHandler:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/WandHandler.cs — a MonoBehaviour that manages hint reveals.
>
> Requirements:
> - [SerializeField] int maxHints (set from story data hint_budget)
> - Private int hintsUsed
> - Reference to UIController and StoryEngine (via [SerializeField])
>
> - Public method RevealHint(int zoneIndex):
>   1. If hintsUsed >= maxHints → show "No hints remaining" via UIController, return
>   2. Get the current scene's option at zoneIndex from StoryEngine
>   3. Call uiController.ShowHint(option.hint, maxHints - hintsUsed - 1)
>   4. Increment hintsUsed
>   5. Fire event OnHintUsed(int zoneIndex, string word) for logging
>
> - Public method Reset() — resets hintsUsed to 0
> - Public method SetBudget(int budget) — sets maxHints
> - Public int GetRemainingHints() → maxHints - hintsUsed
>
> Events:
>   - public event System.Action<int, string> OnHintUsed
> ```

**3.4** Create the ScoreManager:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/ScoreManager.cs — a MonoBehaviour that tracks score and stats.
>
> Requirements:
> - Private int score, int correctCount, int closeCount, int wrongCount, int retryCount
> - Reference to UIController (via [SerializeField])
>
> - Public method RecordResult(string type):
>   - "correct" → score += 10, correctCount++
>   - "close" → score += 3, closeCount++
>   - "wrong" → score += 0, wrongCount++
>   - Update UI via uiController.UpdateScore(score)
>
> - Public method RecordRetry(): retryCount++
>
> - Getters: GetScore(), GetCorrectCount(), GetTotalAnswered(), GetAccuracy() (float 0-1)
>
> - Public method Reset() — zeros everything
> ```

### Verification

Play Mode test flow (using simulator):
- [ ] Title screen shows, any piece placement starts the game
- [ ] First scene displays with intro text, then blank text + word options
- [ ] Placing spoon on Zone A highlights it blue
- [ ] Placing knife on Zone B highlights it orange
- [ ] "Discuss!" message appears (disagreement)
- [ ] Moving knife to Zone A → both committed → agreement triggers
- [ ] Outcome text displays
- [ ] Lifting both pieces advances to next scene
- [ ] After all 7 scenes, ending screen shows with score

---

## Phase 4: Wand Hints & Story Content

**Goal:** Wand piece reveals hints. Load and play through the full Brave Explorer story.

### Steps

**4.1** Wire up the wand interaction:

The WandHandler should already be created. Now connect it:

> **Cursor Prompt:**
> ```
> In GameManager.cs, wire up the wand interaction:
>
> When PieceHandler fires OnWandPlaced(int zoneIndex) AND currentState == PLAYING:
>   1. Call wandHandler.RevealHint(zoneIndex)
>   2. The hint panel should appear showing the hint text for that word option
>   3. After 5 seconds (or when wand is lifted), hide the hint panel
>
> Also: when transitioning to a new scene (SCENE_INTRO state enter):
>   - Do NOT reset the wand hint budget — hints are per story, not per scene
>   - Update the hint counter display
> ```

**4.2** Add the brave_explorer.json to the project:

```bash
# If not already done, ensure the story file is in the right location
# For TextAsset loading:
cp brave_explorer.json Assets/Data/Stories/brave_explorer.json
```

In the Inspector: select the StoryEngine component and drag `brave_explorer.json` into the `storyFile` TextAsset field.

**4.3** Playtest the full story:

Open the Simulator, enable simulation, and play through all 7 scenes. For each scene:
1. Read the story text
2. Place the wand on a word to see its hint
3. Place spoon and knife on the same word
4. Read the outcome
5. Lift both pieces to advance

Check that:
- [ ] All 7 scenes display correctly (no JSON parsing errors)
- [ ] Hints show the right text for each word option
- [ ] Correct/close/wrong outcomes display with appropriate color coding
- [ ] The ending text appears after Scene 7 with the right tier based on score
- [ ] The "valuable" callback (wrong in Scene 1, correct in Scene 7) works properly

---

## Phase 5: Interaction Logging (CSV)

**Goal:** Log every meaningful interaction to a CSV file for the "Cognitive Genome" proof-of-concept.

### Steps

**5.1** Create the InteractionLogger:

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/InteractionLogger.cs — a MonoBehaviour that logs game
> interactions to a CSV file.
>
> Requirements:
> - On Awake(), create a CSV file at Application.persistentDataPath + "/interaction_log.csv"
> - Write header row:
>   timestamp,event,piece,glyph_id,player,zone,word,is_touched,story_id,scene,grade
>
> - Public method LogEvent(string eventType, string piece, int glyphId, int player,
>   int zone, string word, bool isTouched, string storyId, int scene, int grade):
>   1. Format timestamp as ISO 8601 (System.DateTime.Now.ToString("o"))
>   2. Append a CSV row to the file
>   3. Also Debug.Log the row for console visibility
>
> - Convenience methods that wrap LogEvent:
>   - LogHintReveal(int zone, string word, int glyphId, string storyId, int scene, int grade)
>   - LogZoneEnter(int player, int zone, string word, bool isTouched, int glyphId, string storyId, int scene, int grade)
>   - LogCommit(int player, int zone, string word, int glyphId, string storyId, int scene, int grade)
>   - LogAgreement(int zone, string word, string storyId, int scene, int grade)
>   - LogDisagreement(string storyId, int scene, int grade)
>   - LogResult(string word, string resultType, string storyId, int scene, int grade)
>
> - On application quit (OnApplicationQuit or OnDestroy), flush and close the file writer
>
> - Public method GetLogPath() → returns the full file path (for README documentation)
>
> Use System.IO.StreamWriter with autoFlush = true so data isn't lost on crash.
> ```

**5.2** Wire up logging to game events:

> **Cursor Prompt:**
> ```
> In GameManager.cs, subscribe to all relevant events and call InteractionLogger methods:
>
> - PieceHandler.OnWandPlaced → logger.LogHintReveal(...)
> - PieceHandler.OnPlayerZoneChanged → logger.LogZoneEnter(...)
>   (only log when zone actually changes, not every frame)
> - AgreementChecker.OnAgreementReached → logger.LogAgreement(...)
> - AgreementChecker.OnDisagreement → logger.LogDisagreement(...)
> - When isTouched changes from true to false for a player → logger.LogCommit(...)
> - When outcome is resolved → logger.LogResult(...)
>
> Pass the current story context (storyId, scene number, grade) from StoryEngine.
> ```

**5.3** Verify the CSV output:

After a playthrough, check the file:

```bash
# Find the log file (macOS)
cat ~/Library/Application\ Support/DefaultCompany/WordDetective/interaction_log.csv
```

### Verification

- [ ] CSV file is created on game start
- [ ] Every wand hint, zone enter, commit, agree/disagree, and result is logged
- [ ] Timestamps are correct and in order
- [ ] The CSV can be opened in Excel/Google Sheets and makes sense

---

## Phase 6: Visual Polish & Feedback

**Goal:** Make the game feel good — animations, colors, sound, transitions.

### Steps

**6.1** Add zone animations:

> **Cursor Prompt:**
> ```
> Enhance ZoneHighlighter.cs with animations:
>
> 1. When a player enters a zone (isTouched = true): 
>    - Smoothly lerp the zone panel's color to the player color at 0.3 alpha
>    - Scale the panel to 1.05x with a gentle bounce (use DOTween if available,
>      otherwise a coroutine with Mathf.Lerp and AnimationCurve)
>
> 2. When a player commits (isTouched = false):
>    - Snap the color to full player color at 0.7 alpha
>    - Add a subtle "lock in" effect (brief flash, then settle)
>
> 3. When agreement is reached (both in same zone, both committed):
>    - Bright green pulse on the zone
>    - Scale up to 1.1x then back to 1.0x
>    - If possible, spawn simple particle confetti (or just flash the screen gold briefly)
>
> 4. When disagreement detected:
>    - Both zones briefly flash red then return to player colors
>    - Subtle shake animation on the "Discuss!" text
>
> 5. Scene transition:
>    - Fade all zones to black, then fade in with new content
>
> Keep all animations short (0.2-0.5 seconds). The game should feel responsive.
> If DOTween isn't installed, use coroutines with AnimationCurve.EaseInOut.
> ```

**6.2** Add outcome screen styling:

> **Cursor Prompt:**
> ```
> Enhance UIController.ShowOutcome() with visual differentiation:
>
> - "correct": 
>   - Story text in white, outcome text with a green left border or green tint
>   - Show a "✓ Correct!" badge above the outcome
>   - Display the transition text (if present) below the outcome
>   - Show "Lift both pieces to continue →"
>
> - "close": 
>   - Outcome text with a yellow/amber left border
>   - Show a "~ Almost!" badge
>   - Display the learn_note in italics below the outcome
>   - Show "Lift both pieces to continue →"
>
> - "wrong": 
>   - Outcome text with a red left border
>   - Show a "✗ Not quite!" badge
>   - Display the learn_note in italics below the outcome
>   - Show "Lift both pieces to try again!"
>
> All outcomes should have smooth fade-in (0.3s).
> ```

**6.3** Add sound effects (optional but recommended for demo):

> **Cursor Prompt:**
> ```
> Create Assets/Scripts/SFXManager.cs — a simple audio manager.
>
> Requirements:
> - [SerializeField] AudioClip fields for:
>   - piecePlaced (soft thud)
>   - hintRevealed (magical chime)
>   - agreement (cheerful ding)
>   - disagreement (gentle buzz)
>   - correctAnswer (success fanfare)
>   - closeAnswer (uncertain tone)  
>   - wrongAnswer (comical boing)
>   - sceneAdvance (page turn swoosh)
>
> - Uses AudioSource.PlayOneShot() for each
> - Public methods matching each sound: PlayPiecePlaced(), PlayAgreement(), etc.
> - Reference from GameManager, called at appropriate moments
>
> For MVP, use free sounds from Unity Asset Store or freesound.org.
> If no audio files available yet, create the script anyway with the architecture —
> sounds can be added later by dragging clips into the Inspector.
> ```

### Verification

- [ ] Zone highlights animate smoothly (not instant on/off)
- [ ] Agreement trigger feels celebratory
- [ ] Correct/close/wrong outcomes are visually distinct
- [ ] Scene transitions feel like turning a page
- [ ] Sound effects play at the right moments (if audio files added)

---

## Phase 7: End-to-End Playtest & Bug Fixes

**Goal:** Complete a full playthrough with no crashes. Fix all issues found.

### Steps

**7.1** Full playtest checklist:

Play through all 7 scenes of "The Brave Explorer" in the simulator. For EACH scene:

- [ yes] Intro text displays correctly
- [ yes] Blank text shows with gold "________"
- [ yes] All three words display in zones
- [ yes] Wand hint works for each word option 
- [ yes] Hint counter decrements correctly
- [ yes] Player 1 (spoon) highlights blue
- [ yes] Player 2 (knife) highlights orange
- [ yes] Disagreement message appears when pieces in different zones
- [ yes] Agreement triggers when both pieces in same zone, both released
- [ yes] Correct outcome shows green
- [ yes] Close outcome shows yellow with learn_note
- [ yes] Wrong outcome shows red with learn_note and retry option
- [ no] Lifting both pieces advances the scene (or retries on wrong) -- note: i don't have a way to pick up both pieces at the same time while in play mode but if I disable the board simulation then the scene advances as if the pieces were lifted. So the answer maybe yes actually. 
- [ yes] Score updates correctly (+10 correct, +3 close, +0 wrong)
- [ yes] CSV log captures all events

After Scene 7:
- [ yes] Ending screen shows appropriate text based on score tier
- [ yes] Final score displays

Additional Notes after playtest:
- I noticed that ALL of the correct answers are on the left. I think we need to mix it up a bit. 
- I noticed that when the agreement triggers when both pieces are in the same zone, the box turns green for both the wrong answers and almost answers. I think if they (both players) agree on a wrong answer the box should turn red, and if they agree on the almost answer the box should turn yellow. It should only turn green if they agree on the correct answer.


**7.2** Edge case testing:

> **Cursor Prompt:**
> ```
> Review all scripts for these edge cases and add handling where missing:
>
> 1. Player places piece OUTSIDE all zones (in the story text area or off-screen)
>    → Should be ignored, no zone highlight
>
> 2. Player lifts and re-places piece rapidly
>    → Should not cause double-counting or stale state
>
> 3. Wand placed on same zone twice in a row
>    → Should show hint again (not error), but still decrement hint counter only once per zone per scene
>    (Actually: should it use a hint each time? Design decision. For now: each wand placement costs 1 hint.)
>
> 4. Both players place on wrong answer, see outcome, lift pieces, then one player
>    places on correct answer before the other lifts
>    → Should transition back to PLAYING cleanly and allow re-voting
>
> 5. Piece placed during scene transition animation
>    → Should be ignored (check currentState != PLAYING)
>
> 6. All hints used, wand placed again
>    → Show "No hints remaining — talk it out!" briefly, no error
>
> 7. Story JSON fails to parse
>    → Show error message on screen, don't crash. Log the parse error.
>
> Add null checks and state guards wherever needed.
> ```

**7.3** Fix any bugs found during testing.

### Verification

- [ yes ] Full 7-scene playthrough completes without errors
- [ yes ] No console errors or warnings (yellow or red)
- [ ] CSV log is complete and correctly formatted
- [ ] All edge cases handled gracefully

---

## Phase 8: Demo Video & README

**Goal:** Record a 3-5 minute demo and write the project README.

### Steps

**8.1** Plan the demo video:

Record the screen while playing in the simulator. Show:

1. **(0:00-0:30)** Title screen → game starts
2. **(0:30-1:30)** Scene 1: Show the wand revealing a hint, both players voting, agreement, correct outcome
3. **(1:30-2:30)** Scene 3 (rope bridge): Show disagreement → discussion → re-vote → agreement on wrong answer → funny outcome → retry → correct answer
4. **(2:30-3:30)** Scene 7 (the callback): Show "valuable" being correct this time (callback from Scene 1). Ending screen with score
5. **(3:30-4:30)** Show the CSV log file briefly. Explain the "Cognitive Genome" data capture
6. **(4:30-5:00)** Recap: collaborative play, physical pieces, vocabulary learning, interaction tracking

I'll do this manually myself using the screen recording software on my laptop. However, you can create an outline and video script for my to follow / read off of. 

**8.2** Write the README:

> **Cursor Prompt:**
> ```
> Create a README.md for the Word Detective project with these sections:
>
> # Word Detective 🔍📖
> A collaborative reading comprehension game for the Board.fun console.
>
> ## Overview
> Brief description: 2 players, fill-in-the-blank vocabulary, physical pieces,
> branching story outcomes. Built for the Superbuilders "Board of Education" challenge.
>
> ## How to Play
> - Player 1 uses the SPOON, Player 2 uses the KNIFE
> - Read the story and choose the word that fits the blank
> - Place the WAND on a word to reveal a hint (limited uses!)
> - Both players must agree — place your pieces on the same word
> - Correct words advance the story. Wrong words are funny and educational!
>
> ## Setup & Running
> ### Prerequisites
> - Unity 6 (6000.0+)
> - Board SDK v3.2.1
> - Chop Chop + Mushka Piece Set Model
>
> ### Running in Simulator
> 1. Open WordDetective.unity scene
> 2. Enter Play Mode
> 3. Board → Input → Simulator → Enable Simulation
> 4. Use the piece palette to simulate spoon, knife, and wand placements
>
> ### Building for Board Hardware
> ```bash
> # Build APK in Unity: File → Build Settings → Build
> bdb install path/to/WordDetective.apk
> bdb launch com.gauntlet.worddetective
> ```
>
> ## Piece Mapping
> | Piece | Role | glyphId |
> |-------|------|---------|
> | Wand  | Hint Revealer | [TBD] |
> | Spoon | Player 1 Selector | [TBD] |
> | Knife | Player 2 Selector | [TBD] |
>
> ## Story Content
> - "The Brave Explorer" (Grade 3, 7 scenes)
> - Vocabulary source: GreatSchools.org 3rd grade academic word list
> - Adding new stories: Create a JSON file following the format in Data/Stories/
>
> ## Interaction Logging
> All gameplay interactions are logged to CSV at:
> `[Application.persistentDataPath]/interaction_log.csv`
> This captures piece placements, hints used, agreements, and outcomes —
> a simplified "Cognitive Genome" proof-of-concept.
>
> ## Architecture
> Brief description of scripts and their roles.
>
> ## Credits
> - Alberto Jauregui — Gauntlet AI Fellowship Cohort 4
> - Vocabulary: GreatSchools.org
> - Board SDK: Board.fun (Harris Hill Products Inc)
> - Story content reviewed by [wife's name if she wants credit]
> ```

**8.3** Ensure all deliverables are ready:

- [ ] Game prototype runs in simulator (or sideloaded on Board)
- [ ] CSV log file from sample playthrough
- [ ] 3-5 minute demo video
- [ ] README.md with setup instructions

---

## Quick Reference: All Scripts

| Script | Purpose | Phase |
|--------|---------|-------|
| `GlyphMapper.cs` | Temporary debug — logs piece glyphIds | 0 |
| `ZoneDetector.cs` | Maps screenPosition → zone index (0,1,2,-1) | 1 |
| `PieceHandler.cs` | Routes Board SDK contacts to game logic | 1 |
| `ZoneHighlighter.cs` | Visual feedback on zone panels | 1 |
| `StoryData.cs` | Data classes for JSON deserialization | 2 |
| `StoryEngine.cs` | Loads story JSON, manages scene progression | 2 |
| `UIController.cs` | Updates all on-screen text and UI states | 2 |
| `GameManager.cs` | Central state machine orchestrating game flow | 3 |
| `AgreementChecker.cs` | Detects when both players commit to same zone | 3 |
| `WandHandler.cs` | Manages hint reveals and budget | 3 |
| `ScoreManager.cs` | Tracks score and result counts | 3 |
| `InteractionLogger.cs` | Writes CSV interaction log | 5 |
| `SFXManager.cs` | Plays sound effects | 6 |

---

## Quick Reference: Game States

```
TITLE → (any piece placed) → SCENE_INTRO → (auto after delay) → PLAYING
                                                                    │
                                            ┌───────────────────────┤
                                            │                       │
                                     wand placed            both players vote
                                     → reveal hint          → check agreement
                                            │                       │
                                            └───────┐       ┌──────┴───────┐
                                                    │       │              │
                                               (stay in  AGREE         DISAGREE
                                                PLAYING)    │         (stay in
                                                            │          PLAYING)
                                                            ▼
                                                       RESOLVING
                                                            │
                                                ┌───────────┴───────────┐
                                                │                       │
                                          wrong answer            correct/close
                                          + both lifted            + both lifted
                                                │                       │
                                                ▼                       ▼
                                        back to PLAYING          SCENE_INTRO
                                        (same scene, retry)      (next scene)
                                                                        │
                                                                  (if last scene)
                                                                        │
                                                                        ▼
                                                                 GAME_COMPLETE
```

---

## Quick Reference: Board SDK Essentials

```csharp
// Get pieces
var pieces = BoardInput.GetActiveContacts(BoardContactType.Glyph);

// Get fingers
var fingers = BoardInput.GetActiveContacts(BoardContactType.Finger);

// Key properties on BoardContact:
contact.contactId       // unique per contact session — use for tracking
contact.glyphId         // which piece type (0 to N-1) — NOT unique
contact.screenPosition  // Vector2 in pixels (1920×1080)
contact.orientation     // float in radians (CCW from vertical)
contact.isTouched       // bool: finger on piece (true) vs resting (false)
contact.phase           // Began, Moved, Stationary, Ended, Canceled

// Phase helpers
contact.phase.IsActive()           // true for Began/Moved/Stationary
contact.phase.IsEndedOrCanceled()  // true for Ended/Canceled

// Namespaces (import individually, never "using Board;")
using Board.Input;     // BoardInput, BoardContact, BoardContactType, BoardContactPhase
using Board.Core;      // BoardApplication, BoardPauseScreenContext
using Board.Session;   // BoardSession, BoardSessionPlayer
using Board.Save;      // BoardSaveGameManager
```
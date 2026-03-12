---
name: Phase 2 Story Engine
overview: Create the story data layer (JSON models, story content, engine, and UI controller) for Word Detective Phase 2, enabling story text display, scene progression, and word option rendering.
todos:
  - id: story-data-models
    content: Create Assets/Scripts/StoryData.cs with StoryData, SceneData, OptionData, EndingData serializable classes
    status: completed
  - id: brave-explorer-json
    content: Author Assets/Data/Stories/brave_explorer.json — full 7-scene story with vocabulary, hints, outcomes, and the Scene 1/7 'valuable' callback
    status: completed
  - id: story-engine
    content: Create Assets/Scripts/StoryEngine.cs — JSON loading, scene progression, display text formatting, ending text selection
    status: completed
  - id: ui-controller
    content: Create Assets/Scripts/UIController.cs — DisplayScene, ShowHint, ShowOutcome, ShowDisagreement, ShowEnding, UpdateScore
    status: completed
  - id: scene-wiring
    content: Update WordDetectiveSceneSetup.cs to add StoryEngine and UIController components with auto-wired SerializeField references
    status: completed
isProject: false
---

# Phase 2: Story Engine & Data Loading

## Current State

Phase 1 is complete. The project has:

- [ZoneDetector.cs](Assets/Scripts/ZoneDetector.cs) — proportional zone mapping
- [PieceHandler.cs](Assets/Scripts/PieceHandler.cs) — Board SDK contact routing with events
- [ZoneHighlighter.cs](Assets/Scripts/ZoneHighlighter.cs) — visual zone feedback
- [WordDetectiveSceneSetup.cs](Assets/Scripts/Editor/WordDetectiveSceneSetup.cs) — editor scene builder
- Scene UI: Canvas (1920x1080), StoryText, ZoneA/B/C with WordLabels, BottomBar (HintCounter, SceneCounter, ScoreDisplay), HintPanel

**No story content or data scripts exist yet.** The `Assets/Data/Stories/` folder is empty.

## Pre-existing Issue (flagged, not blocking)

`ZoneDetector.cs` still uses `Screen.width`/`Screen.height` instead of the Board's fixed 1920x1080 reference (per the [fix_zone_coordinates plan](.cursor/plans/fix_zone_coordinates_80d79fa4.plan.md)). This will matter on device but works in simulator if Game view matches. Can be fixed alongside or deferred.

---

## Task Breakdown

### 2.1 — Create StoryData.cs (data models)

Create `Assets/Scripts/StoryData.cs` with `[System.Serializable]` plain C# classes:

- `StoryData` — top-level: id, title, grade, theme, description, hint_budget, scenes[], ending
- `SceneData` — scene number, intro_text, blank_text (with `{BLANK}`), target_concept, options[3]
- `OptionData` — word, type ("correct"/"close"/"wrong"), hint, outcome, transition (nullable), learn_note (nullable)
- `EndingData` — perfect_score, good_score, okay_score

All field names snake_case to match `JsonUtility` deserialization. No MonoBehaviour — pure data.

### 2.2 — Author brave_explorer.json

Create `Assets/Data/Stories/brave_explorer.json` — the full 7-scene "Brave Explorer" story (Grade 3 vocabulary). Structure:

- 7 scenes, each with intro_text, blank_text containing `{BLANK}`, target_concept, and exactly 3 options
- Each option has: word, type, hint, outcome; correct options get transition; wrong/close get learn_note
- hint_budget: 5 (shared across all scenes)
- 3 ending tiers (perfect_score, good_score, okay_score)
- Scene 1 uses "valuable" as a wrong answer; Scene 7 calls it back as the correct answer (per build guide spec)
- Vocabulary sourced from 3rd grade academic word list themes (exploration, nature, problem-solving)

### 2.3 — Create StoryEngine.cs

Create `Assets/Scripts/StoryEngine.cs` (MonoBehaviour) that:

- Loads story JSON from a `[SerializeField] TextAsset storyFile` via `JsonUtility.FromJson<StoryData>`
- Tracks current scene index (starts at 0)
- Exposes: `GetCurrentScene()`, `GetOption(int zoneIndex)`, `GetDisplayText()` (replaces `{BLANK}` with gold-colored underscores), `GetIntroText()`, `AdvanceScene()`, `IsStoryComplete()`, `GetSceneCount()`, `GetCurrentSceneNumber()` (1-indexed), `GetHintBudget()`, `GetEndingText(int correctCount)`
- Fires `event Action<SceneData> OnSceneChanged` when scene advances
- Wraps `FromJson` in try/catch with `Debug.LogError` for parse failures

### 2.4 — Create UIController.cs

Create `Assets/Scripts/UIController.cs` (MonoBehaviour) that wires to existing scene UI elements:

- SerializeField refs: `TMP_Text storyText`, `TMP_Text[] wordLabels` (3), `TMP_Text hintCounter`, `TMP_Text sceneCounter`, `TMP_Text scoreDisplay`, `GameObject hintPanel`, `TMP_Text hintText`
- `DisplayScene(SceneData scene)` — sets story text with gold `<color=#FFD700>________</color>` blank, populates word labels, updates scene counter
- `ShowHint(string hint, int remaining)` — shows hint panel, updates hint counter with filled/empty circles, auto-hides after 5s via coroutine
- `ShowOutcome(string outcome, string type)` — replaces story text with color-coded outcome (green/yellow/red), shows contextual prompt ("Lift pieces to continue" vs "Lift pieces to try again")
- `ShowDisagreement()` — shows "You picked different words! Discuss and agree."
- `ShowEnding(string ending, int score, int totalScenes)` — final score display
- `UpdateScore(int score)` — updates score text

### 2.5 — Wire up and attach components in scene

- Add `StoryEngine` component to GameController (or new GameObject)
- Add `UIController` component and wire SerializeField refs to existing scene UI objects
- Drag `brave_explorer.json` into StoryEngine's `storyFile` field
- The editor scene setup script (`WordDetectiveSceneSetup.cs`) should be updated to add these new components and wire refs automatically

---

## Verification (from build guide)

After completion, in Play Mode:

- First scene's intro text and blank text display with gold "________"
- Three word options appear in zone panels
- Scene counter shows "Scene 1/7"
- Calling `DisplayScene()` with different scene data updates the UI correctly

## File Summary


| File                                               | Action                                         |
| -------------------------------------------------- | ---------------------------------------------- |
| `Assets/Scripts/StoryData.cs`                      | Create                                         |
| `Assets/Data/Stories/brave_explorer.json`          | Create                                         |
| `Assets/Scripts/StoryEngine.cs`                    | Create                                         |
| `Assets/Scripts/UIController.cs`                   | Create                                         |
| `Assets/Scripts/Editor/WordDetectiveSceneSetup.cs` | Update (add StoryEngine + UIController wiring) |



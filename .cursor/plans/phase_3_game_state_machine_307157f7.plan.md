---
name: Phase 3 Game State Machine
overview: Create the four Phase 3 scripts (GameManager, AgreementChecker, WandHandler, ScoreManager), update UIController to remove the temporary bootstrap, and update the editor scene setup to wire everything together.
todos:
  - id: agreement-checker
    content: Create Assets/Scripts/AgreementChecker.cs — player zone tracking, agreement/disagreement events, CheckAgreement() method
    status: completed
  - id: wand-handler
    content: Create Assets/Scripts/WandHandler.cs — hint budget management, RevealHint(), OnHintUsed event
    status: completed
  - id: score-manager
    content: Create Assets/Scripts/ScoreManager.cs — score/result tracking, RecordResult(), RecordRetry()
    status: completed
  - id: game-manager
    content: Create Assets/Scripts/GameManager.cs — state machine (Title/SceneIntro/Playing/Resolving/GameComplete), event subscriptions, state transitions
    status: completed
  - id: update-uicontroller
    content: Update UIController.cs Start() to defer to GameManager when present
    status: completed
  - id: update-scene-setup
    content: Update WordDetectiveSceneSetup.cs to add and wire GameManager, AgreementChecker, WandHandler, ScoreManager
    status: completed
isProject: false
---

# Phase 3: Game State Machine & Agreement

## Context

Phase 2 left us with working story loading and UI display. Currently `UIController.Start()` has a temporary bootstrap that auto-displays the first scene. Phase 3 replaces that with a proper state machine that orchestrates the full game loop.

## Existing Interfaces (from Phases 1-2)

Key events/methods Phase 3 will consume:

- **PieceHandler** events: `OnWandPlaced(int zone)`, `OnPlayerZoneChanged(int player, int zone, bool isTouched)`, `OnPlayerPieceLifted(int player)`
- **StoryEngine**: `GetCurrentScene()`, `GetOption(int)`, `AdvanceScene()`, `IsStoryComplete()`, `GetHintBudget()`, `GetEndingText(int)`, `GetSceneCount()`
- **UIController**: `Init(StoryEngine)`, `DisplayScene(SceneData)`, `ShowHint(string, int)`, `ShowOutcome(string, string)`, `ShowDisagreement()`, `ShowEnding(string, int, int)`, `UpdateScore(int)`, `ShowTitleScreen()`
- **ZoneHighlighter**: `ClearAll()` (already self-subscribes to PieceHandler for zone visuals)

## New Scripts (4 files)

### 3.1 — AgreementChecker.cs

Create [Assets/Scripts/AgreementChecker.cs](Assets/Scripts/AgreementChecker.cs)

- Tracks per-player state: `zone` (int, -1 if unplaced), `isTouched` (bool)
- `SetPlayerZone(int player, int zone, bool isTouched)` — updates tracking, resets the "already fired" flag when state changes
- `ClearPlayerZone(int player)` — resets zone to -1
- `Reset()` — clears both players
- `GetPlayerZones()` returns `(int, int)` tuple
- `CheckAgreement()` called explicitly by GameManager (not in Update) to evaluate:
  - Both placed + both committed + same zone -> fire `OnAgreementReached(int zoneIndex)`
  - Both placed + both committed + different zones -> fire `OnDisagreement()`
  - Otherwise do nothing
- Boolean `_hasFired` flag prevents repeated event firing until state changes

### 3.2 — WandHandler.cs

Create [Assets/Scripts/WandHandler.cs](Assets/Scripts/WandHandler.cs)

- `[SerializeField]` refs to `UIController` and `StoryEngine`
- `int maxHints`, `int hintsUsed`
- `SetBudget(int budget)` — sets maxHints (called by GameManager on init)
- `RevealHint(int zoneIndex)`:
  - Guard: if `hintsUsed >= maxHints`, show "No hints remaining" message via UIController, return
  - Get hint text from `storyEngine.GetOption(zoneIndex).hint`
  - Call `uiController.ShowHint(hint, maxHints - hintsUsed - 1)`
  - Increment `hintsUsed`
  - Fire `OnHintUsed(int zoneIndex, string word)`
- `GetRemainingHints()` -> `maxHints - hintsUsed`
- `Reset()` -> `hintsUsed = 0`

### 3.3 — ScoreManager.cs

Create [Assets/Scripts/ScoreManager.cs](Assets/Scripts/ScoreManager.cs)

- Tracks: `score`, `correctCount`, `closeCount`, `wrongCount`, `retryCount`
- `[SerializeField]` ref to `UIController`
- `RecordResult(string type)` — +10 correct, +3 close, +0 wrong; increments appropriate counter; calls `uiController.UpdateScore(score)`
- `RecordRetry()` — `retryCount++`
- Getters: `GetScore()`, `GetCorrectCount()`, `GetTotalAnswered()`, `GetAccuracy()`
- `Reset()` — zeros everything

### 3.4 — GameManager.cs

Create [Assets/Scripts/GameManager.cs](Assets/Scripts/GameManager.cs)

State machine with enum `GameState { Title, SceneIntro, Playing, Resolving, GameComplete }`:

```mermaid
stateDiagram-v2
    [*] --> Title
    Title --> SceneIntro: any piece placed
    SceneIntro --> Playing: after brief delay
    Playing --> Playing: wand hint / disagreement
    Playing --> Resolving: agreement reached
    Resolving --> Playing: wrong answer, both lifted (retry same scene)
    Resolving --> SceneIntro: correct/close, both lifted (next scene)
    Resolving --> GameComplete: last scene done, both lifted
    GameComplete --> Title: any piece placed
```

`[SerializeField]` refs: `StoryEngine`, `PieceHandler`, `AgreementChecker`, `ZoneHighlighter`, `UIController`, `WandHandler`, `ScoreManager`

Key implementation details:

- **Start()**: subscribe to PieceHandler events + AgreementChecker events, init WandHandler budget from `storyEngine.GetHintBudget()`, init UIController, transition to `Title`
- **ChangeState(GameState)**: exit-old / enter-new pattern
- **Title enter**: call `uiController.ShowTitleScreen()`. On any `OnPlayerZoneChanged` -> transition to `SceneIntro`
- **SceneIntro enter**: call `uiController.DisplayScene(storyEngine.GetCurrentScene())`, start coroutine that waits ~2s then transitions to `Playing`
- **Playing**: 
  - `OnWandPlaced` -> `wandHandler.RevealHint(zoneIndex)`
  - `OnPlayerZoneChanged` -> `agreementChecker.SetPlayerZone(...)` then `agreementChecker.CheckAgreement()`
  - `OnPlayerPieceLifted` -> `agreementChecker.ClearPlayerZone(...)` 
  - `OnAgreementReached(zone)` -> get option, `scoreManager.RecordResult(option.type)`, `uiController.ShowOutcome(option.outcome, option.type)`, store the result type, transition to `Resolving`
  - `OnDisagreement` -> `uiController.ShowDisagreement()`
- **Resolving enter**: track `_player1Lifted`, `_player2Lifted` bools. On `OnPlayerPieceLifted` set the flag. When both true:
  - If last result was "wrong" -> `scoreManager.RecordRetry()`, re-display current scene, transition to `Playing`
  - If "correct"/"close" -> `storyEngine.AdvanceScene()`, check `IsStoryComplete()` -> `GameComplete` or `SceneIntro`
  - `agreementChecker.Reset()`, `zoneHighlighter.ClearAll()`
- **GameComplete enter**: `uiController.ShowEnding(storyEngine.GetEndingText(scoreManager.GetCorrectCount()), scoreManager.GetScore(), storyEngine.GetSceneCount())`. On any piece -> reset everything, transition to `Title`

The `InteractionLogger` reference is declared but nullable (created in Phase 5). All logger calls are guarded with `logger != null` or simply omitted for now.

## Existing File Updates (2 files)

### UIController.cs — Remove temp bootstrap

In [Assets/Scripts/UIController.cs](Assets/Scripts/UIController.cs), remove/guard the `Start()` body (lines 28-41) so GameManager controls initialization. Replace with a simple null-guard:

```csharp
private void Start()
{
    // GameManager handles Init() and DisplayScene() calls.
    // Fallback only if no GameManager exists (for isolated testing).
    if (FindFirstObjectByType<GameManager>() != null) return;

    var engine = GetComponent<StoryEngine>();
    if (engine != null)
    {
        Init(engine);
        var scene = engine.GetCurrentScene();
        if (scene != null)
        {
            DisplayScene(scene);
            UpdateHintCounter(engine.GetHintBudget());
        }
    }
}
```

### WordDetectiveSceneSetup.cs — Wire new components

Update [Assets/Scripts/Editor/WordDetectiveSceneSetup.cs](Assets/Scripts/Editor/WordDetectiveSceneSetup.cs) `WireGameController` to also add and wire:

- `AgreementChecker` on GameController
- `WandHandler` on GameController (wire `uiController` and `storyEngine` refs)
- `ScoreManager` on GameController (wire `uiController` ref)
- `GameManager` on GameController (wire all 6 SerializeField refs: storyEngine, pieceHandler, agreementChecker, zoneHighlighter, uiController, wandHandler, scoreManager)

## Verification

After implementation, in Play Mode with simulator:

- Title screen shows, any piece starts game
- First scene displays with intro text, then blank + word options
- Spoon in Zone A -> blue highlight; Knife in Zone B -> orange highlight
- Disagreement message when pieces in different zones
- Moving Knife to Zone A -> agreement -> outcome text
- Lifting both pieces advances to next scene
- After 7 scenes, ending screen with score

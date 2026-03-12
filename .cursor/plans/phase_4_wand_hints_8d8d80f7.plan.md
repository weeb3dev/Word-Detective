---
name: Phase 4 Wand Hints
overview: Close the remaining gaps in wand hint interaction (wand-lift dismissal, hint counter persistence across scenes) and verify the full Brave Explorer story plays through correctly.
todos:
  - id: wand-lift-event
    content: Add OnWandLifted event to PieceHandler, expand HandleWand to track wand contactId and fire on Ended/Canceled
    status: completed
  - id: hide-hint-method
    content: Add HideHint() public method to UIController that dismisses the hint panel and stops the auto-hide coroutine
    status: completed
  - id: gm-wand-lift
    content: Subscribe GameManager to OnWandLifted, call uiController.HideHint() on wand lift
    status: completed
  - id: hint-counter-scene
    content: In GameManager.EnterState(SceneIntro), call uiController.UpdateHintCounter(wandHandler.GetRemainingHints()) after DisplayScene
    status: completed
  - id: outcome-extra-text
    content: Expand UIController.ShowOutcome to render transition text (correct) and learn_note (close/wrong), update GameManager.HandleAgreementReached to pass them
    status: completed
  - id: gm-cleanup
    content: Add OnWandLifted unsubscribe in GameManager.OnDestroy
    status: completed
isProject: false
---

# Phase 4: Wand Hints and Story Content

## Current State

Phase 3 already built the core wand pipeline:

- `PieceHandler.OnWandPlaced` -> `GameManager.HandleWandPlaced` -> `WandHandler.RevealHint` -> `UIController.ShowHint` (5s auto-hide)
- `brave_explorer.json` is loaded and wired via `WordDetectiveSceneSetup`
- Hint budget is per-story (not reset on scene transitions) -- correct

## Gaps to Close

Three functional gaps remain from Phase 4's spec:

### 4.1 -- Wand lift hides hint panel early

The build guide says "After 5 seconds **(or when wand is lifted)**, hide the hint panel." Currently PieceHandler only fires `OnWandPlaced` on `Began` phase and ignores all other wand contact phases. There is no way to dismiss the hint panel early by lifting the wand.

**Files changed:**

- [Assets/Scripts/PieceHandler.cs](Assets/Scripts/PieceHandler.cs) -- Add `OnWandLifted` event. Expand `HandleWand` to track wand contactId and fire `OnWandLifted` on `Ended`/`Canceled` phase.
- [Assets/Scripts/UIController.cs](Assets/Scripts/UIController.cs) -- Add `public void HideHint()` that deactivates `hintPanel` and stops the auto-hide coroutine.
- [Assets/Scripts/GameManager.cs](Assets/Scripts/GameManager.cs) -- Subscribe to `PieceHandler.OnWandLifted`, call `uiController.HideHint()` when in `Playing` or `Resolving` state.

### 4.2 -- Hint counter display on scene transitions

When transitioning between scenes, the hint counter is not refreshed. It only updates when `ShowHint()` is called. If a player hasn't used a hint for a while, the counter may appear stale.

**Files changed:**

- [Assets/Scripts/UIController.cs](Assets/Scripts/UIController.cs) -- In `DisplayScene()`, also call `UpdateHintCounter(remaining)`. This requires knowing the remaining count, so either pass it as a param or pull it from a WandHandler reference.
- [Assets/Scripts/GameManager.cs](Assets/Scripts/GameManager.cs) -- In `EnterState(SceneIntro)`, after `DisplayScene()`, call `uiController.UpdateHintCounter(wandHandler.GetRemainingHints())`.

### 4.3 -- ShowOutcome should include transition text and learn_note

The build guide Phase 4.3 verification checklist expects correct answers to show the `transition` text and wrong/close answers to show the `learn_note`. Currently `ShowOutcome` only displays the `outcome` string. The option's `transition` and `learn_note` are not surfaced.

**Files changed:**

- [Assets/Scripts/UIController.cs](Assets/Scripts/UIController.cs) -- Expand `ShowOutcome` signature to accept optional transition/learn_note strings and render them below the outcome text.
- [Assets/Scripts/GameManager.cs](Assets/Scripts/GameManager.cs) -- In `HandleAgreementReached`, pass the full option data to `ShowOutcome` (or pass `option.transition` and `option.learn_note` as extra args).

## Implementation Details

### PieceHandler -- wand lift tracking

```csharp
public event Action OnWandLifted;

private int _activeWandContactId = -1;

private void HandleWand(BoardContact contact)
{
    switch (contact.phase)
    {
        case BoardContactPhase.Began:
            int zone = zoneDetector.GetZone(contact.screenPosition);
            if (zone < 0) return;
            _activeWandContactId = contact.contactId;
            OnWandPlaced?.Invoke(zone);
            break;

        case BoardContactPhase.Ended:
        case BoardContactPhase.Canceled:
            if (contact.contactId == _activeWandContactId)
            {
                _activeWandContactId = -1;
                OnWandLifted?.Invoke();
            }
            break;
    }
}
```

### UIController.HideHint

```csharp
public void HideHint()
{
    if (_hideHintCoroutine != null)
        StopCoroutine(_hideHintCoroutine);
    _hideHintCoroutine = null;
    if (hintPanel != null)
        hintPanel.SetActive(false);
}
```

### GameManager subscription additions

In `Start()`:

```csharp
pieceHandler.OnWandLifted += HandleWandLifted;
```

New handler:

```csharp
private void HandleWandLifted()
{
    if (_currentState == GameState.Playing || _currentState == GameState.Resolving)
        uiController.HideHint();
}
```

In `EnterState(SceneIntro)` after `DisplayScene`:

```csharp
uiController.UpdateHintCounter(wandHandler.GetRemainingHints());
```

### UIController.ShowOutcome expansion

Expand to accept and display `transition` and `learn_note`:

```csharp
public void ShowOutcome(string outcomeText, string type, string transition = null, string learnNote = null)
```

- For "correct": append `transition` text if non-null
- For "close"/"wrong": append `learn_note` in italics if non-null

## Verification (manual, per build guide 4.3)

Play through all 7 scenes in the simulator:

- All 7 scenes display correctly (no JSON parsing errors)
- Hints show the right text for each word option
- Placing wand shows hint; lifting wand dismisses hint early
- Hint counter correctly shows remaining hints across scene transitions
- Correct/close/wrong outcomes display with transition text or learn_note
- The ending text appears after Scene 7 based on score tier
- The "valuable" callback (wrong in Scene 1, correct in Scene 7) works


---
name: Phase 7 Playtest Fixes
overview: Fix the two bugs found during playtest (correct answer always on left, agreement always green) and harden edge cases per Phase 7.2 of the build guide.
todos:
  - id: shuffle-options
    content: Add Fisher-Yates shuffle to StoryEngine.Awake() so correct answer isn't always in Zone 0
    status: completed
  - id: agreement-colors
    content: Make ZoneHighlighter agreement color context-aware (green/yellow/red based on option.type via StoryEngine ref)
    status: completed
  - id: wire-story-to-highlighter
    content: Update WordDetectiveSceneSetup editor script to wire StoryEngine into ZoneHighlighter
    status: completed
  - id: null-guards
    content: Add null/empty guard on UIController word capitalization (line 85), and story-load-failure guard in GameManager.Start()
    status: completed
  - id: edge-case-review
    content: Review PieceHandler rapid lift/re-place, GameManager retry flow _prevTouched state, and add on-screen error for JSON parse failure
    status: completed
isProject: false
---

# Phase 7: End-to-End Playtest and Bug Fixes

## Playtest Bug 1: Correct answer always in Zone 0 (left)

The JSON in `[brave_explorer.json](Assets/Data/Stories/brave_explorer.json)` has the correct option at index 0 in every scene. `StoryEngine.GetOption(zoneIndex)` returns `scene.options[zoneIndex]` with no shuffling, so the correct word is always in the left zone.

**Fix:** Add a Fisher-Yates shuffle to `[StoryEngine.cs](Assets/Scripts/StoryEngine.cs)` that randomizes the `options` array for each scene at load time (in `Awake()`, after deserialization). Since the game logic uses `option.type` to determine correctness (not position), shuffling is safe -- everything downstream already checks the `type` field.

```csharp
// In StoryEngine.Awake(), after successful deserialization:
ShuffleAllSceneOptions();

private void ShuffleAllSceneOptions()
{
    foreach (var scene in _story.scenes)
    {
        for (int i = scene.options.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (scene.options[i], scene.options[j]) = (scene.options[j], scene.options[i]);
        }
    }
}
```

---

## Playtest Bug 2: Agreement zone always turns green

In `[ZoneHighlighter.cs](Assets/Scripts/ZoneHighlighter.cs)`, `ComputeTargetColor()` (line 183) always returns `AgreementColor` (green) when both players are committed in the same zone. It has no knowledge of whether the chosen word is correct, close, or wrong.

**Fix:** Add a `[SerializeField] StoryEngine storyEngine` reference to `ZoneHighlighter`. In `ComputeTargetColor()`, when agreement is detected, look up the option type via `storyEngine.GetOption(zoneIndex).type` and return the appropriate color:

- `"correct"` -- green (existing `AgreementColor`)
- `"close"` -- yellow/amber (new `CloseAgreementColor`, e.g. `new Color(1f, 0.76f, 0.03f)`)
- `"wrong"` -- red (new `WrongAgreementColor`, e.g. `new Color(0.96f, 0.26f, 0.21f)`)

Also update the agreement flash color (currently always `GoldFlash`) to match the answer type.

The `WordDetectiveSceneSetup.cs` editor script will also need updating to wire the `storyEngine` reference into `ZoneHighlighter`.

---

## Phase 7.2: Edge Case Hardening

Review all scripts for the 7 edge cases listed in the build guide. Based on my code review, here's the status:

**Already handled (verify only):**

- Piece outside zones -- `ZoneDetector.GetZone()` returns -1, ignored by `AgreementChecker` (checks `zone < 0`)
- Piece during scene transition -- `HandlePlayerZoneChanged` has no case for `SceneIntro` or `Resolving`, so events are ignored
- All hints used -- `WandHandler.RevealHint` checks `hintsUsed >= maxHints` and calls `ShowHint("No hints remaining...")`

**Needs minor fixes:**

- **Rapid lift/re-place** -- In `PieceHandler`, verify that `Ended` followed by immediate `Began` for the same glyphId doesn't produce stale `TrackedContact` state. Add a guard in `[PieceHandler.cs](Assets/Scripts/PieceHandler.cs)` to clear old tracking data when a new `Began` arrives for a glyph that was already tracked.
- **Wand on same zone twice** -- Currently costs a hint each time per the design doc. Confirmed correct.
- **Wrong answer retry flow** -- `ResolveAndAdvance()` calls `agreementChecker.Reset()` and `zoneHighlighter.ClearAll()` before returning to `Playing`. Looks clean but verify no stale `_prevTouched` state in `GameManager`.
- **JSON parse failure** -- `StoryEngine.Awake()` has try-catch but only logs to console. Add a fallback that shows an error message on screen via `UIController` if the story fails to load, so it doesn't silently fail. Add a null guard in `GameManager.Start()` to avoid proceeding if `storyEngine.GetStoryData()` is null.

**Null safety pass in `[UIController.cs](Assets/Scripts/UIController.cs)` line 85:**

- `char.ToUpper(word[0]) + word.Substring(1)` will throw if `word` is null or empty. Add a guard.

---

## Files to modify

- `[Assets/Scripts/StoryEngine.cs](Assets/Scripts/StoryEngine.cs)` -- add option shuffling
- `[Assets/Scripts/ZoneHighlighter.cs](Assets/Scripts/ZoneHighlighter.cs)` -- context-aware agreement colors, add StoryEngine ref
- `[Assets/Scripts/GameManager.cs](Assets/Scripts/GameManager.cs)` -- null guard for story load failure, verify retry flow
- `[Assets/Scripts/UIController.cs](Assets/Scripts/UIController.cs)` -- null guard on word capitalization
- `[Assets/Scripts/PieceHandler.cs](Assets/Scripts/PieceHandler.cs)` -- verify rapid lift/re-place handling
- `[Assets/Scripts/Editor/WordDetectiveSceneSetup.cs](Assets/Scripts/Editor/WordDetectiveSceneSetup.cs)` -- wire StoryEngine into ZoneHighlighter


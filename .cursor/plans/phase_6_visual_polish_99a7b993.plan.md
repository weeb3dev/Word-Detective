---
name: Phase 6 Visual Polish
overview: Add animations, visual feedback, and sound effects to make the game feel polished and fun. Enhance ZoneHighlighter with coroutine-based animations, improve UIController outcome displays with fade-ins, and create an SFXManager for audio cues.
todos:
  - id: zone-animations
    content: Rewrite ZoneHighlighter.cs with coroutine-based color lerps, scale bounce/pulse, lock-in flash, disagreement red flash, and scene transition fade
    status: completed
  - id: ui-animations
    content: Add fade-in/crossfade/shake coroutines to UIController.cs (ShowOutcome fade, ShowDisagreement shake, DisplayScene crossfade, ShowEnding reveal)
    status: completed
  - id: sfx-manager
    content: Create SFXManager.cs with AudioClip SerializeFields and PlayOneShot wrapper methods
    status: completed
  - id: wire-sfx-gamemanager
    content: Add SFXManager reference to GameManager.cs and call Play methods at all event handlers
    status: completed
  - id: update-scene-setup
    content: Update WordDetectiveSceneSetup.cs to add SFXManager, AudioSource, CanvasGroup components and wire references
    status: completed
isProject: false
---

# Phase 6: Visual Polish & Feedback

## Current State

All game logic is functional (Phases 0-5 complete). UI updates are instant with no transitions, color changes snap immediately, and there is no audio feedback. The three files we'll primarily modify/create:

- [ZoneHighlighter.cs](Assets/Scripts/ZoneHighlighter.cs) -- instant color swaps, no scale/pulse effects
- [UIController.cs](Assets/Scripts/UIController.cs) -- rich text outcome display but no animations
- **SFXManager.cs** -- does not exist yet

No `Assets/Audio/` or `Assets/Art/` assets exist. DOTween is not installed, so all animations will use **coroutines + `AnimationCurve`**.

---

## 6.1 -- Animated Zone Highlights (`ZoneHighlighter.cs`)

Replace instant `zonePanels[i].color = ...` calls with coroutine-driven animations. Add scale effects via `RectTransform`.

**New fields to add:**

```csharp
[SerializeField] private float animDuration = 0.25f;
[SerializeField] private AnimationCurve bounceCurve; // EaseOutBack-style
[SerializeField] private AnimationCurve flashCurve;  // spike then settle

private Coroutine[] _colorCoroutines = new Coroutine[3];
private Coroutine[] _scaleCoroutines = new Coroutine[3];
private Vector3[] _baseScales;     // captured at Awake
```

**Animation behaviors:**

- **Player enters zone (isTouched=true):** Lerp color to player color @ alpha 0.3 over `animDuration`. Scale panel to 1.05x with bounce curve.
- **Player commits (isTouched=false):** Snap color to player color @ alpha 0.7. Brief "lock-in" flash: white flash (0.1s) then settle to committed color.
- **Agreement (both committed, same zone):** Green pulse -- scale to 1.1x then back to 1.0x. Bright green with a brief gold flash overlay.
- **Disagreement:** Both highlighted zones flash red briefly (0.15s), then return to player colors. The "Discuss!" text gets a shake (handled by UIController, see 6.2).
- **Scene transition (`ClearAll`):** Fade all zone colors to `DefaultColor` over 0.3s (instead of instant reset).
- **Zone cleared (piece lifted):** Fade back to `DefaultColor` over 0.2s.

Key implementation detail: each `RefreshZone(int)` call should cancel any running coroutine for that zone index before starting a new one, preventing overlapping animations.

The `bounceCurve` default will be created in `Awake()` if null (programmatic `AnimationCurve.EaseInOut` with overshoot).

---

## 6.2 -- Outcome Screen & UI Animations (`UIController.cs`)

**New fields:**

```csharp
[SerializeField] private float fadeInDuration = 0.3f;
[SerializeField] private CanvasGroup storyTextCanvasGroup; // add CanvasGroup to StoryText GO
private Coroutine _fadeCoroutine;
private Coroutine _shakeCoroutine;
```

**Enhancements:**

- `**ShowOutcome()` fade-in:** Set `storyTextCanvasGroup.alpha = 0`, populate text, then lerp alpha to 1 over `fadeInDuration`. Falls back to instant if CanvasGroup is null.
- `**ShowDisagreement()` shake:** After setting the disagreement text, run a brief shake coroutine on the `storyText` RectTransform (oscillate anchoredPosition.x +/- 8px for 0.4s, decaying).
- `**DisplayScene()` crossfade:** Fade out current text (alpha 0 over 0.15s), swap content, fade back in (alpha 1 over 0.15s).
- `**ShowEnding()` dramatic reveal:** Slightly slower fade-in (0.5s) with scale from 0.95 to 1.0 for a cinematic feel.

The `CanvasGroup` component on StoryText will be added by the editor setup script (or manually in Inspector).

---

## 6.3 -- Sound Effects Manager (new `SFXManager.cs`)

Create `Assets/Scripts/SFXManager.cs`:

```csharp
public class SFXManager : MonoBehaviour
{
    [Header("Audio Clips")]
    [SerializeField] private AudioClip piecePlaced;
    [SerializeField] private AudioClip hintRevealed;
    [SerializeField] private AudioClip agreement;
    [SerializeField] private AudioClip disagreement;
    [SerializeField] private AudioClip correctAnswer;
    [SerializeField] private AudioClip closeAnswer;
    [SerializeField] private AudioClip wrongAnswer;
    [SerializeField] private AudioClip sceneAdvance;

    private AudioSource _source;
    // ... PlayPiecePlaced(), PlayAgreement(), etc using _source.PlayOneShot()
}
```

All `AudioClip` fields are nullable -- the script gracefully does nothing if clips aren't assigned. This lets us ship the architecture now and drag audio files in later.

---

## 6.4 -- Wire SFXManager into GameManager

Add `[SerializeField] private SFXManager sfxManager;` to [GameManager.cs](Assets/Scripts/GameManager.cs) and call the appropriate `Play*()` methods at each event:

- `HandleWandPlaced` -> `sfxManager?.PlayHintRevealed()`
- `HandlePlayerZoneChanged` (zone >= 0, Began) -> `sfxManager?.PlayPiecePlaced()`
- `HandleAgreementReached` -> `sfxManager?.PlayAgreement()` then `sfxManager?.PlayCorrectAnswer()` / `PlayCloseAnswer()` / `PlayWrongAnswer()` based on result type
- `HandleDisagreement` -> `sfxManager?.PlayDisagreement()`
- `ResolveAndAdvance` (when advancing scene) -> `sfxManager?.PlaySceneAdvance()`

---

## 6.5 -- Update Editor Scene Setup

Update [WordDetectiveSceneSetup.cs](Assets/Scripts/Editor/WordDetectiveSceneSetup.cs):

- Add `SFXManager` component to GameController, add `AudioSource` component
- Wire `sfxManager` on `GameManager`
- Add `CanvasGroup` component to the StoryText GameObject
- Wire `storyTextCanvasGroup` on `UIController`

---

## File Change Summary


| File                                               | Action                                                                          |
| -------------------------------------------------- | ------------------------------------------------------------------------------- |
| `Assets/Scripts/ZoneHighlighter.cs`                | Major rewrite -- add coroutine animations, scale effects, AnimationCurve fields |
| `Assets/Scripts/UIController.cs`                   | Add fade-in/out coroutines, shake effect, CanvasGroup reference                 |
| `Assets/Scripts/SFXManager.cs`                     | **New file** -- audio clip holder + PlayOneShot wrappers                        |
| `Assets/Scripts/GameManager.cs`                    | Add SFXManager reference + Play calls at event handlers                         |
| `Assets/Scripts/Editor/WordDetectiveSceneSetup.cs` | Add SFXManager, AudioSource, CanvasGroup wiring                                 |



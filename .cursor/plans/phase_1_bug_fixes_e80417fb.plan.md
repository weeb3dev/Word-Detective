---
name: Phase 1 Bug Fixes
overview: Fix the InputSystem compatibility error, the zone X-coordinate mismatch (hardcoded 1920 vs actual Game view width), and reduce console log spam.
todos:
  - id: fix-input-system
    content: Replace StandaloneInputModule with InputSystemUIInputModule in WordDetectiveSceneSetup.cs, then re-run scene creation (or manual fix)
    status: completed
  - id: fix-zone-coords
    content: Make ZoneDetector use proportional screen coords (Screen.width/3) instead of hardcoded 1920x1080 pixel boundaries
    status: completed
  - id: debug-toggle
    content: Add debugLogging toggle to PieceHandler to reduce console noise
    status: completed
isProject: false
---

# Phase 1 Bug Fixes

## Bug 1: InputSystem Error (spamming every frame)

The scene setup script created a `StandaloneInputModule` (old Input system), but the project uses the **new Input System package**. This throws `InvalidOperationException` every frame from `EventSystem.Update()` -- this is also the source of the 999+ console messages.

**Fix in `WordDetectiveSceneSetup.cs`**: Replace `StandaloneInputModule` with `UnityEngine.InputSystem.UI.InputSystemUIInputModule`. Also need to add `using UnityEngine.InputSystem.UI;`.

**Fix in the live scene**: The scene was already generated, so the `EventSystem` GameObject in `WordDetective.unity` currently has `StandaloneInputModule`. The user needs to manually remove it and add `InputSystemUIInputModule` in the Inspector, OR re-run `Tools > Word Detective > Create Scene` after the script fix.

## Bug 2: Zone X-Offset (right third lights up middle zone)

**Root cause**: ZoneDetector hardcodes zone boundaries at 0/640/1280/1920 pixels, but `contact.screenPosition` is in **actual Game view pixels**, which on the user's MacBook is likely NOT 1920px wide. If the Game view is, say, 1200px wide, the right third starts at x=800, which falls in our hardcoded zone1 range (640-1280).

**Fix in `ZoneDetector.cs`**: Use proportional boundaries instead of hardcoded pixel values. Divide the screen into thirds dynamically using `Screen.width` and `Screen.height`:

```csharp
float thirdWidth = Screen.width / 3f;
int zoneX = Mathf.Clamp((int)(x / thirdWidth), 0, 2);

float screenBottom = Screen.height * (80f / 1080f);
float screenMid = Screen.height * (540f / 1080f);
if (flippedY < screenBottom || flippedY > screenMid) return -1;
return zoneX;
```

Keep the `[SerializeField]` fields but express them as **proportions** (0-1) rather than absolute pixels. This makes it resolution-independent.

## Annoyance: Console Spam

`PieceHandler.cs` logs on every zone/isTouched change, which is correct, but the InputSystem error was drowning everything out with 999+ messages per frame. Once Bug 1 is fixed, the spam should stop. Optionally, gate `PieceHandler` debug logs behind a `[SerializeField] bool debugLogging = true` toggle for convenience.

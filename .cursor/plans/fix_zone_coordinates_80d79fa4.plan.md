---
name: Fix Zone Coordinates
overview: Fix ZoneDetector to normalize against the Board's fixed 1920x1080 reference resolution instead of the variable Game view size, which causes all zone lookups to return -1.
todos:
  - id: fix-ref-resolution
    content: Update ZoneDetector.cs to use fixed 1920x1080 reference resolution instead of Screen.width/height
    status: completed
isProject: false
---

# Fix ZoneDetector Coordinate Mismatch

## Root Cause

The Board SDK simulator emits `screenPosition` in the Board hardware's native 1920x1080 coordinate space. But `ZoneDetector` normalizes using `Screen.width`/`Screen.height`, which returns the Unity Game view's actual pixel dimensions (likely ~1200x675 on a MacBook). When SDK gives y=700 and Screen.height=675, `flippedY = 675 - 700 = -25`, which is negative and fails every bounds check, returning zone=-1.

## Fix

In [Assets/Scripts/ZoneDetector.cs](Assets/Scripts/ZoneDetector.cs), replace `Screen.width`/`Screen.height` with constants `1920f`/`1080f` for the Board reference resolution. Make them `[SerializeField]` so they can be tuned if needed:

```csharp
[Header("Board Reference Resolution")]
[SerializeField] private float refWidth = 1920f;
[SerializeField] private float refHeight = 1080f;
```

Then in `GetZone()`:

```csharp
float flippedY = refHeight - sdkScreenPosition.y;
float normY = flippedY / refHeight;
float normX = sdkScreenPosition.x / refWidth;
```

And in `GetZoneRect()`, use `refWidth`/`refHeight` instead of `Screen.width`/`Screen.height`.
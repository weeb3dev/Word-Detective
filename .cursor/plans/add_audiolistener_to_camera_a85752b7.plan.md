---
name: Add AudioListener to camera
overview: Add the missing AudioListener component to the Main Camera in the scene setup script so Unity can play audio.
todos: []
isProject: false
---

# Add AudioListener to Main Camera

The `CreateCamera()` method in [WordDetectiveSceneSetup.cs](Assets/Scripts/Editor/WordDetectiveSceneSetup.cs) creates the camera but never adds an `AudioListener`. Unity requires exactly one in the scene to output any audio.

## Fix

Add `camGO.AddComponent<AudioListener>();` after line 49 in `CreateCamera()`:

```csharp
cam.orthographic = true;
camGO.AddComponent<AudioListener>();
camGO.tag = "MainCamera";
```

After the edit, re-run **Tools > Word Detective > Create Scene** to regenerate the scene with the listener, then re-enter Play Mode.

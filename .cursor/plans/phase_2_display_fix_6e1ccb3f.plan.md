---
name: Phase 2 Display Fix
overview: Add a temporary Start() bootstrap to UIController so it auto-displays the first scene on load, enabling Phase 2 verification before GameManager exists in Phase 3.
todos:
  - id: add-start-bootstrap
    content: Add Start() to UIController.cs that auto-finds StoryEngine and displays the first scene
    status: completed
isProject: false
---

# Phase 2 Display Fix

## Problem

`StoryEngine.Awake()` loads the JSON successfully, but nothing calls `UIController.DisplayScene()`. The `Init(StoryEngine)` method on UIController is never invoked. Result: placeholder text stays on screen.

## Fix

Add a `Start()` method to [Assets/Scripts/UIController.cs](Assets/Scripts/UIController.cs) that:

1. Finds `StoryEngine` on the same GameObject via `GetComponent<StoryEngine>()`
2. Calls `Init(storyEngine)`
3. If story data loaded, calls `DisplayScene(storyEngine.GetCurrentScene())`
4. Also initializes the hint counter display with the full budget

This is intentionally simple bootstrap logic. Phase 3's `GameManager` will take over scene display orchestration and this `Start()` body can be removed or guarded behind a "no GameManager present" check.

```csharp
private void Start()
{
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

One file changed, ~12 lines added.

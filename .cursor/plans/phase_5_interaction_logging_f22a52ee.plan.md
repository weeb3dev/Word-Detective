---
name: Phase 5 Interaction Logging
overview: Create `InteractionLogger.cs` to write a CSV log of all meaningful game interactions, then wire it into `GameManager.cs` event handlers so every wand hint, zone enter, commit, agreement, disagreement, and result is captured for the "Cognitive Genome" proof-of-concept.
todos:
  - id: create-logger
    content: Create Assets/Scripts/InteractionLogger.cs with StreamWriter, CSV header, LogEvent, convenience methods, and cleanup
    status: completed
  - id: expose-glyphids
    content: Add public getters for wandGlyphId, player1GlyphId, player2GlyphId on PieceHandler.cs
    status: completed
  - id: wire-gamemanager
    content: Add InteractionLogger field + StoryContext helper to GameManager.cs, add logging calls in all event handlers
    status: completed
  - id: update-scene-setup
    content: Add InteractionLogger component to GameController in scene (Inspector or editor script)
    status: completed
  - id: verify-csv
    content: Playtest in simulator, inspect CSV output for correctness
    status: completed
isProject: false
---

# Phase 5: Interaction Logging (CSV)

## Context

No logging or CSV code exists yet. `GameManager.cs` already subscribes to all the events we need to tap into (`PieceHandler`, `AgreementChecker`, `WandHandler`). `StoryEngine` exposes `GetStoryData()` (with `.id`, `.grade`) and `GetCurrentSceneNumber()` for context fields.

## 5.1 — Create `InteractionLogger.cs`

New file: `Assets/Scripts/InteractionLogger.cs`

- MonoBehaviour using `System.IO.StreamWriter` with `autoFlush = true`
- On `Awake()`, open/create `Application.persistentDataPath + "/interaction_log.csv"`
- Write CSV header: `timestamp,event,piece,glyph_id,player,zone,word,is_touched,story_id,scene,grade`
- Core method `LogEvent(string eventType, string piece, int glyphId, int player, int zone, string word, bool isTouched, string storyId, int scene, int grade)` — formats ISO 8601 timestamp, appends row, also `Debug.Log`s
- Convenience wrappers per the build guide:
  - `LogHintReveal(int zone, string word, int glyphId, string storyId, int scene, int grade)`
  - `LogZoneEnter(int player, int zone, string word, bool isTouched, int glyphId, string storyId, int scene, int grade)`
  - `LogCommit(int player, int zone, string word, int glyphId, string storyId, int scene, int grade)`
  - `LogAgreement(int zone, string word, string storyId, int scene, int grade)`
  - `LogDisagreement(string storyId, int scene, int grade)`
  - `LogResult(string word, string resultType, string storyId, int scene, int grade)`
- `GetLogPath()` returns full file path
- `OnDestroy()` flushes and closes the writer
- CSV values containing commas or quotes must be escaped (wrap in quotes, double internal quotes)

## 5.2 — Wire logging into `GameManager.cs`

Edits to [GameManager.cs](Assets/Scripts/GameManager.cs):

- Add `[SerializeField] private InteractionLogger logger;` field (line ~15, after `scoreManager`)
- Add a private helper to fetch story context:

```csharp
private (string storyId, int scene, int grade) StoryContext()
{
    var d = storyEngine.GetStoryData();
    return (d?.id ?? "", storyEngine.GetCurrentSceneNumber(), d?.grade ?? 0);
}
```

- `**HandleWandPlaced(int zoneIndex)**` — after `wandHandler.RevealHint(zoneIndex)`, call:

```csharp
var opt = storyEngine.GetOption(zoneIndex);
var ctx = StoryContext();
logger?.LogHintReveal(zoneIndex, opt?.word ?? "", 0, ctx.storyId, ctx.scene, ctx.grade);
```

Note: we pass `glyphId = 0` because PieceHandler's `OnWandPlaced` event only gives us the zone — the actual glyphId is configured on PieceHandler and isn't forwarded. Alternatively we could expose `wandGlyphId` from PieceHandler as a public getter and reference it here. Worth doing — one-line addition to PieceHandler.

- `**HandlePlayerZoneChanged(int player, int zone, bool isTouched)**` — in the `Playing` case, after setting zone on agreementChecker, log zone enter. To detect commits (isTouched transitions false), track previous `isTouched` per player in a `bool[]` field; when it goes from true to false, also call `LogCommit`:

```csharp
var opt = storyEngine.GetOption(zone);
var ctx = StoryContext();
logger?.LogZoneEnter(player, zone, opt?.word ?? "", isTouched, 0, ctx.storyId, ctx.scene, ctx.grade);

if (!isTouched && _prevTouched[player])
    logger?.LogCommit(player, zone, opt?.word ?? "", 0, ctx.storyId, ctx.scene, ctx.grade);
_prevTouched[player] = isTouched;
```

Add `private bool[] _prevTouched = { false, false, false };` (index 0 unused, 1 = P1, 2 = P2).

- `**HandleAgreementReached(int zoneIndex)**` — after getting `option`, before `ChangeState`:

```csharp
var ctx = StoryContext();
logger?.LogAgreement(zoneIndex, option.word, ctx.storyId, ctx.scene, ctx.grade);
```

- `**HandleDisagreement()**` — log:

```csharp
var ctx = StoryContext();
logger?.LogDisagreement(ctx.storyId, ctx.scene, ctx.grade);
```

- **Result logging** — inside `HandleAgreementReached`, after `scoreManager.RecordResult(option.type)`:

```csharp
logger?.LogResult(option.word, option.type, ctx.storyId, ctx.scene, ctx.grade);
```

## 5.3 — Expose `wandGlyphId` from PieceHandler (optional quality touch)

In [PieceHandler.cs](Assets/Scripts/PieceHandler.cs), add a public getter:

```csharp
public int WandGlyphId => wandGlyphId;
public int Player1GlyphId => player1GlyphId;
public int Player2GlyphId => player2GlyphId;
```

Then GameManager can pass the real glyphIds into the log calls instead of hardcoding 0.

## 5.4 — Scene wiring

After creating `InteractionLogger.cs`, it needs to be added to a GameObject in the scene and dragged into GameManager's `logger` field. The existing [WordDetectiveSceneSetup.cs](Assets/Scripts/Editor/WordDetectiveSceneSetup.cs) editor script could be updated to add `InteractionLogger` to the GameController object and wire it, but this can also just be done manually in the Inspector.

## Verification

- Play through 1-2 scenes in simulator
- Check CSV at `~/Library/Application Support/DefaultCompany/WordDetective/interaction_log.csv` (macOS path)
- Confirm: header row present, every wand hint / zone enter / commit / agreement / disagreement / result logged with correct timestamps and story context
- Open in a spreadsheet and verify data makes sense


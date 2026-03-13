# Word Detective

A collaborative reading comprehension game for the [Board.fun](https://board.fun) console. Two players fill in story blanks by placing physical Board pieces on word choices. Built for the Superbuilders "Board of Education" challenge.

## Overview

Word Detective is a 2-player vocabulary game targeting Grade 3 readers. Players read a branching story together and choose words to fill in blanks — using physical game pieces on a shared screen. Both players must agree on an answer before it locks in. Correct answers advance the story, "close" answers teach a lesson, and wrong answers produce funny outcomes before letting players retry.

The game tracks every interaction to a CSV log as a proof-of-concept "Cognitive Genome" — capturing how players explore, discuss, and decide.

**Tech Stack:** Unity 6 (C#) + Board SDK v3.2.1 + Chop Chop/Mushka Piece Set

## How to Play

- **Player 1** uses the **Spoon** piece, **Player 2** uses the **Knife** piece
- Read the story and choose the word that fits the blank
- Place the **Wand** on a word to reveal a hint (limited uses — 4 per story!)
- Both players must agree — place your pieces on the same word and release them
- **Correct** words advance the story (+10 points)
- **Close** words advance but teach a lesson (+3 points)
- **Wrong** words are funny and educational — lift both pieces to retry

## Setup & Running

### Prerequisites

- Unity 6 (6000.0+)
- Board SDK v3.2.1
- Chop Chop + Mushka Piece Set Model

### Running in Simulator

1. Open `Assets/Scenes/WordDetective.unity`
2. Enter Play Mode
3. Board → Input → Simulator → Enable Simulation
4. Use the piece palette to simulate spoon, knife, and wand placements

### Building for Board Hardware

```bash
# Build APK in Unity: File → Build Settings → Build
bdb install path/to/WordDetective.apk
bdb launch com.gauntlet.worddetective
```

## Piece Mapping

| Piece | Role | glyphId |
|-------|------|---------|
| Wand | Hint Revealer | 4 |
| Spoon | Player 1 Selector | 0 |
| Knife | Player 2 Selector | 3 |

## Story Content

**Included:** "The Brave Explorer" — Grade 3, 7 scenes, adventure theme.

Maya finds a mysterious map in her grandmother's attic and follows it to a hidden cave. Along the way she learns words like *flexible*, *recognize*, *nervous*, *examine*, *predicted*, *disappointment*, and *valuable*. The story features a narrative callback where "valuable" appears as a close answer in Scene 1 but becomes the correct answer in Scene 7.

Vocabulary source: GreatSchools.org 3rd grade academic word list. Option order is shuffled at load time so the correct answer isn't always in the same position.

## Interaction Logging

All gameplay interactions are logged to CSV at:

```
[Application.persistentDataPath]/interaction_log.csv
```

On macOS this is typically `~/Library/Application Support/DefaultCompany/WordDetective/`.

**Columns:** `timestamp`, `event`, `piece`, `glyph_id`, `player`, `zone`, `word`, `is_touched`, `story_id`, `scene`, `grade`

**Captured events:** piece placements, zone enters, commits (piece released), hint reveals, agreements, disagreements, and outcomes. This is a simplified "Cognitive Genome" proof-of-concept for tracking how players explore vocabulary and reach consensus.

## Architecture

### Game States

```
TITLE → SCENE_INTRO → PLAYING → RESOLVING → GAME_COMPLETE
                         ↑          │
                         └──────────┘  (wrong answer → retry same scene)
```

### Scripts

| Script | Purpose |
|--------|---------|
| `GameManager.cs` | Central state machine orchestrating the game flow |
| `StoryEngine.cs` | Loads story JSON, manages scene progression, shuffles options |
| `StoryData.cs` | Data classes for JSON deserialization |
| `PieceHandler.cs` | Routes Board SDK piece contacts to game logic |
| `ZoneDetector.cs` | Maps screen positions to word zones (0, 1, 2) |
| `ZoneHighlighter.cs` | Visual feedback — player colors, agreement flash, animations |
| `AgreementChecker.cs` | Detects when both players commit to the same zone |
| `WandHandler.cs` | Manages hint reveals and budget |
| `ScoreManager.cs` | Tracks score and result counts |
| `UIController.cs` | Updates all on-screen text and manages display states |
| `InteractionLogger.cs` | Writes CSV interaction log |
| `SFXManager.cs` | Plays sound effects |
| `GlyphMapper.cs` | Debug utility — logs piece glyph IDs |
| `Editor/WordDetectiveSceneSetup.cs` | Editor script for scene wiring |

## Adding New Stories

Create a JSON file in `Assets/Data/Stories/` following this schema:

```json
{
  "id": "story_id",
  "title": "Story Title",
  "grade": 3,
  "theme": "adventure",
  "description": "Brief description",
  "hint_budget": 4,
  "scenes": [
    {
      "scene": 1,
      "intro_text": "Narrative setup...",
      "blank_text": "Sentence with a {BLANK} to fill in.",
      "target_concept": "What this word teaches",
      "options": [
        {
          "word": "correct_word",
          "type": "correct",
          "hint": "Hint text for the wand",
          "outcome": "What happens when chosen",
          "transition": "Bridge to next scene"
        },
        {
          "word": "close_word",
          "type": "close",
          "hint": "Hint text",
          "outcome": "Almost-right outcome",
          "learn_note": "Why this isn't quite right"
        },
        {
          "word": "wrong_word",
          "type": "wrong",
          "hint": "Hint text",
          "outcome": "Funny wrong outcome",
          "learn_note": "What this word actually means"
        }
      ]
    }
  ],
  "ending": {
    "perfect_score": "All correct ending text",
    "good_score": "Most correct ending text",
    "okay_score": "Some correct ending text"
  }
}
```

Each scene must have exactly 3 options: one `correct`, one `close`, one `wrong`. The game shuffles option order at load time. Drag the JSON file into the StoryEngine's `storyFile` field in the Inspector.

## Credits

- **Alberto Jauregui** — Gauntlet AI Fellowship Cohort 4
- **Vocabulary:** GreatSchools.org
- **Board SDK:** Board.fun (Harris Hill Products Inc)

using System;
using UnityEngine;

public class StoryEngine : MonoBehaviour
{
    [SerializeField] private TextAsset storyFile;

    public event Action<SceneData> OnSceneChanged;

    private StoryData _story;
    private int _currentSceneIndex;

    private void Awake()
    {
        if (storyFile == null)
        {
            Debug.LogError("[StoryEngine] No story file assigned!");
            return;
        }

        try
        {
            _story = JsonUtility.FromJson<StoryData>(storyFile.text);
        }
        catch (Exception e)
        {
            Debug.LogError($"[StoryEngine] Failed to parse story JSON: {e.Message}");
            return;
        }

        if (_story == null || _story.scenes == null || _story.scenes.Length == 0)
        {
            Debug.LogError("[StoryEngine] Story data is empty or has no scenes.");
            return;
        }

        ShuffleAllSceneOptions();

        _currentSceneIndex = 0;
        Debug.Log($"[StoryEngine] Loaded '{_story.title}' — {_story.scenes.Length} scenes, hint budget {_story.hint_budget}");
    }

    private void ShuffleAllSceneOptions()
    {
        foreach (var scene in _story.scenes)
        {
            if (scene.options == null || scene.options.Length <= 1) continue;
            for (int i = scene.options.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (scene.options[i], scene.options[j]) = (scene.options[j], scene.options[i]);
            }
        }
    }

    public StoryData GetStoryData() => _story;

    public SceneData GetCurrentScene()
    {
        if (_story == null || _currentSceneIndex >= _story.scenes.Length) return null;
        return _story.scenes[_currentSceneIndex];
    }

    public OptionData GetOption(int zoneIndex)
    {
        var scene = GetCurrentScene();
        if (scene == null || scene.options == null) return null;
        if (zoneIndex < 0 || zoneIndex >= scene.options.Length) return null;
        return scene.options[zoneIndex];
    }

    public string GetDisplayText()
    {
        var scene = GetCurrentScene();
        if (scene == null) return "";
        return scene.blank_text.Replace("{BLANK}", "<color=#FFD700>________</color>");
    }

    public string GetIntroText()
    {
        var scene = GetCurrentScene();
        return scene?.intro_text ?? "";
    }

    public void AdvanceScene()
    {
        _currentSceneIndex++;
        if (!IsStoryComplete())
        {
            Debug.Log($"[StoryEngine] Advanced to scene {GetCurrentSceneNumber()}/{GetSceneCount()}");
            OnSceneChanged?.Invoke(GetCurrentScene());
        }
        else
        {
            Debug.Log("[StoryEngine] Story complete.");
        }
    }

    public bool IsStoryComplete()
    {
        return _story == null || _currentSceneIndex >= _story.scenes.Length;
    }

    public int GetSceneCount()
    {
        return _story?.scenes?.Length ?? 0;
    }

    public int GetCurrentSceneNumber()
    {
        return _currentSceneIndex + 1;
    }

    public int GetHintBudget()
    {
        return _story?.hint_budget ?? 0;
    }

    public string GetEndingText(int correctCount)
    {
        if (_story?.ending == null) return "The End.";

        int total = GetSceneCount();
        if (correctCount >= total)
            return _story.ending.perfect_score;
        if (correctCount >= total / 2)
            return _story.ending.good_score;
        return _story.ending.okay_score;
    }
}

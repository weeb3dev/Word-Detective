using System.Collections;
using TMPro;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [Header("Story Display")]
    [SerializeField] private TMP_Text storyText;
    [SerializeField] private CanvasGroup storyTextCanvasGroup;

    [Header("Word Zones")]
    [SerializeField] private TMP_Text[] wordLabels = new TMP_Text[3];

    [Header("Bottom Bar")]
    [SerializeField] private TMP_Text hintCounter;
    [SerializeField] private TMP_Text sceneCounter;
    [SerializeField] private TMP_Text scoreDisplay;

    [Header("Hint Panel")]
    [SerializeField] private GameObject hintPanel;
    [SerializeField] private TMP_Text hintText;

    [Header("Animation Settings")]
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float hintDisplayDuration = 5f;

    private StoryEngine _storyEngine;
    private Coroutine _hideHintCoroutine;
    private Coroutine _fadeCoroutine;
    private Coroutine _shakeCoroutine;
    private RectTransform _storyTextRT;
    private Vector2 _storyTextBasePos;

    private void Start()
    {
        CacheStoryTextRT();

        if (FindFirstObjectByType<GameManager>() != null) return;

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

    private void CacheStoryTextRT()
    {
        if (storyText != null)
        {
            _storyTextRT = storyText.GetComponent<RectTransform>();
            if (_storyTextRT != null)
                _storyTextBasePos = _storyTextRT.anchoredPosition;
        }
    }

    public void Init(StoryEngine storyEngine)
    {
        _storyEngine = storyEngine;
        if (hintPanel != null)
            hintPanel.SetActive(false);
    }

    public void DisplayScene(SceneData scene)
    {
        if (scene == null) return;

        string displayText = scene.intro_text + "\n\n" +
            scene.blank_text.Replace("{BLANK}", "<color=#FFD700>________</color>");

        if (_storyEngine != null && sceneCounter != null)
            sceneCounter.text = $"Scene {_storyEngine.GetCurrentSceneNumber()}/{_storyEngine.GetSceneCount()}";

        for (int i = 0; i < wordLabels.Length && i < scene.options.Length; i++)
        {
            if (wordLabels[i] != null)
            {
                string word = scene.options[i].word;
                wordLabels[i].text = string.IsNullOrEmpty(word) ? "" : char.ToUpper(word[0]) + word.Substring(1);
            }
        }

        CrossfadeText(displayText);
    }

    public void ShowHint(string hint, int remainingHints)
    {
        if (hintPanel == null || hintText == null) return;

        hintText.text = hint;
        hintPanel.SetActive(true);

        UpdateHintCounter(remainingHints);

        if (_hideHintCoroutine != null)
            StopCoroutine(_hideHintCoroutine);
        _hideHintCoroutine = StartCoroutine(HideHintAfterDelay());
    }

    public void UpdateHintCounter(int remaining)
    {
        if (hintCounter == null) return;

        int budget = _storyEngine != null ? _storyEngine.GetHintBudget() : remaining;
        int used = budget - remaining;

        string dots = "";
        for (int i = 0; i < budget; i++)
            dots += i < remaining ? "\u25cf" : "\u25cb";

        hintCounter.text = $"Hints: {dots}";
    }

    public void ShowOutcome(string outcomeText, string type, string transition = null, string learnNote = null)
    {
        if (storyText == null) return;

        string colorTag = type switch
        {
            "correct" => "<color=#4CAF50>",
            "close"   => "<color=#FFC107>",
            "wrong"   => "<color=#F44336>",
            _         => "<color=#FFFFFF>",
        };

        string badge = type switch
        {
            "correct" => "<size=60>\u2713 Correct!</size>\n\n",
            "close"   => "<size=60>~ Almost!</size>\n\n",
            "wrong"   => "<size=60>\u2717 Not quite!</size>\n\n",
            _         => "",
        };

        string extra = "";
        if (type == "correct" && !string.IsNullOrEmpty(transition))
            extra = $"\n\n<size=36><color=#CCCCCC>{transition}</color></size>";
        else if (!string.IsNullOrEmpty(learnNote))
            extra = $"\n\n<size=36><i><color=#CCCCCC>{learnNote}</color></i></size>";

        string prompt = type == "wrong"
            ? "\n\n<size=36><color=#AAAAAA>Lift both pieces to try again!</color></size>"
            : "\n\n<size=36><color=#AAAAAA>Lift both pieces to continue \u2192</color></size>";

        string fullText = $"{colorTag}{badge}{outcomeText}</color>{extra}{prompt}";
        FadeInText(fullText);
    }

    public void ShowDisagreement()
    {
        if (storyText == null) return;

        storyText.text = "<color=#FF9800><size=56>You picked different words!</size></color>" +
            "\n\n<size=44>Discuss and agree on the same word.</size>";

        if (_shakeCoroutine != null)
            StopCoroutine(_shakeCoroutine);
        _shakeCoroutine = StartCoroutine(ShakeText());
    }

    public void ShowEnding(string endingText, int score, int totalScenes)
    {
        if (storyText == null) return;

        string fullText = $"<size=56><color=#FFD700>The End!</color></size>" +
            $"\n\n{endingText}" +
            $"\n\n<size=44>Final Score: {score}</size>";

        for (int i = 0; i < wordLabels.Length; i++)
        {
            if (wordLabels[i] != null)
                wordLabels[i].text = "";
        }

        if (sceneCounter != null)
            sceneCounter.text = "Complete!";

        FadeInText(fullText, 0.5f);
    }

    public void UpdateScore(int score)
    {
        if (scoreDisplay != null)
            scoreDisplay.text = $"Score: {score}";
    }

    public void ShowTitleScreen()
    {
        if (storyText != null)
        {
            storyText.text = "<size=72><color=#FFD700>Word Detective</color></size>" +
                "\n\n<size=40>Place any piece on the board to begin!</size>";
        }

        for (int i = 0; i < wordLabels.Length; i++)
        {
            if (wordLabels[i] != null)
                wordLabels[i].text = "";
        }

        SetAlpha(1f);
    }

    public void ShowError(string message)
    {
        if (storyText != null)
        {
            storyText.text = $"<color=#F44336><size=56>Error</size></color>\n\n<size=40>{message}</size>";
        }
    }

    public void HideHint()
    {
        if (_hideHintCoroutine != null)
            StopCoroutine(_hideHintCoroutine);
        _hideHintCoroutine = null;
        if (hintPanel != null)
            hintPanel.SetActive(false);
    }

    // --- Animation Coroutines ---

    private void FadeInText(string newText, float duration = -1f)
    {
        if (duration < 0f) duration = fadeInDuration;

        if (storyTextCanvasGroup == null)
        {
            if (storyText != null) storyText.text = newText;
            return;
        }

        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeInRoutine(newText, duration));
    }

    private void CrossfadeText(string newText)
    {
        if (storyTextCanvasGroup == null)
        {
            if (storyText != null) storyText.text = newText;
            return;
        }

        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(CrossfadeRoutine(newText));
    }

    private IEnumerator FadeInRoutine(string newText, float duration)
    {
        SetAlpha(0f);
        if (storyText != null) storyText.text = newText;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetAlpha(Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        SetAlpha(1f);
        _fadeCoroutine = null;
    }

    private IEnumerator CrossfadeRoutine(string newText)
    {
        float halfDur = 0.15f;

        float startAlpha = storyTextCanvasGroup != null ? storyTextCanvasGroup.alpha : 1f;
        float elapsed = 0f;
        while (elapsed < halfDur)
        {
            elapsed += Time.deltaTime;
            SetAlpha(Mathf.Lerp(startAlpha, 0f, elapsed / halfDur));
            yield return null;
        }

        if (storyText != null) storyText.text = newText;

        elapsed = 0f;
        while (elapsed < halfDur)
        {
            elapsed += Time.deltaTime;
            SetAlpha(Mathf.Clamp01(elapsed / halfDur));
            yield return null;
        }
        SetAlpha(1f);
        _fadeCoroutine = null;
    }

    private IEnumerator ShakeText()
    {
        if (_storyTextRT == null)
        {
            _shakeCoroutine = null;
            yield break;
        }

        float duration = 0.4f;
        float magnitude = 8f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float decay = 1f - t;
            float offset = Mathf.Sin(t * Mathf.PI * 8f) * magnitude * decay;
            _storyTextRT.anchoredPosition = _storyTextBasePos + new Vector2(offset, 0f);
            yield return null;
        }

        _storyTextRT.anchoredPosition = _storyTextBasePos;
        _shakeCoroutine = null;
    }

    private void SetAlpha(float alpha)
    {
        if (storyTextCanvasGroup != null)
            storyTextCanvasGroup.alpha = alpha;
    }

    private IEnumerator HideHintAfterDelay()
    {
        yield return new WaitForSeconds(hintDisplayDuration);
        if (hintPanel != null)
            hintPanel.SetActive(false);
        _hideHintCoroutine = null;
    }
}

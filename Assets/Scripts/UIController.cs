using System.Collections;
using TMPro;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [Header("Story Display")]
    [SerializeField] private TMP_Text storyText;

    [Header("Word Zones")]
    [SerializeField] private TMP_Text[] wordLabels = new TMP_Text[3];

    [Header("Bottom Bar")]
    [SerializeField] private TMP_Text hintCounter;
    [SerializeField] private TMP_Text sceneCounter;
    [SerializeField] private TMP_Text scoreDisplay;

    [Header("Hint Panel")]
    [SerializeField] private GameObject hintPanel;
    [SerializeField] private TMP_Text hintText;

    [Header("Settings")]
    [SerializeField] private float hintDisplayDuration = 5f;

    private StoryEngine _storyEngine;
    private Coroutine _hideHintCoroutine;

    private void Start()
    {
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
        if (storyText != null)
            storyText.text = displayText;

        for (int i = 0; i < wordLabels.Length && i < scene.options.Length; i++)
        {
            if (wordLabels[i] != null)
            {
                string word = scene.options[i].word;
                wordLabels[i].text = char.ToUpper(word[0]) + word.Substring(1);
            }
        }

        if (_storyEngine != null && sceneCounter != null)
            sceneCounter.text = $"Scene {_storyEngine.GetCurrentSceneNumber()}/{_storyEngine.GetSceneCount()}";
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

        storyText.text = $"{colorTag}{badge}{outcomeText}</color>{extra}{prompt}";
    }

    public void ShowDisagreement()
    {
        if (storyText == null) return;

        storyText.text = "<color=#FF9800><size=56>You picked different words!</size></color>" +
            "\n\n<size=44>Discuss and agree on the same word.</size>";
    }

    public void ShowEnding(string endingText, int score, int totalScenes)
    {
        if (storyText == null) return;

        storyText.text = $"<size=56><color=#FFD700>The End!</color></size>" +
            $"\n\n{endingText}" +
            $"\n\n<size=44>Final Score: {score}</size>";

        for (int i = 0; i < wordLabels.Length; i++)
        {
            if (wordLabels[i] != null)
                wordLabels[i].text = "";
        }

        if (sceneCounter != null)
            sceneCounter.text = "Complete!";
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
    }

    public void HideHint()
    {
        if (_hideHintCoroutine != null)
            StopCoroutine(_hideHintCoroutine);
        _hideHintCoroutine = null;
        if (hintPanel != null)
            hintPanel.SetActive(false);
    }

    private IEnumerator HideHintAfterDelay()
    {
        yield return new WaitForSeconds(hintDisplayDuration);
        if (hintPanel != null)
            hintPanel.SetActive(false);
        _hideHintCoroutine = null;
    }
}

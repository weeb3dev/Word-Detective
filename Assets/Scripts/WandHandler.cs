using System;
using UnityEngine;

public class WandHandler : MonoBehaviour
{
    [SerializeField] private UIController uiController;
    [SerializeField] private StoryEngine storyEngine;

    public event Action<int, string> OnHintUsed;

    private int _maxHints;
    private int _hintsUsed;

    public void SetBudget(int budget)
    {
        _maxHints = budget;
    }

    public void RevealHint(int zoneIndex)
    {
        if (_hintsUsed >= _maxHints)
        {
            if (uiController != null)
                uiController.ShowHint("No hints remaining — talk it out!", 0);
            return;
        }

        var option = storyEngine != null ? storyEngine.GetOption(zoneIndex) : null;
        if (option == null) return;

        _hintsUsed++;
        int remaining = _maxHints - _hintsUsed;

        if (uiController != null)
            uiController.ShowHint(option.hint, remaining);

        OnHintUsed?.Invoke(zoneIndex, option.word);
    }

    public int GetRemainingHints() => _maxHints - _hintsUsed;

    public void Reset()
    {
        _hintsUsed = 0;
    }
}

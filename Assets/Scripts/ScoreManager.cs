using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    [SerializeField] private UIController uiController;

    private int _score;
    private int _correctCount;
    private int _closeCount;
    private int _wrongCount;
    private int _retryCount;

    public void RecordResult(string type)
    {
        switch (type)
        {
            case "correct":
                _score += 10;
                _correctCount++;
                break;
            case "close":
                _score += 3;
                _closeCount++;
                break;
            case "wrong":
                _wrongCount++;
                break;
        }

        if (uiController != null)
            uiController.UpdateScore(_score);
    }

    public void RecordRetry()
    {
        _retryCount++;
    }

    public int GetScore() => _score;
    public int GetCorrectCount() => _correctCount;
    public int GetTotalAnswered() => _correctCount + _closeCount + _wrongCount;

    public float GetAccuracy()
    {
        int total = GetTotalAnswered();
        return total > 0 ? (float)_correctCount / total : 0f;
    }

    public void Reset()
    {
        _score = 0;
        _correctCount = 0;
        _closeCount = 0;
        _wrongCount = 0;
        _retryCount = 0;

        if (uiController != null)
            uiController.UpdateScore(0);
    }
}

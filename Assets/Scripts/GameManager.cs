using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum GameState { Title, SceneIntro, Playing, Resolving, GameComplete }

    [Header("References")]
    [SerializeField] private StoryEngine storyEngine;
    [SerializeField] private PieceHandler pieceHandler;
    [SerializeField] private AgreementChecker agreementChecker;
    [SerializeField] private ZoneHighlighter zoneHighlighter;
    [SerializeField] private UIController uiController;
    [SerializeField] private WandHandler wandHandler;
    [SerializeField] private ScoreManager scoreManager;

    [Header("Timing")]
    [SerializeField] private float introDelay = 2f;

    private GameState _currentState;
    private string _lastResultType;
    private bool _player1Lifted;
    private bool _player2Lifted;
    private Coroutine _introCoroutine;

    public GameState CurrentState => _currentState;

    private void Start()
    {
        uiController.Init(storyEngine);
        wandHandler.SetBudget(storyEngine.GetHintBudget());

        pieceHandler.OnWandPlaced += HandleWandPlaced;
        pieceHandler.OnWandLifted += HandleWandLifted;
        pieceHandler.OnPlayerZoneChanged += HandlePlayerZoneChanged;
        pieceHandler.OnPlayerPieceLifted += HandlePlayerPieceLifted;

        agreementChecker.OnAgreementReached += HandleAgreementReached;
        agreementChecker.OnDisagreement += HandleDisagreement;

        ChangeState(GameState.Title);
    }

    private void OnDestroy()
    {
        if (pieceHandler != null)
        {
            pieceHandler.OnWandPlaced -= HandleWandPlaced;
            pieceHandler.OnWandLifted -= HandleWandLifted;
            pieceHandler.OnPlayerZoneChanged -= HandlePlayerZoneChanged;
            pieceHandler.OnPlayerPieceLifted -= HandlePlayerPieceLifted;
        }

        if (agreementChecker != null)
        {
            agreementChecker.OnAgreementReached -= HandleAgreementReached;
            agreementChecker.OnDisagreement -= HandleDisagreement;
        }
    }

    private void ChangeState(GameState newState)
    {
        ExitState(_currentState);
        _currentState = newState;
        EnterState(newState);
    }

    private void ExitState(GameState state)
    {
        switch (state)
        {
            case GameState.SceneIntro:
                if (_introCoroutine != null)
                {
                    StopCoroutine(_introCoroutine);
                    _introCoroutine = null;
                }
                break;
        }
    }

    private void EnterState(GameState state)
    {
        switch (state)
        {
            case GameState.Title:
                uiController.ShowTitleScreen();
                uiController.UpdateScore(0);
                break;

            case GameState.SceneIntro:
                zoneHighlighter.ClearAll();
                agreementChecker.Reset();
                uiController.DisplayScene(storyEngine.GetCurrentScene());
                uiController.UpdateHintCounter(wandHandler.GetRemainingHints());
                _introCoroutine = StartCoroutine(IntroDelayRoutine());
                break;

            case GameState.Playing:
                break;

            case GameState.Resolving:
                _player1Lifted = false;
                _player2Lifted = false;
                break;

            case GameState.GameComplete:
                string ending = storyEngine.GetEndingText(scoreManager.GetCorrectCount());
                uiController.ShowEnding(ending, scoreManager.GetScore(), storyEngine.GetSceneCount());
                break;
        }
    }

    private IEnumerator IntroDelayRoutine()
    {
        yield return new WaitForSeconds(introDelay);
        _introCoroutine = null;
        ChangeState(GameState.Playing);
    }

    // --- Event Handlers ---

    private void HandleWandPlaced(int zoneIndex)
    {
        if (_currentState == GameState.Playing)
            wandHandler.RevealHint(zoneIndex);
    }

    private void HandleWandLifted()
    {
        if (_currentState == GameState.Playing || _currentState == GameState.Resolving)
            uiController.HideHint();
    }

    private void HandlePlayerZoneChanged(int player, int zone, bool isTouched)
    {
        switch (_currentState)
        {
            case GameState.Title:
                ChangeState(GameState.SceneIntro);
                break;

            case GameState.Playing:
                agreementChecker.SetPlayerZone(player, zone, isTouched);
                agreementChecker.CheckAgreement();
                break;

            case GameState.GameComplete:
                ResetGame();
                break;
        }
    }

    private void HandlePlayerPieceLifted(int player)
    {
        switch (_currentState)
        {
            case GameState.Playing:
                agreementChecker.ClearPlayerZone(player);
                break;

            case GameState.Resolving:
                if (player == 1) _player1Lifted = true;
                if (player == 2) _player2Lifted = true;

                if (_player1Lifted && _player2Lifted)
                    ResolveAndAdvance();
                break;
        }
    }

    private void HandleAgreementReached(int zoneIndex)
    {
        if (_currentState != GameState.Playing) return;

        var option = storyEngine.GetOption(zoneIndex);
        if (option == null) return;

        _lastResultType = option.type;
        scoreManager.RecordResult(option.type);
        uiController.ShowOutcome(option.outcome, option.type, option.transition, option.learn_note);

        ChangeState(GameState.Resolving);
    }

    private void HandleDisagreement()
    {
        if (_currentState != GameState.Playing) return;
        uiController.ShowDisagreement();
    }

    private void ResolveAndAdvance()
    {
        agreementChecker.Reset();
        zoneHighlighter.ClearAll();

        if (_lastResultType == "wrong")
        {
            scoreManager.RecordRetry();
            uiController.DisplayScene(storyEngine.GetCurrentScene());
            ChangeState(GameState.Playing);
            return;
        }

        storyEngine.AdvanceScene();

        if (storyEngine.IsStoryComplete())
            ChangeState(GameState.GameComplete);
        else
            ChangeState(GameState.SceneIntro);
    }

    private void ResetGame()
    {
        scoreManager.Reset();
        wandHandler.Reset();
        wandHandler.SetBudget(storyEngine.GetHintBudget());

        // Reload story from the beginning by reloading the scene
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}

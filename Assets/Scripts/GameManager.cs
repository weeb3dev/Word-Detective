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
    [SerializeField] private InteractionLogger logger;
    [SerializeField] private SFXManager sfxManager;

    [Header("Timing")]
    [SerializeField] private float introDelay = 2f;

    private GameState _currentState;
    private string _lastResultType;
    private bool _player1Lifted;
    private bool _player2Lifted;
    private Coroutine _introCoroutine;
    private bool[] _prevTouched = { false, false, false };

    public GameState CurrentState => _currentState;

    private (string storyId, int scene, int grade) StoryContext()
    {
        var d = storyEngine.GetStoryData();
        return (d?.id ?? "", storyEngine.GetCurrentSceneNumber(), d?.grade ?? 0);
    }

    private void Start()
    {
        uiController.Init(storyEngine);

        if (storyEngine.GetStoryData() == null)
        {
            Debug.LogError("[GameManager] Story failed to load. Game cannot start.");
            if (uiController != null)
            {
                uiController.ShowError("Story failed to load.\nCheck that a story JSON is assigned to StoryEngine.");
            }
            enabled = false;
            return;
        }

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
        if (_currentState != GameState.Playing) return;

        wandHandler.RevealHint(zoneIndex);
        sfxManager?.PlayHintRevealed();

        var opt = storyEngine.GetOption(zoneIndex);
        var ctx = StoryContext();
        logger?.LogHintReveal(zoneIndex, opt?.word ?? "", pieceHandler.WandGlyphId, ctx.storyId, ctx.scene, ctx.grade);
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
                if (zone >= 0)
                    sfxManager?.PlayPiecePlaced();

                agreementChecker.SetPlayerZone(player, zone, isTouched);
                agreementChecker.CheckAgreement();

                var opt = storyEngine.GetOption(zone);
                var ctx = StoryContext();
                int gid = player == 1 ? pieceHandler.Player1GlyphId : pieceHandler.Player2GlyphId;
                logger?.LogZoneEnter(player, zone, opt?.word ?? "", isTouched, gid, ctx.storyId, ctx.scene, ctx.grade);

                if (!isTouched && _prevTouched[player])
                    logger?.LogCommit(player, zone, opt?.word ?? "", gid, ctx.storyId, ctx.scene, ctx.grade);
                _prevTouched[player] = isTouched;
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

        sfxManager?.PlayAgreement();
        switch (option.type)
        {
            case "correct": sfxManager?.PlayCorrectAnswer(); break;
            case "close":   sfxManager?.PlayCloseAnswer();   break;
            case "wrong":   sfxManager?.PlayWrongAnswer();   break;
        }

        var ctx = StoryContext();
        logger?.LogAgreement(zoneIndex, option.word, ctx.storyId, ctx.scene, ctx.grade);
        logger?.LogResult(option.word, option.type, ctx.storyId, ctx.scene, ctx.grade);

        uiController.ShowOutcome(option.outcome, option.type, option.transition, option.learn_note);

        ChangeState(GameState.Resolving);
    }

    private void HandleDisagreement()
    {
        if (_currentState != GameState.Playing) return;

        sfxManager?.PlayDisagreement();
        zoneHighlighter.FlashDisagreement();

        var ctx = StoryContext();
        logger?.LogDisagreement(ctx.storyId, ctx.scene, ctx.grade);

        uiController.ShowDisagreement();
    }

    private void ResolveAndAdvance()
    {
        agreementChecker.Reset();
        zoneHighlighter.ClearAll();
        _prevTouched[1] = false;
        _prevTouched[2] = false;

        if (_lastResultType == "wrong")
        {
            scoreManager.RecordRetry();
            uiController.DisplayScene(storyEngine.GetCurrentScene());
            ChangeState(GameState.Playing);
            return;
        }

        storyEngine.AdvanceScene();
        sfxManager?.PlaySceneAdvance();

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

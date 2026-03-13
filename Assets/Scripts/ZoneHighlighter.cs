using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ZoneHighlighter : MonoBehaviour
{
    [SerializeField] private Image[] zonePanels = new Image[3];
    [SerializeField] private PieceHandler pieceHandler;
    [SerializeField] private StoryEngine storyEngine;

    [Header("Animation")]
    [SerializeField] private float animDuration = 0.25f;
    [SerializeField] private AnimationCurve bounceCurve;
    [SerializeField] private AnimationCurve flashCurve;

    private static readonly Color Player1Color = new Color(0.3f, 0.5f, 1.0f);
    private static readonly Color Player2Color = new Color(1.0f, 0.6f, 0.2f);
    private static readonly Color AgreementCorrectColor = new Color(0.2f, 0.9f, 0.3f);
    private static readonly Color AgreementCloseColor = new Color(1f, 0.76f, 0.03f);
    private static readonly Color AgreementWrongColor = new Color(0.96f, 0.26f, 0.21f);
    private static readonly Color DefaultColor = new Color(0.15f, 0.15f, 0.18f, 1f);
    private static readonly Color DisagreementFlash = new Color(1f, 0.2f, 0.2f, 0.8f);
    private static readonly Color GoldFlash = new Color(1f, 0.84f, 0f, 0.9f);
    private static readonly Color AmberFlash = new Color(1f, 0.76f, 0.03f, 0.9f);
    private static readonly Color RedFlash = new Color(0.96f, 0.26f, 0.21f, 0.9f);

    private const float AlphaThinking = 0.3f;
    private const float AlphaCommitted = 0.7f;

    private struct PlayerZoneState
    {
        public int zone;
        public bool isTouched;
        public bool present;
    }

    private PlayerZoneState _p1;
    private PlayerZoneState _p2;

    private Coroutine[] _colorCoroutines = new Coroutine[3];
    private Coroutine[] _scaleCoroutines = new Coroutine[3];
    private RectTransform[] _zoneRTs;
    private Vector3[] _baseScales;

    private void Awake()
    {
        _p1 = new PlayerZoneState { zone = -1, present = false };
        _p2 = new PlayerZoneState { zone = -1, present = false };

        if (bounceCurve == null || bounceCurve.keys.Length == 0)
        {
            bounceCurve = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 2f),
                new Keyframe(0.6f, 1.15f, 0f, 0f),
                new Keyframe(0.8f, 0.97f, 0f, 0f),
                new Keyframe(1f, 1f, 0f, 0f)
            );
        }

        if (flashCurve == null || flashCurve.keys.Length == 0)
        {
            flashCurve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.15f, 1f),
                new Keyframe(1f, 0f)
            );
        }

        CacheRectTransforms();
    }

    private void CacheRectTransforms()
    {
        _zoneRTs = new RectTransform[zonePanels.Length];
        _baseScales = new Vector3[zonePanels.Length];
        for (int i = 0; i < zonePanels.Length; i++)
        {
            if (zonePanels[i] != null)
            {
                _zoneRTs[i] = zonePanels[i].GetComponent<RectTransform>();
                _baseScales[i] = _zoneRTs[i] != null ? _zoneRTs[i].localScale : Vector3.one;
            }
            else
            {
                _baseScales[i] = Vector3.one;
            }
        }
    }

    private void OnEnable()
    {
        if (pieceHandler == null) return;
        pieceHandler.OnPlayerZoneChanged += HandlePlayerZoneChanged;
        pieceHandler.OnPlayerPieceLifted += HandlePlayerPieceLifted;
    }

    private void OnDisable()
    {
        if (pieceHandler == null) return;
        pieceHandler.OnPlayerZoneChanged -= HandlePlayerZoneChanged;
        pieceHandler.OnPlayerPieceLifted -= HandlePlayerPieceLifted;
    }

    private void HandlePlayerZoneChanged(int player, int zone, bool isTouched)
    {
        ref var state = ref (player == 1 ? ref _p1 : ref _p2);
        int prevZone = state.zone;
        bool wasTouched = state.isTouched;

        state.zone = zone;
        state.isTouched = isTouched;
        state.present = zone >= 0;

        if (prevZone >= 0 && prevZone != zone)
            RefreshZone(prevZone, AnimationType.FadeOut);

        if (zone >= 0)
        {
            bool justCommitted = wasTouched && !isTouched && prevZone == zone;
            RefreshZone(zone, justCommitted ? AnimationType.LockIn : AnimationType.Enter);
        }
    }

    private void HandlePlayerPieceLifted(int player)
    {
        ref var state = ref (player == 1 ? ref _p1 : ref _p2);
        int prevZone = state.zone;

        state.zone = -1;
        state.present = false;

        if (prevZone >= 0)
            RefreshZone(prevZone, AnimationType.FadeOut);
    }

    private enum AnimationType { Enter, LockIn, FadeOut, Agreement, Disagreement, Clear }

    private void RefreshZone(int zoneIndex, AnimationType animType)
    {
        if (zoneIndex < 0 || zoneIndex >= zonePanels.Length || zonePanels[zoneIndex] == null)
            return;

        Color targetColor = ComputeTargetColor(zoneIndex, out bool isAgreement);

        if (isAgreement)
            animType = AnimationType.Agreement;

        StopZoneCoroutines(zoneIndex);

        switch (animType)
        {
            case AnimationType.Enter:
                _colorCoroutines[zoneIndex] = StartCoroutine(
                    LerpColor(zoneIndex, targetColor, animDuration));
                _scaleCoroutines[zoneIndex] = StartCoroutine(
                    BounceScale(zoneIndex, 1.05f, animDuration));
                break;

            case AnimationType.LockIn:
                _colorCoroutines[zoneIndex] = StartCoroutine(
                    FlashThenSettle(zoneIndex, Color.white, targetColor, 0.15f));
                _scaleCoroutines[zoneIndex] = StartCoroutine(
                    BounceScale(zoneIndex, 1.08f, 0.2f));
                break;

            case AnimationType.Agreement:
                _colorCoroutines[zoneIndex] = StartCoroutine(
                    FlashThenSettle(zoneIndex, GetAgreementFlashForZone(zoneIndex), targetColor, 0.3f));
                _scaleCoroutines[zoneIndex] = StartCoroutine(
                    PulseScale(zoneIndex, 1.12f, 0.4f));
                break;

            case AnimationType.Disagreement:
                _colorCoroutines[zoneIndex] = StartCoroutine(
                    FlashThenSettle(zoneIndex, DisagreementFlash, targetColor, 0.25f));
                break;

            case AnimationType.FadeOut:
            case AnimationType.Clear:
                _colorCoroutines[zoneIndex] = StartCoroutine(
                    LerpColor(zoneIndex, targetColor, 0.2f));
                _scaleCoroutines[zoneIndex] = StartCoroutine(
                    LerpScale(zoneIndex, 1f, 0.2f));
                break;
        }
    }

    private Color GetAgreementColorForZone(int zoneIndex)
    {
        if (storyEngine == null) return AgreementCorrectColor;
        var option = storyEngine.GetOption(zoneIndex);
        if (option == null) return AgreementCorrectColor;
        return option.type switch
        {
            "close" => AgreementCloseColor,
            "wrong" => AgreementWrongColor,
            _ => AgreementCorrectColor,
        };
    }

    private Color GetAgreementFlashForZone(int zoneIndex)
    {
        if (storyEngine == null) return GoldFlash;
        var option = storyEngine.GetOption(zoneIndex);
        if (option == null) return GoldFlash;
        return option.type switch
        {
            "close" => AmberFlash,
            "wrong" => RedFlash,
            _ => GoldFlash,
        };
    }

    private Color ComputeTargetColor(int zoneIndex, out bool isAgreement)
    {
        isAgreement = false;
        bool p1Here = _p1.present && _p1.zone == zoneIndex;
        bool p2Here = _p2.present && _p2.zone == zoneIndex;

        if (p1Here && p2Here && !_p1.isTouched && !_p2.isTouched)
        {
            isAgreement = true;
            return WithAlpha(GetAgreementColorForZone(zoneIndex), 0.85f);
        }

        if (p1Here && p2Here)
        {
            bool eitherCommitted = !_p1.isTouched || !_p2.isTouched;
            float alpha = eitherCommitted ? AlphaCommitted : AlphaThinking;
            return WithAlpha(Color.Lerp(Player1Color, Player2Color, 0.5f), alpha);
        }

        if (p1Here)
        {
            float alpha = _p1.isTouched ? AlphaThinking : AlphaCommitted;
            return WithAlpha(Player1Color, alpha);
        }

        if (p2Here)
        {
            float alpha = _p2.isTouched ? AlphaThinking : AlphaCommitted;
            return WithAlpha(Player2Color, alpha);
        }

        return DefaultColor;
    }

    private void StopZoneCoroutines(int zoneIndex)
    {
        if (_colorCoroutines[zoneIndex] != null)
        {
            StopCoroutine(_colorCoroutines[zoneIndex]);
            _colorCoroutines[zoneIndex] = null;
        }
        if (_scaleCoroutines[zoneIndex] != null)
        {
            StopCoroutine(_scaleCoroutines[zoneIndex]);
            _scaleCoroutines[zoneIndex] = null;
        }
    }

    // --- Coroutine Animations ---

    private IEnumerator LerpColor(int idx, Color target, float duration)
    {
        Color start = zonePanels[idx].color;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            zonePanels[idx].color = Color.Lerp(start, target, t);
            yield return null;
        }
        zonePanels[idx].color = target;
        _colorCoroutines[idx] = null;
    }

    private IEnumerator FlashThenSettle(int idx, Color flashColor, Color settleColor, float duration)
    {
        float elapsed = 0f;
        Color start = zonePanels[idx].color;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float flash = flashCurve.Evaluate(t);
            zonePanels[idx].color = Color.Lerp(
                Color.Lerp(start, settleColor, t),
                flashColor,
                flash);
            yield return null;
        }
        zonePanels[idx].color = settleColor;
        _colorCoroutines[idx] = null;
    }

    private IEnumerator BounceScale(int idx, float peakScale, float duration)
    {
        if (_zoneRTs[idx] == null) yield break;

        Vector3 baseScale = _baseScales[idx];
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float curve = bounceCurve.Evaluate(t);
            float s = Mathf.LerpUnclamped(1f, peakScale, curve);
            _zoneRTs[idx].localScale = baseScale * s;
            yield return null;
        }
        _zoneRTs[idx].localScale = baseScale;
        _scaleCoroutines[idx] = null;
    }

    private IEnumerator PulseScale(int idx, float peakScale, float duration)
    {
        if (_zoneRTs[idx] == null) yield break;

        Vector3 baseScale = _baseScales[idx];
        float half = duration * 0.4f;

        float elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            float s = Mathf.Lerp(1f, peakScale, Mathf.SmoothStep(0f, 1f, t));
            _zoneRTs[idx].localScale = baseScale * s;
            yield return null;
        }

        elapsed = 0f;
        float remaining = duration - half;
        while (elapsed < remaining)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / remaining);
            float s = Mathf.Lerp(peakScale, 1f, Mathf.SmoothStep(0f, 1f, t));
            _zoneRTs[idx].localScale = baseScale * s;
            yield return null;
        }

        _zoneRTs[idx].localScale = baseScale;
        _scaleCoroutines[idx] = null;
    }

    private IEnumerator LerpScale(int idx, float targetScale, float duration)
    {
        if (_zoneRTs[idx] == null) yield break;

        Vector3 baseScale = _baseScales[idx];
        Vector3 startScale = _zoneRTs[idx].localScale;
        Vector3 endScale = baseScale * targetScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            _zoneRTs[idx].localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }
        _zoneRTs[idx].localScale = endScale;
        _scaleCoroutines[idx] = null;
    }

    // --- Public API ---

    public void HighlightZone(int zoneIndex, int player, bool isTouched)
    {
        HandlePlayerZoneChanged(player, zoneIndex, isTouched);
    }

    public void ClearZone(int zoneIndex, int player)
    {
        ref var state = ref (player == 1 ? ref _p1 : ref _p2);
        if (state.zone == zoneIndex)
            HandlePlayerPieceLifted(player);
    }

    public void ClearAll()
    {
        _p1 = new PlayerZoneState { zone = -1, present = false };
        _p2 = new PlayerZoneState { zone = -1, present = false };

        for (int i = 0; i < zonePanels.Length; i++)
        {
            if (zonePanels[i] != null)
            {
                StopZoneCoroutines(i);
                _colorCoroutines[i] = StartCoroutine(LerpColor(i, DefaultColor, 0.3f));
                _scaleCoroutines[i] = StartCoroutine(LerpScale(i, 1f, 0.3f));
            }
        }
    }

    public void FlashDisagreement()
    {
        for (int i = 0; i < zonePanels.Length; i++)
        {
            bool p1Here = _p1.present && _p1.zone == i;
            bool p2Here = _p2.present && _p2.zone == i;
            if (p1Here || p2Here)
            {
                Color settleColor = ComputeTargetColor(i, out _);
                StopZoneCoroutines(i);
                _colorCoroutines[i] = StartCoroutine(
                    FlashThenSettle(i, DisagreementFlash, settleColor, 0.25f));
            }
        }
    }

    private static Color WithAlpha(Color c, float a)
    {
        return new Color(c.r, c.g, c.b, a);
    }
}

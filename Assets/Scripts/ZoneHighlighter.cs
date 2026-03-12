using UnityEngine;
using UnityEngine.UI;

public class ZoneHighlighter : MonoBehaviour
{
    [SerializeField] private Image[] zonePanels = new Image[3];
    [SerializeField] private PieceHandler pieceHandler;

    private static readonly Color Player1Color = new Color(0.3f, 0.5f, 1.0f);
    private static readonly Color Player2Color = new Color(1.0f, 0.6f, 0.2f);
    private static readonly Color AgreementColor = new Color(0.2f, 0.9f, 0.3f);
    private static readonly Color DefaultColor = new Color(0.15f, 0.15f, 0.18f, 1f);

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

    private void Awake()
    {
        _p1 = new PlayerZoneState { zone = -1, present = false };
        _p2 = new PlayerZoneState { zone = -1, present = false };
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

        state.zone = zone;
        state.isTouched = isTouched;
        state.present = zone >= 0;

        if (prevZone >= 0 && prevZone != zone)
            RefreshZone(prevZone);

        if (zone >= 0)
            RefreshZone(zone);
    }

    private void HandlePlayerPieceLifted(int player)
    {
        ref var state = ref (player == 1 ? ref _p1 : ref _p2);
        int prevZone = state.zone;

        state.zone = -1;
        state.present = false;

        if (prevZone >= 0)
            RefreshZone(prevZone);
    }

    private void RefreshZone(int zoneIndex)
    {
        if (zoneIndex < 0 || zoneIndex >= zonePanels.Length || zonePanels[zoneIndex] == null)
            return;

        bool p1Here = _p1.present && _p1.zone == zoneIndex;
        bool p2Here = _p2.present && _p2.zone == zoneIndex;

        if (p1Here && p2Here && !_p1.isTouched && !_p2.isTouched)
        {
            zonePanels[zoneIndex].color = WithAlpha(AgreementColor, 0.85f);
            return;
        }

        if (p1Here && p2Here)
        {
            bool eitherCommitted = !_p1.isTouched || !_p2.isTouched;
            float alpha = eitherCommitted ? AlphaCommitted : AlphaThinking;
            Color blended = Color.Lerp(Player1Color, Player2Color, 0.5f);
            zonePanels[zoneIndex].color = WithAlpha(blended, alpha);
            return;
        }

        if (p1Here)
        {
            float alpha = _p1.isTouched ? AlphaThinking : AlphaCommitted;
            zonePanels[zoneIndex].color = WithAlpha(Player1Color, alpha);
            return;
        }

        if (p2Here)
        {
            float alpha = _p2.isTouched ? AlphaThinking : AlphaCommitted;
            zonePanels[zoneIndex].color = WithAlpha(Player2Color, alpha);
            return;
        }

        zonePanels[zoneIndex].color = DefaultColor;
    }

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
                zonePanels[i].color = DefaultColor;
        }
    }

    private static Color WithAlpha(Color c, float a)
    {
        return new Color(c.r, c.g, c.b, a);
    }
}

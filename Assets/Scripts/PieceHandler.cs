using System;
using System.Collections.Generic;
using Board.Input;
using UnityEngine;

public class PieceHandler : MonoBehaviour
{
    [Header("Glyph IDs (from Phase 0 mapping)")]
    [SerializeField] private int wandGlyphId = 4;
    [SerializeField] private int player1GlyphId = 0;
    [SerializeField] private int player2GlyphId = 3;

    [Header("References")]
    [SerializeField] private ZoneDetector zoneDetector;

    [Header("Debug")]
    [SerializeField] private bool debugLogging = true;

    public event Action<int> OnWandPlaced;
    public event Action OnWandLifted;
    public event Action<int, int, bool> OnPlayerZoneChanged;
    public event Action<int> OnPlayerPieceLifted;

    private struct TrackedContact
    {
        public int zone;
        public bool isTouched;
        public int player;
    }

    public int WandGlyphId => wandGlyphId;
    public int Player1GlyphId => player1GlyphId;
    public int Player2GlyphId => player2GlyphId;

    private readonly Dictionary<int, TrackedContact> _tracked = new();
    private int _activeWandContactId = -1;

    private void Update()
    {
        var contacts = BoardInput.GetActiveContacts(BoardContactType.Glyph);

        for (var i = 0; i < contacts.Length; i++)
        {
            var contact = contacts[i];

            if (contact.glyphId == wandGlyphId)
            {
                HandleWand(contact);
            }
            else if (contact.glyphId == player1GlyphId)
            {
                HandlePlayerPiece(contact, 1);
            }
            else if (contact.glyphId == player2GlyphId)
            {
                HandlePlayerPiece(contact, 2);
            }
        }
    }

    private void HandleWand(BoardContact contact)
    {
        switch (contact.phase)
        {
            case BoardContactPhase.Began:
            {
                int zone = zoneDetector.GetZone(contact.screenPosition);
                if (zone < 0) return;
                _activeWandContactId = contact.contactId;
                if (debugLogging) Debug.Log($"[PieceHandler] Wand placed in zone {zone}");
                OnWandPlaced?.Invoke(zone);
                break;
            }

            case BoardContactPhase.Ended:
            case BoardContactPhase.Canceled:
            {
                if (contact.contactId == _activeWandContactId)
                {
                    _activeWandContactId = -1;
                    if (debugLogging) Debug.Log("[PieceHandler] Wand lifted");
                    OnWandLifted?.Invoke();
                }
                break;
            }
        }
    }

    private void HandlePlayerPiece(BoardContact contact, int player)
    {
        int id = contact.contactId;

        switch (contact.phase)
        {
            case BoardContactPhase.Began:
            case BoardContactPhase.Moved:
            case BoardContactPhase.Stationary:
            {
                int zone = zoneDetector.GetZone(contact.screenPosition);
                bool touched = contact.isTouched;

                if (_tracked.TryGetValue(id, out var prev))
                {
                    if (prev.zone == zone && prev.isTouched == touched)
                        return;
                }

                _tracked[id] = new TrackedContact
                {
                    zone = zone,
                    isTouched = touched,
                    player = player
                };

                if (debugLogging) Debug.Log($"[PieceHandler] Player {player} zone={zone} isTouched={touched} (contactId={id})");
                OnPlayerZoneChanged?.Invoke(player, zone, touched);
                break;
            }

            case BoardContactPhase.Ended:
            case BoardContactPhase.Canceled:
            {
                _tracked.Remove(id);
                if (debugLogging) Debug.Log($"[PieceHandler] Player {player} piece lifted (contactId={id})");
                OnPlayerPieceLifted?.Invoke(player);
                break;
            }
        }
    }
}

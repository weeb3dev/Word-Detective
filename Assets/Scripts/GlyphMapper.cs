using Board.Input;
using UnityEngine;

public class GlyphMapper : MonoBehaviour
{
    void Update()
    {
        var contacts = BoardInput.GetActiveContacts(BoardContactType.Glyph);

        for (var i = 0; i < contacts.Length; i++)
        {
            var contact = contacts[i];

            switch (contact.phase)
            {
                case BoardContactPhase.Began:
                    Debug.Log($"PIECE PLACED -- glyphId: {contact.glyphId}, contactId: {contact.contactId}, position: {contact.screenPosition}, isTouched: {contact.isTouched}");
                    break;

                case BoardContactPhase.Ended:
                case BoardContactPhase.Canceled:
                    Debug.Log($"PIECE LIFTED -- glyphId: {contact.glyphId}, contactId: {contact.contactId}");
                    break;
            }
        }
    }
}

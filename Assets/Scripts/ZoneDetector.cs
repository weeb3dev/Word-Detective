using UnityEngine;

public class ZoneDetector : MonoBehaviour
{
    [Header("Zone Vertical Bounds (proportional, 0=bottom 1=top)")]
    [SerializeField] private float zoneYMinProp = 0.074f;  // ~80/1080
    [SerializeField] private float zoneYMaxProp = 0.5f;    // ~540/1080

    [Header("Zone Horizontal Splits (proportional, 0=left 1=right)")]
    [SerializeField] private float zone0End = 0.333f;
    [SerializeField] private float zone1End = 0.666f;

    [Header("Debug")]
    [SerializeField] private bool diagnosticLogging = false;

    /// <summary>
    /// Maps a Board SDK screen position to a zone index.
    /// SDK simulator gives coords in Game view pixels with y=0 at bottom.
    /// Returns 0, 1, 2 for valid zones, -1 if outside all zones.
    /// </summary>
    public int GetZone(Vector2 sdkScreenPosition)
    {
        float normX = sdkScreenPosition.x / Screen.width;
        float normY = sdkScreenPosition.y / Screen.height;

        if (diagnosticLogging)
        {
            Debug.Log($"[ZoneDetector] raw=({sdkScreenPosition.x:F1}, {sdkScreenPosition.y:F1}) Screen=({Screen.width}, {Screen.height}) normX={normX:F3} normY={normY:F3}");
        }

        if (normY < zoneYMinProp || normY > zoneYMaxProp)
            return -1;

        if (normX < zone0End) return 0;
        if (normX < zone1End) return 1;
        return 2;
    }

    /// <summary>
    /// Returns the screen-space Rect for a zone (y=0 at bottom).
    /// </summary>
    public Rect GetZoneRect(int zoneIndex)
    {
        float yMin = zoneYMinProp * Screen.height;
        float yMax = zoneYMaxProp * Screen.height;
        float h = yMax - yMin;

        return zoneIndex switch
        {
            0 => new Rect(0f, yMin, zone0End * Screen.width, h),
            1 => new Rect(zone0End * Screen.width, yMin, (zone1End - zone0End) * Screen.width, h),
            2 => new Rect(zone1End * Screen.width, yMin, (1f - zone1End) * Screen.width, h),
            _ => Rect.zero,
        };
    }
}

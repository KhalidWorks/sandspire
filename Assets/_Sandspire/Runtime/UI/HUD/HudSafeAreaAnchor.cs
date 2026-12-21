using UnityEngine;

namespace Sandspire.UI.HUD
{
    public static class HudSafeAreaAnchor
    {
        public static Vector2 Map(Rect safeArea, Vector2 normalizedAnchor)
        {
            return Rect.NormalizedToPoint(safeArea, normalizedAnchor);
        }
    }
}

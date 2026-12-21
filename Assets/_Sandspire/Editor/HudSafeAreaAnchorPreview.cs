using Sandspire.UI.HUD;
using UnityEngine;

namespace Sandspire.Editor
{
    public static class HudSafeAreaAnchorPreview
    {
        public static Vector2 Map(Rect safeArea, Vector2 normalizedAnchor)
        {
            return HudSafeAreaAnchor.Map(safeArea, normalizedAnchor);
        }
    }
}

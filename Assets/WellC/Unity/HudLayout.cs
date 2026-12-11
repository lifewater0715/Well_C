using UnityEngine;
namespace WellC.Unity
{
    internal static class HudLayout
    {
        internal static void Layout(out float scale, out float width, out float height)
        {
            scale = Mathf.Max(.25f, Mathf.Min(Screen.width / 180f, Screen.height / 320f));
            width = Screen.width / scale; height = Screen.height / scale;
        }
        internal static Rect ActionRect(int action, float width, float height)
        {
            float x = width - 84, y = height - 70;
            if (action == 1) return new Rect(x + 26, y, 24, 24);
            if (action == 2) return new Rect(x, y + 26, 24, 24);
            if (action == 3) return new Rect(x + 26, y + 26, 24, 24);
            if (action == 4) return new Rect(x + 52, y + 26, 24, 24);
            if (action == 5) return new Rect(width - 32, 6, 24, 24);
            return new Rect(width / 2 - 48, height / 2 + 67, 96, 21);
        }
        internal static bool BlocksWorld(Vector2 p, float width, float height, bool terminal)
        {
            if (terminal || p.y < 72 || p.y > height - 18) return true;
            for (int i = 1; i <= 5; i++) if (ActionRect(i, width, height).Contains(p)) return true;
            return false;
        }
    }
}

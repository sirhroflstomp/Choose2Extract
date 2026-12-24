using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Choose2Extract
{
    /// <summary>
    /// The countdown panel is shared with transits (orange). While the extract hold runs, its box
    /// is painted in the extraction timer's color, and put back afterwards.
    /// </summary>
    internal static class TimerBox
    {
        private static readonly Color FallbackColor =
            new Color { r = 0x7C / 255f, g = 0xB7 / 255f, b = 0x04 / 255f, a = 0xDC / 255f };
        private static readonly Dictionary<IntPtr, Color> OriginalColors = new Dictionary<IntPtr, Color>();

        private static bool _failed;

        public static void Apply(Component panel, bool extractStyle)
        {
            if (_failed || panel == null) return;

            try
            {
                foreach (var image in panel.GetComponentsInChildren<Image>(true))
                {
                    var id = image.Pointer;
                    var current = image.color;

                    if (!OriginalColors.TryGetValue(id, out var original))
                    {
                        // Only the colored box is touched, not the white icon and glow
                        if (!IsColored(current)) continue;
                        original = current;
                        OriginalColors[id] = current;
                    }

                    image.color = extractStyle ? GetBoxColor(original) : original;
                }
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Log.LogWarning($"Could not recolor the hold timer: {e.Message}");
            }
        }

        private static Color GetBoxColor(Color original)
        {
            string value = Settings.HoldBoxColor.Value ?? "";

            if (!ColorUtility.TryParseHtmlString(value, out var color)) return FallbackColor;

            bool hasAlpha = value.TrimStart('#').Length == 8;
            if (!hasAlpha) color.a = original.a;
            return color;
        }

        private static bool IsColored(Color color)
        {
            Color.RGBToHSV(color, out _, out float saturation, out float value);
            return color.a > 0.05f && saturation > 0.35f && value > 0.3f;
        }
    }
}

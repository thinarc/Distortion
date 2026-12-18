using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace _Project.Develop.UI
{
    internal static class GameText
    {
        public static bool UsesOriginalArt =>
            LocalizationSettings.SelectedLocale.Identifier.Code is "en" or "ru-RU";

        public static string Get(string key) =>
            LocalizationSettings.StringDatabase.GetLocalizedString("Table", key);

        public static void FitScene()
        {
            if (UsesOriginalArt) return;
            foreach (var binding in Object.FindObjectsByType<LocalizeStringEvent>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (binding.TryGetComponent<TMP_Text>(out var label)) Fit(label);
            }
        }

        public static void Fit(TMP_Text label, string code = null)
        {
            code ??= LocalizationSettings.SelectedLocale.Identifier.Code;
            if (code is "en" or "ru-RU" || label.enableAutoSizing) return;

            var cjk = code is "ja" or "zh-Hans";
            var name = cjk ? "Localization SDF" : "comic_sans";
            var font = TMP_Settings.fallbackFontAssets.Find(asset => asset != null && asset.name == name);
            if (font == null) return;

            // Senkisslo's ink occupies roughly half the em. Match the visible glyphs,
            // keeping the scene's point size as the reference for each individual field.
            var size = label.fontSize;
            label.font = font;
            label.fontSize = size * (cjk ? 0.56f : 0.54f);
            var margin = label.margin;
            if (label.lineSpacing < 0)
                label.lineSpacing = label.lineSpacing < -30 ? 0 : 10;
            if (label.verticalAlignment == VerticalAlignmentOptions.Top)
            {
                // Preserve the line box height while aligning with the original first line.
                var offset = size * (cjk ? 0.04f : 0.06f);
                margin.y += offset;
                margin.w -= offset;
                if (label.horizontalAlignment == HorizontalAlignmentOptions.Justified)
                    label.horizontalAlignment = HorizontalAlignmentOptions.Center;
            }
            // Clickable dialogue and hint panels also have a Button, but need wrapping.
            if (label.alignment == TextAlignmentOptions.Center && label.GetComponentInParent<Button>(true) != null)
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
                margin.x = Mathf.Max(margin.x, 12);
                margin.z = Mathf.Max(margin.z, 12);
            }
            label.margin = margin;
            EnableFitting(label);
        }

        public static void EnableFitting(TMP_Text label)
        {
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.5f;
            label.enableAutoSizing = true;
        }
    }
}

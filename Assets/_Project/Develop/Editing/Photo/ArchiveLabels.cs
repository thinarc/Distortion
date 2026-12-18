using _Project.Develop.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace _Project.Develop.Editing.Photo
{
    internal static class ArchiveLabels
    {
        public static void SetUp(EditView edit, Transform spray)
        {
            if (GameText.UsesOriginalArt) return;

            var notes = edit.transform.parent.Find("Notes");
            var memo = Label(notes, "tool.memo", new Vector2(268, 308), new Vector2(7, 16),
                12.5f, new Color32(22, 47, 59, 255), 29);
            memo.alignment = TextAlignmentOptions.MidlineLeft;
            memo.text = GameText.Get("tool.memo");
            memo.lineSpacing = 2;
            // Keep the seven handwritten lines at the same height in every translation.
            memo.enableAutoSizing = false;
            memo.fontSize = IsCjk ? 28 : 29;
            var widthScale = Mathf.Min(0.92f, 260f / memo.preferredWidth);
            memo.transform.localScale = new Vector3(widthScale, 1, 1);
            memo.rectTransform.sizeDelta = new Vector2(268 / widthScale, 308);
            notes.gameObject.AddComponent<PrintedLabel>().Configure(memo, new(35, 75),
                new(89, 321), new(32, 17), new(293, 8), new(367, 275));

            var bottle = Label(spray, "tool.spray", new Vector2(150, 70), new Vector2(-12, 90),
                6, new Color32(32, 62, 99, 255), 28);
            bottle.text = GameText.Get("tool.spray");
            bottle.lineSpacing = -15;
            spray.gameObject.AddComponent<PrintedLabel>().Configure(bottle, new(46, 180),
                new(28, 201), new(23, 135), new(166, 124), new(170, 187));

            var list = edit.Checklist.transform;
            var title = Label(list, "list.title", new Vector2(431, 65), new Vector2(9, 235),
                0, new Color32(49, 77, 90, 255), 41);
            title.text = GameText.Get("list.title");
            edit.Checklist.Title = title.gameObject;
            list.gameObject.AddComponent<PrintedLabel>().Configure(title, new(279, 121),
                new(108, 110), new(108, 60), new(469, 60), new(469, 110));
        }

        public static TMP_Text Photo(EditingPhoto photo)
        {
            // Most original backs already have the correct handwritten caption.
            var code = LocalizationSettings.SelectedLocale.Identifier.Code;
            if ((code == "en" && photo.Number != 12) || (code == "ru-RU" && photo.Number != 3))
                return null;

            string caption;
            if (photo.Number > 0)
            {
                var row = GameText.Get("list.strings").Split('\n')[photo.Number - 1];
                var comma = row.IndexOf(',');
                caption = row[(row.IndexOf('.') + 2)..comma] + "\n" + row[(comma + 2)..];
            }
            else caption = GameText.Get("photo.odd");

            var size = photo.Image.rectTransform.rect.size;
            var label = Label(photo.transform, "Photo caption", new Vector2(size.x - 66, 91),
                new Vector2(0, 72 - size.y / 2), 0, new Color32(34, 55, 65, 255), 31);
            label.alignment = TextAlignmentOptions.BottomRight;
            if (GameText.UsesOriginalArt)
            {
                var edit = photo.GetComponentInParent<EditView>(true);
                label.font = edit.Checklist.GetComponentInChildren<TMP_Text>(true).font;
                label.fontStyle = FontStyles.Normal;
                label.fontSizeMax = 54;
                label.lineSpacing = -28;
            }
            label.text = caption;
            photo.gameObject.AddComponent<PrintedLabel>().Configure(label, size / 2,
                new(22, size.y - 19), new(22, size.y - 124),
                new(size.x - 20, size.y - 124), new(size.x - 20, size.y - 19));
            return label;
        }

        private static bool IsCjk => LocalizationSettings.SelectedLocale.Identifier.Code is "ja" or "zh-Hans";

        private static TMP_Text Label(Transform parent, string key, Vector2 size, Vector2 position,
            float angle, Color ink, float fontSize)
        {
            var text = new GameObject(key, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = size;
            text.rectTransform.anchoredPosition = position;
            text.transform.localRotation = Quaternion.Euler(0, 0, angle);
            text.raycastTarget = false;
            text.color = ink;
            text.alignment = TextAlignmentOptions.Center;
            var fontName = IsCjk ? "Localization SDF" : "comic_sans";
            var font = TMP_Settings.fallbackFontAssets.Find(asset => asset != null && asset.name == fontName);
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.characterSpacing = -2;
            text.characterWidthAdjustment = 12;
            GameText.EnableFitting(text);
            return text;
        }
    }
}

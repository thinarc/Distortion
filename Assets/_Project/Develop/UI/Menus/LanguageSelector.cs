using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace _Project.Develop.UI.Menus
{
    public class LanguageSelector : MonoBehaviour
    {
        private CanvasGroup _group;

        private bool _selected;
        
        public void Init()
        {
            _group = GetComponent<CanvasGroup>();
        }

        public async UniTask Show(float duration, float startDelay)
        {
            if (transform.childCount == 1)
            {
                await LocalizationSettings.InitializationOperation.Task;
                
                var locales = LocalizationSettings.AvailableLocales.Locales;
                var selectorPrefab = transform.GetChild(0).gameObject;
                var template = selectorPrefab.GetComponentInChildren<TextMeshProUGUI>();
                var originalFont = template.font;
                var originalSize = template.fontSize;
                var grid = GetComponent<GridLayoutGroup>();
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;
                grid.childAlignment = TextAnchor.MiddleCenter;
                grid.spacing = new Vector2(30, 30);

                var initPrefab = false;

                foreach (var locale in locales)
                {
                    GameObject selector;
                    
                    if (!initPrefab)
                    {
                        selector = selectorPrefab;
                        initPrefab = true;
                    }
                    else selector = Instantiate(selectorPrefab, transform);
                    
                    var label = selector.GetComponentInChildren<TextMeshProUGUI>();
                    label.font = originalFont;
                    label.enableAutoSizing = false;
                    label.fontSize = originalSize;
                    GameText.Fit(label, locale.Identifier.Code);
                    if (!label.enableAutoSizing) GameText.EnableFitting(label);
                    var baselineOffset = locale.Identifier.Code switch
                    {
                        "en" => 2f,
                        "ru-RU" => 4f,
                        _ => 0f
                    };
                    label.margin = new Vector4(20, baselineOffset, 20, -baselineOffset);
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.text = locale.Identifier.Code switch
                    {
                        "ru-RU" => "Русский",
                        "en" => "English",
                        _ => locale.LocaleName
                    };
                    
                    selector.GetComponent<Button>().onClick.AddListener(() => Select(locale));
                }
            }
            
            await Tween.Alpha(_group, endValue: 1f, duration: duration, startDelay: startDelay);
            _group.blocksRaycasts = true;
            _group.interactable = true;
            
            await UniTask.WaitUntil(() => _selected);
            _group.blocksRaycasts = false;
            _group.interactable = false;
            await LocalizationSettings.StringDatabase.GetTableAsync("Table").Task;
        }

        private void Select(Locale locale)
        {
            LocalizationSettings.SelectedLocale = locale;
            _selected = true;
        }
        
        public async UniTask Hide(float duration)
        {
            await Tween.Alpha(_group, endValue: 0f, duration: duration);
        }
    }
}

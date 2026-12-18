using System;
using System.Linq;
using _Project.Develop.Input;
using _Project.Develop.Sound;
using _Project.Develop.UI;
using _Project.Develop.UI.Cursor;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace _Project.Develop.Editing.Photo
{
    public class EditingChecklist : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private RectTransform strikesContainer;
        [SerializeField] private RectTransform stringsContainer;
        [SerializeField] private Vector2 rowHitPadding = new(12f, 8f);

        [SerializeField, Space(5)] private Sprite rotatedList;
        [SerializeField] private Sprite openHand;
        [SerializeField] private Sprite closedHand;

        private const string FlipLearnedKey = "checklist.flip-learned";
        private Tween _swipeTween;
        private CanvasGroup _swipeHint;

        private Image _image;
        private Sprite _baseList;
        internal GameObject Title { get; set; }
        
        private Image[] _strikes;
        private TextMeshProUGUI[] _strings;

        private readonly float[] _strikesContained = new float[19];
        
        private UIEffects[] _stringsEffects;
        private EventTrigger[] _stringsTriggers;
        
        private UIEffects _effects;
        private CursorToolTrigger _toolTrigger;

        private int _numberToCrossOut = -1;
        private string[] _splitTexts;
        
        private Vector2 _pointerStartPosition;
        private bool _isRotating;
        
        private bool _rotated;
        private int _revision;

        public void StopEditing()
        {
            HideSwipeHint();
            _revision++;
            _numberToCrossOut = -1;
            _isRotating = false;
            if (_effects != null) _effects.SetEffect(UIEffectType.PressScale, false);
            if (_toolTrigger != null) _toolTrigger.Disable();
            if (_stringsEffects == null) return;
            foreach (var effect in _stringsEffects) effect.enabled = false;
            foreach (var trigger in _stringsTriggers) trigger.enabled = false;
            foreach (var row in _strings) row.raycastTarget = false;
        }

        public void RestoreArchived(int mask)
        {
            for (var i = 0; i < _strikesContained.Length; i++)
                _strikesContained[i] = (mask >> i) & 1;
            ResetChecklist(false);
        }

        public void ResetChecklist(bool fullReset)
        {
            if (fullReset)
            {
                Array.Clear(_strikesContained, 0, _strikesContained.Length);
                _rotated = false;
            }
            // An inactive checklist may be reset before Start initializes its visuals.
            if (_image == null) return;
            _image.sprite = _rotated ? rotatedList : _baseList;
            if (Title != null) Title.SetActive(!_rotated);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            for (var i = 0; i < 10; i++)
            {
                var index = i + (_rotated ? 10 : 0);
                _strikes[i].fillAmount = index < _strikesContained.Length ? _strikesContained[index] : 0f;
                if (_splitTexts != null) _strings[i].text = index < _splitTexts.Length ? _splitTexts[index] : "";
            }
        }

        private void OnDestroy()
        {
            _revision++;
            _swipeTween.Stop();
        }

        private void Start()
        {
            _image = GetComponent<Image>();
            _baseList = _image.sprite;
            
            _strikes = strikesContainer.GetComponentsInChildren<Image>();
            foreach (var strike in _strikes) strike.raycastTarget = false;
            ResetChecklist(false);
            
            _effects = GetComponent<UIEffects>();
            _toolTrigger = GetComponent<CursorToolTrigger>();
            
            _effects.SetEffect(UIEffectType.PressScale, false);
            Disable().Forget();
        }

        private async UniTaskVoid SimulateHover()
        {
            var revision = _revision;
            _effects.OnPointerEnter(null);
            await UniTask.Delay(180);
            if (revision != _revision) return;
            _effects.OnPointerExit(null);
        }

        public void CrossOut()
        {
            CrossOutAsync().Forget();
        }
        
        private async UniTaskVoid CrossOutAsync()
        {
            var rowIndex = _numberToCrossOut - (_rotated ? 10 : 0);
            if (_isRotating || rowIndex < 0 || rowIndex >= _strings.Length ||
                !_strings[rowIndex].raycastTarget) return;

            var revision = _revision;
            G.Get<SoundController>().ActionHandle.PlayCross();
            _effects.SetEffect(UIEffectType.PressScale, true);
            
            if (_numberToCrossOut < 10 && !_rotated)
            {
                _stringsEffects[_numberToCrossOut].enabled = false;
                _stringsTriggers[_numberToCrossOut].enabled = false;
                _strings[_numberToCrossOut].raycastTarget = false;
            }
            else if (_numberToCrossOut >= 10 && _rotated)
            {
                _stringsEffects[_numberToCrossOut - 10].enabled = false;
                _stringsTriggers[_numberToCrossOut - 10].enabled = false;
                _strings[_numberToCrossOut - 10].raycastTarget = false;
            }
            
            _effects.OnPointerDown(null);

            
            Image strike;
            
            if (_numberToCrossOut < 10 && !_rotated)
                strike = _strikes[_numberToCrossOut];
            else if (_numberToCrossOut >= 10 && _rotated)
                strike = _strikes[_numberToCrossOut - 10];
            else throw new IndexOutOfRangeException();
            
            var t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime * 3f;
                
                var noise = Mathf.PerlinNoise(Time.time * 18f, 0f) * 0.08f;
                
                strike.fillAmount = Mathf.Clamp01(t + noise);
                
                await UniTask.Yield();
                if (revision != _revision) return;
            }

            _strikesContained[_numberToCrossOut] = strike.fillAmount;
            _numberToCrossOut = -1;
            
            _effects.OnPointerUp(null);


            await UniTask.Delay(Random.Range(450, 700));
            if (revision != _revision) return;

            _effects.SetEffect(UIEffectType.PressScale, false);
            Disable().Forget();
            
            G.Get<EditController>().CompletePhoto();
            G.Get<EventBus>().ChecklistDown?.Invoke();
            return;


        }

        internal void FitRows()
        {
            if (GameText.UsesOriginalArt) return;
            foreach (var row in stringsContainer.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                row.textWrappingMode = TextWrappingModes.NoWrap;
                GameText.Fit(row);
            }
        }

        public void SetText(string text)
        {
            _strings ??= stringsContainer.GetComponentsInChildren<TextMeshProUGUI>();
            _stringsEffects ??= _strings.Select(e => e.GetComponent<UIEffects>()).ToArray();
            _stringsTriggers ??= _strings.Select(t => t.GetComponent<EventTrigger>()).ToArray();
            
            // Inactive overlapping rows must not intercept the active row's pointer events.
            foreach (var row in _strings)
            {
                row.raycastTarget = false;
                row.raycastPadding = new Vector4(-rowHitPadding.x, -rowHitPadding.y,
                    -rowHitPadding.x, -rowHitPadding.y);
            }

            _splitTexts = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            
            for (var i = 0; i < 10; i++)
                _strings[i].text = _splitTexts[i];
        }
        
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_isRotating) return;
            _pointerStartPosition = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isRotating) return;

            var dragDelta = eventData.position - _pointerStartPosition;
            
            if (Mathf.Abs(dragDelta.x) > 50f)
                if ((dragDelta.x < 0 && !_rotated) || (dragDelta.x > 0 && _rotated))
                    RotateChecklistAsync().Forget();
        }

        private async UniTaskVoid RotateChecklistAsync()
        {
            var revision = _revision;
            if (_numberToCrossOut is < 10 and > -1 && !_rotated)
            {
                _stringsEffects[_numberToCrossOut].enabled = false;
                _stringsTriggers[_numberToCrossOut].enabled = false;
                _strings[_numberToCrossOut].raycastTarget = false;
            }
            else if (_numberToCrossOut >= 10 && _rotated)
            {
                _stringsEffects[_numberToCrossOut - 10].enabled = false;
                _stringsTriggers[_numberToCrossOut - 10].enabled = false;
                _strings[_numberToCrossOut - 10].raycastTarget = false;
            }
            
            _isRotating = true;
            var teachingFlip = _swipeTween.isAlive;
            HideSwipeHint();
            G.Get<SoundController>().ActionHandle.PlayPhoto();
            _rotated = !_rotated;
            
            var midEuler = new Vector3(transform.localEulerAngles.x, 90f, transform.localEulerAngles.z);
            await Tween.LocalRotation(transform, midEuler, duration: 0.25f, ease: Ease.InQuad);
            if (revision != _revision) return;

            if (Title != null) Title.SetActive(!_rotated);
            if (_rotated)
            {
                _image.sprite = rotatedList;
                
                for (var i = 0; i < 9; i++)
                    _strings[i].text = _splitTexts[i + 10];

                _strings[^1].text = "";
                
                for (var i = 0; i < 9; i++)
                    _strikes[i].fillAmount = _strikesContained[i + 10];
                
                _strikes[^1].fillAmount = 0;
            }
            else
            {
                _image.sprite = _baseList;
                
                for (var i = 0; i < 10; i++)
                    _strings[i].text = _splitTexts[i];

                for (var i = 0; i < 10; i++)
                    _strikes[i].fillAmount = _strikesContained[i];
            }
            
            var targetEuler = new Vector3(transform.localEulerAngles.x, 0f, transform.localEulerAngles.z);
            await Tween.LocalRotation(transform, targetEuler, duration: 0.25f, ease: Ease.OutQuad);
            if (revision != _revision) return;
            
            if (_numberToCrossOut is < 10 and > -1 && !_rotated)
            {
                _stringsEffects[_numberToCrossOut].enabled = true;
                _stringsTriggers[_numberToCrossOut].enabled = true;
                _strings[_numberToCrossOut].raycastTarget = true;
            }
            else if (_numberToCrossOut >= 10 && _rotated)
            {
                _stringsEffects[_numberToCrossOut - 10].enabled = true;
                _stringsTriggers[_numberToCrossOut - 10].enabled = true;
                _strings[_numberToCrossOut - 10].raycastTarget = true;
            }
            
            _isRotating = false;
            if (teachingFlip)
            {
                PlayerPrefs.SetInt(FlipLearnedKey, 1);
                PlayerPrefs.Save();
            }
        }

        private void HideSwipeHint()
        {
            _swipeTween.Stop();
            if (_swipeHint != null) _swipeHint.gameObject.SetActive(false);
        }

        private void ShowSwipeHint()
        {
            if (PlayerPrefs.GetInt(FlipLearnedKey) != 0) return;
            var direction = _rotated ? 1f : -1f;
            if (_swipeHint == null)
            {
                var root = new GameObject("Checklist swipe", typeof(RectTransform), typeof(CanvasGroup));
                _swipeHint = root.GetComponent<CanvasGroup>();
                _swipeHint.blocksRaycasts = false;
                var rect = (RectTransform)root.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.anchoredPosition = Vector2.up * 20f;
                AddIcon("Shadow", openHand, 72f);
                AddIcon("Hand", openHand, 72f);
            }

            _swipeHint.gameObject.SetActive(true);
            var shadow = _swipeHint.transform.GetChild(0).GetComponent<Image>();
            var hand = _swipeHint.transform.GetChild(1).GetComponent<Image>();
            _swipeHint.alpha = 0f;
            _swipeTween = Tween.Custom(0f, 1f, 2.4f, t =>
            {
                float Phase(float start, float end) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));
                var enter = Phase(0f, 0.14f);
                var press = Phase(0.14f, 0.23f) - Phase(0.49f, 0.59f);
                var sweep = Phase(0.24f, 0.51f);
                var arc = Mathf.Sin(sweep * Mathf.PI);
                var settle = Phase(0.51f, 0.64f);
                var lift = Phase(0.56f, 0.76f);
                _swipeHint.alpha = enter * (1f - Phase(0.65f, 0.8f));

                // Pull back, drag along a shallow arc, then ease out of the overshoot.
                var x = -68f - 12f * press + 139f * sweep - 9f * settle;
                var y = 14f * (1f - enter) - 9f * press + 8f * arc + 16f * lift;
                var scale = 0.92f + 0.08f * enter - 0.15f * press + 0.06f * lift;
                hand.sprite = shadow.sprite = press > 0.72f ? closedHand : openHand;
                hand.rectTransform.anchoredPosition = new Vector2(direction * x, y);
                hand.rectTransform.localScale = shadow.rectTransform.localScale = Vector3.one * scale;
                hand.rectTransform.localRotation = shadow.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f, direction * (7f * press - 17f * arc));
                shadow.rectTransform.anchoredPosition = hand.rectTransform.anchoredPosition + Vector2.down * (8f - 5f * press);
                shadow.color = new Color(0.02f, 0.08f, 0.09f, 0.22f + 0.16f * press);

            }, Ease.Linear, cycles: -1);

            void AddIcon(string label, Sprite sprite, float size)
            {
                var icon = new GameObject(label, typeof(Image)).GetComponent<Image>();
                icon.rectTransform.SetParent(_swipeHint.transform, false);
                icon.rectTransform.sizeDelta = Vector2.one * size;
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
        }

        private async UniTaskVoid Disable()
        {
            var revision = _revision;
            await UniTask.Delay(700);
            if (revision != _revision) return;
            
            _toolTrigger.Disable();
        }

        public void Enable(int numberToCrossOut)
        {
            _toolTrigger.Enable();
            
            _numberToCrossOut = numberToCrossOut;
            if ((_numberToCrossOut >= 10) != _rotated) ShowSwipeHint();

            if (_numberToCrossOut < 10 && !_rotated)
            {
                _stringsEffects[_numberToCrossOut].enabled = true;
                _stringsTriggers[_numberToCrossOut].enabled = true;
                _strings[_numberToCrossOut].raycastTarget = true;
            }
            else if (_numberToCrossOut >= 10 && _rotated)
            {
                _stringsEffects[_numberToCrossOut - 10].enabled = true;
                _stringsTriggers[_numberToCrossOut - 10].enabled = true;
                _strings[_numberToCrossOut - 10].raycastTarget = true;
            }
            
            SimulateHover().Forget();
        }
    }
}

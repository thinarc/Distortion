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
        public static void ResetFlipProgress() => PlayerPrefs.DeleteKey(FlipLearnedKey);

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
        private bool _crossing;
        private int PageOffset => _rotated ? 10 : 0;
        
        private bool _rotated;
        private int _revision;

        public void StopEditing()
        {
            HideSwipeHint();
            _revision++;
            _numberToCrossOut = -1;
            _crossing = false;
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
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            RefreshPage();
        }

        private void RefreshPage()
        {
            if (_image == null) return;
            _image.sprite = _rotated ? rotatedList : _baseList;
            if (Title != null) Title.SetActive(!_rotated);
            for (var i = 0; i < 10; i++)
            {
                var index = i + PageOffset;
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
            var index = _numberToCrossOut;
            var rowIndex = index - PageOffset;
            if (_isRotating || _crossing || rowIndex < 0 || rowIndex >= 10 ||
                index >= _strikesContained.Length || index >= _splitTexts.Length || !_strings[rowIndex].raycastTarget ||
                _strings[rowIndex].text != _splitTexts[index]) return;

            _crossing = true;
            RefreshTargets();
            var revision = _revision;
            G.Get<SoundController>().ActionHandle.PlayCross();
            _effects.SetEffect(UIEffectType.PressScale, true);
            _effects.OnPointerDown(null);
            var strike = _strikes[rowIndex];
            
            var t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime * 3f;
                
                var noise = Mathf.PerlinNoise(Time.time * 18f, 0f) * 0.08f;
                
                strike.fillAmount = Mathf.Clamp01(t + noise);
                
                await UniTask.Yield();
                if (revision != _revision) return;
            }

            _strikesContained[index] = strike.fillAmount;
            _crossing = false;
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
            
            // The text rectangles are taller than the spacing between rows.
            var spacing = Mathf.Abs(_strings[1].rectTransform.anchoredPosition.y -
                                    _strings[0].rectTransform.anchoredPosition.y);
            foreach (var row in _strings)
            {
                var inset = Mathf.Max(-rowHitPadding.y, (row.rectTransform.rect.height - spacing) / 2f);
                row.raycastPadding = new Vector4(-rowHitPadding.x, inset, -rowHitPadding.x, inset);
            }

            _splitTexts = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            RefreshPage();
            RefreshTargets();
        }

        private void RefreshTargets()
        {
            for (var i = 0; i < _strings.Length; i++)
            {
                var active = !_isRotating && !_crossing && PageOffset + i == _numberToCrossOut &&
                             _numberToCrossOut < _strikesContained.Length && _numberToCrossOut < _splitTexts.Length;
                _stringsEffects[i].enabled = active;
                _stringsTriggers[i].enabled = active;
                _strings[i].raycastTarget = active;
            }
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
            if (_crossing) return;
            _isRotating = true;
            RefreshTargets();
            var teachingFlip = _swipeTween.isAlive;
            HideSwipeHint();
            G.Get<SoundController>().ActionHandle.PlayPhoto();
            _rotated = !_rotated;
            
            var midEuler = new Vector3(transform.localEulerAngles.x, 90f, transform.localEulerAngles.z);
            await Tween.LocalRotation(transform, midEuler, duration: 0.25f, ease: Ease.InQuad);
            if (revision != _revision) return;

            RefreshPage();
            
            var targetEuler = new Vector3(transform.localEulerAngles.x, 0f, transform.localEulerAngles.z);
            await Tween.LocalRotation(transform, targetEuler, duration: 0.25f, ease: Ease.OutQuad);
            if (revision != _revision) return;
            
            _isRotating = false;
            RefreshTargets();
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

            RefreshTargets();
            
            SimulateHover().Forget();
        }
    }
}

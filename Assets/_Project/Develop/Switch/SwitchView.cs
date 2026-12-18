using System.Collections.Generic;
using _Project.Develop.Anomaly.Anxiety;
using _Project.Develop.Configs;
using _Project.Develop.Input;
using _Project.Develop.Switch.Scenes;
using _Project.Develop.UI.Curtain;
using _Project.Develop.UI.HUD;
using _Project.Develop.UI;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace _Project.Develop.Switch
{
    public class SwitchView : MonoBehaviour
    {
        [SerializeField] private List<Button> buttons;
        
        private CanvasGroup _group;
        
        private bool _init;
        public bool Resetting { get; private set; }
        private DirectionsData _currentDirections;

        private void LateUpdate()
        {
            if (_currentDirections == null || _group == null || !_group.interactable) return;
            var dialogue = G.Get<DialogueController>();
            for (var i = 0; i < buttons.Count; i++)
            {
                var target = i switch
                {
                    0 => _currentDirections.left,
                    1 => _currentDirections.right,
                    2 => _currentDirections.bottom,
                    3 => _currentDirections.up,
                    4 => _currentDirections.things,
                    _ => null
                };
                buttons[i].interactable = !string.IsNullOrEmpty(target) && dialogue.CanNavigateTo(target) &&
                    (i < 3 || G.Get<UICurtain>().BothOpen);
            }
        }

        private void Start()
        {
            _group = GetComponent<CanvasGroup>();
        }
        
        public void Init(SwitchController controller)
        {
            buttons[0].onClick.AddListener(controller.MoveLeft);
            buttons[1].onClick.AddListener(controller.MoveRight);
            buttons[2].onClick.AddListener(controller.MoveBottom);
            buttons[3].onClick.AddListener(controller.MoveUp);
            buttons[4].onClick.AddListener(controller.MoveThings);
            
            G.Get<InputController>().Player.Player.Navigate.performed += OnNavigate;
            
            var eventBus = G.Get<EventBus>();
            
            eventBus.BothSidesChanged += OnBothSidesChanged;
            eventBus.Pause += OnPause;
            eventBus.Resume += OnResume;
            eventBus.EffectApply += OnPause;
            eventBus.EffectRemove += OnResume;
            eventBus.SceneReset += OnSceneReset;
            eventBus.PreSceneReset += OnPreSceneReset;
            eventBus.SceneReady += OnSceneReady;
        }
        
        private void OnBothSidesChanged()
        {
            buttons[3].interactable = G.Get<UICurtain>().BothOpen;
            buttons[4].interactable = G.Get<UICurtain>().BothOpen;
        }

        private void OnPause()
        {
            Tween.StopAll(_group);
            if (_group.alpha != 0) Tween.Alpha(_group, endValue: 0f, duration: 0.3f, Ease.InOutSine, useUnscaledTime: true);
            _group.interactable = false;
        }

        private void OnResume()
        {
            if (Resetting || _currentDirections == null) return;
            Tween.Alpha(_group, endValue: 1f, duration: 0.4f, Ease.InOutSine).OnComplete(() => _group.interactable = true);
        }

        private void OnPreSceneReset()
        {
            Resetting = true;
            _group.interactable = false;
        }

        private void OnSceneReady() => Resetting = false;

        private void OnSceneReset()
        {
            _init = false;
        }
        
        private void OnNavigate(InputAction.CallbackContext ctx)
        {
            if (_group == null || !_group.interactable) return;
            var direction = ctx.ReadValue<Vector2>();
            if (direction.x < 0 && buttons[0].interactable) buttons[0].onClick.Invoke();
            else if (direction.x > 0 && buttons[1].interactable) buttons[1].onClick.Invoke();
            else if (direction.y < 0 && buttons[2].interactable) buttons[2].onClick.Invoke();
            else if (direction.y > 0 && buttons[3].interactable) buttons[3].onClick.Invoke();
            else if (direction.y > 0 && buttons[4].interactable) buttons[4].onClick.Invoke();
        }
        
        public async UniTask ChangeLocation(BaseLocation current, BaseLocation target)
        {
            InteractButtons(null);
            if (Resetting) SetVisibleDirections(target.Config.directions);
            
            if (current != null)
            {
                if (current.Config.key == "Workplace")
                    G.Get<AnxietyController>().EndTutorialReturn();
                G.Get<DialogueController>().SetLocationVisible(false, current.TransitionTime, current.TransitionEase);
                if (current.Config.key != "Editing") G.Get<UIBar>().Hide(current.TransitionTime, current.TransitionEase);
                
                current.UpdateLight(initial: false).Forget();
                await current.Hide(current.TransitionTime, current.TransitionEase);
                if (current is EditingLocation editing && target.Config.key == "Workplace" &&
                    DialogueController.TutorialInProgress)
                    G.Get<AnxietyController>().BeginTutorialReturn(editing.AnxietyRate);
            }

            target.UpdateLight(initial: target.Config.key == "Window" || G.Get<UICurtain>().BothOpen).Forget();
            G.Get<DialogueController>().SetLocationVisible(true, target.TransitionTime, target.TransitionEase, target.Config.key);
            if (_init) _ = target.Show();
            else
            {
                await target.Show();
                _init = true;
            }
            
            if (target.Config.key != "Editing") G.Get<UIBar>().Show(target.TransitionTime, target.TransitionEase);
            
            InteractButtons(target.Config.directions);
        }
        
        private void InteractButtons(DirectionsData directions)
        {
            _currentDirections = directions;
            if (directions == null)
            {
                OnPause();
                return;
            }
            
            SetVisibleDirections(directions);
            OnResume();
            OnBothSidesChanged();
        }

        private void SetVisibleDirections(DirectionsData directions)
        {
            buttons[0].gameObject.SetActive(!string.IsNullOrEmpty(directions.left));
            buttons[1].gameObject.SetActive(!string.IsNullOrEmpty(directions.right));
            buttons[2].gameObject.SetActive(!string.IsNullOrEmpty(directions.bottom));
            buttons[3].gameObject.SetActive(!string.IsNullOrEmpty(directions.up));
        }

        private void OnDestroy()
        {
            var eventBus = G.Get<EventBus>();
            
            eventBus.BothSidesChanged -= OnBothSidesChanged;
            eventBus.Pause -= OnPause;
            eventBus.Resume -= OnResume;
            eventBus.EffectApply -= OnPause;
            eventBus.EffectRemove -= OnResume;
            eventBus.SceneReset -= OnSceneReset;
            eventBus.PreSceneReset -= OnPreSceneReset;
            eventBus.SceneReady -= OnSceneReady;
        }
    }
}

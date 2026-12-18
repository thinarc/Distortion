using System;
using _Project.Develop.Editing.Photo;
using _Project.Develop.Sound;
using _Project.Develop.UI;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;

namespace _Project.Develop.Editing.States
{
    public class RotateState : IState, IDisposable
    {
        private readonly EditView _editView;
        
        private EditingPhoto _photoToRotate;
        private UIEffects _effects;

        public RotateState(EditView editView) => _editView = editView;

        public RotateState WithPhoto(EditingPhoto photoToRotate)
        {
            _photoToRotate = photoToRotate;
            _effects = photoToRotate.GetComponentInParent<UIEffects>();
            return this;
        }
        
        public UniTask Enter()
        {
            G.Get<EventBus>().PhotoDown += OnPhotoDown;
            _editView.ShowPhotoTip();
            return UniTask.CompletedTask;
        }

        private void OnPhotoDown() => Flip().Forget();

        private async UniTask Flip()
        {
            var controller = G.Get<EditController>();
            var revision = controller.Revision;
            G.Get<EventBus>().PhotoDown -= OnPhotoDown;
            _editView.HidePhotoTip();
            G.Get<EventBus>().EndEditing?.Invoke();
            
            G.Get<SoundController>().ActionHandle.PlayPhoto();
            
            // Let the flip reach 180 degrees before handing rotation back to UIEffects.
            _effects.enabled = false;
            await Tween.LocalRotation(_effects.transform, endValue: new Vector3(0f, 90f, 0f), duration: 0.15f, ease: Ease.InQuad);
            if (revision != controller.Revision) return;
            
            _photoToRotate.ShowBack();
            _editView.SpotsGroup.alpha = 0;

            await Tween.LocalRotation(_effects.transform, endValue: new Vector3(0f, 180f, 0f), duration: 0.25f, ease: Ease.OutQuad);
            if (revision != controller.Revision) return;
            controller.StateController.ChangeState(controller.DecisionState.WithPhoto(_photoToRotate));
        }

        public UniTask Exit() => UniTask.CompletedTask;

        public void Dispose()
        {
            _editView.HidePhotoTip();
            G.Get<EventBus>().PhotoDown -= OnPhotoDown;
        }
    }
}

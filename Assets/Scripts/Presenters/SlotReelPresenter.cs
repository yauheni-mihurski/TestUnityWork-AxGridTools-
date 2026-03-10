using Core.Models;
using Core.UseCases;
using Core.Interfaces;
using R3;
using UnityEngine;

namespace Core.Presenters
{
    /// <summary>
    /// Presenter for one reel. Subscribes to Model and updates View; exposes StartScroll/RequestStop/WhenStopped for slot-level coordination.
    /// </summary>
    public class SlotReelPresenter : MonoBehaviour, ISlotReelPresenter
    {
        private ISlotReelView _view;
        private SlotReelModel _model;
        private SlotReelUseCase _useCase;
        private CompositeDisposable _disposable;
        private ParticleSystem _stopEffect;
        private GameObject _reelEffect;

        public void Initialize(ISlotReelView view, SlotReelModel model, SlotReelUseCase useCase)
        {
            _view = view;
            _model = model;
            _useCase = useCase;
            _disposable = new CompositeDisposable();

            _model.ContentOffsetY
                .Subscribe(offsetY => _view.SetContentOffsetY(offsetY))
                .AddTo(_disposable);

            _model.WhenStopped
                .Subscribe(_ =>
                {
                    if (_stopEffect != null)
                        _stopEffect.Play(true);
                    if (_reelEffect != null)
                        _reelEffect.SetActive(false);
                })
                .AddTo(_disposable);
        }

        /// <summary>
        /// Optional particle effect to play when this reel stops (rectangular ripple).
        /// </summary>
        public void SetStopEffect(ParticleSystem effect)
        {
            _stopEffect = effect;
        }

        private void Update()
        {
            _useCase?.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            _disposable?.Dispose();
        }

        /// <summary>
        /// Optional CFXR (or other) effect shown while reel is spinning. Enabled when StartScroll(), disabled by default.
        /// </summary>
        public void SetReelEffect(GameObject effect)
        {
            _reelEffect = effect;
        }

        public void StartScroll()
        {
            _model.RequestStart = true;
            if (_reelEffect != null)
                _reelEffect.SetActive(true);
        }

        public void RequestStop()
        {
            _model.RequestStop = true;
        }

        public Observable<Unit> WhenStoppedAsObservable()
        {
            return _model.WhenStopped;
        }
    }
}

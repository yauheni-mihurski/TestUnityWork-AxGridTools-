using Core.Models;
using Core.UseCases;
using Core.Interfaces;
using R3;
using UnityEngine;

namespace Core.Interfaces
{
    /// <summary>
    /// Presenter contract for one reel: init, scroll/stop control, optional effects, WhenStopped stream.
    /// </summary>
    public interface ISlotReelPresenter
    {
        void Initialize(ISlotReelView view, SlotReelModel model, SlotReelUseCase useCase);
        void SetStopEffect(ParticleSystem effect);
        void SetReelEffect(GameObject effect);
        void StartScroll();
        void RequestStop();
        Observable<Unit> WhenStoppedAsObservable();
    }
}

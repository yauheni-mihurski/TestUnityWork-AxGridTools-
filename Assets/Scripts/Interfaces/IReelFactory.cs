using Core.Models;
using Core.UseCases;

namespace Core.Interfaces
{
    /// <summary>
    /// Factory for reel logic (Model + UseCase). Registered in VContainer; Bootstrap creates View/Presenter and wires via Initialize.
    /// </summary>
    public interface IReelFactory
    {
        (SlotReelModel model, SlotReelUseCase useCase) Create(int index, float itemHeight, int symbolCount, float preciseStopSpeedThreshold);
    }
}

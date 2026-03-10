using Core.Interfaces;
using Core.Models;
using Core.UseCases;

namespace Core.Infrastructure
{
    public sealed class ReelFactory : IReelFactory
    {
        public (SlotReelModel model, SlotReelUseCase useCase) Create(int index, float itemHeight, int symbolCount, float preciseStopSpeedThreshold)
        {
            var model = new SlotReelModel
            {
                ItemHeight = itemHeight,
                SymbolCount = symbolCount,
                Acceleration = 800f,
                MaxSpeed = 2000f,
                Deceleration = 667f,
                PreciseStopSpeedThreshold = preciseStopSpeedThreshold
            };
            model.ContentOffsetY.Value = symbolCount > 0 ? itemHeight : 0f;

            var useCase = new SlotReelUseCase(model);
            return (model, useCase);
        }
    }
}

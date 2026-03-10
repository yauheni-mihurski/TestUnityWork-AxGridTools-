namespace Core.Interfaces
{
    /// <summary>
    /// Slot-level presenter contract: set reels and react to FSM/events (implementation subscribes to AxGrid).
    /// </summary>
    public interface ISlotPresenter
    {
        void SetReels(ISlotReelPresenter[] reels);
    }
}

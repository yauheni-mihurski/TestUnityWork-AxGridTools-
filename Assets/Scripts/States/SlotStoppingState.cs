using AxGrid;
using AxGrid.FSM;
using AxGrid.Model;

namespace Core.States
{
    [State("SlotStopping")]
    public class SlotStoppingState : FSMState
    {
        [Bind("SlotAllReelsStopped")]
        private void OnAllStopped()
        {
            Log.Debug("[Slot] All reels stopped -> Idle");
            Settings.Model.Set("BtnStartEnable", true);
            Settings.Model.Set("BtnStopEnable", false);
            Parent.Change("SlotIdle");
        }

        [Exit]
        private void ExitThis() { }
    }
}

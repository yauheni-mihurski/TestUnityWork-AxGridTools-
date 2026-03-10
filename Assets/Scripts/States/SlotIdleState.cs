using AxGrid;
using AxGrid.FSM;
using AxGrid.Model;

namespace Core.States
{
    [State("SlotIdle")]
    public class SlotIdleState : FSMState
    {
        [Enter]
        private void EnterThis()
        {
            Log.Debug("[Slot] State: Idle (Start enabled, Stop disabled)");
            Settings.Model.Set("BtnStartEnable", true);
            Settings.Model.Set("BtnStopEnable", false);
        }

        [Bind("SlotStart")]
        private void OnStart()
        {
            Log.Debug("[Slot] SlotStart -> spinning");
            Settings.Model.Set("BtnStartEnable", false);
            Settings.Model.Set("BtnStopEnable", false);
            Settings.Model.EventManager.Invoke("SlotStartScroll");
            Parent.Change("SlotSpinning");
        }

        [Exit]
        private void ExitThis() { }
    }
}

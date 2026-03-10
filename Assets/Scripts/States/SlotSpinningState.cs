using AxGrid;
using AxGrid.FSM;
using AxGrid.Model;

namespace Core.States
{
    [State("SlotSpinning")]
    public class SlotSpinningState : FSMState
    {
        [Enter]
        private void EnterThis()
        {
            Settings.Model.Set("SlotStopAllowed", false);
        }

        [One(3f)]
        private void AllowStop()
        {
            Log.Debug("[Slot] 3 sec passed -> Stop button enabled");
            Settings.Model.Set("SlotStopAllowed", true);
            Settings.Model.Set("BtnStopEnable", true);
        }

        [Bind("SlotStop")]
        private void OnStop()
        {
            if (!Settings.Model.GetBool("SlotStopAllowed", false))
                return;
            Settings.Model.Set("BtnStopEnable", false);
            Settings.Model.EventManager.Invoke("SlotStopScroll");
            Parent.Change("SlotStopping");
        }

        [Exit]
        private void ExitThis() { }
    }
}

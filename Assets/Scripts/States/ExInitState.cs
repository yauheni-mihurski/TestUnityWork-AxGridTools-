using AxGrid;
using AxGrid.FSM;
using UnityEngine;

namespace Core.States
{
    [State("ExInit")]
    public class ExInitState : FSMState
    {
        [Enter]
        private void EnterThis()
        {
            Log.Debug($"{Parent.CurrentStateName} ENTER");
            Parent.Change("SlotIdle");
        }

        [Exit]
        private void ExitThis()
        {
            Log.Debug($"{Parent.CurrentStateName} EXIT");
        }
    }
}

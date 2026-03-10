using AxGrid;
using AxGrid.Base;
using UnityEngine;

namespace Core.Services
{
    public class SlotButtonBridge : Binder
    {
        [OnStart]
        private void StartThis()
        {
            Model.EventManager.AddAction("OnStartClick", OnStartClick);
            Model.EventManager.AddAction("OnStopClick", OnStopClick);
        }

        [OnDestroy]
        private void DestroyThis()
        {
            Model.EventManager.RemoveAction("OnStartClick", OnStartClick);
            Model.EventManager.RemoveAction("OnStopClick", OnStopClick);
        }

        private void OnStartClick()
        {
            Log.Debug("[Slot] Start clicked -> FSM SlotStart");
            Settings.Fsm?.Invoke("SlotStart");
        }

        private void OnStopClick()
        {
            Log.Debug("[Slot] Stop clicked -> FSM SlotStop");
            Settings.Fsm?.Invoke("SlotStop");
        }
    }
}

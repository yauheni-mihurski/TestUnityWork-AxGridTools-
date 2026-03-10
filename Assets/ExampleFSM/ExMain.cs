using AxGrid;
using AxGrid.Base;
using AxGrid.FSM;
using AxGrid.Model;
using Core.Infrastructure;
using UnityEngine;
using VContainer.Unity;

namespace ExampleFSM
{
    public class ExMain : MonoBehaviourExtBind
    {
        [OnAwake]
        private void AwakeThis()
        {
            Log.Debug("ExMain Awake");
        }
        
        [OnStart]
        private void StartThis()
        {
            Log.Debug("ExMain Start");
            // FSM is created and started by GameLifetimeScope

            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            var slotGo = new GameObject("SlotBootstrap");
            slotGo.transform.SetParent(canvas.transform, false);
            slotGo.AddComponent<SlotBootstrap>();

            var scope = FindFirstObjectByType<Core.Infrastructure.GameLifetimeScope>();
            if (scope != null && scope.Container != null)
                scope.Container.InjectGameObject(slotGo);
        }

        [OnUpdate]
        private void UpdateThis()
        {
            if (Settings.Fsm == null) return;
            Settings.Fsm.Update(Time.deltaTime);
        }
        
        [OnRefresh(2f)]
        private void RefreshThis()
        {
            Log.Debug("ExMain Refresh 2 sec");
            if (Settings.Fsm != null)
                Settings.Fsm.Invoke("MonoToFsmEvent");
        }

        [OnDelay(1f)]
        private void DelayTwoSec()
        {
            Log.Debug("ExMain Delay 1 sec");
        }
        
        [Bind("OnOneStateLoopCountChanged")]
        private void BindEventOne()
        {
            Log.Debug($"ExMain FsmToMonoEvent, COUNT loop one state = {Settings.Model.GetInt("OneStateLoopCount")}");
            
        }
        
        [Bind("FsmToMonoEvent")]
        private void BindEventTwo()
        {
            Log.Debug("ExMain FsmToMonoEvent");
        }
        

        
    }
}

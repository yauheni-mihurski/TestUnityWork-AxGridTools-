using AxGrid;
using AxGrid.FSM;
using AxGrid.Model;
using Core.Configs;
using Core.Interfaces;
using Core.States;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Core.Infrastructure
{
    /// <summary>
    /// Composition root: registers FSM, Model, Canvas, SlotSymbolsConfig, IReelFactory and wires them to AxGrid Settings after build.
    /// </summary>
    public class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private SlotSymbolsConfig _slotSymbolsConfig;

        protected override void Configure(IContainerBuilder builder)
        {
            var config = _slotSymbolsConfig != null ? _slotSymbolsConfig : ScriptableObject.CreateInstance<SlotSymbolsConfig>();
            builder.RegisterInstance(config);

            builder.RegisterInstance(new ReelStopEffectPrefabProvider { Prefab = config.ReelStopEffectPrefab });

            builder.Register<IReelFactory, ReelFactory>(Lifetime.Singleton);

            var fsm = new FSM();
            fsm.Add(new ExInitState());
            fsm.Add(new ExReadyState());
            fsm.Add(new ExStateOneState());
            fsm.Add(new ExStateTwoState());
            fsm.Add(new SlotIdleState());
            fsm.Add(new SlotSpinningState());
            fsm.Add(new SlotStoppingState());

            builder.RegisterInstance(fsm);

            if (Settings.Model != null)
                builder.RegisterInstance(Settings.Model);

            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas != null)
                builder.RegisterInstance(canvas);

            builder.RegisterBuildCallback(resolver =>
            {
                var resolvedFsm = resolver.Resolve<FSM>();
                Settings.Fsm = resolvedFsm;
                Settings.Fsm.Start("ExInit");
            });
        }
    }

    /// <summary>
    /// Провайдер префаба эффекта остановки рельса (для инжекта в SlotBootstrap). Prefab может быть null.
    /// </summary>
    public class ReelStopEffectPrefabProvider
    {
        public GameObject Prefab { get; set; }
    }
}

using R3;
using UnityEngine;

namespace Core.Models
{
    /// <summary>
    /// Model for a single slot reel. UseCase reads/writes state; Presenter subscribes to ContentOffsetY and WhenStopped.
    /// </summary>
    public class SlotReelModel
    {
        public float ItemHeight { get; set; } = 200f;
        public float Acceleration { get; set; } = 800f;
        public float MaxSpeed { get; set; } = 2000f;
        public float Deceleration { get; set; } = 667f;
        public float PreciseStopSpeedThreshold { get; set; } = 100f;

        public int SymbolCount { get; set; }

        /// <summary>Current vertical offset of the content (logical). UseCase updates; Presenter pushes to View.</summary>
        public ReactiveProperty<float> ContentOffsetY { get; } = new ReactiveProperty<float>(0f);

        /// <summary>Current speed (positive = scrolling down). UseCase only.</summary>
        public float CurrentSpeed { get; set; }

        /// <summary>UseCase sets from request flags and internal logic.</summary>
        public bool IsSpinning { get; set; }
        public bool StopRequested { get; set; }
        public bool PreciseStopComputed { get; set; }
        public float PreciseStopTargetY { get; set; }
        public float PreciseStopDeceleration { get; set; }

        /// <summary>True when reel has fully stopped. UseCase sets; Presenter subscribes.</summary>
        public ReactiveProperty<bool> IsStopped { get; } = new ReactiveProperty<bool>(true);

        /// <summary>One-shot: fired when reel stops. UseCase calls OnNext.</summary>
        public Subject<Unit> WhenStopped { get; } = new Subject<Unit>();

        /// <summary>Presenter sets to true; UseCase reads and starts spin, then clears.</summary>
        public bool RequestStart { get; set; }
        /// <summary>Presenter sets to true; UseCase reads and begins stop, then uses as ongoing flag.</summary>
        public bool RequestStop { get; set; }
    }
}

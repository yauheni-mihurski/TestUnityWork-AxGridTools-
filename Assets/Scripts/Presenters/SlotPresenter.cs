using System.Collections;
using AxGrid;
using AxGrid.Base;
using Core.Interfaces;
using R3;
using UnityEngine;

namespace Core.Presenters
{
    /// <summary>
    /// Slot-level presenter: subscribes to AxGrid SlotStartScroll/SlotStopScroll, drives reel presenters, invokes FSM when all reels stopped.
    /// </summary>
    public class SlotPresenter : Binder, ISlotPresenter
    {
        private ISlotReelPresenter[] _reels = System.Array.Empty<ISlotReelPresenter>();
        [SerializeField] private float _reelStopDelay = 1f;

        public void SetReels(ISlotReelPresenter[] reels)
        {
            _reels = reels ?? System.Array.Empty<ISlotReelPresenter>();
        }

        [OnStart]
        private void StartThis()
        {
            Model.EventManager.AddAction("SlotStartScroll", OnSlotStartScroll);
            Model.EventManager.AddAction("SlotStopScroll", OnSlotStopScroll);
        }

        [OnDestroy]
        private void DestroyThis()
        {
            Model.EventManager.RemoveAction("SlotStartScroll", OnSlotStartScroll);
            Model.EventManager.RemoveAction("SlotStopScroll", OnSlotStopScroll);
            StopAllCoroutines();
        }

        private void OnSlotStartScroll()
        {
            foreach (var reel in _reels)
            {
                if (reel != null)
                    reel.StartScroll();
            }
        }

        private void OnSlotStopScroll()
        {
            if (_reels == null || _reels.Length == 0)
            {
                InvokeAllReelsStopped();
                return;
            }
            SubscribeAllReelsStopped();
            var r0 = _reels[0];
            if (r0 == null) return;
            r0.RequestStop();
            StartCoroutine(RequestStopReelWithDelays());
        }

        private IEnumerator RequestStopReelWithDelays()
        {
            if (_reels.Length >= 2 && _reels[1] != null)
            {
                yield return new WaitForSeconds(_reelStopDelay);
                _reels[1].RequestStop();
            }
            if (_reels.Length >= 3 && _reels[2] != null)
            {
                yield return new WaitForSeconds(_reelStopDelay);
                _reels[2].RequestStop();
            }
        }

        private void SubscribeAllReelsStopped()
        {
            if (_reels == null || _reels.Length < 3)
                return;
            var r0 = _reels[0];
            var r1 = _reels[1];
            var r2 = _reels[2];
            if (r0 == null || r1 == null || r2 == null)
                return;

            Observable
                .CombineLatest(
                    r0.WhenStoppedAsObservable().Take(1),
                    r1.WhenStoppedAsObservable().Take(1),
                    r2.WhenStoppedAsObservable().Take(1))
                .Take(1)
                .Subscribe(_ => InvokeAllReelsStopped())
                .AddTo(gameObject);
        }

        private void InvokeAllReelsStopped()
        {
            Settings.Fsm?.Invoke("SlotAllReelsStopped");
        }
    }
}

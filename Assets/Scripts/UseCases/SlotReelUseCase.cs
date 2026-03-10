using Core.Models;
using R3;
using UnityEngine;

namespace Core.UseCases
{
    /// <summary>
    /// Reel spin/brake logic. Only knows SlotReelModel. Call Tick(deltaTime) every frame.
    /// </summary>
    public class SlotReelUseCase
    {
        private readonly SlotReelModel _model;

        public SlotReelUseCase(SlotReelModel model)
        {
            _model = model;
        }

        public void Tick(float dt)
        {
            if (_model.SymbolCount == 0)
                return;

            if (_model.RequestStart)
            {
                _model.RequestStart = false;
                _model.RequestStop = false;
                _model.IsSpinning = true;
                _model.StopRequested = false;
                _model.PreciseStopComputed = false;
                _model.CurrentSpeed = 0f;
                _model.IsStopped.Value = false;
            }

            if (_model.RequestStop)
                _model.StopRequested = true;

            if (!_model.IsSpinning)
                return;

            float itemHeight = _model.ItemHeight;
            float contentOffsetY = _model.ContentOffsetY.Value;

            if (_model.StopRequested)
            {
                if (_model.CurrentSpeed <= _model.PreciseStopSpeedThreshold && !_model.PreciseStopComputed)
                {
                    _model.PreciseStopComputed = true;
                    float wrappedY = contentOffsetY; // already in [0, itemHeight]
                    float targetY = Mathf.Floor(wrappedY / itemHeight) * itemHeight;
                    _model.PreciseStopTargetY = Mathf.Clamp(targetY, 0f, itemHeight);
                    float D = wrappedY - _model.PreciseStopTargetY;
                    if (D <= itemHeight * 0.01f)
                    {
                        _model.ContentOffsetY.Value = _model.PreciseStopTargetY;
                        _model.CurrentSpeed = 0f;
                        FinishStop();
                        return;
                    }
                    _model.PreciseStopDeceleration = (_model.CurrentSpeed * _model.CurrentSpeed) / (2f * D);
                }

                contentOffsetY -= _model.CurrentSpeed * dt;
                _model.ContentOffsetY.Value = WrapToStoredRange(contentOffsetY, itemHeight);

                float a = _model.PreciseStopComputed ? _model.PreciseStopDeceleration : _model.Deceleration;
                _model.CurrentSpeed -= a * dt;

                contentOffsetY = _model.ContentOffsetY.Value;
                if (_model.PreciseStopComputed && Mathf.Abs(contentOffsetY - _model.PreciseStopTargetY) <= itemHeight * 0.005f)
                {
                    _model.ContentOffsetY.Value = _model.PreciseStopTargetY;
                    _model.CurrentSpeed = 0f;
                    FinishStop();
                    return;
                }
                if (_model.CurrentSpeed <= 0f)
                {
                    _model.CurrentSpeed = 0f;
                    float snapY = _model.PreciseStopComputed ? _model.PreciseStopTargetY : GetSnapTargetY(contentOffsetY);
                    _model.ContentOffsetY.Value = snapY;
                    FinishStop();
                    return;
                }
            }
            else
            {
                _model.CurrentSpeed += _model.Acceleration * dt;
                if (_model.CurrentSpeed > _model.MaxSpeed)
                    _model.CurrentSpeed = _model.MaxSpeed;
                contentOffsetY -= _model.CurrentSpeed * dt;
                _model.ContentOffsetY.Value = WrapToStoredRange(contentOffsetY, itemHeight);
            }
        }

        /// <summary>
        /// Like old View: keep stored offset in [0, itemHeight] so Y never goes above 180. When &lt;= 0 add itemHeight, when &gt; itemHeight subtract.
        /// </summary>
        private static float WrapToStoredRange(float offset, float itemHeight)
        {
            while (offset <= 0f) offset += itemHeight;
            while (offset > itemHeight) offset -= itemHeight;
            return offset;
        }

        private void FinishStop()
        {
            _model.IsSpinning = false;
            _model.StopRequested = false;
            _model.RequestStop = false;
            _model.PreciseStopComputed = false;
            _model.IsStopped.Value = true;
            _model.WhenStopped.OnNext(Unit.Default);
        }

        private float GetSnapTargetY(float offset)
        {
            if (_model.SymbolCount == 0) return 0f;
            float itemHeight = _model.ItemHeight;
            float target = Mathf.Round(offset / itemHeight) * itemHeight;
            return Mathf.Clamp(target, 0f, itemHeight);
        }
    }
}
